using AgentForge.Infrastructure.Persistence;
using AgentForge.Modules.Access;
using Microsoft.AspNetCore.Mvc;

namespace AgentForge.Api;

static class Permissions
{
    public static void Register(IServiceCollection services)
    {
        services.AddSingleton(PermissionLimits.Configure(Environment.GetEnvironmentVariable("AF_ASK_SECONDS"),
            Environment.GetEnvironmentVariable("AF_ONCE_SECONDS")));
        services.AddHostedService<PermissionPump>();
    }

    public static void Map(RouteGroupBuilder gateway)
    {
        var inbox = gateway.MapGroup("/permissions");
        inbox.MapGet("", (Guid? runId, GatewayStore store, HttpContext ctx) =>
            store.Inbox(ctx.Features.Get<OperatorSession>()!.Actor, runId))
            .ProducesProblem(401).ProducesProblem(403).ProducesProblem(503);
        inbox.MapPost("", (PermissionCommand body, GatewayStore store, HttpContext ctx,
            [FromHeader(Name = ConsoleAccess.Header)] string proof, [FromHeader(Name = "Idempotency-Key")] Guid key) =>
            Administration.Reply(ctx, actor => store.Decide(actor, key, body)))
            .Produces<PermissionReceipt>().ProducesProblem(400).ProducesProblem(401).ProducesProblem(403)
            .ProducesProblem(409).ProducesProblem(503);
        inbox.MapPost("/{intent:guid}/dispatch", (Guid intent, GatewayStore store, HttpContext ctx,
            [FromHeader(Name = ConsoleAccess.Header)] string proof) =>
            Administration.Reply(ctx, actor => store.Dispatch(actor, intent)))
            .Produces<DispatchReceipt>().ProducesProblem(400).ProducesProblem(401).ProducesProblem(403)
            .ProducesProblem(409).ProducesProblem(503);
    }
}

// S2 simulations have no Temporal workflow or worker. Only committed grants
// can be picked up after restart, without a browser or an occupied agent slot.
sealed class PermissionPump(IServiceScopeFactory scopes, ILogger<PermissionPump> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<GatewayStore>().Pump();
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Permission recovery delayed ({ErrorType})", ex.GetType().Name);
            }
        }
    }
}
