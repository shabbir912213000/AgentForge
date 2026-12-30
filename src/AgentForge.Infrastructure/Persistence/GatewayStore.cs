using System.Security.Cryptography;
using AgentForge.Infrastructure.Connectors;
using AgentForge.Modules.Access;
using AgentForge.Modules.Projects;
using Npgsql;

namespace AgentForge.Infrastructure.Persistence;

public interface IReadAuthorization
{
    Task<ReadVerdict> Authorize(ReadCheck check);
}

public sealed partial class GatewayStore(Fixture fixture, SettingsStore settings, InstallationKeys keys,
    IConnectorCredentials credentials, IReadAuthorization authorization, PermissionLimits limits)
{
    const string AssignmentColumns = "project,reader,run_id,attempt_id,definition_digest,revision,expires_at";
    static Simulation Assignment(NpgsqlDataReader row) => new(
        new(row.GetString(0), row.GetString(1), row.GetGuid(2), row.GetGuid(3), row.GetString(4)),
        row.GetString(5), row.GetFieldValue<DateTimeOffset>(6));

    public async Task<Simulation> Start(OperatorSession session, Guid key, StartSimulation request)
    {
        if (key == Guid.Empty) throw new SettingsConflict("invalid_request");
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();
        var snapshot = await settings.ForAccess(db);
        var fingerprint = keys.Sign(new { Purpose = "simulation", session.Id, request });
        await using var previous = new NpgsqlCommand($"""
            SELECT {AssignmentColumns},fingerprint FROM access.simulations
            WHERE installation=$1 AND actor=$2 AND request_id=$3
            """, db);
        Bind(previous, fixture.Id, session.Actor, key);
        await using (var row = await previous.ExecuteReaderAsync())
        {
            if (await row.ReadAsync())
            {
                if (!CryptographicOperations.FixedTimeEquals(row.GetFieldValue<byte[]>(7), fingerprint))
                    throw new SettingsConflict("key_conflict");
                return Assignment(row);
            }
        }

        var project = ProjectSettings.RequireScope(snapshot, request.Scope?.ProjectId ?? "", request.Scope);
        var reader = project.Agents.SingleOrDefault(a => a.Definition.Id == request.ReaderId)?.Definition
            ?? throw new SettingsConflict("invalid_request");
        (await DispatchGate.Load(db, fixture.Id)).RequireAssignment(project.Id, reader.Id);
        await using var insert = new NpgsqlCommand($"""
            INSERT INTO access.simulations
                (installation,actor,request_id,fingerprint,session_id,{AssignmentColumns})
            VALUES ($1,$2,$3,$4,$5,$6,$7,$8,$9,$10,$11,least($12,clock_timestamp()+interval '10 minutes'))
            RETURNING {AssignmentColumns}
            """, db);
        Bind(insert, fixture.Id, session.Actor, key, fingerprint, session.Id, project.Id, reader.Id,
            Guid.NewGuid(), Guid.NewGuid(), reader.Digest(), snapshot.Revision, session.ExpiresAt);
        Simulation result;
        await using (var row = await insert.ExecuteReaderAsync())
        {
            await row.ReadAsync();
            result = Assignment(row);
        }
        await tx.CommitAsync();
        return result;
    }

    public async Task<ReadResult> Read(OperatorSession session, ReadRequest request)
    {
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();
        var snapshot = await settings.ForAccess(db);
        await using var lookup = new NpgsqlCommand($"""
            SELECT {AssignmentColumns},clock_timestamp() FROM access.simulations
            WHERE installation=$1 AND actor=$2 AND session_id=$3 AND attempt_id=$4
            """, db);
        Bind(lookup, fixture.Id, session.Actor, session.Id, request.AttemptId);
        Simulation? assignment = null;
        DateTimeOffset now = default;
        await using (var row = await lookup.ExecuteReaderAsync())
        {
            if (await row.ReadAsync())
            {
                assignment = Assignment(row);
                now = row.GetFieldValue<DateTimeOffset>(7);
            }
        }

        var check = new ReadCheck(snapshot, assignment, request, now);
        var verdict = await authorization.Authorize(check);
        Guid? runGrantEventId = null;
        if (verdict.Outcome != "Deny")
        {
            if (await Ended(db, request.RunId)) verdict = new("Deny", "run_ended");
            else if ((await DispatchGate.Load(db, fixture.Id)).Emergency)
                verdict = new("Deny", "emergency_hold", verdict.Target);
            else if (verdict.Outcome == "Ask")
            {
                var existing = await Load(db, snapshot, session.Actor, request.RunId);
                var duplicate = existing.FirstOrDefault(r => r.Operation == request.Operation &&
                    r.Target.ResourceId == request.ResourceId);
                if (duplicate != null)
                {
                    // A repeated notification is not a new read or evidence entitlement.
                    return new((await Inspect(db, session.Actor, duplicate.Id))!, null);
                }
                var grant = existing.FirstOrDefault(r => r.ActiveRunGrant &&
                    r.Grant(snapshot.Revision, true).Covers(check, verdict.Target!) &&
                    !existing.Any(other => other.RevokedCoverage(r.Current.Id, verdict.Target!)));
                if (grant != null)
                {
                    verdict = await authorization.Authorize(check with { Grant = grant.Grant(snapshot.Revision, true) });
                    runGrantEventId = grant.Current.Id;
                }
            }
        }
        var result = await Record(db, session.Actor, check, verdict);
        if (result.Decision.Outcome == "Ask")
            await Enqueue(db, request.RunId, request.Operation, request.ResourceId, result.Decision);
        await tx.CommitAsync();
        return result.Evidence != null && result.Decision.Reason == "run_grant"
            ? result with { RunGrantEventId = runGrantEventId }
            : result;
    }

    async Task<ReadResult> Record(NpgsqlConnection db, Guid actor, ReadCheck check, ReadVerdict verdict,
        Guid? originalAttempt = null)
    {
        var id = Guid.NewGuid();
        var snapshot = check.Settings;
        var assignment = check.Assignment;
        using var span = RunTelemetry.Start("gateway.read", assignment?.Attempt.RunId ?? Guid.Empty, id)
            ?? throw new InvalidOperationException("Gateway tracing unavailable.");
        var capability = check.Capability;
        var target = verdict.Target;
        ReadEvidence? evidence = null;
        if (verdict.Outcome == "Allow")
        {
            evidence = await new SimulatedReads(credentials).Read(db, id, snapshot.ConnectionId,
                snapshot.CredentialReference, capability!, target!);
            if (evidence == null) verdict = new("Deny", "evidence_unavailable", target);
        }

        // Only record trusted values. Never echo unknown operations, claimed
        // identities or unvalidated resource names to diagnostics or storage.
        await using var record = new NpgsqlCommand("""
            INSERT INTO access.read_audit
                (id,installation,actor,attempt_id,connection,credential_ref,revision,operation,
                 action,route,target_project,resource,resource_revision,outcome,reason,trace_id)
            VALUES ($1,$2,$3,$4,$5,$6,$7,$8,$9,$10,$11,$12,$13,$14,$15,$16)
            """, db);
        Bind(record, id, fixture.Id, actor, originalAttempt ?? assignment?.Attempt.AttemptId,
            snapshot.ConnectionId, snapshot.CredentialReference, snapshot.Revision, capability?.Operation,
            capability?.Action ?? "Unknown", capability?.Route ?? "None", target?.ProjectId,
            target?.ResourceId, target?.Revision, verdict.Outcome, verdict.Reason, span.TraceId.ToString());
        await record.ExecuteNonQueryAsync();
        var decision = await Inspect(db, actor, id);
        return new(decision!, evidence);
    }

    public async Task<ReadDecision?> Inspect(Guid actor, Guid id)
    {
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        return await Inspect(db, actor, id);
    }

    async Task<ReadDecision?> Inspect(NpgsqlConnection db, Guid actor, Guid id)
    {
        await using var query = new NpgsqlCommand("""
            SELECT outcome,reason,route,action,
                (SELECT count(*)::int FROM connectors.simulated_calls WHERE decision_id=a.id),
                trace_id,recorded_at FROM access.read_audit a
            WHERE installation=$1 AND actor=$2 AND id=$3
            """, db);
        Bind(query, fixture.Id, actor, id);
        await using var row = await query.ExecuteReaderAsync();
        return await row.ReadAsync() ? new(id, row.GetString(0), row.GetString(1), row.GetString(2),
            row.GetString(3), row.GetInt32(4), row.GetString(5), row.GetFieldValue<DateTimeOffset>(6)) : null;
    }

    static void Bind(NpgsqlCommand cmd, params object?[] values)
    {
        foreach (var value in values) cmd.Parameters.AddWithValue(value ?? DBNull.Value);
    }
}
