using System.Diagnostics;
using System.Security.Cryptography;
using AgentForge.Infrastructure;
using AgentForge.Infrastructure.Connectors;
using AgentForge.Infrastructure.Persistence;
using AgentForge.Modules.Access;
using AgentForge.Modules.Projects;
using Npgsql;
using Xunit;

namespace AgentForge.Tests;

public partial class DatabaseTests
{
    sealed class Policy : IReadAuthorization
    {
        public Task<ReadVerdict> Authorize(ReadCheck check) => Task.FromResult(check.Evaluate());
    }

    sealed class InterruptedPolicy : IReadAuthorization
    {
        public Task<ReadVerdict> Authorize(ReadCheck check) => throw new TimeoutException();
    }

    static async Task VerifyPermissions(Fixture service, OperatorSession session)
    {
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "AgentForge",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            SampleUsingParentId = (ref ActivityCreationOptions<string> _) => ActivitySamplingResult.AllDataAndRecorded
        };
        ActivitySource.AddActivityListener(listener);
        var keys = new InstallationKeys(service.Id, RandomNumberGenerator.GetBytes(32));
        var vault = new LocalCredentials(keys);
        var settings = new SettingsStore(service, SettingsRules.Definitions(), keys, vault);
        var actor = session.Actor;
        var normal = PermissionLimits.Configure(null, null);
        GatewayStore Restart(PermissionLimits? limits = null) =>
            new(service, settings, keys, vault, new Policy(), limits ?? normal);

        async Task<ProjectScope> Scope() => new("storefront", "STORE", "fictional", (await settings.Read()).Revision);
        await settings.Replace(actor, Guid.NewGuid(), "storefront", new()
        {
            Scope = await Scope(),
            Secret = "fictional-" + Guid.NewGuid().ToString("N")
        });

        async Task Save(string target)
        {
            var state = (await settings.Read()).Projects.Single(p => p.Id == "storefront");
            var change = new ProjectChange(await Scope(), [new("r1", target), new("r2", "main")],
                state.Filter, state.Agents.SelectMany(a => a.Reads).Select(r =>
                    r.AgentId == "analyzer" ? r with { Policy = "Ask" } : r).ToArray());
            var preview = await settings.Preview(actor, "storefront", change);
            await settings.Save(actor, Guid.NewGuid(), "storefront", new(change, preview.Token));
        }
        await Save("main");
        var store = Restart();
        async Task<ReadRequest> Ask(GatewayStore gateway, bool shortAttempt = false)
        {
            var simulation = await gateway.Start(
                shortAttempt ? session with { ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(1) } : session,
                Guid.NewGuid(), new(await Scope(), "analyzer"));
            var reader = simulation.Attempt;
            var request = new ReadRequest(reader.RunId, reader.AttemptId, reader.ProjectId, reader.ReaderId,
                "Repository", "r1");
            Assert.Equal("Ask", (await gateway.Read(session, request)).Decision.Outcome);
            return request;
        }
        static PermissionItem Portal(PermissionInbox inbox) =>
            Assert.Single(inbox.Groups).Requests.Single(r => r.Resource == "r1");
        async Task<PermissionItem> Item(ReadRequest read) => Portal(await store.Inbox(actor, read.RunId));
        async Task<PermissionCommand> Select(ReadRequest read, string choice, GatewayStore? gateway = null)
        {
            var inbox = await (gateway ?? store).Inbox(actor, read.RunId);
            var item = Portal(inbox);
            return new(read.RunId, inbox.Revision, choice,
                choice == "End" ? [] : [new(item.Id, item.Current.Id)]);
        }
        async Task<Guid> Grant(ReadRequest read, string choice = "Once") =>
            Assert.Single((await store.Decide(actor, Guid.NewGuid(), await Select(read, choice))).Intents);

        // Keep both competitors behind the same serialization point until
        // after the database deadline. Exactly one timeout survives restart.
        var shortClock = Restart(PermissionLimits.Configure("2", "1"));
        var late = await Ask(shortClock, shortAttempt: true);
        var lateCommand = await Select(late, "Once");
        await using var db = new NpgsqlConnection(service.Connection);
        await db.OpenAsync();
        await using (var barrier = await db.BeginTransactionAsync())
        {
            await using var hold = new NpgsqlCommand("SELECT id FROM projects.connections FOR UPDATE", db);
            await hold.ExecuteScalarAsync();
            var decide = store.Decide(actor, Guid.NewGuid(), lateCommand);
            var sweep = Restart().Pump();
            await Task.Delay(2100);
            await barrier.CommitAsync();
            var conflict = await Assert.ThrowsAsync<SettingsConflict>(() => decide);
            Assert.Equal("permission_stale", conflict.Code);
            await sweep;
        }
        Assert.Equal("Expired", (await Item(late)).Current.State);
        Assert.Equal("expired_assignment", (await store.Read(session, late)).Decision.Reason);
        var fresh = await Grant(late, "Resume");
        await Restart().Pump();
        var resumed = await Item(late);
        Assert.Equal(["Pending", "Expired", "Granted"], resumed.History.Select(e => e.State));
        Assert.Equal(resumed.History[1].Id, resumed.Current.Source);
        Assert.Equal(fresh, resumed.Dispatch!.IntentId);
        Assert.Equal("Allow", resumed.Dispatch.Outcome);
        Assert.Equal(resumed.Dispatch, await Restart().Dispatch(actor, fresh));

        // Only the proposed lifetime changes across these restarts. No pending request
        // or elapsed grant may silently acquire a longer lifetime than was reviewed.
        var brief = Restart(PermissionLimits.Configure(null, "1"));
        var queued = await Ask(brief);
        var once = await Select(queued, "Once", brief);
        var onceKey = Guid.NewGuid();
        var staleOnce = await Assert.ThrowsAsync<SettingsConflict>(() => Restart().Decide(actor, onceKey, once));
        Assert.Equal("permission_stale", staleOnce.Code);
        Assert.Single((await Item(queued)).History);
        var elapsed = Assert.Single((await brief.Decide(actor, onceKey, once)).Intents);
        Assert.Equal(elapsed, Assert.Single((await Restart().Decide(actor, onceKey, once)).Intents));
        await Task.Delay(1100);
        Assert.Equal("grant_elapsed", (await Restart().Dispatch(actor, elapsed)).Reason);
        Assert.Equal("Elapsed", (await Item(queued)).Current.State);
        var resume = await Select(queued, "Resume", brief);
        var staleResume = await Assert.ThrowsAsync<SettingsConflict>(() => Restart().Decide(actor, Guid.NewGuid(), resume));
        Assert.Equal("permission_stale", staleResume.Code);
        Assert.Equal("Elapsed", (await Item(queued)).Current.State);
        var renewed = await Grant(queued, "Resume");
        var reviewed = (await Item(queued)).Current;
        Assert.Equal(normal.Once, reviewed.Until!.Value - reviewed.At);
        Assert.NotEqual(renewed, elapsed);
        Assert.Equal("Allow", (await Restart().Dispatch(actor, renewed)).Outcome);
        Assert.Equal("Deny", (await store.Dispatch(actor, elapsed)).Outcome);

        var cancelled = await Ask(store);
        var ended = await Grant(cancelled);
        await store.Decide(actor, Guid.NewGuid(), await Select(cancelled, "End"));
        Assert.Equal("run_ended", (await Restart().Dispatch(actor, ended)).Reason);
        var stopped = await Ask(store);
        var revoked = await Grant(stopped);
        var interrupted = new GatewayStore(service, settings, keys, vault, new InterruptedPolicy(), normal);
        await Assert.ThrowsAsync<TimeoutException>(() => interrupted.Dispatch(actor, revoked));
        Assert.Null((await Item(stopped)).Dispatch);
        await store.Decide(actor, Guid.NewGuid(), await Select(stopped, "Revoke"));
        Assert.Equal("grant_inactive", (await Restart().Dispatch(actor, revoked)).Reason);

        var race = await Ask(store);
        var selected = await Select(race, "Once");
        async Task<string> Compete(string choice)
        {
            try { return (await Restart().Decide(actor, Guid.NewGuid(), selected with { Choice = choice })).Choice; }
            catch (SettingsConflict conflict) { return conflict.Code; }
        }
        var winners = await Task.WhenAll(Compete("Once"), Compete("Deny"));
        Assert.Single(winners, outcome => outcome == "permission_stale");
        Assert.Equal(2, (await Item(race)).History.Length);

        // Both choices cover exactly the same two operations with a single revocable run grant.
        foreach (var selectBoth in new[] { false, true })
        {
            var batch = await Ask(store);
            await store.Read(session, batch with { ResourceId = "r2" });
            var command = await Select(batch, "Run");
            var other = Assert.Single((await store.Inbox(actor, batch.RunId)).Groups).Requests
                .Single(r => r.Resource == "r2");
            if (selectBoth) command = command with { Selected = [.. command.Selected, new(other.Id, other.Current.Id)] };
            var key = Guid.NewGuid();
            var grant = await store.Decide(actor, key, command);
            Assert.Equal(2, grant.Intents.Length);
            Assert.Equal(command.Selected.Select(s => s.RequestId), grant.SelectedRequestIds);
            Assert.Equal(grant.SelectedRequestIds, (await Restart().Decide(actor, key, command)).SelectedRequestIds);
            var audited = Assert.Single((await Restart().Inbox(actor, batch.RunId)).Groups).Requests;
            var root = Assert.Single(audited, r => r.Current.Choice == "Run");
            Assert.True(root.Current.ExplicitlySelected);
            var covered = Assert.Single(audited, r => r.Current.Choice == "Covered");
            Assert.Equal(other.Id, covered.Id);
            Assert.Equal(root.Current.Id, covered.Current.Source);
            Assert.Equal(selectBoth, covered.Current.ExplicitlySelected);
            await store.Decide(actor, Guid.NewGuid(), await Select(batch, "Revoke"));
            foreach (var intent in grant.Intents) Assert.Equal("Deny", (await store.Dispatch(actor, intent)).Outcome);
        }

        var stale = await Ask(store);
        var changed = await Grant(stale);
        await Save("dev");
        Assert.Equal("settings_stale", (await Restart().Dispatch(actor, changed)).Reason);
        await using var inspect = new NpgsqlCommand("""
            SELECT count(*) FROM connectors.simulated_calls
            """, db);
        Assert.Equal(2L, await inspect.ExecuteScalarAsync());
        await using var privilege = new NpgsqlCommand("""
            SELECT has_table_privilege('access.permission_events','UPDATE')
                OR has_table_privilege('access.permission_commands','DELETE')
                OR has_table_privilege('access.permission_dispatches','UPDATE')
                OR has_table_privilege('access.permission_requests','DELETE')
            """, db);
        Assert.Equal(false, await privilege.ExecuteScalarAsync());
    }
}
