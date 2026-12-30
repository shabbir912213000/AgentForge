using Npgsql;

namespace AgentForge.Infrastructure.Operations;

public sealed class OperationsRevision(Fixture fixture)
{
    // One statement sees a single committed snapshot. Count append-only records
    // plus the irreversible pending -> decided transition. Sequence maxima could
    // miss a lower-numbered transaction committing late. The fictional database
    // belongs to one installation and maintenance resets require stopped services.
    public async Task<long> Read(CancellationToken token)
    {
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync(token);
        await using var command = new NpgsqlCommand("""
            SELECT 1 +
                (SELECT count(*) + count("DecidedAt") FROM runs."Commands" WHERE "Installation"=$1) +
                (SELECT count(*) FROM access.settings_audit WHERE installation=$1) +
                (SELECT count(*) FROM access.read_audit WHERE installation=$1) +
                (SELECT count(*) FROM access.permission_commands WHERE installation=$1) +
                (SELECT count(*) FROM access.permission_events) +
                (SELECT count(*) FROM access.permission_dispatches) +
                (SELECT count(*) FROM access.control_commands WHERE installation=$1) +
                (SELECT count(*) FROM access.read_flights) +
                (SELECT count(*) FROM access.read_isolations)
            """, db) { CommandTimeout = 3 };
        command.Parameters.AddWithValue(fixture.Id);
        var revision = (long)(await command.ExecuteScalarAsync(token))!;
        return revision is > 0 and <= 9_007_199_254_740_991
            ? revision : throw new InvalidOperationException("Invalid operations revision.");
    }
}
