using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentForge.Infrastructure;
using AgentForge.Modules.Access;
using Npgsql;
using Xunit;

namespace AgentForge.Tests;

public sealed partial class Recovery
{
    const string Permissions = Gateway + "/permissions";

    [Fact, Trait("Category", "Acceptance"), Trait("Slice", "Permissions")]
    public async Task Decide_selected_permissions_and_resume_exactly_one_approved_intent()
    {
        var fixture = await Fixture.LoadAsync();
        await StartApi();
        await SendSettings(HttpMethod.Get, Permissions, expected: HttpStatusCode.Unauthorized);
        await SignIn(api);
        var contract = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(root, "contracts/v1.json")));
        Assert.True(JsonNode.DeepEquals(contract, await api.GetFromJsonAsync<JsonNode>("openapi/v1.json")));
        await ReplaceFictionalCredential();
        var seed = Edit(await Settings());
        var asks = seed with
        {
            Reads = seed.Reads.Select(r =>
                r.AgentId == "analyzer" ? r with { Policy = "Ask" } : r).ToArray()
        };
        await SaveStorefront(asks);

        async Task<PermissionGroup> Group(Guid run) =>
            Assert.Single((await Get<PermissionInbox>(Permissions + "?runId=" + run)).Groups);
        async Task<PermissionCommand> Select(Guid run, string choice, params Guid[] ids)
        {
            var inbox = await Get<PermissionInbox>(Permissions + "?runId=" + run);
            var requests = Assert.Single(inbox.Groups).Requests;
            return new(run, inbox.Revision, choice, ids.Select(id =>
                new PermissionSelection(id, requests.Single(w => w.Id == id).Current.Id)).ToArray());
        }
        async Task<PermissionReceipt> Decide(PermissionCommand decision, Guid? key = null) =>
            JsonSerializer.Deserialize<PermissionReceipt>(await SendSettings(HttpMethod.Post, Permissions, decision, key), Json)!;
        async Task<DispatchReceipt> Dispatch(Guid id) => JsonSerializer.Deserialize<DispatchReceipt>(
            await SendSettings(HttpMethod.Post, Permissions + "/" + id + "/dispatch", new { }), Json)!;

        var request = await SimulationRequest();
        var run = request.RunId;
        var first = await VerifyRead(request, "Ask", "permission_required");
        var duplicate = await VerifyRead(request, "Ask", "permission_required");
        Assert.Equal(first.Decision.Id, duplicate.Decision.Id);
        var second = await VerifyRead(request with { ResourceId = "r2" }, "Ask", "permission_required");
        var cross = await VerifyRead(request with { ResourceId = "r3" }, "Ask", "outside_project");
        var group = await Group(run);
        Assert.Equal(3, group.Requests.Length);
        Assert.All(group.Requests, item => Assert.Equal(TimeSpan.FromHours(72), item.Deadline - item.Current.At));
        var chosen = await Select(run, "Once", first.Decision.Id);
        await SendSettings(HttpMethod.Post, Permissions, await Select(run, "Always", cross.Decision.Id),
            expected: HttpStatusCode.Forbidden, error: "scope_mismatch");

        await StopApi();
        await StartApi();
        api.DefaultRequestHeaders.Remove("X-AgentForge");
        var proof = (await Get<JsonObject>(Session))["requestToken"]!.ToString();
        secrets.Add(proof);
        api.DefaultRequestHeaders.Add("X-AgentForge", proof);
        Assert.Equal(group.Requests[0].Deadline, (await Group(run)).Requests[0].Deadline);

        var key = Guid.NewGuid();
        var receipt = await Decide(chosen, key);
        var intent = Assert.Single(receipt.Intents);
        var raced = await Task.WhenAll(Dispatch(intent), Dispatch(intent));
        Assert.Equal(raced[0], raced[1]);
        Assert.Equal("Allow", raced[0].Outcome);
        Assert.NotEqual(request.AttemptId, raced[0].AttemptId);
        Assert.Equal(intent, Assert.Single((await Decide(chosen, key)).Intents));
        await SendSettings(HttpMethod.Post, Permissions, chosen with { Choice = "Run" }, key,
            HttpStatusCode.Conflict, "key_conflict");
        await SendSettings(HttpMethod.Post, Permissions, chosen, expected: HttpStatusCode.Conflict, error: "permission_stale");
        group = await Group(run);
        Assert.Equal(2, group.Requests.Count(w => w.Current.State == "Pending"));
        var grant = group.Requests.Single(w => w.Id == first.Decision.Id).Current;
        Assert.Equal(TimeSpan.FromMinutes(30), grant.Until!.Value - grant.At);
        var runReceipt = await Decide(await Select(run, "Run", second.Decision.Id));
        Assert.Equal("Allow", (await Dispatch(Assert.Single(runReceipt.Intents))).Outcome);
        var localRead = await VerifyRead(request with { ResourceId = "r4" }, "Allow", "run_grant");
        Assert.Equal(Assert.Single(runReceipt.Intents), localRead.RunGrantEventId);
        await VerifyRead(request with { Operation = "Ticket", ResourceId = "STORE" }, "Ask", "permission_required");
        await Decide(await Select(run, "Revoke", second.Decision.Id));
        await VerifyRead(request with { Operation = "RepositorySearch", ResourceId = "r4" }, "Ask", "permission_required");
        var named = await Decide(await Select(run, "Run", cross.Decision.Id));
        Assert.Equal("Allow", (await Dispatch(Assert.Single(named.Intents))).Outcome);
        var grantedForeign = JsonSerializer.Deserialize<ReadResult>(await SendSettings(HttpMethod.Post, Reads,
            request with { Operation = "RepositorySearch", ResourceId = "r3" }), Json)!;
        Assert.Equal("Allow", grantedForeign.Decision.Outcome);
        Assert.Equal("run_grant", grantedForeign.Decision.Reason);
        Assert.Equal(Assert.Single(named.Intents), grantedForeign.RunGrantEventId);
        Assert.Equal("r3", grantedForeign.Evidence!.ResourceId);
        Assert.Contains("Ledger", grantedForeign.Evidence.Content);
        Assert.DoesNotContain("Ledger", await SendSettings(HttpMethod.Get, Decisions + grantedForeign.Decision.Id));
        await Decide(await Select(run, "Revoke", cross.Decision.Id));
        var search = await VerifyRead(request with { Operation = "RepositorySearch", ResourceId = "r3" },
            "Ask", "outside_project");
        var replacement = await Decide(await Select(run, "Run", search.Decision.Id));
        var cached = JsonSerializer.Deserialize<ReadResult>(await SendSettings(HttpMethod.Post, Reads,
            request with { Operation = "CachedRepository", ResourceId = "r3" }), Json)!;
        Assert.Equal("run_grant", cached.Decision.Reason);
        Assert.Equal(Assert.Single(replacement.Intents), cached.RunGrantEventId);
        Assert.NotEqual(grantedForeign.RunGrantEventId, cached.RunGrantEventId);
        Assert.Contains("Ledger", cached.Evidence!.Content);
        await VerifyRead(request with { Operation = "GraphNeighbor" }, "Ask", "permission_required");
        await Decide(await Select(run, "End"));
        Assert.True((await Group(run)).Ended);
        await VerifyRead(request with { Operation = "CachedRepository", ResourceId = "r3" }, "Deny", "run_ended");
        Assert.Equal(raced[0], await Dispatch(intent));
        await VerifyRead(await SimulationRequest(), "Ask", "permission_required");
        await Browser(fixture, permissionsOnly: true);
        await SaveStorefront(asks with { Scope = Scope(await Settings()) });

        var persistent = await SimulationRequest();
        var local = await VerifyRead(persistent, "Ask", "permission_required");
        await VerifyRead(persistent with { ResourceId = "r2" }, "Ask", "permission_required");
        await VerifyRead(persistent with { ResourceId = "r3" }, "Ask", "outside_project");
        Assert.All((await Group(persistent.RunId)).Requests, item => Assert.Equal("Ask", item.CurrentPolicy));
        var save = await Decide(await Select(persistent.RunId, "Always", local.Decision.Id));
        Assert.Equal("Allow", (await Dispatch(Assert.Single(save.Intents))).Outcome);
        var refreshed = (await Group(persistent.RunId)).Requests;
        Assert.All(refreshed, item => Assert.Equal("Allow", item.CurrentPolicy));
        Assert.Equal(2, refreshed.Count(item => item.Current.State == "Pending"));
        Assert.Equal("permission_required", refreshed.Single(item => item.Resource == "r2").Reason);
        Assert.Equal("outside_project", refreshed.Single(item => item.Resource == "r3").Reason);
        var fresh = await SimulationRequest();
        await VerifyRead(fresh, "Allow", "permitted");
        await VerifyRead(fresh with { ResourceId = "r3" }, "Ask", "outside_project");
        var before = await Select(fresh.RunId, "Once", (await Group(fresh.RunId)).Requests[0].Id);
        await SaveStorefront(seed with { Scope = Scope(await Settings()) });
        Assert.Equal("Deny", Assert.Single((await Group(fresh.RunId)).Requests).CurrentPolicy);
        await SendSettings(HttpMethod.Post, Permissions, before, expected: HttpStatusCode.Conflict, error: "permission_stale");
        await VerifyRead(await SimulationRequest(), "Deny", "action_denied");

        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var count = new NpgsqlCommand("""
            SELECT count(*) FROM access.permission_dispatches d
            JOIN connectors.simulated_calls c ON c.decision_id=d.decision_id WHERE d.request_id=$1
            """, db);
        count.Parameters.AddWithValue(first.Decision.Id);
        Assert.Equal(1L, await count.ExecuteScalarAsync());
        using var logout = await api.DeleteAsync(Session);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        await StopApi();
        output.WriteLine($"Verified {profile} Ask grouping, restart, grant scope, dispatch race, revocation and browser.");
    }
}
