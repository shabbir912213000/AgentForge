using System.Security.Cryptography;
using AgentForge.Modules.Access;
using AgentForge.Modules.Projects;
using Npgsql;

namespace AgentForge.Infrastructure.Persistence;

public sealed partial class GatewayStore
{
    public async Task<ControlSnapshot> Controls(Guid actor, string? preview = null, bool summary = false)
    {
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();
        var snapshot = await settings.ForAccess(db);
        var gate = await DispatchGate.Load(db, fixture.Id);
        if (summary && preview != null) throw new SettingsConflict("invalid_request");
        await Supervise(db, snapshot);
        var view = await View(db, actor, snapshot, gate, preview, summary);
        await tx.CommitAsync();
        return view;
    }

    public async Task<ControlReceipt> Control(Guid actor, Guid key, ControlCommand command)
    {
        if (key == Guid.Empty || command.Action is not ("Pause" or "Resume" or "Complete") ||
            string.IsNullOrEmpty(command.Target) || command.Action != "Resume" && command.PreviewToken != null)
            throw new SettingsConflict("invalid_request");
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();
        var snapshot = await settings.ForAccess(db);
        var fingerprint = keys.Sign(new { Purpose = "dispatch-control", command });
        var receipt = new ControlReceipt(key, command.Action, command.Target);
        await using var previous = new NpgsqlCommand("""
            SELECT fingerprint FROM access.control_commands WHERE installation=$1 AND actor=$2 AND id=$3
            """, db);
        Bind(previous, fixture.Id, actor, key);
        if (await previous.ExecuteScalarAsync() is byte[] saved)
        {
            if (!CryptographicOperations.FixedTimeEquals(saved, fingerprint)) throw new SettingsConflict("key_conflict");
            return receipt;
        }

        var gate = await DispatchGate.Load(db, fixture.Id);
        if (gate.Revision != command.ExpectedRevision) throw new SettingsConflict("controls_stale");
        if (command.Action == "Complete")
        {
            if (!Guid.TryParseExact(command.Target, "D", out var intent)) throw new SettingsConflict("invalid_request");
            await Supervise(db, snapshot);
            await Complete(db, snapshot, actor, intent);
        }
        else
        {
            var target = gate.Describe(snapshot).SingleOrDefault(c => c.Id == command.Target)
                ?? throw new SettingsConflict("invalid_request");
            if (target.Held != (command.Action == "Resume")) throw new SettingsConflict("controls_stale");
            if (target.Held)
            {
                await Supervise(db, snapshot);
                var current = await View(db, actor, snapshot, gate, target.Id, false);
                if (command.PreviewToken != current.PreviewToken) throw new SettingsConflict("controls_stale");
            }
        }

        await Execute(db, """
            INSERT INTO access.control_commands (installation,actor,id,action,target,fingerprint)
            VALUES ($1,$2,$3,$4,$5,$6)
            """, fixture.Id, actor, key, command.Action, command.Target, fingerprint);
        await tx.CommitAsync();
        return receipt;
    }

    async Task<ControlSnapshot> View(NpgsqlConnection db, Guid actor, SettingsSnapshot snapshot,
        DispatchControls gate, string? preview, bool summary)
    {
        var controls = gate.Describe(snapshot);
        if (preview != null && !controls.Any(c => c.Id == preview && c.Held))
            throw new SettingsConflict("controls_stale");
        var reserved = await DispatchGate.Reserved(db);
        if (summary) return new(gate.Revision, controls, DispatchControls.Capacity, reserved, [], null);

        var waits = await Load(db, snapshot, actor, null);
        var flights = await Flights(db, actor);
        var work = new List<ControlledRead>();
        var now = await Now(db);
        foreach (var wait in waits)
        {
            var reader = wait.Reader;
            var ticket = snapshot.Projects.Single(p => p.Id == reader.ProjectId).TrackerScope + "-1";
            foreach (var grant in wait.Events.Where(e => e.State == "Granted"))
            {
                flights.TryGetValue(grant.Id, out var flight);
                var final = flight?.Final ?? (wait.Dispatch?.IntentId == grant.Id ? wait.Dispatch : null);
                var unresolved = flight != null && final == null;
                var active = unresolved && flight!.Isolation == null;
                var queued = flight == null && final == null;
                if (queued && wait.Current.Id != grant.Id) continue;
                var blockers = gate.Blockers(reader.ProjectId, reader.ReaderId);
                var affected = queued && preview != null && blockers.Contains(preview);
                var state = flight?.Isolation != null ? "Isolated" : active ? "Active" :
                    queued ? "Queued" : final!.Outcome == "Allow" ? "Completed" : "Denied";
                var reason = flight?.Isolation ?? final?.Reason ?? "awaiting_result";
                if (queued)
                {
                    var refusal = Refusal(waits, wait, grant.Id, now);
                    if (refusal == null)
                    {
                        var verdict = await authorization.Authorize(wait.Reissue(snapshot, now));
                        if (verdict.Outcome != "Allow" || verdict.Target != wait.Target) refusal = "permission_stale";
                    }
                    var remaining = blockers.Where(id => id != preview).ToArray();
                    reason = refusal ?? DispatchControls.WaitReason(remaining, reserved) ?? "eligible";
                }
                work.Add(new(grant.Id, wait.Id, reader.RunId, reader.ProjectId, reader.ReaderId,
                    DispatchControls.Workflow(reader.ReaderId), ticket, wait.Operation, wait.Target.ResourceId,
                    state, reason, blockers, affected, queued && reason == "eligible", flight?.Copies ?? 0,
                    unresolved, active, final?.Outcome == "Allow"));
            }
        }

        // Freeze the affected queue, including exclusions, against the reviewed
        // settings and holds. Dispatch independently repeats all live checks.
        var token = preview == null ? null : Convert.ToHexString(keys.Sign(new
        {
            Purpose = "reopen",
            actor,
            preview,
            settings = snapshot.Revision,
            gate.Revision,
            reserved,
            queue = work.Where(w => w.Affected).OrderBy(w => w.IntentId)
        }));
        return new(gate.Revision, controls, DispatchControls.Capacity, reserved, work.ToArray(), token);
    }
}
