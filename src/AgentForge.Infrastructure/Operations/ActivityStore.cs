using AgentForge.Modules.Operations;
using Npgsql;

namespace AgentForge.Infrastructure.Operations;

public sealed class ActivityStore(Fixture fixture)
{
    // Only project trusted decision metadata. Never load run labels, submitted
    // command bodies, secrets, evidence content or unvalidated read claims.
    const string History = """
        WITH activity (id,recorded_at,source,project,run_id,reader,action,outcome,reason,revision,
                       target_project,resource,receipt_id,request_id) AS (
            SELECT "OperationId","SubmittedAt",'Run',NULL,"RunId",NULL,"Action","Disposition",
                   "Decision","ExpectedRevision"::text,NULL,NULL,"OperationId",NULL::uuid
            FROM runs."Commands" WHERE "Installation"=$1 AND "Actor"=$2::uuid::text
            UNION ALL
            SELECT a.id,a.recorded_at,'Gateway',s.project,s.run_id,s.reader,a.action,a.outcome,a.reason,
                   a.revision,a.target_project,a.resource,NULL,p.id
            FROM access.read_audit a
            LEFT JOIN access.simulations s ON s.attempt_id=a.attempt_id
                AND s.installation=a.installation AND s.actor=a.actor
            LEFT JOIN access.permission_requests p ON p.id=a.id
            WHERE a.installation=$1 AND a.actor=$2
            UNION ALL
            SELECT e.id,e.recorded_at,'Permission',s.project,s.run_id,s.reader,e.choice,e.state,a.reason,
                   a.revision,a.target_project,a.resource,e.command_id,e.request_id
            FROM access.permission_events e
            JOIN access.read_audit a ON a.id=e.request_id
            JOIN access.simulations s ON s.attempt_id=a.attempt_id
                AND s.installation=a.installation AND s.actor=a.actor
            WHERE a.installation=$1 AND a.actor=$2
            UNION ALL
            -- Ending a run with no pending or granted requests emits no request event.
            -- Use the run's immutable end record only when the command has no such rows.
            SELECT z.run_id,z.ended_at,'Permission',s.project,s.run_id,s.reader,'End','Ended',NULL,
                   NULL,NULL,NULL,z.command_id,NULL
            FROM access.simulation_ends z
            JOIN access.simulations s ON s.run_id=z.run_id AND s.actor=z.actor
            WHERE s.installation=$1 AND s.actor=$2 AND NOT EXISTS (
                SELECT FROM access.permission_requests p
                JOIN access.permission_events e ON e.request_id=p.id
                WHERE p.run_id=z.run_id AND e.command_id=z.command_id AND e.choice='End')
            UNION ALL
            SELECT d.intent_id,d.recorded_at,'Dispatch',s.project,s.run_id,s.reader,a.action,d.outcome,d.reason,
                   a.revision,a.target_project,a.resource,d.intent_id,d.request_id
            FROM access.permission_dispatches d
            JOIN access.read_audit a ON a.id=d.request_id
            JOIN access.simulations s ON s.attempt_id=a.attempt_id
                AND s.installation=a.installation AND s.actor=a.actor
            WHERE a.installation=$1 AND a.actor=$2
            UNION ALL
            SELECT request_id,recorded_at,'Settings',project,NULL,NULL,operation,'Applied',NULL,
                   revision,NULL,NULL,request_id,NULL
            FROM access.settings_audit WHERE installation=$1 AND actor=$2
            UNION ALL
            SELECT c.id,c.recorded_at,'Control',
                   CASE WHEN c.target LIKE 'project:%' THEN substr(c.target,9) ELSE s.project END,
                   s.run_id,s.reader,c.action,'Applied',NULL,c.sequence::text,NULL,
                   CASE WHEN c.action='Complete' THEN e.id::text ELSE c.target END,c.id,e.request_id
            FROM access.control_commands c
            -- Complete stores the submitted D-format UUID. Guid.TryParseExact also
            -- accepts surrounding Unicode whitespace, which SQL trim leaves intact.
            LEFT JOIN access.permission_events e ON c.action='Complete'
                AND e.id::text=lower(substring(c.target FROM '[0-9A-Fa-f-]{36}'))
            LEFT JOIN access.permission_requests p ON p.id=e.request_id
            LEFT JOIN access.simulations s ON s.run_id=p.run_id AND s.installation=c.installation AND s.actor=c.actor
            WHERE c.installation=$1 AND c.actor=$2 AND (c.action<>'Complete' OR s.run_id IS NOT NULL)
        )
        SELECT * FROM activity
        WHERE ($3::text IS NULL OR project=$3) AND ($4::text IS NULL OR source=$4)
          AND ($5::timestamptz IS NULL OR recorded_at >= $5)
          AND ($6::timestamptz IS NULL OR recorded_at < $6)
          AND ($7::timestamptz IS NULL OR (recorded_at,id,source,action)<($7,$8::uuid,$9::text,$10::text))
        ORDER BY recorded_at DESC,id DESC,source DESC,action DESC
        LIMIT $11
        """;

    public async Task<ActivityPage> Read(Guid actor, ActivityQuery query, CancellationToken token)
    {
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync(token);
        await using var command = new NpgsqlCommand(History, db);
        object?[] values = [fixture.Id, actor, query.Project, query.Source, query.From, query.Until,
            query.Before?.At, query.Before?.Id, query.Before?.Source, query.Before?.Action, query.Limit + 1];
        foreach (var value in values) command.Parameters.AddWithValue(value ?? DBNull.Value);

        await using var row = await command.ExecuteReaderAsync(token);
        string? Text(int i) => row.IsDBNull(i) ? null : row.GetString(i);
        Guid? Id(int i) => row.IsDBNull(i) ? null : row.GetGuid(i);
        var items = new List<ActivityEntry>();
        while (await row.ReadAsync(token))
            items.Add(new(row.GetGuid(0), row.GetFieldValue<DateTimeOffset>(1), row.GetString(2), actor,
                Text(3), Id(4), Text(5), row.GetString(6), row.GetString(7), Text(8), Text(9),
                Text(10), Text(11), Id(12), Id(13)));
        return query.Page(items);
    }
}
