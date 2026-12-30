using System.Security.Cryptography;
using System.Text.Json;
using AgentForge.Modules.Access;
using AgentForge.Modules.Projects;
using Npgsql;

namespace AgentForge.Infrastructure.Persistence;

public sealed partial class GatewayStore
{
    public async Task<PermissionReceipt> Decide(Guid actor, Guid key, PermissionCommand command)
    {
        var choice = command.Choice;
        if (key == Guid.Empty || command.RunId == Guid.Empty ||
            choice is not ("Once" or "Run" or "Always" or "Deny" or "Resume" or "Revoke" or "End") ||
            command.DeferCompletion && choice is not ("Once" or "Run") ||
            command.Selected is not { Length: <= 200 } || command.Selected.Any(s => s == null) ||
            (choice == "End") != (command.Selected.Length == 0) ||
            command.Selected.DistinctBy(s => s.RequestId).Count() != command.Selected.Length)
            throw new SettingsConflict("invalid_request");

        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();
        var snapshot = await settings.ForAccess(db);
        var fingerprint = keys.Sign(new { Purpose = "permission", command });
        await using var previous = new NpgsqlCommand("""
            SELECT fingerprint,receipt FROM access.permission_commands WHERE installation=$1 AND actor=$2 AND id=$3
            """, db);
        Bind(previous, fixture.Id, actor, key);
        await using (var row = await previous.ExecuteReaderAsync())
        {
            if (await row.ReadAsync())
            {
                if (!CryptographicOperations.FixedTimeEquals(row.GetFieldValue<byte[]>(0), fingerprint))
                    throw new SettingsConflict("key_conflict");
                return JsonSerializer.Deserialize<PermissionReceipt>(row.GetString(1))!;
            }
        }

        if (InboxRevision(snapshot) != command.ExpectedRevision) throw new SettingsConflict("permission_stale");
        var waits = await Load(db, snapshot, actor, command.RunId);
        if (waits.Length == 0 || waits[0].Ended || (waits[0].Stale && choice != "End"))
            throw new SettingsConflict("permission_stale");
        var selected = command.Selected.Select(s => waits.SingleOrDefault(w =>
            w.Id == s.RequestId && w.Current.Id == s.ExpectedEvent)
                ?? throw new SettingsConflict("permission_stale")).ToArray();
        if (choice == "Always" && selected.Any(w => w.CrossProject))
            throw new SettingsConflict("scope_mismatch");

        foreach (var wait in selected)
        {
            if (choice == "Resume" && wait.Outstanding != null) throw new SettingsConflict("read_unresolved");
            var valid = choice switch
            {
                "Resume" => wait.Current.State is "Expired" or "Elapsed",
                "Revoke" => wait.ActiveRunGrant || wait.Current.State == "Granted" && wait.Dispatch == null,
                _ => wait.Current.State == "Pending"
            };
            if (!valid) throw new SettingsConflict("permission_stale");
            if (choice is not ("Deny" or "Revoke"))
            {
                var verdict = await authorization.Authorize(wait.Reissue(snapshot, await Now(db)));
                if (verdict.Outcome != "Allow" || verdict.Target != wait.Target)
                    throw new SettingsConflict("permission_stale");
            }
        }

        // Linearize approval against timeout *after* taking the writer lock and
        // checking scope. A late command cannot double as Approve and resume.
        var now = await Now(db);
        if (selected.Any(w => w.Current.State == "Pending" && w.Deadline <= now ||
            w.Current.State == "Granted" && w.Current.Until <= now))
        {
            await Expire(db, now);
            await tx.CommitAsync();
            throw new SettingsConflict("permission_stale");
        }
        var intents = new List<Guid>();
        if (choice == "End")
        {
            await Expire(db, now);
            await Execute(db, "INSERT INTO access.simulation_ends (run_id,actor,command_id) VALUES ($1,$2,$3)",
                command.RunId, actor, key);
            foreach (var wait in await Load(db, snapshot, actor, command.RunId))
                if (wait.Current.State is "Pending" or "Granted")
                    await Append(db, wait.Id, "Ended", choice, now, key, source: wait.Current.Id);
        }
        else if (choice is "Deny" or "Revoke")
        {
            var affected = waits.Where(w => selected.Contains(w) ||
                choice == "Revoke" && selected.Any(s => s.Revokes(w)));
            foreach (var wait in affected)
            {
                // The Run event is both an intent and the grant for other targets.
                // Fence its own read without withdrawing unrelated coverage.
                if (wait.ActiveRunGrant && !selected.Contains(wait))
                {
                    if (wait.Outstanding != null)
                        await Execute(db, """
                            INSERT INTO access.read_isolations(intent_id,reason) VALUES ($1,'grant_inactive')
                            ON CONFLICT DO NOTHING
                            """, wait.Current.Id);
                    else if (wait.Dispatch == null)
                        await Disposition(db, wait.Current.Id, wait.Id, "Deny", "grant_inactive", null, null);
                    continue;
                }
                await Append(db, wait.Id, choice == "Deny" ? "Denied" : "Revoked", choice, now, key,
                    source: wait.Current.Id);
            }
        }
        else
        {
            if (choice == "Always")
            {
                var reader = selected[0].Reader;
                var project = snapshot.Projects.Single(p => p.Id == reader.ProjectId);
                var agent = project.Agents.Single(a => a.Definition.Id == reader.ReaderId);
                var actions = agent.Reads.Where(r => r.Policy == "Ask" && selected.Any(w => w.Action == r.Action))
                    .Select(r => r.Action).ToArray();
                if (actions.Length != 0)
                    await settings.Promote(db, snapshot, actor, key, reader.ProjectId, reader.ReaderId,
                        actions, fingerprint);
            }
            var covered = new HashSet<Guid>();
            foreach (var wait in selected)
            {
                if (!covered.Add(wait.Id)) continue;
                var intent = await Append(db, wait.Id, "Granted", choice, now, key,
                    choice is "Once" or "Resume" ? now + limits.Once : null, wait.Current.Id);
                intents.Add(intent);
                if (choice != "Run") continue;
                foreach (var other in waits.Where(w => w.Current.State == "Pending" && w.Deadline > now &&
                    wait.Includes(w) && covered.Add(w.Id)))
                    intents.Add(await Append(db, other.Id, "Granted", "Covered", now, key, source: intent));
            }
        }
        // One run grant can cover both selected and unselected requests.
        var receipt = new PermissionReceipt(key, command.RunId, choice,
            selected.Select(w => w.Id).ToArray(), intents.ToArray());
        await Execute(db, """
            INSERT INTO access.permission_commands (installation,actor,id,fingerprint,receipt,defer_completion)
            VALUES ($1,$2,$3,$4,$5::jsonb,$6)
            """, fixture.Id, actor, key, fingerprint, JsonSerializer.Serialize(receipt), command.DeferCompletion);
        if (choice is "End" or "Revoke") await DispatchGate.IsolateInactive(db);
        await tx.CommitAsync();
        return receipt;
    }
}
