using AgentForge.Api;
using AgentForge.Api.Operations;
using static AgentForge.Api.Errors;
using System.Text.Json.Serialization;
using AgentForge.Infrastructure;
using AgentForge.Infrastructure.Persistence;
using AgentForge.Modules.Runs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

if (args.Length != 0) return await Maintenance.Execute(args);

var fixture = await Fixture.LoadAsync();
await using var lease = await fixture.AcquireApi();
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    WebRootPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
        fixture.Profile == "compose" ? "wwwroot" : "../../../../console/dist"))
});
builder.WebHost.UseUrls(fixture.Profile == "compose" ? "http://0.0.0.0:8080" : "http://127.0.0.1:5080");
fixture.Register(builder.Services);
ConsoleAccess.Register(builder.Services);
Administration.Register(builder.Services);
Gateway.Register(builder.Services);
builder.Services.AddOperations();
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
builder.Services.AddOpenApi(options => options.AddOperationTransformer((operation, context, _) =>
{
    if (context.Description.ActionDescriptor.EndpointMetadata.OfType<Microsoft.AspNetCore.Authorization.IAllowAnonymous>().Any())
        operation.Security = [];
    foreach (var parameter in operation.Parameters ?? [])
    {
        if (parameter.Name == "X-AgentForge")
            parameter.Description = "Antiforgery proof from GET /sign-in for code exchange or GET /api/v1/session for signed-in changes. Send the matching cookie and Origin.";
    }
    return Task.CompletedTask;
}).AddDocumentTransformer((document, _, _) =>
{
    document.Components ??= new();
    document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
    {
        ["OperatorSession"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Cookie,
            Name = ConsoleAccess.Cookie,
            Description = "HttpOnly, SameSite=Strict. Exchange the single-use host code at POST /api/v1/session."
        }
    };
    document.Security = [new OpenApiSecurityRequirement { [new("OperatorSession", document)] = [] }];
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
    ctx.Response.Headers.CacheControl = "no-store";
    ctx.Response.Headers["Content-Security-Policy"] = "default-src 'self'; frame-ancestors 'none'";
    ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
    ctx.Response.Headers.XContentTypeOptions = "nosniff";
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
ConsoleAccess.Protect(app);
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapOpenApi();
var api = app.MapGroup("/api/v1");
ConsoleAccess.Map(app, api);
Administration.Map(api);
Gateway.Map(api);
api.MapOperations();
api.MapGet("/installation", () => new Installation(fixture.Id, fixture.Profile))
    .ProducesProblem(401).ProducesProblem(403).ProducesProblem(503);
api.MapGet("/receipts/{id:guid}", async (Guid id, RunStore store, HttpContext ctx) =>
    await store.Lookup(id) is { } receipt ? Results.Ok(receipt) : Problem(ctx, "unknown_receipt", 404))
    .Produces<Receipt>().ProducesProblem(404).ProducesProblem(401).ProducesProblem(403).ProducesProblem(503);
api.MapGet("/runs/{id:guid}", async (Guid id, RunStore store, HttpContext ctx) =>
    await store.Inspect(id) is { } run ? Results.Ok(run) : Problem(ctx, "unknown_run", 404))
    .Produces<Snapshot>().ProducesProblem(404).ProducesProblem(401).ProducesProblem(403).ProducesProblem(503);
api.MapPost("/runs", async (StartRequest body, [FromHeader(Name = "Idempotency-Key")] string key,
    [FromHeader(Name = "X-AgentForge")] string proof, RunCommands commands, HttpContext ctx) =>
    Reply(ctx, await commands.Start(key, body)))
    .Produces<Receipt>(202).ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(409).ProducesProblem(503);
api.MapPost("/runs/{id:guid}/resume", async (Guid id, ResumeRequest body,
    [FromHeader(Name = "Idempotency-Key")] string key, [FromHeader(Name = "X-AgentForge")] string proof,
    RunCommands commands, HttpContext ctx) => Reply(ctx, await commands.Resume(key, id, body)))
    .Produces<Receipt>(202).ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(404)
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

record Installation(Guid Id, string Profile);
