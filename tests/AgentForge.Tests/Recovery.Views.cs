using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentForge.Infrastructure;
using AgentForge.Infrastructure.Operations;
using AgentForge.Modules.Access;
using AgentForge.Modules.Operations;
using AgentForge.Modules.Runs;
using Xunit;

namespace AgentForge.Tests;

public sealed partial class Recovery
{
    const string HealthPath = "api/v1/operations/health";
    const string ActivityPath = "api/v1/operations/activity";

    [Fact, Trait("Category", "Acceptance"), Trait("Slice", "Views")]
    public async Task Recover_authorized_views_and_original_receipt_after_worker_outage()
    {
        var fixture = await Fixture.LoadAsync();
        if (profile == "compose") await Docker("stop worker");
        await StartApi();
        foreach (var path in new[] { ActivityPath, HealthPath })
            await SendSettings(HttpMethod.Get, path, expected: HttpStatusCode.Unauthorized);
        var token = await SignIn(api);
        var contract = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(root, "contracts/v1.json")));
        Assert.True(JsonNode.DeepEquals(contract, await api.GetFromJsonAsync<JsonNode>("openapi/v1.json")));
        foreach (var query in new[] { "limit=201", "cursor=invalid", "source=Other", "project=bad/project" })
            await SendSettings(HttpMethod.Get, ActivityPath + "?" + query, expected: HttpStatusCode.BadRequest,
                error: "invalid_request");

        await ReplaceFictionalCredential();
        await VerifyGatewayPages();
        var revisions = new OperationsRevision(fixture);
        using (var updates = await OpenUpdates(token))
        {
            const string target = "project:storefront";
            var before = await revisions.Read(default);
            var state = await Get<ControlSnapshot>(Controls);
            var key = Guid.NewGuid();
            await SendSettings(HttpMethod.Post, Controls, new ControlCommand("Pause", target, state.Revision, null), key);
            var paused = await revisions.Read(default);
            Assert.True(paused > before);
            await ExpectInvalidation(updates, paused);
            var page = await Activity("?source=Control&project=storefront&limit=1");
            var entry = Assert.Single(page.Items);
            Assert.Equal(key, entry.ReceiptId);
            Assert.Equal("Pause", entry.Action);
            Assert.Equal(target, entry.Resource);
            var preview = await Get<ControlSnapshot>(Controls + "?preview=" + target);
            await SendSettings(HttpMethod.Post, Controls,
                new ControlCommand("Resume", target, preview.Revision, preview.PreviewToken));
            await ExpectInvalidation(updates, paused + 1);
        }

        // HTTP still works without SignalR. Recover by receipt after reconnecting,
        // including changes committed while no subscription existed.
        var baseline = await WaitForHealth(state =>
            Status(state, "Worker") == "Unavailable" && state.PendingCommands.HasValue);
        var label = "Private " + Guid.NewGuid().ToString("N");
        secrets.Add(label);
        var start = await Post("api/v1/runs", Guid.NewGuid().ToString("N"), new StartRequest(label));
        Assert.Equal(Disposition.Pending, start.Disposition);
        var pending = Assert.Single((await Activity("?source=Run&limit=1")).Items);
        Assert.Equal(start.OperationId, pending.ReceiptId);
        Assert.Equal("Pending", pending.Outcome);
        await WaitForHealth(state => state.PendingCommands == baseline.PendingCommands + 1 &&
            Status(state, "Worker") == "Unavailable" && Status(state, "API") == "Healthy" &&
            Status(state, "Temporal") == "Healthy" && Status(state, "Outbox") == "Delayed" &&
            Status(state, "Models") == "Disabled");
        await Browser(fixture, viewsOnly: true);

        using (var reconnected = await OpenUpdates(token))
        {
            Assert.Equal(start, await Get<Receipt>(start.StatusUrl));
            await StartWorker();
            await Until(async () => (await Get<Receipt>(start.StatusUrl)).Disposition == Disposition.Applied);
            await ExpectInvalidation(reconnected, await revisions.Read(default));
            var run = await Get<Snapshot>("api/v1/runs/" + start.RunId);
            Assert.Equal(Stage.Waiting, run.Stage);
            Assert.Equal(start.OperationId, Assert.Single(run.History).OperationId);
            var resume = await Post($"api/v1/runs/{start.RunId}/resume", Guid.NewGuid().ToString("N"),
                new ResumeRequest(run.Revision));
            await Until(async () => (await Get<Receipt>(resume.StatusUrl)).Disposition == Disposition.Applied);
        }

        // Earlier journeys may have left outstanding work in this installation.
        // The two receipts above establish the outcome of this run specifically.
        await WaitForHealth(state => Status(state, "Worker") == "Healthy" &&
            state.PendingCommands <= baseline.PendingCommands &&
            (state.PendingCommands > 0 || Status(state, "Outbox") == "Healthy"));
        await KillWorker();
        await WaitForHealth(state => state.Services
            .Any(s => s.Component == "Worker" && s.Status == "Unavailable" && s.LastSuccessAt != null));
        using var logout = await api.DeleteAsync(Session);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        await ExpectDenied(token);
        await StopApi();
        output.WriteLine($"Verified {profile} invalidations, paging, HTTP recovery and worker lease transitions.");
    }

    static string Status(HealthSnapshot snapshot, string component) =>
        snapshot.Services.Single(s => s.Component == component).Status;

    async Task<HealthSnapshot> WaitForHealth(Func<HealthSnapshot, bool> ready)
    {
        HealthSnapshot? latest = null;
        try
        {
            await Until(async () => ready(latest = await Get<HealthSnapshot>(HealthPath)));
            return latest!;
        }
        catch (TimeoutException ex) when (latest != null)
        {
            var statuses = string.Join(", ", latest.Services.Select(s => $"{s.Component}={s.Status}"));
            throw new TimeoutException($"Health check timed out. Pending={latest.PendingCommands}, {statuses}", ex);
        }
    }

    async Task<ActivityPage> Activity(string query) =>
        JsonSerializer.Deserialize<ActivityPage>(await SendSettings(HttpMethod.Get, ActivityPath + query), Json)!;

    async Task VerifyGatewayPages()
    {
        var read = await SimulationRequest();
        var canary = "Private" + Guid.NewGuid().ToString("N");
        secrets.Add(canary);
        await VerifyRead(read with { Operation = canary, ResourceId = canary }, "Deny", "unknown_operation");
        for (var i = 0; i < 9; i++) await VerifyRead(read, "Deny", "action_denied");
        const string query = "?source=Gateway&project=storefront&limit=";
        var before = (await Activity(query + "10")).Items;
        Assert.Equal(10, before.Length);
        Assert.All(before, item =>
        {
            Assert.Equal(read.RunId, item.RunId);
            Assert.Equal("Deny", item.Outcome);
            Assert.Equal(TimeSpan.Zero, item.RecordedAt.Offset);
        });
        var first = await Activity(query + "5");
        Assert.NotNull(first.NextCursor);
        var inserted = await VerifyRead(read, "Deny", "action_denied");
        var second = await Activity(query + "5&cursor=" + first.NextCursor);
        Assert.Equal(before, first.Items.Concat(second.Items));
        Assert.Equal(inserted.Decision.Id, Assert.Single((await Activity(query + "1")).Items).Id);
    }

    static async Task ExpectInvalidation(ClientWebSocket socket, long minimumRevision)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        var buffer = new byte[1024];
        var pending = "";
        while (true)
        {
            var frame = await socket.ReceiveAsync(buffer, timeout.Token);
            Assert.Equal(WebSocketMessageType.Text, frame.MessageType);
            var records = (pending + Encoding.UTF8.GetString(buffer, 0, frame.Count)).Split('\u001e');
            pending = records[^1];
            foreach (var record in records[..^1])
            {
                var message = JsonNode.Parse(record)!.AsObject();
                if (message["type"]!.GetValue<int>() == 6) continue; // SignalR ping
                Assert.Equal(1, message["type"]!.GetValue<int>());
                Assert.Equal("Invalidate", message["target"]!.GetValue<string>());
                var hint = Assert.Single(message["arguments"]!.AsArray())!.AsObject();
                Assert.Equal("revision", Assert.Single(hint).Key);
                if (hint["revision"]!.GetValue<long>() >= minimumRevision) return;
            }
        }
    }
}
