using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentForge.Modules.Access;
using AgentForge.Modules.Projects;
using Xunit;

namespace AgentForge.Tests;

public sealed partial class Recovery
{
    const string SettingsPath = "api/v1/administration/settings";
    const string Storefront = SettingsPath + "/storefront";
    const string Finance = SettingsPath + "/finance";

    static ProjectScope Scope(SettingsSnapshot state, string id = "storefront")
    {
        var project = state.Projects.Single(p => p.Id == id);
        return new(project.Id, project.TrackerScope, state.ConnectionId, state.Revision);
    }

    static ProjectChange Edit(SettingsSnapshot state, string id = "storefront")
    {
        var project = state.Projects.Single(p => p.Id == id);
        return new(Scope(state, id), project.Mappings, project.Filter, project.Agents.SelectMany(a => a.Reads).ToArray());
    }

    async Task<string> SendSettings(HttpMethod method, string path, object? body = null, Guid? key = null,
        HttpStatusCode expected = HttpStatusCode.OK, string? error = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body != null)
        {
            request.Content = JsonContent.Create(body);
            request.Headers.Add("Idempotency-Key", (key ?? Guid.NewGuid()).ToString());
        }
        using var result = await api.SendAsync(request);
        var response = await result.Content.ReadAsStringAsync();
        Assert.False(secrets.Any(s => response.Contains(s, StringComparison.Ordinal)), "Sensitive settings response.");
        Assert.Equal(expected, result.StatusCode);
        if (error != null) Assert.Equal(error, JsonNode.Parse(response)!["code"]!.ToString());
        return response;
    }

    async Task<SettingsSnapshot> Settings() =>
        JsonSerializer.Deserialize<SettingsSnapshot>(await SendSettings(HttpMethod.Get, SettingsPath), Json)!;

    async Task<SettingsPreview> Preview(ProjectChange change) =>
        JsonSerializer.Deserialize<SettingsPreview>(await SendSettings(HttpMethod.Post, Storefront + "/preview", change), Json)!;

    async Task ReplaceFictionalCredential()
    {
        var current = await Settings();
        var canary = "fictional-" + Guid.NewGuid().ToString("N");
        secrets.Add(canary);
        var key = Guid.NewGuid();
        var input = new CredentialInput { Scope = Scope(current), Secret = canary };
        const string path = Storefront + "/credential";
        var receipt = await SendSettings(HttpMethod.Put, path, input, key);
        Assert.Equal(receipt, await SendSettings(HttpMethod.Put, path, input, key));
        await SendSettings(HttpMethod.Put, path, new CredentialInput { Scope = input.Scope, Secret = canary + "x" },
            key, HttpStatusCode.Conflict, "key_conflict");
        await SendSettings(HttpMethod.Put, path, input, expected: HttpStatusCode.Conflict, error: "settings_stale");
        var updated = await Settings();
        Assert.NotNull(updated.CredentialReference);
        Assert.NotEqual(current.CredentialReference, updated.CredentialReference);
        Assert.All(updated.Projects, p => Assert.False(p.Setup.ConnectionVerified));
    }

    [Fact, Trait("Category", "Acceptance"), Trait("Slice", "Settings")]
    public async Task Configure_fictional_projects_without_worker_or_inference()
    {
        var logs = new List<Task<string>>();
        async Task StartApi()
        {
            if (profile == "compose") await Docker("up -d --no-deps api");
            else
            {
                server = Launch("Api", capture: true);
                logs.Add(server.StandardOutput.ReadToEndAsync());
                logs.Add(server.StandardError.ReadToEndAsync());
            }
            await WaitForApi();
        }
        async Task StopApi()
        {
            if (profile == "compose") await Docker("stop api");
            else
            {
                server!.Kill();
                await server.WaitForExitAsync().WaitAsync(Limit);
                server.Dispose();
                server = null;
            }
        }

        await StartApi();
        await SignIn(api);
        var seed = await Settings();
        Assert.Equal("fictional", seed.ConnectionId);
        Assert.Equal(["Storefront", "Finance"], seed.Projects.Select(p => p.Name));
        string[] Mapped(string id) => Edit(seed, id).Mappings
            .Select(m => seed.Catalog.Single(r => r.Id == m.RepositoryId).Name).ToArray();
        Assert.Equal(["Portal", "Orders", "Common"], Mapped("storefront"));
        Assert.Equal(["Ledger", "Common"], Mapped("finance"));
        Assert.All(seed.Projects, p =>
        {
            Assert.Equal(3, p.Agents.Count(a => a.Definition.Kind == "Background"));
            Assert.All(p.Agents.SelectMany(a => a.Reads), grant => Assert.Equal("Deny", grant.Policy));
        });

        var original = Scope(seed);
        const string check = Storefront + "/check";
        if (!seed.CredentialReference.HasValue)
            await SendSettings(HttpMethod.Post, check, original, expected: HttpStatusCode.Conflict, error: "connection_unavailable");
        await SendSettings(HttpMethod.Put, Storefront + "/credential", new { scope = original, secret = "invalid" },
            expected: HttpStatusCode.BadRequest, error: "invalid_credential");
        await ReplaceFictionalCredential();
        var connected = Scope(await Settings());
        await SendSettings(HttpMethod.Post, Finance + "/check", connected, expected: HttpStatusCode.Forbidden, error: "scope_mismatch");
        await SendSettings(HttpMethod.Post, check, connected with { TrackerScope = "FIN" },
            expected: HttpStatusCode.Forbidden, error: "scope_mismatch");
        await SendSettings(HttpMethod.Post, check, connected with { ConnectionId = "other" },
            expected: HttpStatusCode.Forbidden, error: "scope_mismatch");
        await SendSettings(HttpMethod.Post, check, new
        {
            connected.ProjectId,
            connected.ConnectionId,
            connected.TrackerScope,
            connected.ExpectedRevision,
            reader = "scanner"
        }, expected: HttpStatusCode.BadRequest);
        await SendSettings(HttpMethod.Post, check, connected);
        var checkedState = await Settings();
        Assert.True(checkedState.Projects.First().Setup.ConnectionVerified);
        Assert.False(checkedState.Projects.Last().Setup.ConnectionVerified);
        Assert.All(checkedState.Projects.SelectMany(p => p.Agents).SelectMany(a => a.Reads),
            grant => Assert.Equal("Deny", grant.Policy));

        var initialEdit = Edit(checkedState);
        var edit = initialEdit with
        {
            Filter = new("Anyone", "Open"),
            Mappings = initialEdit.Mappings.Append(new("r3", "dev")).ToArray(),
            Reads = initialEdit.Reads.Select(r => r.AgentId == "scanner" ? r with { Policy = "Allow" } : r).ToArray()
        };
        var preview = await Preview(edit);
        Assert.Equal(2, preview.SampleMatches);
        Assert.Equal("scanner", Assert.Single(preview.AffectedAgents).AgentId);
        var save = new SaveProject(edit, preview.Token);
        await SendSettings(HttpMethod.Put, Finance, save, expected: HttpStatusCode.Forbidden, error: "scope_mismatch");
        await SendSettings(HttpMethod.Put, Storefront, save with { Change = initialEdit },
            expected: HttpStatusCode.Conflict, error: "preview_required");
        await SendSettings(HttpMethod.Post, Storefront + "/preview", edit with { Reads = [new("scanner", "Write", "Allow")] },
            expected: HttpStatusCode.BadRequest, error: "invalid_settings");
        using var one = new HttpRequestMessage(HttpMethod.Put, Storefront) { Content = JsonContent.Create(save) };
        using var two = new HttpRequestMessage(HttpMethod.Put, Storefront) { Content = JsonContent.Create(save) };
        one.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        two.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var race = await Task.WhenAll(api.SendAsync(one), api.SendAsync(two));
        Assert.Single(race, response => response.StatusCode == HttpStatusCode.OK);
        Assert.Single(race, response => response.StatusCode == HttpStatusCode.Conflict);
        foreach (var response in race) response.Dispose();
        await SendSettings(HttpMethod.Put, Storefront, save, expected: HttpStatusCode.Conflict, error: "settings_stale");
        var saved = await Settings();
        Assert.Equal(edit.Mappings.OrderBy(m => m.RepositoryId, StringComparer.Ordinal), Edit(saved).Mappings);
        Assert.Equal(edit.Reads, Edit(saved).Reads);
        Assert.Equal(edit.Filter, Edit(saved).Filter);
        Assert.True(saved.Projects.First().Setup.SettingsReviewed);
        Assert.Equal(Edit(seed, "finance").Reads, Edit(saved, "finance").Reads);
        Assert.Equal(Edit(seed, "finance").Mappings, Edit(saved, "finance").Mappings);

        await StopApi();
        await StartApi();
        api.DefaultRequestHeaders.Remove("X-AgentForge");
        var fresh = (await Get<JsonObject>(Session))["requestToken"]!.ToString();
        api.DefaultRequestHeaders.Add("X-AgentForge", fresh);
        secrets.Add(fresh);
        var recovered = await Settings();
        Assert.Equal(JsonSerializer.Serialize(saved), JsonSerializer.Serialize(recovered));
        await SendSettings(HttpMethod.Post, check, Scope(recovered));
        // Restore the seed mappings and denied settings so either profile can run first.
        var revert = initialEdit with { Scope = Scope(await Settings()) };
        var revertReview = await Preview(revert);
        Assert.Equal("scanner", Assert.Single(revertReview.AffectedAgents).AgentId);
        await SendSettings(HttpMethod.Put, Storefront, new SaveProject(revert, revertReview.Token));
        await ReplaceFictionalCredential();
        await SendSettings(HttpMethod.Get, SettingsPath);
        using var logout = await api.DeleteAsync(Session);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        await StopApi();
        if (profile == "compose") logs.Add(Docker("logs --no-color api"));
        foreach (var log in await Task.WhenAll(logs))
            Assert.False(secrets.Any(value => log.Contains(value, StringComparison.Ordinal)), "Sensitive value in API logs.");
        output.WriteLine($"Verified {profile} setup, scoped test, preview, stale edit race, restart and rotation.");
    }
}
