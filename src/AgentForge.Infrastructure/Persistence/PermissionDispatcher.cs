using AgentForge.Modules.Access;
using AgentForge.Modules.Projects;
using Npgsql;

namespace AgentForge.Infrastructure.Persistence;

public sealed partial class GatewayStore
{
    static string? Refusal(Wait[] waits, Wait wait, Guid intent, DateTimeOffset now) =>
        wait.Ended ? "run_ended" : wait.Stale ? "settings_stale" :
        wait.Current.Id != intent ? "grant_inactive" :
        wait.Current.Until <= now ? "grant_elapsed" :
        wait.Outstanding is { } prior && prior.IntentId != intent ? "read_unresolved" :
        wait.RunGrantId is { } grant && waits.Any(w => w.RevokedCoverage(grant, wait.Target)) ? "grant_inactive" :
        wait.Current.Choice == "Covered" && !waits.Any(w => w.Current.Id == wait.Current.Source &&
            w.ActiveRunGrant && w.Includes(wait)) ? "grant_inactive" : null;

    // A granted event is the immutable intent. Reconcile both terminal and
    // outstanding calls before considering a new claim under the same lock.
    public async Task<DispatchReceipt> Dispatch(Guid actor, Guid intent)
    {
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();
        var snapshot = await settings.ForAccess(db);
        await using var query = new NpgsqlCommand("""
            SELECT p.run_id,d.intent_id,d.request_id,d.outcome,d.reason,d.decision_id,d.attempt_id,d.recorded_at,
                cmd.defer_completion,f.intent_id
            FROM access.permission_events e
            JOIN access.permission_requests p ON p.id=e.request_id
            JOIN access.simulations s ON s.run_id=p.run_id
            JOIN access.permission_commands cmd ON cmd.installation=s.installation AND cmd.actor=s.actor AND cmd.id=e.command_id
            LEFT JOIN access.permission_dispatches d ON d.intent_id=e.id
            LEFT JOIN access.read_flights f ON f.intent_id=e.id
            WHERE e.id=$1 AND e.state='Granted' AND s.installation=$2 AND s.actor=$3
            """, db);
        Bind(query, intent, fixture.Id, actor);
        Guid run;
        bool deferred, outstanding;
        await using (var row = await query.ExecuteReaderAsync())
        {
            if (!await row.ReadAsync()) throw new SettingsConflict("permission_stale");
            if (!row.IsDBNull(1)) return Receipt(row, 1);
            run = row.GetGuid(0);
            deferred = row.GetBoolean(8);
            outstanding = !row.IsDBNull(9);
        }
        if (outstanding)
        {
            await Supervise(db, snapshot);
            var previous = (await Flights(db, actor, intent))[intent].Receipt;
            await tx.CommitAsync();
            return previous;
        }

        var waits = await Load(db, snapshot, actor, run);
        var wait = waits.Single(w => w.Events.Any(e => e.Id == intent));
        var now = await Now(db);
        var check = wait.Reissue(snapshot, now);
        var refusal = Refusal(waits, wait, intent, now);

        if (refusal == "grant_elapsed") await Expire(db, now);
        if (refusal == "settings_stale" && wait.Current.Id == intent)
            await Append(db, wait.Id, "Stale", "Settings", now, source: intent);
        ReadDecision? decision = null;
        if (refusal == null)
        {
            var gate = await DispatchGate.Load(db, fixture.Id);
            var blockers = gate.Blockers(wait.Reader.ProjectId, wait.Reader.ReaderId);
            if (DispatchControls.WaitReason(blockers, await DispatchGate.Reserved(db)) is { } reason)
                return new(intent, wait.Id, "Queued", reason, null, null, wait.Current.At);
            var verdict = await authorization.Authorize(check);
            var claimedAt = await Now(db);
            if (verdict.Target != wait.Target || verdict.Outcome != "Allow")
                refusal = "permission_stale";
            else if (wait.Current.Until <= claimedAt || check.Assignment!.ExpiresAt <= claimedAt)
            {
                await Expire(db, claimedAt);
                refusal = "grant_elapsed";
            }
            else
            {
                var chunk = await Record(db, actor, check, verdict, wait.Reader.AttemptId);
                decision = chunk.Decision;
                if (deferred && chunk.Evidence != null)
                {
                    await Stage(db, intent, check.Request.AttemptId, chunk);
                    var active = (await Flights(db, actor, intent))[intent].Receipt;
                    await tx.CommitAsync();
                    return active;
                }
            }
        }

        var receipt = await Disposition(db, intent, wait.Id, decision?.Outcome ?? "Deny",
            refusal ?? decision!.Reason, decision?.Id, decision == null ? null : check.Request.AttemptId);
        await tx.CommitAsync();
        return receipt;
    }

    static async Task<DispatchReceipt> Disposition(NpgsqlConnection db, Guid intent, Guid request,
        string outcome, string reason, Guid? decision, Guid? attempt)
    {
        await using var record = new NpgsqlCommand("""
            INSERT INTO access.permission_dispatches
                (intent_id,request_id,outcome,reason,decision_id,attempt_id)
            VALUES ($1,$2,$3,$4,$5,$6)
            RETURNING intent_id,request_id,outcome,reason,decision_id,attempt_id,recorded_at
            """, db);
        Bind(record, intent, request, outcome, reason, decision, attempt);
        await using var row = await record.ExecuteReaderAsync();
        await row.ReadAsync();
        return Receipt(row, 0);
    }

    static async Task Supervise(NpgsqlConnection db, SettingsSnapshot snapshot)
    {
        await Expire(db, await Now(db));
        await DispatchGate.IsolateStale(db, snapshot.Revision);
    }

    public async Task Pump()
    {
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();
        await Supervise(db, await settings.ForAccess(db));
        var gate = await DispatchGate.Load(db, fixture.Id);
        if (gate.Emergency || gate.Held.Contains("installation") ||
            await DispatchGate.Reserved(db) >= DispatchControls.Capacity)
        {
            await tx.CommitAsync();
            return;
        }
        var ready = new List<(Guid Actor, Guid Intent)>();
        await using var query = new NpgsqlCommand("""
            SELECT s.actor,e.id,s.project,s.reader FROM access.permission_events e
            JOIN access.permission_requests p ON p.id=e.request_id
            JOIN access.simulations s ON s.run_id=p.run_id
            WHERE s.installation=$1 AND e.state='Granted'
              AND NOT EXISTS (SELECT FROM access.permission_dispatches WHERE intent_id=e.id)
              AND NOT EXISTS (SELECT FROM access.read_flights WHERE intent_id=e.id)
              AND NOT EXISTS (SELECT FROM access.permission_events n
                              WHERE n.request_id=e.request_id AND n.sequence>e.sequence)
            ORDER BY e.sequence
            """, db);
        Bind(query, fixture.Id);
        await using (var row = await query.ExecuteReaderAsync())
            // Paused work cannot starve unrelated queues behind the batch limit.
            while (ready.Count < 32 && await row.ReadAsync())
                if (gate.Blockers(row.GetString(2), row.GetString(3)).Length == 0)
                    ready.Add((row.GetGuid(0), row.GetGuid(1)));
        await tx.CommitAsync();
        foreach (var item in ready) await Dispatch(item.Actor, item.Intent);
    }
}
