using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AgentForge.Modules.Projects;
using Npgsql;

namespace AgentForge.Infrastructure.Connectors;

public interface IConnectorCredentials
{
    Task<Guid> Replace(NpgsqlConnection db, string connection, Guid? previous, string secret);
    // Local storage only. Rendering a checklist must never initiate a provider request.
    Task<bool> CanResolveLocally(NpgsqlConnection db, string connection, Guid reference);
    Task<bool> Check(NpgsqlConnection db, string connection, Guid reference, string trackerScope);
}

// The host key stays with the API. Different keys protect the local vault and
// command fingerprints. Even a short fictional value cannot be tested offline
// against an unkeyed digest in an audit or a settings export.
public sealed class InstallationKeys
{
    readonly byte[] encryption;
    readonly byte[] signing;

    public InstallationKeys(Guid installation, byte[] master)
    {
        if (master.Length != 32) throw new InvalidOperationException("Invalid connector key.");
        encryption = HMACSHA256.HashData(master, Encoding.UTF8.GetBytes($"credentials/v1/{installation}"));
        signing = HMACSHA256.HashData(master, Encoding.UTF8.GetBytes($"settings/v1/{installation}"));
    }

    public byte[] Sign(object value)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value);
        try { return HMACSHA256.HashData(signing, bytes); }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }

    internal AesGcm Cipher() => new(encryption, 16);
}

public sealed class LocalCredentials(InstallationKeys keys) : IConnectorCredentials
{
    static bool Fictional(string? secret) => secret is { Length: >= 18 and <= 106 } &&
        secret.StartsWith("fictional-", StringComparison.Ordinal) && secret.AsSpan(10).IndexOfAnyExcept(
            System.Buffers.SearchValues.Create("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789")) < 0;

    public async Task<Guid> Replace(NpgsqlConnection db, string connection, Guid? previous, string secret)
    {
        if (!Fictional(secret)) throw new SettingsConflict("invalid_credential");
        var reference = Guid.NewGuid();
        var bytes = Encoding.UTF8.GetBytes(secret);
        var envelope = new byte[28 + bytes.Length];
        try
        {
            RandomNumberGenerator.Fill(envelope.AsSpan(0, 12));
            using var cipher = keys.Cipher();
            cipher.Encrypt(envelope.AsSpan(0, 12), bytes, envelope.AsSpan(28), envelope.AsSpan(12, 16),
                Encoding.UTF8.GetBytes($"{connection}/{reference}"));
        }
        finally { CryptographicOperations.ZeroMemory(bytes); }
        await using var insert = new NpgsqlCommand("INSERT INTO connectors.credentials VALUES ($1,$2)", db);
        insert.Parameters.AddWithValue(reference);
        insert.Parameters.AddWithValue(envelope);
        await insert.ExecuteNonQueryAsync();
        if (previous is Guid old)
        {
            await using var delete = new NpgsqlCommand("DELETE FROM connectors.credentials WHERE reference=$1", db);
            delete.Parameters.AddWithValue(old);
            await delete.ExecuteNonQueryAsync();
        }
        return reference;
    }

    // Fixed local adapter. No account discovery, ticket read or agent grant.
    public async Task<bool> Check(NpgsqlConnection db, string connection, Guid reference, string trackerScope) =>
        connection == "fictional" && trackerScope is "STORE" or "FIN" &&
        await CanResolveLocally(db, connection, reference);

    public async Task<bool> CanResolveLocally(NpgsqlConnection db, string connection, Guid reference)
    {
        await using var select = new NpgsqlCommand("SELECT sealed_value FROM connectors.credentials WHERE reference=$1", db);
        select.Parameters.AddWithValue(reference);
        if (await select.ExecuteScalarAsync() is not byte[] envelope || envelope.Length is < 46 or > 134) return false;
        var bytes = new byte[envelope.Length - 28];
        try
        {
            using var cipher = keys.Cipher();
            cipher.Decrypt(envelope.AsSpan(0, 12), envelope.AsSpan(28), envelope.AsSpan(12, 16), bytes,
                Encoding.UTF8.GetBytes($"{connection}/{reference}"));
            return bytes.AsSpan().StartsWith("fictional-"u8);
        }
        catch (CryptographicException) { return false; }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }
}
