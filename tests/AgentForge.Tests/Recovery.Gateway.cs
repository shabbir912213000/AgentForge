using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentForge.Infrastructure;
using AgentForge.Modules.Access;
using AgentForge.Modules.Projects;
using Npgsql;
using Xunit;

namespace AgentForge.Tests;

public sealed partial class Recovery
{
    const string Gateway = "api/v1/administration/gateway";
    const string Simulations = Gateway + "/simulations";
    const string Reads = Gateway + "/reads";
    const string Decisions = Gateway + "/decisions/";

    async Task SaveStorefront(ProjectChange edit)
    {
        var preview = await Preview(edit);
        await SendSettings(HttpMethod.Put, Storefront, new SaveProject(edit, preview.Token));
    }

    async Task<ReadRequest> SimulationRequest(string project = "storefront", string reader = "analyzer")
    {
        var start = new StartSimulation(Scope(await Settings(), project), reader);
        var key = Guid.NewGuid();
        var created = await SendSettings(HttpMethod.Post, Simulations, start, key);
        Assert.Equal(created, await SendSettings(HttpMethod.Post, Simulations, start, key));
        var attempt = JsonSerializer.Deserialize<Simulation>(created, Json)!.Attempt;
        return new(attempt.RunId, attempt.AttemptId, project, reader, "Repository", "r1");
    }

    async Task<ReadResult> VerifyRead(ReadRequest request, string outcome, string reason, string? route = null)
    {
        var raw = await SendSettings(HttpMethod.Post, Reads, request);
        var read = JsonSerializer.Deserialize<ReadResult>(raw, Json)!;
        var decision = read.Decision;
        Assert.Equal(outcome, decision.Outcome);
        Assert.Equal(reason, decision.Reason);
        if (reason != "run_grant") Assert.DoesNotContain("runGrantEventId", raw);
        if (route != null) Assert.Equal(route, decision.Route);
        Assert.Matches("^[a-f0-9]{32}$", decision.TraceId);
        Assert.Equal(outcome == "Allow" ? 1 : 0, decision.AdapterCalls);
        if (outcome == "Allow") Assert.Equal(request.ResourceId, read.Evidence!.ResourceId);
        else Assert.Null(read.Evidence);

        var audit = await SendSettings(HttpMethod.Get, Decisions + decision.Id);
        Assert.Equal(decision, JsonSerializer.Deserialize<ReadDecision>(audit, Json));
        foreach (var blocked in new[] { "Finance", "Ledger", "Journal entries", "Reconcile balances" })
        {
            Assert.DoesNotContain(blocked, raw);
            Assert.DoesNotContain(blocked, audit);
        }
        return read;
    }

    [Fact, Trait("Category", "Acceptance"), Trait("Slice", "Gateway")]
    public async Task Read_simulated_evidence_only_under_the_trusted_project_and_attempt()
    {
        var fixture = await Fixture.LoadAsync();
        await StartApi();
        api.DefaultRequestHeaders.Add("Origin", Origin);
        await SendSettings(HttpMethod.Post, Reads, new { }, expected: HttpStatusCode.Unauthorized);
        api.DefaultRequestHeaders.Remove("Origin");
        await SignIn(api);
        var contract = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(root, "contracts/v1.json")));
        Assert.True(JsonNode.DeepEquals(contract, await api.GetFromJsonAsync<JsonNode>("openapi/v1.json")), "Regenerate OpenAPI");
        await ReplaceFictionalCredential();
        await SendSettings(HttpMethod.Post, Storefront + "/check", Scope(await Settings()));
        var seed = Edit(await Settings());
        await VerifyRead(await SimulationRequest(), "Deny", "action_denied");

        await SaveStorefront(seed with
        {
            Reads = seed.Reads.Select(r => r.AgentId switch
            {
                "analyzer" => r with { Policy = "Allow" },
                "monitor" => r with { Policy = "Ask" },
                _ => r
            }).ToArray()
        });

        var request = await SimulationRequest();
        var denied = await SimulationRequest(reader: "scanner");
        var ask = await SimulationRequest(reader: "monitor");
        var finance = await SimulationRequest("finance");
        var allowed = await VerifyRead(request, "Allow", "permitted", "Native");
        Assert.Contains("Checkout", allowed.Evidence!.Content);
        await VerifyRead(request with { ProjectId = "finance", ResourceId = "r3" }, "Deny", "invalid_assignment");
        await VerifyRead(request with { ReaderId = "monitor" }, "Deny", "invalid_assignment");
        await VerifyRead(request with { RunId = finance.RunId }, "Deny", "invalid_assignment");
        await VerifyRead(request with { AttemptId = Guid.NewGuid() }, "Deny", "invalid_assignment");
        await VerifyRead(denied with { ReaderId = request.ReaderId }, "Deny", "invalid_assignment");
        var untrusted = "Unknown" + Guid.NewGuid().ToString("N");
        secrets.Add(untrusted);
        await VerifyRead(request with { Operation = untrusted }, "Deny", "unknown_operation", "None");
        await VerifyRead(request with { ResourceId = untrusted }, "Deny", "unmapped_resource");
        await VerifyRead(request with { Operation = "Push" }, "Deny", "unknown_operation");
        await VerifyRead(request with { ResourceId = "STORE" }, "Deny", "unmapped_resource");
        await VerifyRead(ask, "Ask", "permission_required");
        await VerifyRead(finance with { ResourceId = "r4" }, "Deny", "action_denied");

        foreach (var (operation, route) in new[] {
            ("Repository", "Native"), ("RepositorySearch", "MCP"),
            ("CachedRepository", "Cache"), ("GraphNeighbor", "Graph")
        })
        {
            var other = request with { Operation = operation, ResourceId = "r3" };
            await VerifyRead(other, "Ask", "outside_project", route);
            await VerifyRead(denied with { Operation = operation, ResourceId = "r3" }, "Deny", "action_denied", route);
            var common = await VerifyRead(other with { ResourceId = "r4" }, "Allow", "permitted", route);
            Assert.Contains("Common", common.Evidence!.Content);
            Assert.Equal("main-v1", common.Evidence.Revision);
        }
        foreach (var operation in new[] { "Ticket", "TicketSearch" })
        {
            var ticket = request with { Operation = operation, ResourceId = "STORE" };
            var local = await VerifyRead(ticket, "Allow", "permitted");
            Assert.Contains("Storefront", local.Evidence!.Content);
            await VerifyRead(ticket with { ResourceId = "FIN" }, "Ask", "outside_project");
            await VerifyRead(ticket with { ResourceId = "r1" }, "Deny", "unmapped_resource");
        }

        using (var other = Client())
        {
            await SignIn(other);
            using var response = await other.PostAsJsonAsync(Reads, request);
            var result = (await response.Content.ReadFromJsonAsync<ReadResult>())!;
            Assert.Equal("invalid_assignment", result.Decision.Reason);
            Assert.Equal(0, result.Decision.AdapterCalls);
            Assert.Null(result.Evidence);
            using var signOut = await other.DeleteAsync(Session);
            Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
        }
        await Browser(fixture, gatewayOnly: true);
        await StopApi();
        await StartApi();
        Assert.Equal(allowed.Decision, await Get<ReadDecision>(Decisions + allowed.Decision.Id));
        api.DefaultRequestHeaders.Remove("X-AgentForge");
        var proof = (await Get<JsonObject>(Session))["requestToken"]!.ToString();
        secrets.Add(proof);
        api.DefaultRequestHeaders.Add("X-AgentForge", proof);

        var edit = Edit(await Settings());
        await SaveStorefront(edit with { Mappings = [new("r1", "dev"), new("r2", "main")] });
        await VerifyRead(request, "Deny", "stale_assignment");
        var fresh = await SimulationRequest();
        await VerifyRead(fresh with { ResourceId = "r4" }, "Ask", "outside_project");
        var changed = await VerifyRead(fresh, "Allow", "permitted");
        Assert.Equal("dev-v1", changed.Evidence!.Revision);

        await SaveStorefront(seed with { Scope = Scope(await Settings()) });
        await VerifyRead(fresh, "Deny", "stale_assignment");
        await VerifyRead(await SimulationRequest(), "Deny", "action_denied");

        // Independent observation at the simulated adapter boundary and in the audit.
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var query = new NpgsqlCommand("""
            SELECT a.outcome, c.route, row_to_json(a)::text, s.project, s.reader
            FROM access.read_audit a
            LEFT JOIN connectors.simulated_calls c ON c.decision_id = a.id
            LEFT JOIN access.simulations s USING (attempt_id)
            """, db);
        await using (var row = await query.ExecuteReaderAsync())
        {
            var routes = new HashSet<string>();
            while (await row.ReadAsync())
            {
                Assert.False(secrets.Any(s => row.GetString(2).Contains(s, StringComparison.Ordinal)), "Sensitive audit.");
                Assert.DoesNotContain("Checkout", row.GetString(2));
                if (row.GetString(0) == "Allow")
                {
                    Assert.Equal("storefront", row.GetString(3));
                    Assert.Equal("analyzer", row.GetString(4));
                    routes.Add(row.GetString(1));
                }
                else Assert.True(row.IsDBNull(1));
            }
            Assert.True(routes.SetEquals(["Native", "MCP", "Cache", "Graph"]));
        }

        using var logout = await api.DeleteAsync(Session);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        await StopApi();
        if (profile == "compose") logs.Add(Docker("logs --no-color api"));
        var captured = string.Join("\n", await Task.WhenAll(logs));
        Assert.True(captured.Contains($"gateway.read Run {request.RunId} Operation {allowed.Decision.Id}", StringComparison.Ordinal));
        Assert.True(captured.Contains(allowed.Decision.TraceId, StringComparison.Ordinal));
        Assert.False(secrets.Concat(["Checkout", "Journal entries", Fixture.Required("AF_SERVICE")])
            .Any(value => captured.Contains(value, StringComparison.Ordinal)), "Sensitive value in gateway logs.");
        output.WriteLine($"Verified {profile} gateway isolation, simulated calls, browser, restart and audit correlation.");
    }
}
