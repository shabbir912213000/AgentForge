using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentForge.Infrastructure;
using AgentForge.Modules.Access;
using Xunit;

namespace AgentForge.Tests;

public sealed partial class Recovery
{
    const string Controls = Gateway + "/controls";

    [Fact, Trait("Category", "Acceptance"), Trait("Slice", "Controls")]
    public async Task Supervise_outstanding_reads_and_resume_only_reviewed_work()
    {
        var fixture = await Fixture.LoadAsync();
        await StartApi();
        await SendSettings(HttpMethod.Get, Controls, expected: HttpStatusCode.Unauthorized);
        await SignIn(api);
        var contract = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(root, "contracts/v1.json")));
        Assert.True(JsonNode.DeepEquals(contract, await api.GetFromJsonAsync<JsonNode>("openapi/v1.json")));
        await ReplaceFictionalCredential();
        var seed = Edit(await Settings());
        await SaveStorefront(seed with
        {
            Reads = seed.Reads.Select(r => r.AgentId == "analyzer" ? r with { Policy = "Ask" } : r).ToArray()
        });

        Task<ControlSnapshot> View(string? preview = null) =>
            Get<ControlSnapshot>(preview == null ? Controls : Controls + "?preview=" + preview);
        async Task<ControlCommand> Prepare(string action, string target)
        {
            var snapshot = await View(action == "Resume" ? target : null);
            return new(action, target, snapshot.Revision, snapshot.PreviewToken);
        }
        async Task Apply(string action, string target)
        {
            var command = await Prepare(action, target);
            var key = Guid.NewGuid();
            var receipt = await SendSettings(HttpMethod.Post, Controls, command, key);
            Assert.Equal(receipt, await SendSettings(HttpMethod.Post, Controls, command, key));
            Assert.Equal(new ControlReceipt(key, action, target), JsonSerializer.Deserialize<ControlReceipt>(receipt, Json));
        }
        async Task<ReadRequest> Ask()
        {
            var read = await SimulationRequest();
            await VerifyRead(read, "Ask", "permission_required");
            return read;
        }
        async Task<PermissionReceipt> Decide(ReadRequest read, string choice, bool deferred = false)
        {
            var inbox = await Get<PermissionInbox>(Permissions + "?runId=" + read.RunId);
            var request = Assert.Single(inbox.Groups).Requests.Single(w => w.Operation == "Repository");
            var selection = new PermissionCommand(read.RunId, inbox.Revision, choice,
                [new(request.Id, request.Current.Id)], deferred);
            return JsonSerializer.Deserialize<PermissionReceipt>(
                await SendSettings(HttpMethod.Post, Permissions, selection), Json)!;
        }
        async Task<DispatchReceipt> Dispatch(Guid intent) => JsonSerializer.Deserialize<DispatchReceipt>(
            await SendSettings(HttpMethod.Post, Permissions + "/" + intent + "/dispatch", new { }), Json)!;
        async Task<ControlledRead> Row(Guid intent) => (await View()).Work.Single(w => w.IntentId == intent);
        async Task<Guid> Begin(ReadRequest read)
        {
            var intent = Assert.Single((await Decide(read, "Run", deferred: true)).Intents);
            var race = await Task.WhenAll(Dispatch(intent), Dispatch(intent));
            Assert.Equal(race[0], race[1]);
            Assert.Equal("Active", race[0].Outcome);
            Assert.True(await Row(intent) is { State: "Active", SlotReserved: true, Copies: 2, Unresolved: true, Advanced: false });
            return intent;
        }
        async Task BlockStart(string reader, string reason) =>
            await SendSettings(HttpMethod.Post, Simulations, new StartSimulation(Scope(await Settings()), reader),
                expected: HttpStatusCode.Conflict, error: reason);

        Assert.DoesNotContain((await View()).Controls, c => c.Held);
        var current = await Ask();
        var active = await Begin(current);
        var waiting = await Ask();
        var pause = await Prepare("Pause", "workflow:analysis");
        using (var client = Client())
        {
            await SignIn(client);
            client.DefaultRequestHeaders.Remove("X-AgentForge");
            using var forbidden = await client.PostAsJsonAsync(Controls, pause);
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        }
        await Apply("Pause", "workflow:analysis");
        await BlockStart("analyzer", "dispatch_paused");
        await SimulationRequest(reader: "finder");
        await VerifyRead(current with { Operation = "CachedRepository" }, "Allow", "run_grant");
        await Apply("Pause", "project:storefront");
        await BlockStart("finder", "dispatch_paused");
        await SimulationRequest("finance", "finder");
        await Apply("Pause", "installation");
        var beforeEnqueue = await Prepare("Resume", "installation");
        var queued = Assert.Single((await Decide(waiting, "Once")).Intents);
        await SendSettings(HttpMethod.Post, Controls, beforeEnqueue, expected: HttpStatusCode.Conflict,
            error: "controls_stale");
        Assert.Equal("Queued", (await Dispatch(queued)).Outcome);
        await Apply("Pause", "emergency");
        await BlockStart("finder", "emergency_hold");
        await SendSettings(HttpMethod.Post, Storefront + "/check", Scope(await Settings()),
            expected: HttpStatusCode.Conflict, error: "emergency_hold");
        foreach (var operation in new[] { "Repository", "RepositorySearch", "GraphNeighbor", "CachedRepository" })
            await VerifyRead(current with { Operation = operation, ResourceId = "r2" }, "Deny", "emergency_hold");
        Assert.Empty((await Get<ControlSnapshot>(Controls + "?summary=true")).Work);
        await StopApi();
        await StartApi();
        api.DefaultRequestHeaders.Remove("X-AgentForge");
        var proof = (await Get<JsonObject>(Session))["requestToken"]!.ToString();
        secrets.Add(proof);
        api.DefaultRequestHeaders.Add("X-AgentForge", proof);

        Assert.Equal(4, (await Row(queued)).Blockers.Length);
        Assert.Equal("emergency_hold", (await Dispatch(queued)).Reason);
        Assert.True(await Row(active) is { State: "Active", Copies: 2, Unresolved: true, SlotReserved: true });
        var beforeRevoke = await Prepare("Resume", "installation");
        await Decide(current, "Revoke");
        Assert.True(await Row(active) is { State: "Isolated", Copies: 0, Advanced: false, Unresolved: true, SlotReserved: false });
        await SendSettings(HttpMethod.Post, Controls, beforeRevoke, expected: HttpStatusCode.Conflict,
            error: "controls_stale");
        await Apply("Resume", "emergency");
        Assert.Equal("dispatch_paused", (await Dispatch(queued)).Reason);
        Assert.Equal("Isolated", (await Dispatch(active)).Outcome);
        foreach (var operation in new[] { "CachedRepository", "GraphNeighbor" })
            await VerifyRead(current with { Operation = operation }, "Ask", "permission_required");
        await Apply("Complete", active.ToString());
        Assert.True(await Row(active) is { State: "Isolated", Advanced: false, Unresolved: false });
        Assert.Equal("Deny", (await Dispatch(active)).Outcome);
        await Apply("Resume", "installation");
        await Apply("Resume", "project:storefront");
        var preview = await View("workflow:analysis");
        Assert.True(preview.Work.Single(w => w.IntentId == queued) is { Affected: true, Eligible: true });
        await SendSettings(HttpMethod.Post, Controls, new ControlCommand("Resume", "workflow:analysis", preview.Revision, null),
            expected: HttpStatusCode.Conflict, error: "controls_stale");
        await Apply("Resume", "workflow:analysis");
        await Until(async () => (await Row(queued)).Advanced);
        Assert.False((await Row(active)).Advanced);

        var browserRead = await Ask();
        var browserIntent = await Begin(browserRead);
        var pending = await Ask();
        await Browser(fixture, controls: (browserRead.RunId, pending.RunId));
        var final = await View();
        Assert.DoesNotContain(final.Controls, c => c.Held);
        Assert.Equal(0, final.Reserved);
        Assert.True(final.Work.Single(w => w.IntentId == browserIntent) is { State: "Isolated", Advanced: false, Unresolved: false });
        Assert.True(final.Work.Single(w => w.RunId == pending.RunId) is { State: "Completed", Advanced: true });

        await SaveStorefront(seed with { Scope = Scope(await Settings()) });
        using var logout = await api.DeleteAsync(Session);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        await StopApi();
        output.WriteLine($"Verified {profile} overlapping holds, active reads, restart, isolation, queue preview and browser.");
    }
}
