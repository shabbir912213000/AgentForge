using AgentForge.Modules.Access;
using Npgsql;

namespace AgentForge.Infrastructure.Persistence;

// For trusted dispatchers only. No operator or agent endpoint can register an
// attempt. One run keeps its project and identity across all of its attempts.
public sealed class BackgroundReaders(Fixture fixture, ReaderDefinitions definitions)
{
    public async Task<ReaderAttempt> Register(string project, string reader, Guid run, Guid attempt)
    {
        var identity = definitions.Background(project, reader, run, attempt);
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();
        await using var gate = new NpgsqlCommand(
            "SELECT id FROM projects.connections WHERE installation=$1 FOR UPDATE", db);
        gate.Parameters.AddWithValue(fixture.Id);
        if (await gate.ExecuteScalarAsync() == null) throw new InvalidOperationException("Missing connection.");
        if (await Lookup(db, attempt) == identity) return identity;
        (await DispatchGate.Load(db, fixture.Id)).RequireAssignment(project, reader);
        await using var record = new NpgsqlCommand("""
            INSERT INTO access.background_runs VALUES ($1,$2,$3,$4) ON CONFLICT DO NOTHING
            """, db);
        record.Parameters.AddWithValue(run);
        record.Parameters.AddWithValue(project);
        record.Parameters.AddWithValue(reader);
        record.Parameters.AddWithValue(identity.DefinitionDigest);
        await record.ExecuteNonQueryAsync();
        await using var bind = new NpgsqlCommand("""
            INSERT INTO access.reader_attempts (attempt_id,run_id) VALUES ($1,$2) ON CONFLICT DO NOTHING
            """, db);
        bind.Parameters.AddWithValue(attempt);
        bind.Parameters.AddWithValue(run);
        await bind.ExecuteNonQueryAsync();
        if (await Lookup(db, attempt) != identity)
            throw new InvalidOperationException("Background assignment conflict.");
        await tx.CommitAsync();
        return identity;
    }

    public async Task<ReaderAttempt?> Resolve(Guid attempt)
    {
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        return await Lookup(db, attempt);
    }

    static async Task<ReaderAttempt?> Lookup(NpgsqlConnection db, Guid attempt)
    {
        await using var select = new NpgsqlCommand("""
            SELECT project,reader,run_id,definition_digest FROM access.reader_attempts
            JOIN access.background_runs USING (run_id) WHERE attempt_id=$1
            """, db);
        select.Parameters.AddWithValue(attempt);
        await using var row = await select.ExecuteReaderAsync();
        return await row.ReadAsync() ? new(row.GetString(0), row.GetString(1), row.GetGuid(2), attempt, row.GetString(3)) : null;
    }
}
