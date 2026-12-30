using AgentForge.Modules.Access;
using AgentForge.Modules.Projects;
using Npgsql;

namespace AgentForge.Infrastructure.Persistence;

public sealed partial class GatewayStore
{
    // The simulated connector can deliver an initial chunk and defer its
    // terminal result. No transaction, request or worker is kept open while
    // the reservation, derived references and unresolved outcome survive.
    sealed record Flight(Guid Intent, Guid Request, Guid Run, Guid Decision, Guid Attempt, DateTimeOffset Started,
        string? Isolation, int Copies, DispatchReceipt? Final)
    {
        public DispatchReceipt Receipt => Final ?? Pending(Intent, Request, Decision, Attempt, Started, Isolation);

        public static DispatchReceipt Pending(Guid intent, Guid request, Guid decision, Guid attempt,
            DateTimeOffset started, string? isolation) => new(intent, request,
                isolation == null ? "Active" : "Isolated", isolation ?? "awaiting_result", decision, attempt, started);
    }

    static async Task Stage(NpgsqlConnection db, Guid intent, Guid attempt, ReadResult chunk)
    {
        await Execute(db, """
            INSERT INTO access.read_flights(intent_id,decision_id,attempt_id) VALUES ($1,$2,$3)
            """, intent, chunk.Decision.Id, attempt);
        await Execute(db, """
            INSERT INTO access.read_fragments(intent_id,kind,resource,revision)
            VALUES ($1,'Cache',$2,$3), ($1,'Graph',$2,$3)
            """, intent, chunk.Evidence!.ResourceId, chunk.Evidence.Revision);
    }

    async Task<Dictionary<Guid, Flight>> Flights(NpgsqlConnection db, Guid actor, Guid? intent = null)
    {
        await using var query = new NpgsqlCommand("""
            SELECT f.intent_id,p.id,s.run_id,f.decision_id,f.attempt_id,f.started_at,i.reason,
                (SELECT count(*)::int FROM access.live_fragments WHERE intent_id=f.intent_id),
                d.intent_id,d.request_id,d.outcome,d.reason,d.decision_id,d.attempt_id,d.recorded_at
            FROM access.read_flights f
            JOIN access.permission_events e ON e.id=f.intent_id
            JOIN access.permission_requests p ON p.id=e.request_id
            JOIN access.simulations s ON s.run_id=p.run_id
            LEFT JOIN access.read_isolations i ON i.intent_id=f.intent_id
            LEFT JOIN access.permission_dispatches d ON d.intent_id=f.intent_id
            WHERE s.installation=$1 AND s.actor=$2 AND ($3::uuid IS NULL OR f.intent_id=$3)
            """, db);
        Bind(query, fixture.Id, actor, intent);
        var flights = new Dictionary<Guid, Flight>();
        await using var row = await query.ExecuteReaderAsync();
        while (await row.ReadAsync())
        {
            var id = row.GetGuid(0);
            flights.Add(id, new(id, row.GetGuid(1), row.GetGuid(2), row.GetGuid(3), row.GetGuid(4),
                row.GetFieldValue<DateTimeOffset>(5), row.IsDBNull(6) ? null : row.GetString(6),
                row.GetInt32(7), row.IsDBNull(8) ? null : Receipt(row, 8)));
        }
        return flights;
    }

    // A local terminal report for an existing simulated call. It never invokes
    // a connector, even after a restart or an emergency hold. Recheck both the
    // original authority and the staged references before accepting a result.
    async Task Complete(NpgsqlConnection db, SettingsSnapshot snapshot, Guid actor, Guid intent)
    {
        if (!(await Flights(db, actor, intent)).TryGetValue(intent, out var flight) || flight.Final != null)
            throw new SettingsConflict("controls_stale");
        var waits = await Load(db, snapshot, actor, flight.Run);
        var wait = waits.Single(w => w.Id == flight.Request);
        var now = await Now(db);
        var refusal = flight.Isolation ?? Refusal(waits, wait, intent, now);
        if (refusal == null)
        {
            var check = wait.Reissue(snapshot, now);
            var verdict = await authorization.Authorize(check);
            if (verdict.Outcome != "Allow" || verdict.Target != wait.Target)
                refusal = "permission_stale";
            else
            {
                await using var fragments = new NpgsqlCommand("""
                    SELECT count(*)=2 FROM access.live_fragments
                    WHERE intent_id=$1 AND resource=$2 AND revision=$3
                    """, db);
                Bind(fragments, intent, wait.Target.ResourceId, wait.Target.Revision);
                if (await fragments.ExecuteScalarAsync() is not true) refusal = "evidence_unavailable";
            }
        }
        // Authorization and evidence checks can cross the deadline. Record
        // the timeout and isolate before a disposition ends expiry processing.
        var settledAt = await Now(db);
        if (wait.Current.Id == intent && wait.Current.Until <= settledAt)
        {
            await Expire(db, settledAt);
            refusal = flight.Isolation ?? "grant_elapsed";
        }
        await Disposition(db, intent, wait.Id, refusal == null ? "Allow" : "Deny",
            refusal ?? "approved_operation", flight.Decision, flight.Attempt);
    }
}
