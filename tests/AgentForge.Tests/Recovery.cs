using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using AgentForge.Infrastructure;
using AgentForge.Infrastructure.Temporal;
using AgentForge.Modules.Runs;
using Google.Protobuf;
using Npgsql;
using Temporalio.Client;
using Temporalio.Exceptions;
using Temporalio.Worker;
using Xunit;
using Xunit.Abstractions;

namespace AgentForge.Tests;

public sealed partial class Recovery(ITestOutputHelper output) : IDisposable
{
    readonly HttpClient api = Client();
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
    readonly string profile = Fixture.Required("TEST_PROFILE");
    readonly string root = Fixture.Required("TEST_ROOT");
    Process? server;
    Process? worker;
    static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

    [Fact, Trait("Category", "Acceptance")]
    public async Task Recover_one_run()
    {
        var fixture = await Fixture.LoadAsync();
        await using (var service = new NpgsqlConnection(fixture.Connection))
        {
            await service.OpenAsync();
            await using var check = new NpgsqlCommand("SELECT has_database_privilege(current_database(), 'CREATE') OR has_schema_privilege('runs', 'CREATE') OR has_table_privilege('public.\"__EFMigrationsHistory\"','INSERT')", service);
            Assert.Equal(false, await check.ExecuteScalarAsync());
        }
        var startup = Stopwatch.StartNew();
        if (profile == "compose") await Docker("up -d --no-deps api");
        else
        {
            const int sessionSeconds = 4;
            server = Launch("Api", sessionSeconds: sessionSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
            await WaitForApi();
            await CheckExpiry(TimeSpan.FromSeconds(sessionSeconds));
            server.Kill();
            await server.WaitForExitAsync().WaitAsync(Limit);
            server.Dispose();
            server = Launch("Api");
        }
        await WaitForApi();
        await CheckSessions();
        await SignIn(api);
        var data = await Get<JsonObject>("api/v1/installation");
        Assert.Equal(profile, data["profile"]!.ToString());
        Assert.Equal(fixture.Id.ToString(), data["id"]!.ToString());
        output.WriteLine($"API ready {startup.Elapsed.TotalSeconds:F2}s");
        var contract = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(root, "contracts/v1.json")));
        Assert.True(JsonNode.DeepEquals(contract, await api.GetFromJsonAsync<JsonNode>("openapi/v1.json")), "Regenerate OpenAPI");

        // Include a fresh connector canary in the existing history/log checks.
        await ReplaceFictionalCredential();
        var temporal = await TemporalClient.ConnectAsync(new(fixture.Temporal));
        await CheckUncertainStart(temporal, expire: true);
        await CheckUncertainStart(temporal, expire: false);
        await RecoverDecision(temporal, fixture);
        await Browser(fixture);
        if (profile == "compose") await CheckTelemetry(temporal);
        using var signOut = await api.DeleteAsync("api/v1/session");
        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
    }

    async Task RecoverDecision(ITemporalClient temporal, Fixture fixture)
    {
        var key = Guid.NewGuid().ToString("N");
        var body = new StartRequest("Fixture " + key);
        const string start = "api/v1/runs";
        var proof = api.DefaultRequestHeaders.GetValues("X-AgentForge").Single();
        api.DefaultRequestHeaders.Remove("X-AgentForge");
        using var forbidden = await Send(start, key, body);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        api.DefaultRequestHeaders.Add("X-AgentForge", proof);
        api.DefaultRequestHeaders.Remove("Origin");
        api.DefaultRequestHeaders.Add("Origin", "http://example.invalid");
        using var foreign = await Send(start, key, body);
        Assert.Equal(HttpStatusCode.Forbidden, foreign.StatusCode);
        api.DefaultRequestHeaders.Remove("Origin");
        api.DefaultRequestHeaders.Add("Origin", Origin);
        var replies = await Task.WhenAll(Post(start, key, body), Post(start, key, body));
        Assert.Equal(replies[0], replies[1]);
        var first = replies[0];
        var path = start + "/" + first.RunId;
        var resume = path + "/resume";
        Task<Snapshot> Read() => Get<Snapshot>(path);
        await Conflict(start, key, new StartRequest("Changed"), "key_conflict");

        await StartWorker("before-decision");
        await ExpectCrash();
        Assert.Equal(Disposition.Pending, (await Get<Receipt>(first.StatusUrl)).Disposition);
        output.WriteLine("before-decision exit 71, receipt pending");

        await StartWorker();
        await Until(async () => (await Read()).Stage == Stage.Waiting);
        var wait = await Read();
        Assert.Equal(1, wait.Revision);
        Assert.Single(wait.History);
        Assert.Equal(Disposition.Applied, wait.History[0].Disposition);
        using (var second = Launch("Worker", expectedFailure: true))
        {
            await second.WaitForExitAsync().WaitAsync(Limit);
            Assert.NotEqual(0, second.ExitCode);
            Assert.Contains("already owns", await second.StandardError.ReadToEndAsync());
        }
        await KillWorker();
        await StartWorker("after-completion");
        await WaitForLease(fixture);
        Assert.Equal(wait.History, (await Read()).History);
        var answer = new ResumeRequest(wait.Revision);
        await Conflict(resume, "old", new ResumeRequest(0), "stale_revision");
        Assert.Equal(Stage.Waiting, (await Read()).Stage);
        var resumes = await Task.WhenAll(Post(resume, key, answer), Post(resume, key, answer));
        Assert.Equal(resumes[0].OperationId, resumes[1].OperationId);
        await ExpectCrash();
        var done = await Read();
        Assert.Equal(Stage.Completed, done.Stage);
        Assert.Equal(2, done.Revision);
        Assert.Equal(2, done.History.Length);
        Assert.All(done.History, c => Assert.Equal(Disposition.Applied, c.Disposition));
        output.WriteLine("after-completion exit 71, two applied receipts at revision 2");
        await StartWorker();
        var workflowId = Dispatcher.WorkflowId(first.RunId);
        var handle = temporal.GetWorkflowHandle<FictionalWorkflow>(workflowId);
        await handle.GetResultAsync().WaitAsync(Limit);
        var history = await handle.FetchHistoryAsync();
        Assert.False(history.Events.Any(e => secrets.Any(value =>
            e.ToByteArray().AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes(value)) >= 0)),
            "Session material in workflow history");
        var scheduled = history.Events.Select(e => e.ActivityTaskScheduledEventAttributes)
            .Where(activity => activity != null).ToArray();
        Assert.Equal(2, scheduled.Length);
        Assert.All(scheduled, activity => Assert.Equal(3, activity.RetryPolicy.MaximumAttempts));
        await new WorkflowReplayer(new WorkflowReplayerOptions().AddWorkflow<FictionalWorkflow>())
            .ReplayWorkflowAsync(history);
        await Conflict(resume, key, new ResumeRequest(2), "key_conflict");
        await Conflict(resume, "different", answer, "stale_revision");
        await Originals();
        // Remove only this test's closed execution to exercise a missing history without a retention delay.
        await RemoveTestHistory(temporal, handle);
        await Originals();
        await Task.Delay(3500);
        var missing = await Assert.ThrowsAsync<RpcException>(() => handle.DescribeAsync());
        Assert.Equal(RpcException.StatusCode.NotFound, missing.Code);
        output.WriteLine("Replay passed, history removed, original dispositions preserved");
        async Task Originals()
        {
            Assert.Equal(done.History[0], await Post(start, key, body));
            Assert.Equal(done.History[1], await Post(resume, key, answer));
            Assert.Equal(done.History, (await Read()).History);
        }
    }

    async Task CheckUncertainStart(ITemporalClient temporal, bool expire)
    {
        var key = Guid.NewGuid().ToString("N");
        var body = new StartRequest("Fictional " + key);
        var first = await Post("api/v1/runs", key, body);
        var path = "api/v1/runs/" + first.RunId;
        await StartWorker("after-send");
        await ExpectCrash();
        Assert.Equal(Disposition.Pending, (await Get<Receipt>(first.StatusUrl)).Disposition);
        var handle = temporal.GetWorkflowHandle<FictionalWorkflow>(Dispatcher.WorkflowId(first.RunId));
        var execution = (await handle.DescribeAsync()).RunId;
        if (expire)
        {
            await handle.TerminateAsync("End isolated expiry test");
            await RemoveTestHistory(temporal, handle);
        }
        await StartWorker();
        await Until(async () => (await Get<Receipt>(first.StatusUrl)).Disposition != Disposition.Pending);
        var receipt = await Post("api/v1/runs", key, body);
        Assert.Equal(first.OperationId, receipt.OperationId);
        var snapshot = await Get<Snapshot>(path);
        Assert.Equal(1, snapshot.Revision);
        Assert.Equal(receipt, Assert.Single(snapshot.History));
        if (expire)
        {
            Assert.Equal(Disposition.Rejected, receipt.Disposition);
            Assert.Equal(Stage.Failed, snapshot.Stage);
            var missing = await Assert.ThrowsAsync<RpcException>(() => handle.DescribeAsync());
            Assert.Equal(RpcException.StatusCode.NotFound, missing.Code);
            output.WriteLine("Unacknowledged start, history gone, rejected without another workflow");
        }
        else
        {
            Assert.Equal(Stage.Waiting, snapshot.Stage);
            Assert.Equal(execution, (await handle.DescribeAsync()).RunId);
            var answer = new ResumeRequest(snapshot.Revision);
            var race = await Task.WhenAll(Send(path + "/resume", "a-" + key, answer),
                Send(path + "/resume", "b-" + key, answer));
            Assert.Single(race, r => r.StatusCode == HttpStatusCode.Accepted);
            Assert.Single(race, r => r.StatusCode == HttpStatusCode.Conflict);
            await handle.GetResultAsync().WaitAsync(Limit);
            Assert.Equal(Stage.Completed, (await Get<Snapshot>(path)).Stage);
            output.WriteLine("after-send recovered independently, same execution and one winning resume");
        }
        await KillWorker();
    }

    static async Task RemoveTestHistory(ITemporalClient temporal, WorkflowHandle handle)
    {
        var execution = await handle.DescribeAsync();
        Assert.NotEqual(Temporalio.Api.Enums.V1.WorkflowExecutionStatus.Running, execution.Status);
        await temporal.Connection.WorkflowService.DeleteWorkflowExecutionAsync(new()
        {
            Namespace = "default",
            WorkflowExecution = new() { WorkflowId = handle.Id, RunId = execution.RunId }
        });
        await Until(async () =>
        {
            try { await handle.DescribeAsync(); return false; }
            catch (RpcException e) when (e.Code == RpcException.StatusCode.NotFound) { return true; }
        });
    }

    async Task<T> Get<T>(string url) => (await api.GetFromJsonAsync<T>(url, Json))!;

    async Task<HttpResponseMessage> Send(string path, string key, object body)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        message.Headers.Add("Idempotency-Key", key);
        return await api.SendAsync(message);
    }

    async Task<Receipt> Post(string path, string key, object body)
    {
        using var result = await Send(path, key, body);
        Assert.Equal(HttpStatusCode.Accepted, result.StatusCode);
        var receipt = (await result.Content.ReadFromJsonAsync<Receipt>(Json))!;
        Assert.Equal(receipt.StatusUrl, result.Headers.Location!.ToString());
        return receipt;
    }

    async Task Conflict(string path, string key, object body, string code)
    {
        using var response = await Send(path, key, body);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(code, problem!["code"]!.ToString());
        Assert.NotNull(problem["correlationId"]);
        Assert.NotNull(problem["detail"]);
    }

    static async Task Until(Func<Task<bool>> check)
    {
        var timer = Stopwatch.StartNew();
        while (!await check())
        {
            if (timer.Elapsed > Limit) throw new TimeoutException("Fixture did not reach the expected state");
            await Task.Delay(250);
        }
    }

    Process Launch(string name, string fault = "", bool expectedFailure = false, string sessionSeconds = "43200",
        bool capture = false)
    {
        var info = new ProcessStartInfo("dotnet", $"src/AgentForge.{name}/bin/Debug/net10.0/AgentForge.{name}.dll")
        {
            WorkingDirectory = root,
            UseShellExecute = false,
            RedirectStandardError = expectedFailure || capture,
            RedirectStandardOutput = capture,
            CreateNoWindow = true
        };
        if (name == "Api")
            info.Environment["AF_CONNECTOR_KEY"] = File.ReadAllText(Fixture.Required("TEST_CONNECTOR_FILE")).Trim().Split('=')[1];
        info.Environment["AF_FAULT"] = fault;
        info.Environment["AF_SESSION_SECONDS"] = sessionSeconds;
        return Process.Start(info)!;
    }

    async Task<string> Docker(string arguments, string fault = "")
    {
        var compose = Fixture.Required("TEST_COMPOSE_ARGS");
        var info = new ProcessStartInfo("docker", $"{compose} --profile full {arguments}")
        { WorkingDirectory = root, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true };
        info.Environment["AF_FAULT"] = fault;
        using var p = Process.Start(info)!;
        var result = await p.StandardOutput.ReadToEndAsync();
        await p.WaitForExitAsync().WaitAsync(Limit);
        Assert.Equal(0, p.ExitCode);
        return result.Trim();
    }

    async Task StartWorker(string fault = "")
    {
        if (profile == "compose") await Docker("up -d --force-recreate --no-deps worker", fault);
        else worker = Launch("Worker", fault);
    }

    async Task ExpectCrash()
    {
        if (profile == "compose")
            await Until(async () => await Docker("ps -a --format {{.ExitCode}} worker") == "71");
        else
        {
            await worker!.WaitForExitAsync().WaitAsync(Limit);
            Assert.Equal(71, worker.ExitCode);
            worker.Dispose();
            worker = null;
        }
    }

    async Task KillWorker()
    {
        if (profile == "compose") await Docker("kill worker");
        else
        {
            worker!.Kill();
            await worker.WaitForExitAsync().WaitAsync(Limit);
            worker.Dispose();
            worker = null;
        }
    }

    async Task CheckTelemetry(ITemporalClient temporal)
    {
        var key = Guid.NewGuid().ToString("N");
        api.DefaultRequestHeaders.Add("traceparent", "00-9f43d6ca885c4488a02b6d65cbe35b75-1d0ef5ba25db4cf9-00");
        var start = await Post("api/v1/runs", key, new StartRequest("TraceCanary" + key));
        api.DefaultRequestHeaders.Remove("traceparent");
        var path = "api/v1/runs/" + start.RunId;
        await Until(async () => (await Get<Snapshot>(path)).Stage == Stage.Waiting);
        await Post(path + "/resume", key, new ResumeRequest(1));
        await temporal.GetWorkflowHandle<FictionalWorkflow>(Dispatcher.WorkflowId(start.RunId))
            .GetResultAsync().WaitAsync(Limit);
        var logs = await Docker("logs --no-color api worker");
        // Do not print captured logs or the secret itself if this assertion ever fails.
        var forbidden = new[] { key, "TraceCanary", Fixture.Required("AF_SERVICE") };
        Assert.False(forbidden.Concat(secrets).Any(value => logs.Contains(value, StringComparison.Ordinal)), "Sensitive value in logs");
        foreach (var name in new[] { "api.accepted", "outbox.deliver", "temporal.dispatch", "worker.apply" })
            Assert.True(logs.Contains($"{name} Run {start.RunId} Operation {start.OperationId}", StringComparison.Ordinal),
                $"Missing correlated {name} event");
        output.WriteLine("Verified four correlated spans without key, body or service password");
    }

    async Task Browser(Fixture fixture, bool gatewayOnly = false, bool permissionsOnly = false,
        (Guid Active, Guid Pending)? controls = null, bool viewsOnly = false)
    {
        var filter = gatewayOnly ? "--grep @gateway" : permissionsOnly ? "--grep @permissions" :
            controls != null ? "--grep @controls" : viewsOnly ? "--grep @views" :
            "--grep-invert @gateway|@permissions|@controls|@views";
        var restart = !gatewayOnly && !permissionsOnly && controls == null && !viewsOnly;
        var info = new ProcessStartInfo("node", $"node_modules/@playwright/test/cli.js test {filter}")
        {
            WorkingDirectory = Path.Combine(root, "src/console"),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        info.Environment.Remove("AF_SERVICE");
        if (controls is { } runs)
        {
            info.Environment["CONTROLS_RUN_ID"] = runs.Active.ToString("D");
            info.Environment["CONTROLS_QUEUED_RUN_ID"] = runs.Pending.ToString("D");
        }
        var handshake = Path.Combine(root, ".local", $"restart-{Guid.NewGuid():N}");
        info.Environment["RESTART_HANDSHAKE"] = handshake;
        using var browser = Process.Start(info)!;
        var stdout = browser.StandardOutput.ReadToEndAsync();
        var stderr = browser.StandardError.ReadToEndAsync();
        if (restart) await Until(() => Task.FromResult(File.Exists(handshake) || browser.HasExited));
        if (restart && !browser.HasExited)
        {
            await KillWorker();
            await StartWorker();
            await WaitForLease(fixture);
            await File.WriteAllTextAsync(handshake + ".ready", "restarted");
        }
        await browser.WaitForExitAsync().WaitAsync(TimeSpan.FromMinutes(2));
        output.WriteLine(await stdout);
        if (browser.ExitCode != 0) output.WriteLine(await stderr);
        Assert.Equal(0, browser.ExitCode);
        if (restart) Assert.True(File.Exists(handshake + ".ready"));
    }

    static async Task WaitForLease(Fixture fixture)
    {
        await using var db = new NpgsqlConnection(fixture.Connection);
        await db.OpenAsync();
        await using var check = new NpgsqlCommand("SELECT EXISTS(SELECT FROM pg_locks WHERE locktype='advisory' AND classid=0 AND objid=7411001 AND granted AND database=(SELECT oid FROM pg_database WHERE datname=current_database()))", db);
        await Until(async () => await check.ExecuteScalarAsync() is true);
    }

    public void Dispose()
    {
        if (worker is { HasExited: false }) worker.Kill();
        if (server is { HasExited: false }) server.Kill();
        server?.Dispose();
        worker?.Dispose();
        api.Dispose();
    }
}
