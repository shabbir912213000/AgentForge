using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;
using Xunit;

namespace AgentForge.Tests;

public sealed partial class Recovery
{
    const string Origin = "http://127.0.0.1:5080";
    const string Cookie = "AgentForge.Session";
    const string Session = "api/v1/session";
    readonly List<string> secrets = [];

    static HttpClient Client() => new(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
    {
        BaseAddress = new(Origin + "/")
    };

    Task WaitForApi() => Until(async () =>
    {
        try { return await api.GetStringAsync("live") == "up"; }
        catch (HttpRequestException) { return false; }
    });

    async Task<string> HostCommand(string command = "sign-in", string seconds = "300")
    {
        var start = new ProcessStartInfo("pwsh", $"-NoProfile -File deploy/fixture.ps1 {command}")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        start.Environment.Remove("AF_SERVICE");
        start.Environment["AF_CODE_SECONDS"] = seconds;
        using var process = Process.Start(start)!;
        var stdout = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync().WaitAsync(Limit);
        Assert.Equal(0, process.ExitCode);
        if (command != "sign-in") return "";
        var code = stdout.Split('\n')[0].Trim();
        Assert.True(code.Length == 32 && code.All(char.IsAsciiHexDigit));
        secrets.Add(code);
        return code;
    }

    static async Task<HttpResponseMessage> Exchange(HttpClient client, string code, bool forged = false)
    {
        using var challenge = await client.GetAsync("sign-in");
        Assert.Equal(HttpStatusCode.OK, challenge.StatusCode);
        using var request = new HttpRequestMessage(HttpMethod.Post, Session) { Content = JsonContent.Create(new { code }) };
        request.Headers.Add("Origin", Origin);
        request.Headers.Add("X-AgentForge", forged ? "fictional" : challenge.Headers.GetValues("X-AgentForge").Single());
        return await client.SendAsync(request);
    }

    async Task<string> SignIn(HttpClient client, string? issued = null)
    {
        var code = issued ?? await HostCommand();
        using var response = await Exchange(client, code);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var cookie = response.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith(Cookie + "="));
        var token = cookie.Split(';')[0].Split('=')[1];
        Assert.True(token.Length == 64 && token.All(char.IsAsciiHexDigit));
        secrets.Add(token);
        var status = (await client.GetFromJsonAsync<JsonObject>(Session))!;
        var proof = status["requestToken"]!.ToString();
        secrets.Add(proof);
        client.DefaultRequestHeaders.Add("Origin", Origin);
        client.DefaultRequestHeaders.Add("X-AgentForge", proof);
        return token;
    }

    async Task CheckExpiry(TimeSpan sessionLifetime)
    {
        using var client = Client();
        var code = await HostCommand(seconds: "1");
        await Task.Delay(1100);
        using var expired = await Exchange(client, code);
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);
        var token = await SignIn(client);
        // SignalR can close at the whole-second deadline before PostgreSQL expires the session.
        var lifetimeElapsed = Task.Delay(sessionLifetime + TimeSpan.FromMilliseconds(100));
        using var socket = await OpenUpdates(token);
        await ExpectClosed(socket);
        await lifetimeElapsed;
        await ExpectDenied(token);
    }

    async Task CheckSessions()
    {
        await ExpectDenied(null);
        using var first = Client();
        var code = await HostCommand();
        using var forged = await Exchange(first, code, forged: true);
        Assert.Equal(HttpStatusCode.Forbidden, forged.StatusCode);
        var token = await SignIn(first, code);
        using var second = Client();
        using var reused = await Exchange(second, code);
        Assert.Equal(HttpStatusCode.Unauthorized, reused.StatusCode);
        await RejectSocket(token, "http://foreign.invalid", HttpStatusCode.Forbidden);
        await RejectSocket(token, null, HttpStatusCode.Forbidden);
        using var wrongHost = new HttpRequestMessage(HttpMethod.Get, Session);
        wrongHost.Headers.Host = "example.invalid:5080";
        using var foreign = await first.SendAsync(wrongHost);
        Assert.Equal(HttpStatusCode.Forbidden, foreign.StatusCode);
        using var wrongPort = new HttpRequestMessage(HttpMethod.Get, Session);
        wrongPort.Headers.Host = "localhost:8123";
        using var port = await first.SendAsync(wrongPort);
        Assert.Equal(HttpStatusCode.Forbidden, port.StatusCode);
        var other = await SignIn(second);
        using var logout = new HttpRequestMessage(HttpMethod.Delete, Session);
        logout.Headers.Add("X-AgentForge", second.DefaultRequestHeaders.GetValues("X-AgentForge").Single());
        using var swapped = await first.SendAsync(logout);
        Assert.Equal(HttpStatusCode.Forbidden, swapped.StatusCode);
        using var negotiation = await first.PostAsync("api/v1/updates/negotiate?negotiateVersion=1", null);
        Assert.Equal(HttpStatusCode.OK, negotiation.StatusCode);
        using var socket = await OpenUpdates(token);
        using var ended = await first.DeleteAsync(Session);
        Assert.Equal(HttpStatusCode.NoContent, ended.StatusCode);
        await ExpectClosed(socket);
        await ExpectDenied(token);
        using var independent = await second.GetAsync(Session);
        Assert.Equal(HttpStatusCode.OK, independent.StatusCode);
        using var third = Client();
        var another = await SignIn(third);
        using var connected = await OpenUpdates(other);
        var pending = await HostCommand();
        await HostCommand("sign-out-all");
        await ExpectClosed(connected);
        await ExpectDenied(other);
        await ExpectDenied(another);
        using var revoked = await Exchange(api, pending);
        Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
    }

    // Replay the captured cookie even after browser expiry or deletion.
    static async Task ExpectDenied(string? token)
    {
        using var client = Client();
        if (token != null) client.DefaultRequestHeaders.Add("Cookie", $"{Cookie}={token}");
        client.DefaultRequestHeaders.Add("Origin", Origin);
        using var home = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.Redirect, home.StatusCode);
        Assert.Equal("/sign-in", home.Headers.Location!.ToString());
        foreach (var path in new[] { "index.html", "openapi/v1.json", "api/v1/installation", Session, SettingsPath,
            ActivityPath, HealthPath })
        {
            using var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        using var negotiate = await client.PostAsync("api/v1/updates/negotiate", null);
        Assert.Equal(HttpStatusCode.Unauthorized, negotiate.StatusCode);
        await RejectSocket(token, Origin, HttpStatusCode.Unauthorized);
    }

    static ClientWebSocket Updates(string? token, string? origin)
    {
        var socket = new ClientWebSocket();
        socket.Options.CollectHttpResponseDetails = true;
        socket.Options.Proxy = null;
        if (token != null) socket.Options.SetRequestHeader("Cookie", $"{Cookie}={token}");
        if (origin != null) socket.Options.SetRequestHeader("Origin", origin);
        return socket;
    }

    static readonly Uri UpdatesUri = new("ws://127.0.0.1:5080/api/v1/updates");

    static async Task RejectSocket(string? token, string? origin, HttpStatusCode status)
    {
        using var socket = Updates(token, origin);
        await Assert.ThrowsAsync<WebSocketException>(() => socket.ConnectAsync(UpdatesUri, default));
        Assert.Equal(status, socket.HttpStatusCode);
    }

    static async Task<ClientWebSocket> OpenUpdates(string token)
    {
        var socket = Updates(token, Origin);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await socket.ConnectAsync(UpdatesUri, timeout.Token);
        var handshake = Encoding.UTF8.GetBytes("{\"protocol\":\"json\",\"version\":1}\u001e");
        await socket.SendAsync(handshake, WebSocketMessageType.Text, true, timeout.Token);
        var buffer = new byte[128];
        var frame = await socket.ReceiveAsync(buffer, timeout.Token);
        Assert.StartsWith("{}\u001e", Encoding.UTF8.GetString(buffer, 0, frame.Count));
        return socket;
    }

    static async Task ExpectClosed(ClientWebSocket socket)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            while (socket.State == WebSocketState.Open)
            {
                var frame = await socket.ReceiveAsync(new byte[256], timeout.Token);
                if (frame.MessageType == WebSocketMessageType.Close) return;
            }
        }
        catch (WebSocketException) when (socket.State == WebSocketState.Aborted) { }
    }
}
