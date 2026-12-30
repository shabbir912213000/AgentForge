using AgentForge.Infrastructure;
using AgentForge.Infrastructure.Connectors;
using AgentForge.Infrastructure.Persistence;
using AgentForge.Modules.Access;
using AgentForge.Modules.Projects;
using Microsoft.AspNetCore.Mvc;

namespace AgentForge.Api;

static class Administration
{
    public static void Register(IServiceCollection services)
    {
        services.AddSingleton(SettingsStore.LoadDefinitions(Path.Combine(AppContext.BaseDirectory, "Definitions")));
        services.AddSingleton(sp => new InstallationKeys(sp.GetRequiredService<Fixture>().Id,
            Convert.FromHexString(Fixture.Required("AF_CONNECTOR_KEY"))));
        services.AddSingleton<IConnectorCredentials, LocalCredentials>();
        services.AddSingleton<SettingsStore>();
        services.AddSingleton<BackgroundReaders>();
    }

    public static void Map(RouteGroupBuilder api)
    {
        var settings = api.MapGroup("/administration/settings").RequireAuthorization();
        settings.MapGet("", (SettingsStore store) => store.Read())
            .ProducesProblem(401).ProducesProblem(403).ProducesProblem(503);
        var project = settings.MapGroup("/{project}");
        Command<SettingsPreview>(project.MapPost("/preview", (string project, ProjectChange body,
            [FromHeader(Name = ConsoleAccess.Header)] string proof, SettingsStore store, HttpContext ctx) =>
            Reply(ctx, actor => store.Preview(actor, project, body))));
        Command<SettingsReceipt>(project.MapPut("", (string project, SaveProject body,
            [FromHeader(Name = ConsoleAccess.Header)] string proof, [FromHeader(Name = "Idempotency-Key")] Guid key,
            SettingsStore store, HttpContext ctx) => Reply(ctx, actor => store.Save(actor, key, project, body))));
        Command<SettingsReceipt>(project.MapPut("/credential", (string project, CredentialInput body,
            [FromHeader(Name = ConsoleAccess.Header)] string proof, [FromHeader(Name = "Idempotency-Key")] Guid key,
            SettingsStore store, HttpContext ctx) => Reply(ctx, actor => store.Replace(actor, key, project, body))));
        Command<SettingsReceipt>(project.MapPost("/check", (string project, ProjectScope body,
            [FromHeader(Name = ConsoleAccess.Header)] string proof, [FromHeader(Name = "Idempotency-Key")] Guid key,
            SettingsStore store, HttpContext ctx) => Reply(ctx, actor => store.Check(actor, key, project, body))));
    }

    static void Command<T>(RouteHandlerBuilder builder) => builder.Produces<T>().ProducesProblem(400)
        .ProducesProblem(401).ProducesProblem(403).ProducesProblem(409).ProducesProblem(503);

    internal static async Task<IResult> Reply<T>(HttpContext ctx, Func<Guid, Task<T>> execute)
    {
        try { return Results.Ok(await execute(ctx.Features.Get<OperatorSession>()!.Actor)); }
        catch (SettingsConflict conflict)
        {
            return Errors.Problem(ctx, conflict.Code, conflict.Code switch
            {
                "scope_mismatch" => 403,
                "controls_stale" or "emergency_hold" or "dispatch_paused" or "read_unresolved" or
                    "settings_stale" or "key_conflict" or "preview_required" or "connection_unavailable" or "permission_stale" => 409,
                _ => 400
            });
        }
    }
}
