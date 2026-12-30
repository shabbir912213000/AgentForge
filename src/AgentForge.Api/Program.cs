using System.Text.Json.Serialization;
using AgentForge.Infrastructure;
using AgentForge.Infrastructure.Persistence;
using AgentForge.Modules.Runs;
using Microsoft.AspNetCore.Mvc;

if (args.Length != 0) return await Maintenance.Execute(args);

var fixture = await Fixture.LoadAsync();
await using var lease = await fixture.AcquireApi();
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    WebRootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot")
});
builder.WebHost.UseUrls(fixture.Profile == "compose" ? "http://0.0.0.0:8080" : "http://127.0.0.1:5080");
fixture.Register(builder.Services);
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
builder.Services.AddOpenApi(options => options.AddOperationTransformer((operation, _, _) =>
{
    foreach (var parameter in operation.Parameters ?? [])
    {
        if (parameter.Name == "X-AgentForge")
            parameter.Description = "Required for fictional commands. Send the literal value fictional.";
    }
    return Task.CompletedTask;
}));
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
});
var app = builder.Build();
app.Use(async (ctx, next) =>
{
    var request = ctx.Request;
    var origin = request.Headers.Origin.ToString();
    if (request.Host.Host is not ("localhost" or "127.0.0.1") ||
        origin.Length > 0 && origin != $"http://{request.Host}" ||
        HttpMethods.IsPost(request.Method) && request.Headers["X-AgentForge"] != "fictional")
    {
        await Problem(ctx, "forbidden", 403).ExecuteAsync(ctx);
        return;
    }
    ctx.Response.Headers.CacheControl = "no-store";
    ctx.Response.Headers["Content-Security-Policy"] = "default-src 'self'; frame-ancestors 'none'";
    using var span = Fixture.Trace.StartActivity("api.request");
    try
    {
        await next(ctx);
        if (ctx.Response.StatusCode == 400 && !ctx.Response.HasStarted)
            await Problem(ctx, "invalid_request", 400).ExecuteAsync(ctx);
    }
    catch (Exception ex) when (!ctx.Response.HasStarted)
    {
        app.Logger.LogWarning("Request {CorrelationId} failed with {ErrorType}", ctx.TraceIdentifier, ex.GetType().Name);
        if (ex is BadHttpRequestException) await Problem(ctx, "invalid_request", 400).ExecuteAsync(ctx);
        else await Problem(ctx, "unavailable", 503).ExecuteAsync(ctx);
    }
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapOpenApi();
var api = app.MapGroup("/api/v1");
api.MapGet("/installation", () => new Installation(fixture.Id, fixture.Profile))
    .ProducesProblem(403).ProducesProblem(503);
api.MapGet("/receipts/{id:guid}", async (Guid id, RunStore store, HttpContext ctx) =>
    await store.Lookup(id) is { } receipt ? Results.Ok(receipt) : Problem(ctx, "unknown_receipt", 404))
    .Produces<Receipt>().ProducesProblem(404).ProducesProblem(403).ProducesProblem(503);
api.MapGet("/runs/{id:guid}", async (Guid id, RunStore store, HttpContext ctx) =>
    await store.Inspect(id) is { } run ? Results.Ok(run) : Problem(ctx, "unknown_run", 404))
    .Produces<Snapshot>().ProducesProblem(404).ProducesProblem(403).ProducesProblem(503);
api.MapPost("/runs", async (StartRequest body, [FromHeader(Name = "Idempotency-Key")] string key,
    [FromHeader(Name = "X-AgentForge")] string fixtureHeader, RunCommands commands, HttpContext ctx) =>
    Reply(ctx, await commands.Start(key, body)))
    .Produces<Receipt>(202).ProducesProblem(400).ProducesProblem(403).ProducesProblem(409).ProducesProblem(503);
api.MapPost("/runs/{id:guid}/resume", async (Guid id, ResumeRequest body,
    [FromHeader(Name = "Idempotency-Key")] string key, [FromHeader(Name = "X-AgentForge")] string fixtureHeader,
    RunCommands commands, HttpContext ctx) => Reply(ctx, await commands.Resume(key, id, body)))
    .Produces<Receipt>(202).ProducesProblem(400).ProducesProblem(403).ProducesProblem(404)
    .ProducesProblem(409).ProducesProblem(503);
await app.RunAsync();
return 0;

static IResult Reply(HttpContext ctx, Submission submission)
{
    if (submission.Receipt is not { } receipt)
        return Problem(ctx, submission.Conflict!, submission.Conflict switch { "unknown_run" => 404, "invalid_request" => 400, _ => 409 });
    using var span = RunTelemetry.Start("api.accepted", receipt.RunId, receipt.OperationId);
    return Results.Accepted(receipt.StatusUrl, receipt);
}

static IResult Problem(HttpContext ctx, string code, int status) =>
    Results.Problem(title: code, statusCode: status, detail: code switch
    {
        "key_conflict" => "Retry with the original payload or choose a new key.",
        "stale_revision" or "resume_pending" => "Refresh the run before resuming.",
        "unavailable" => "Retry with the same key when the service recovers.",
        "forbidden" => "Use the local fictional console.",
        "invalid_request" => "Check the command key and request fields.",
        _ => "Check the installation and identifier."
    }, extensions: new Dictionary<string, object?> { ["code"] = code, ["correlationId"] = ctx.TraceIdentifier });

record Installation(Guid Id, string Profile);
