using AgentForge.Modules.Access;
using Npgsql;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace AgentForge.Infrastructure.Persistence;

public sealed class SessionStore(Fixture fixture, LocalSessions policy)
{
    public async Task<(string Token, DateTimeOffset Deadline)?> Exchange(string? code, string origin)
    {
        if (code is not { Length: 32 } || !code.All(char.IsAsciiHexDigit)) return null;
        var token = LocalSessions.NewSession();
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT access.exchange($1,$2,$3,$4,$5)", db);
        cmd.Parameters.AddWithValue(fixture.Id);
        cmd.Parameters.AddWithValue(LocalSessions.Digest(code));
        cmd.Parameters.AddWithValue(LocalSessions.Digest(token));
        cmd.Parameters.AddWithValue(origin);
        cmd.Parameters.AddWithValue(policy.SessionLifetime);
        return await cmd.ExecuteScalarAsync() is DateTime expires ? (token, new DateTimeOffset(expires)) : null;
    }

    public async Task<OperatorSession?> Lookup(string? token, string origin, CancellationToken cancellation)
    {
        if (token is not { Length: 64 } || !token.All(char.IsAsciiHexDigit)) return null;
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync(cancellation);
        await using var cmd = new NpgsqlCommand("SELECT * FROM access.authorize($1,$2,$3)", db);
        cmd.Parameters.AddWithValue(fixture.Id);
        cmd.Parameters.AddWithValue(LocalSessions.Digest(token));
        cmd.Parameters.AddWithValue(origin);
        await using var reader = await cmd.ExecuteReaderAsync(cancellation);
        return await reader.ReadAsync(cancellation)
            ? new(reader.GetGuid(0), reader.GetGuid(1), reader.GetFieldValue<DateTimeOffset>(2))
            : null;
    }

    public async Task SignOut(string token)
    {
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT access.sign_out($1,$2)", db);
        cmd.Parameters.AddWithValue(fixture.Id);
        cmd.Parameters.AddWithValue(LocalSessions.Digest(token));
        await cmd.ExecuteNonQueryAsync();
    }
}

public static class HostOperator
{
    [DllImport("libc")]
    static extern uint geteuid();

    // The first host migration enrolls the OS principal. Never accept a user
    // name, account id or reset instruction from an environment variable.
    static byte[] Account()
    {
        if (!OperatingSystem.IsWindows()) return LocalSessions.Digest($"uid:{geteuid()}");
        using var current = WindowsIdentity.GetCurrent();
        var sid = current.User?.Value ?? throw new InvalidOperationException("Host identity unavailable");
        return LocalSessions.Digest(sid);
    }

    public static async Task Enroll(NpgsqlConnection db, Guid installation)
    {
        await using var tx = await db.BeginTransactionAsync();
        await using var insert = new NpgsqlCommand("""
            INSERT INTO access.operators (installation, host_account)
            VALUES ($1, $2) ON CONFLICT DO NOTHING
            """, db);
        insert.Parameters.AddWithValue(installation);
        insert.Parameters.AddWithValue(Account());
        await insert.ExecuteNonQueryAsync();
        var actor = await RequireAccount(db, installation);
        // Preserve the original S1 idempotency scope across the migration.
        await using var migrate = new NpgsqlCommand("""
            UPDATE runs."Commands" SET "Actor" = $1
            WHERE "Installation" = $2 AND "Actor" = 'fictional-operator'
            """, db);
        migrate.Parameters.AddWithValue(actor.ToString("D"));
        migrate.Parameters.AddWithValue(installation);
        await migrate.ExecuteNonQueryAsync();
        await tx.CommitAsync();
    }

    static async Task<Guid> RequireAccount(NpgsqlConnection db, Guid installation)
    {
        await using var check = new NpgsqlCommand("""
            SELECT actor FROM access.operators WHERE installation = $1 AND host_account = $2 FOR UPDATE
            """, db);
        check.Parameters.AddWithValue(installation);
        check.Parameters.AddWithValue(Account());
        return await check.ExecuteScalarAsync() is Guid actor
            ? actor : throw new InvalidOperationException("Run as the enrolled host operator");
    }

    public static async Task<string> IssueCode(NpgsqlConnection db, Guid installation, LocalSessions policy)
    {
        await using var tx = await db.BeginTransactionAsync();
        await RequireAccount(db, installation);
        await DeleteTickets(db, installation, expiredOnly: true);
        var code = LocalSessions.NewCode();
        await using var cmd = new NpgsqlCommand("""
            INSERT INTO access.codes VALUES ($1, $2, clock_timestamp() + $3)
            """, db);
        cmd.Parameters.AddWithValue(installation);
        cmd.Parameters.AddWithValue(LocalSessions.Digest(code));
        cmd.Parameters.AddWithValue(policy.CodeLifetime);
        await cmd.ExecuteNonQueryAsync();
        await tx.CommitAsync();
        return code;
    }

    public static async Task RevokeAll(NpgsqlConnection db, Guid installation)
    {
        await using var tx = await db.BeginTransactionAsync();
        await RequireAccount(db, installation);
        await DeleteTickets(db, installation, expiredOnly: false);
        await tx.CommitAsync();
    }

    static async Task DeleteTickets(NpgsqlConnection db, Guid installation, bool expiredOnly)
    {
        await using var delete = new NpgsqlCommand("""
            WITH codes AS (
                DELETE FROM access.codes WHERE installation = $1 AND (NOT $2 OR expires_at <= clock_timestamp())
            )
            DELETE FROM access.sessions WHERE installation = $1 AND (NOT $2 OR expires_at <= clock_timestamp())
            """, db);
        delete.Parameters.AddWithValue(installation);
        delete.Parameters.AddWithValue(expiredOnly);
        await delete.ExecuteNonQueryAsync();
    }
}
