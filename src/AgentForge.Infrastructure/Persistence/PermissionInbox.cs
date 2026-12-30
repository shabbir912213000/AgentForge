using AgentForge.Modules.Access;
using AgentForge.Modules.Projects;
using Npgsql;

namespace AgentForge.Infrastructure.Persistence;

public sealed partial class GatewayStore
{
    sealed record Wait(Guid Id, ReaderAttempt Reader, ReadTarget Target, string Operation, string Action,
        string Reason, DateTimeOffset Deadline, bool Ended, bool Stale)
    {
        public List<PermissionEvent> Events { get; } = [];
        public PermissionEvent Current => Events[^1];
        public DispatchReceipt? Dispatch { get; set; }
        public DispatchReceipt? Outstanding { get; set; }
        public bool ActiveRunGrant => !Ended && !Stale && Current is { State: "Granted", Choice: "Run" };
        public Guid? RunGrantId => Current.Choice switch
        {
            "Run" => Current.Id,
            "Covered" => Current.Source,
            _ => null
        };
        public bool CrossProject => Reader.ProjectId != Target.ProjectId;

        public ReadGrant Grant(string revision, bool forRun = false) =>
            new(Reader.RunId, Reader.ProjectId, Reader.ReaderId, Action, Target, Operation, revision,
                Current.State == "Granted" ? Current.Until : null, forRun);

        public bool Includes(Wait other) => Reader == other.Reader && Action == other.Action &&
            (CrossProject ? Target == other.Target : !other.CrossProject);

        public bool Revokes(Wait other) => RunGrantId is { } grant && grant == other.RunGrantId &&
            (ActiveRunGrant || Target == other.Target);

        // Withdrawing just one covered request must not let the same parent
        // grant recover that target via search, a cache or a graph neighbor.
        public bool RevokedCoverage(Guid grant, ReadTarget target) =>
            Target == target && Current.State == "Revoked" &&
            Events.Any(e => e.Id == Current.Source && e.Choice == "Covered" && e.Source == grant);

        public ReadCheck Reissue(SettingsSnapshot snapshot, DateTimeOffset now)
        {
            // The continuing operation is internal and single-purpose. Never renew
            // a browser's expired simulation token or authorize an arbitrary target.
            var attempt = Reader with { AttemptId = Guid.NewGuid() };
            return new(snapshot, new(attempt, snapshot.Revision, now.AddMinutes(1)),
                new(attempt.RunId, attempt.AttemptId, attempt.ProjectId, attempt.ReaderId, Operation,
                    Target.ResourceId), now, Grant(snapshot.Revision));
        }
    }

    static async Task Execute(NpgsqlConnection db, string sql, params object?[] values)
    {
        await using var command = new NpgsqlCommand(sql, db);
        Bind(command, values);
        await command.ExecuteNonQueryAsync();
    }

    static async Task<DateTimeOffset> Now(NpgsqlConnection db)
    {
        await using var command = new NpgsqlCommand("SELECT clock_timestamp()", db);
        return new DateTimeOffset((DateTime)(await command.ExecuteScalarAsync())!);
    }

    static async Task<bool> Ended(NpgsqlConnection db, Guid run)
    {
        await using var command = new NpgsqlCommand("SELECT 1 FROM access.simulation_ends WHERE run_id=$1", db);
        Bind(command, run);
        return await command.ExecuteScalarAsync() != null;
    }

    async Task Enqueue(NpgsqlConnection db, Guid run, string operation, string resource, ReadDecision decision)
    {
        await Execute(db, "INSERT INTO access.permission_requests VALUES ($1,$2,$3,$4,$5)",
            decision.Id, run, operation, resource, decision.RecordedAt + limits.Pending);
        await Append(db, decision.Id, "Pending", "Ask", decision.RecordedAt);
    }

    static async Task<Guid> Append(NpgsqlConnection db, Guid id, string state, string choice, DateTimeOffset at,
        Guid? command = null, DateTimeOffset? until = null, Guid? source = null)
    {
        var eventId = Guid.NewGuid();
        await Execute(db, """
            INSERT INTO access.permission_events
                (id,request_id,state,choice,recorded_at,valid_until,command_id,source)
                VALUES ($1,$2,$3,$4,$5,$6,$7,$8)
            """, eventId, id, state, choice, at, until, command, source);
        return eventId;
    }

    // Every writer holds the shared connection row lock first. Only the latest
    // event may time out. PostgreSQL time is authoritative, including on restart.
    static async Task Expire(NpgsqlConnection db, DateTimeOffset now)
    {
        await Execute(db, """
            INSERT INTO access.permission_events (id,request_id,state,choice,recorded_at,source)
            SELECT gen_random_uuid(),p.id,CASE e.state WHEN 'Pending' THEN 'Expired' ELSE 'Elapsed' END,
                'Timeout',$1,e.id
            FROM access.permission_requests p
            CROSS JOIN LATERAL (SELECT * FROM access.permission_events WHERE request_id=p.id
                ORDER BY sequence DESC LIMIT 1) e
            WHERE (e.state='Pending' AND p.deadline <= $1)
               OR (e.state='Granted' AND e.valid_until <= $1 AND NOT EXISTS
                   (SELECT FROM access.permission_dispatches d WHERE d.intent_id=e.id))
            """, now);
        await DispatchGate.IsolateInactive(db);
    }

    static T? Optional<T>(NpgsqlDataReader row, int index) where T : struct =>
        row.IsDBNull(index) ? null : row.GetFieldValue<T>(index);

    static DispatchReceipt Receipt(NpgsqlDataReader row, int i) =>
        new(row.GetGuid(i), row.GetGuid(i + 1), row.GetString(i + 2), row.GetString(i + 3),
            Optional<Guid>(row, i + 4), Optional<Guid>(row, i + 5), row.GetFieldValue<DateTimeOffset>(i + 6));

    async Task<Wait[]> Load(NpgsqlConnection db, SettingsSnapshot snapshot, Guid actor, Guid? run)
    {
        await using var query = new NpgsqlCommand("""
            WITH RECURSIVE compatible(revision) AS (
                SELECT $1::text UNION
                SELECT p.previous FROM access.permission_promotions p JOIN compatible c ON c.revision=p.revision
            )
            SELECT p.id,s.project,s.reader,s.run_id,s.attempt_id,s.definition_digest,
                a.target_project,a.resource,a.resource_revision,a.operation,a.action,a.reason,p.deadline,
                z.run_id IS NOT NULL,c.revision IS NULL,
                e.id,e.state,e.choice,e.recorded_at,e.valid_until,e.command_id,e.source,
                d.intent_id,d.request_id,d.outcome,d.reason,d.decision_id,d.attempt_id,d.recorded_at,
                jsonb_exists(cmd.receipt->'SelectedRequestIds',p.id::text),
                f.decision_id,f.attempt_id,f.started_at,i.reason
            FROM access.permission_requests p
            JOIN access.read_audit a ON a.id=p.id
            JOIN access.simulations s ON s.run_id=p.run_id AND s.attempt_id=a.attempt_id
            JOIN access.permission_events e ON e.request_id=p.id
            LEFT JOIN access.permission_commands cmd
                ON cmd.installation=s.installation AND cmd.actor=s.actor AND cmd.id=e.command_id
            LEFT JOIN access.simulation_ends z ON z.run_id=p.run_id
            LEFT JOIN compatible c ON c.revision=a.revision
            LEFT JOIN access.permission_dispatches d ON d.intent_id=e.id
            LEFT JOIN access.read_flights f ON f.intent_id=e.id AND d.intent_id IS NULL
            LEFT JOIN access.read_isolations i ON i.intent_id=f.intent_id
            WHERE s.installation=$2 AND s.actor=$3 AND ($4::uuid IS NULL OR s.run_id=$4)
            ORDER BY a.recorded_at DESC,p.id,e.sequence
            """, db);
        Bind(query, snapshot.Revision, fixture.Id, actor, run);
        var requests = new Dictionary<Guid, Wait>();
        await using var row = await query.ExecuteReaderAsync();
        while (await row.ReadAsync())
        {
            var id = row.GetGuid(0);
            if (!requests.TryGetValue(id, out var wait))
            {
                wait = new(id, new(row.GetString(1), row.GetString(2), row.GetGuid(3), row.GetGuid(4),
                    row.GetString(5)), new(row.GetString(6), row.GetString(7), row.GetString(8)),
                    row.GetString(9), row.GetString(10), row.GetString(11), row.GetFieldValue<DateTimeOffset>(12),
                    row.GetBoolean(13), row.GetBoolean(14));
                requests.Add(id, wait);
            }
            wait.Events.Add(new(row.GetGuid(15), row.GetString(16), row.GetString(17),
                row.GetFieldValue<DateTimeOffset>(18), Optional<DateTimeOffset>(row, 19),
                Optional<Guid>(row, 20), Optional<Guid>(row, 21), Optional<bool>(row, 29)));
            if (!row.IsDBNull(22)) wait.Dispatch = Receipt(row, 22);
            else if (row.GetString(16) == "Granted") wait.Dispatch = null;
            // A timeout supersedes the grant, but the call still belongs to this
            // request until a terminal disposition reconciles it.
            if (!row.IsDBNull(30))
                wait.Outstanding ??= Flight.Pending(wait.Current.Id, id, row.GetGuid(30), row.GetGuid(31),
                    row.GetFieldValue<DateTimeOffset>(32), row.IsDBNull(33) ? null : row.GetString(33));
        }
        return requests.Values.ToArray();
    }

    // The host can restart with a different grant lifetime without changing project settings.
    string InboxRevision(SettingsSnapshot snapshot) =>
        Convert.ToHexString(keys.Sign(new { Purpose = "permission-inbox", snapshot.Revision, limits.Once }));

    public async Task<PermissionInbox> Inbox(Guid actor, Guid? runId)
    {
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();
        var snapshot = await settings.ForAccess(db);
        await Expire(db, await Now(db));
        var requests = await Load(db, snapshot, actor, runId);
        await tx.CommitAsync();
        var groups = requests.GroupBy(w => w.Reader).Select(group =>
        {
            var reader = group.Key;
            var project = snapshot.Projects.Single(p => p.Id == reader.ProjectId);
            var agent = project.Agents.FirstOrDefault(a => a.Definition.Id == reader.ReaderId);
            return new PermissionGroup(reader.RunId, project.TrackerScope + "-1", reader.ReaderId,
                agent?.Definition.Name ?? reader.ReaderId,
                reader.ProjectId, snapshot.ConnectionId, group.First().Ended, group.First().Stale,
                group.Select(w => new PermissionItem(w.Id, w.Operation, w.Action, w.Target.ResourceId,
                    snapshot.Catalog.FirstOrDefault(r => r.Id == w.Target.ResourceId)?.Name ?? w.Target.ResourceId,
                    w.Target.ProjectId, w.Target.Revision, w.Reason,
                    agent?.Reads.SingleOrDefault(r => r.Action == w.Action)?.Policy ?? "Deny",
                    "This simulation requires the selected evidence. Denial stops this read only.",
                    w.Deadline, w.Current, w.Dispatch ?? w.Outstanding, w.Events.ToArray())).ToArray());
        });
        return new(InboxRevision(snapshot), (int)limits.Once.TotalSeconds, groups.ToArray());
    }
}
