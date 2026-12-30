using AgentForge.Modules.Access;
using Npgsql;

namespace AgentForge.Infrastructure.Persistence;

// The installation's connection row is locked before every gate check and
// through the corresponding claim, connector entry, isolation or completion.
internal static class DispatchGate
{
    internal static async Task<DispatchControls> Load(NpgsqlConnection db, Guid installation)
    {
        await using var query = new NpgsqlCommand("""
            SELECT DISTINCT ON (target) target,action,sequence
            FROM access.control_commands
            WHERE installation=$1 AND action IN ('Pause','Resume')
            ORDER BY target,sequence DESC
            """, db);
        query.Parameters.AddWithValue(installation);
        long revision = 0;
        var held = new HashSet<string>();
        await using var row = await query.ExecuteReaderAsync();
        while (await row.ReadAsync())
        {
            revision = Math.Max(revision, row.GetInt64(2));
            if (row.GetString(1) == "Pause") held.Add(row.GetString(0));
        }
        return new(revision.ToString(System.Globalization.CultureInfo.InvariantCulture), held);
    }

    internal static async Task<int> Reserved(NpgsqlConnection db)
    {
        await using var query = new NpgsqlCommand("""
            SELECT count(*)::int FROM access.read_flights f
            WHERE NOT EXISTS (SELECT FROM access.read_isolations WHERE intent_id=f.intent_id)
              AND NOT EXISTS (SELECT FROM access.permission_dispatches WHERE intent_id=f.intent_id)
            """, db);
        return (int)(await query.ExecuteScalarAsync())!;
    }

    // Isolation is the fence in this simulator. It removes access to every
    // dependent fragment and vetoes advancement, even for a late return.
    internal static async Task IsolateInactive(NpgsqlConnection db)
    {
        await using var command = new NpgsqlCommand("""
            INSERT INTO access.read_isolations(intent_id,reason)
            SELECT f.intent_id,CASE e.state WHEN 'Ended' THEN 'run_ended'
                WHEN 'Elapsed' THEN 'grant_elapsed' ELSE 'grant_inactive' END
            FROM access.read_flights f
            JOIN access.permission_events e ON e.source=f.intent_id
            WHERE e.state IN ('Revoked','Ended','Elapsed')
              AND NOT EXISTS (SELECT FROM access.permission_dispatches WHERE intent_id=f.intent_id)
            ON CONFLICT DO NOTHING
            """, db);
        await command.ExecuteNonQueryAsync();
    }

    internal static async Task IsolateStale(NpgsqlConnection db, string revision)
    {
        await using var command = new NpgsqlCommand("""
            WITH RECURSIVE compatible(revision) AS (
                SELECT $1::text UNION
                SELECT p.previous FROM access.permission_promotions p JOIN compatible c ON c.revision=p.revision
            )
            INSERT INTO access.read_isolations(intent_id,reason)
            SELECT f.intent_id,'settings_stale' FROM access.read_flights f
            JOIN access.read_audit a ON a.id=f.decision_id
            WHERE NOT EXISTS (SELECT FROM compatible WHERE revision=a.revision)
              AND NOT EXISTS (SELECT FROM access.permission_dispatches WHERE intent_id=f.intent_id)
            ON CONFLICT DO NOTHING
            """, db);
        command.Parameters.AddWithValue(revision);
        await command.ExecuteNonQueryAsync();
    }
}
