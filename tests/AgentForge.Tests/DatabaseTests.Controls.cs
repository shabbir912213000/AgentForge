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
    sealed class DelayedCompletionPolicy(bool reevaluate) : IReadAuthorization
    {
        public bool Checked { get; private set; }

        public async Task<ReadVerdict> Authorize(ReadCheck check)
        {
            var until = Assert.IsType<DateTimeOffset>(check.Grant?.Until);
            var verdict = check.Evaluate();
            Assert.Equal("Allow", verdict.Outcome);
            Checked = true;
            await Task.Delay(until - check.Now + TimeSpan.FromMilliseconds(100));
            return reevaluate ? (check with { Now = until }).Evaluate() : verdict;
        }
    }

    sealed class CountingConnector(IConnectorCredentials inner) : IConnectorCredentials
    {
        public int Checks { get; private set; }
        public Task<Guid> Replace(NpgsqlConnection db, string connection, Guid? previous, string secret) =>
            inner.Replace(db, connection, previous, secret);
        public Task<bool> CanResolveLocally(NpgsqlConnection db, string connection, Guid reference) =>
            inner.CanResolveLocally(db, connection, reference);
        public Task<bool> Check(NpgsqlConnection db, string connection, Guid reference, string trackerScope)
        {
            Checks++;
            return inner.Check(db, connection, reference, trackerScope);
        }
    }

    static async Task VerifyControls(Fixture service, OperatorSession session)
    {
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "AgentForge",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
        };
        ActivitySource.AddActivityListener(listener);
        var keys = new InstallationKeys(service.Id, RandomNumberGenerator.GetBytes(32));
        var vault = new CountingConnector(new LocalCredentials(keys));
        var definitions = SettingsRules.Definitions();
        var settings = new SettingsStore(service, definitions, keys, vault);
        var actor = session.Actor;
        GatewayStore Restart(string? once = null) =>
            new(service, settings, keys, vault, new Policy(), PermissionLimits.Configure(null, once));
        var store = Restart();
        async Task<ProjectScope> Scope() => new("storefront", "STORE", "fictional", (await settings.Read()).Revision);
        await settings.Replace(actor, Guid.NewGuid(), "storefront", new()
        {
            Scope = await Scope(),
            Secret = "fictional-" + Guid.NewGuid().ToString("N")
        });

        async Task Save(string policy)
        {
            var project = (await settings.Read()).Projects.Single(p => p.Id == "storefront");
            var edit = new ProjectChange(await Scope(), [new("r1", "main"), new("r2", "main")],
                project.Filter, project.Agents.SelectMany(a => a.Reads).Select(r =>
                    r.AgentId == "analyzer" ? r with { Policy = policy } : r).ToArray());
            var preview = await settings.Preview(actor, "storefront", edit);
            await settings.Save(actor, Guid.NewGuid(), "storefront", new(edit, preview.Token));
        }
        await Save("Ask");
        async Task<ReadRequest> Ask()
        {
            var assignment = await store.Start(session, Guid.NewGuid(), new(await Scope(), "analyzer"));
            var reader = assignment.Attempt;
            var request = new ReadRequest(reader.RunId, reader.AttemptId, reader.ProjectId, reader.ReaderId,
                "Repository", "r1");
            Assert.Equal("Ask", (await store.Read(session, request)).Decision.Outcome);
            return request;
        }
        async Task<PermissionCommand> Select(ReadRequest request, string choice, GatewayStore gateway)
        {
            var inbox = await gateway.Inbox(actor, request.RunId);
            var item = Assert.Single(inbox.Groups).Requests.Single(w =>
                w.Resource == request.ResourceId && w.Operation == request.Operation);
            return new(request.RunId, inbox.Revision, choice, [new(item.Id, item.Current.Id)], choice is "Once" or "Run");
        }
        async Task<Guid> Grant(ReadRequest request, GatewayStore? gateway = null)
        {
            gateway ??= store;
            return Assert.Single((await gateway.Decide(actor, Guid.NewGuid(), await Select(request, "Once", gateway))).Intents);
        }
        async Task<ControlCommand> Prepare(string action, string target)
        {
            var state = await Restart().Controls(actor, action == "Resume" ? target : null);
            return new(action, target, state.Revision, state.PreviewToken);
        }
        async Task Apply(string action, string target) =>
            await Restart().Control(actor, Guid.NewGuid(), await Prepare(action, target));
        async Task<ControlledRead> Row(Guid intent) =>
            (await Restart().Controls(actor)).Work.Single(w => w.IntentId == intent);
        async Task Complete(Guid intent) => await Apply("Complete", intent.ToString());

        await using var db = new NpgsqlConnection(service.Connection);
        await db.OpenAsync();
        async Task<long> Calls()
        {
            await using var query = new NpgsqlCommand("SELECT count(*) FROM connectors.simulated_calls", db);
            return (long)(await query.ExecuteScalarAsync())!;
        }
        await using (var privilege = new NpgsqlCommand("""
            SELECT has_table_privilege('access.control_commands','DELETE')
                OR has_table_privilege('access.read_isolations','UPDATE')
                OR has_table_privilege('access.read_flights','DELETE')
                OR has_table_privilege('access.read_fragments','SELECT')
            """, db))
            Assert.Equal(false, await privilege.ExecuteScalarAsync());

        var background = new BackgroundReaders(service, definitions);
        var backgroundRun = Guid.NewGuid();
        var registered = await background.Register("storefront", "monitor", backgroundRun, Guid.NewGuid());
        var pause = await Prepare("Pause", "workflow:background");
        var key = Guid.NewGuid();
        var race = await Task.WhenAll(store.Control(actor, key, pause), Restart().Control(actor, key, pause));
        Assert.Equal(race[0], race[1]);
        var duplicate = await Assert.ThrowsAsync<SettingsConflict>(() =>
            Restart().Control(actor, key, pause with { Target = "installation" }));
        Assert.Equal("key_conflict", duplicate.Code);
        Assert.Equal(registered, await background.Register("storefront", "monitor", backgroundRun, registered.AttemptId));
        await Assert.ThrowsAsync<SettingsConflict>(() =>
            background.Register("storefront", "monitor", backgroundRun, Guid.NewGuid()));
        await settings.Check(actor, Guid.NewGuid(), "storefront", await Scope());
        await Apply("Pause", "emergency");
        var scope = await Scope();
        var blocked = await Assert.ThrowsAsync<SettingsConflict>(() =>
            settings.Check(actor, Guid.NewGuid(), "storefront", scope));
        Assert.Equal("emergency_hold", blocked.Code);
        Assert.Equal(1, vault.Checks);
        await Apply("Resume", "emergency");
        await Apply("Resume", "workflow:background");

        // Competing claims must not overbook. Reconciliation of an old
        // isolated return cannot free the replacement's slot or invoke a read.
        var before = await Calls();
        var requests = new Dictionary<Guid, ReadRequest>();
        for (var index = 0; index <= DispatchControls.Capacity; index++)
        {
            var read = await Ask();
            requests.Add(await Grant(read), read);
        }
        var starts = await Task.WhenAll(requests.Keys.Select(id => Restart().Dispatch(actor, id)));
        var queued = Assert.Single(starts, d => d.Outcome == "Queued");
        Assert.Equal("capacity", queued.Reason);
        Assert.Equal(DispatchControls.Capacity, (await store.Controls(actor)).Reserved);
        Assert.Equal(before + DispatchControls.Capacity, await Calls());
        var victim = starts.First(d => d.Outcome == "Active");
        await store.Decide(actor, Guid.NewGuid(), await Select(requests[victim.IntentId], "Revoke", store));
        Assert.True(await Row(victim.IntentId) is { State: "Isolated", SlotReserved: false, Copies: 0, Unresolved: true });
        await Task.WhenAll(Restart().Pump(), Restart().Pump(), Restart().Dispatch(actor, queued.IntentId));
        Assert.True((await Row(queued.IntentId)).SlotReserved);
        await Complete(victim.IntentId);
        Assert.Equal("Deny", (await store.Dispatch(actor, victim.IntentId)).Outcome);
        Assert.Equal(DispatchControls.Capacity, (await store.Controls(actor)).Reserved);
        Assert.Equal(before + requests.Count, await Calls());
        foreach (var intent in requests.Keys.Where(i => i != victim.IntentId)) await Complete(intent);
        Assert.Equal(0, (await store.Controls(actor)).Reserved);

        // Compete for the same once-grant. A successful revocation and an
        // accepted result for that attempt must never coexist.
        var contender = await Ask();
        var contested = await Grant(contender);
        await store.Dispatch(actor, contested);
        var revoke = await Select(contender, "Revoke", store);
        var complete = await Prepare("Complete", contested.ToString());
        async Task<bool> Revoke()
        {
            try { await Restart().Decide(actor, Guid.NewGuid(), revoke); return true; }
            catch (SettingsConflict conflict) when (conflict.Code == "permission_stale") { return false; }
        }
        var revoked = Revoke();
        await Restart().Control(actor, Guid.NewGuid(), complete);
        Assert.Equal(!await revoked, (await Row(contested)).Advanced);

        // Every operation covered by a single run grant is isolated together.
        var batch = await Ask();
        await store.Read(session, batch with { ResourceId = "r2" });
        var related = (await store.Decide(actor, Guid.NewGuid(), await Select(batch, "Run", store))).Intents;
        Assert.Equal(2, related.Length);
        foreach (var intent in related) Assert.Equal("Active", (await store.Dispatch(actor, intent)).Outcome);
        await store.Decide(actor, Guid.NewGuid(), await Select(batch, "Revoke", store));
        foreach (var intent in related)
        {
            Assert.True(await Row(intent) is { State: "Isolated", Copies: 0, SlotReserved: false });
            await Complete(intent);
            Assert.Equal("grant_inactive", (await store.Dispatch(actor, intent)).Reason);
        }

        // A covered target may include the grant's own read. Withdraw native,
        // cached and graph reads together without losing the other target.
        foreach (var sameAsParent in new[] { false, true })
        {
            var parent = await Ask();
            var second = parent with { ResourceId = "r2" };
            var target = sameAsParent ? parent : second;
            var other = sameAsParent ? second : parent;
            var cached = target with { Operation = "CachedRepository" };
            var graph = target with { Operation = "GraphNeighbor" };
            foreach (var request in new[] { second, cached, graph })
                Assert.Equal("Ask", (await store.Read(session, request)).Decision.Outcome);
            await store.Decide(actor, Guid.NewGuid(), await Select(parent, "Run", store));
            var items = Assert.Single((await store.Inbox(actor, parent.RunId)).Groups).Requests;
            Guid Intent(ReadRequest read) => items.Single(w =>
                w.Resource == read.ResourceId && w.Operation == read.Operation).Current.Id;
            foreach (var read in new[] { parent, second, cached })
                Assert.Equal("Active", (await store.Dispatch(actor, Intent(read))).Outcome);
            Assert.Equal("Queued", (await store.Dispatch(actor, Intent(graph))).Outcome);
            before = await Calls();
            var selected = sameAsParent ? cached : second;
            await store.Decide(actor, Guid.NewGuid(), await Select(selected, "Revoke", store));
            await Restart().Pump();
            Assert.Equal("grant_inactive", (await Restart().Dispatch(actor, Intent(graph))).Reason);
            foreach (var read in new[] { target, cached })
            {
                var id = Intent(read);
                Assert.True(await Row(id) is { State: "Isolated", Copies: 0, SlotReserved: false, Unresolved: true });
                await Complete(id);
                Assert.Equal("grant_inactive", (await Restart().Dispatch(actor, id)).Reason);
                Assert.False((await Row(id)).Advanced);
            }
            Assert.Equal(before, await Calls());
            Assert.True(await Row(Intent(other)) is { State: "Active", Copies: 2, SlotReserved: true });
            await Complete(Intent(other));
            Assert.True((await Row(Intent(other))).Advanced);
            var derived = await store.Read(session, target with { Operation = "RepositorySearch" });
            Assert.Equal("Ask", derived.Decision.Outcome);
            Assert.Equal(0, derived.Decision.AdapterCalls);
            Assert.Null(derived.Evidence);
            Assert.Equal("Allow", (await store.Read(session, other with { Operation = "RepositorySearch" })).Decision.Outcome);
        }

        // Local supervision still expires access during an outage.
        var delayed = await Ask();
        var expiring = await Grant(delayed, Restart("1"));
        Assert.Equal("Active", (await store.Dispatch(actor, expiring)).Outcome);
        before = await Calls();
        await Apply("Pause", "emergency");
        await Task.Delay(1100);
        await Restart().Pump();
        Assert.True(await Row(expiring) is { Reason: "grant_elapsed", Unresolved: true, SlotReserved: false, Copies: 0 });
        await Apply("Resume", "emergency");
        var elapsed = Assert.Single(Assert.Single((await Restart().Inbox(actor, delayed.RunId)).Groups).Requests);
        Assert.Equal("Elapsed", elapsed.Current.State);
        Assert.True(elapsed.Dispatch is { Outcome: "Isolated", Reason: "grant_elapsed" });
        var resume = await Select(delayed, "Resume", store);
        var unresolved = await Assert.ThrowsAsync<SettingsConflict>(() => Restart().Decide(actor, Guid.NewGuid(), resume));
        Assert.Equal("read_unresolved", unresolved.Code);
        await Restart().Pump();
        Assert.Equal(elapsed.Dispatch, await Restart().Dispatch(actor, expiring));
        Assert.Equal(before, await Calls());
        await Complete(expiring);
        Assert.Equal("Deny", (await Restart().Dispatch(actor, expiring)).Outcome);
        var fresh = Assert.Single((await store.Decide(actor, Guid.NewGuid(), await Select(delayed, "Resume", store))).Intents);
        Assert.NotEqual(expiring, fresh);
        await Task.WhenAll(Restart().Pump(), Restart().Dispatch(actor, fresh));
        Assert.Equal("Allow", (await store.Dispatch(actor, fresh)).Outcome);
        Assert.Equal(before + 1, await Calls());

        // The grant can expire inside completion authorization. Both a delayed
        // Allow and a policy that notices expiry must leave a resumable timeout.
        foreach (var reevaluate in new[] { false, true })
        {
            var read = await Ask();
            var intent = await Grant(read, Restart("2"));
            Assert.Equal("Active", (await store.Dispatch(actor, intent)).Outcome);
            before = await Calls();
            var policy = new DelayedCompletionPolicy(reevaluate);
            var slow = new GatewayStore(service, settings, keys, vault, policy, PermissionLimits.Configure(null, null));
            await slow.Control(actor, Guid.NewGuid(), await Prepare("Complete", intent.ToString()));
            Assert.True(policy.Checked);
            var settled = Assert.Single(Assert.Single((await Restart().Inbox(actor, read.RunId)).Groups).Requests);
            Assert.Equal("Elapsed", settled.Current.State);
            Assert.Equal(intent, settled.Current.Source);
            Assert.True(settled.Dispatch is { Outcome: "Deny", Reason: "grant_elapsed" });
            var isolated = await Row(intent);
            Assert.True(isolated is { State: "Isolated", Advanced: false, Unresolved: false, Copies: 0, SlotReserved: false });
            await Restart().Pump();
            Assert.Equal(settled.Dispatch, await Restart().Dispatch(actor, intent));
            Assert.Equal(before, await Calls());
            var approval = await Select(read, "Resume", store);
            var replacement = Assert.Single((await store.Decide(actor, Guid.NewGuid(), approval)).Intents);
            Assert.NotEqual(intent, replacement);
            Assert.Equal("Allow", (await Restart().Dispatch(actor, replacement)).Outcome);
            Assert.Equal(before + 1, await Calls());
        }

        // A changed policy fences active work and invalidates a reviewed
        // queue. Even after a fresh preview the denied intent cannot run.
        var running = await Grant(await Ask());
        await store.Dispatch(actor, running);
        var waiting = await Ask();
        await Apply("Pause", "project:storefront");
        var stale = await Grant(waiting);
        var preview = await Prepare("Resume", "project:storefront");
        before = await Calls();
        await Save("Deny");
        Assert.True(await Row(running) is { Reason: "settings_stale", Copies: 0, SlotReserved: false });
        var changed = await Assert.ThrowsAsync<SettingsConflict>(() => store.Control(actor, Guid.NewGuid(), preview));
        Assert.Equal("controls_stale", changed.Code);
        Assert.False((await Row(stale)).Eligible);
        await Apply("Resume", "project:storefront");
        await Complete(running);
        await Restart().Pump();
        await Restart().Pump();
        Assert.Equal("settings_stale", (await store.Dispatch(actor, stale)).Reason);
        Assert.False((await Row(running)).Advanced);
        Assert.Equal(before, await Calls());
    }
}
