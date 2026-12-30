using AgentForge.Infrastructure.Operations;
using AgentForge.Modules.Access;
using AgentForge.Modules.Operations;
using Microsoft.AspNetCore.SignalR;

namespace AgentForge.Api.Operations;

public static class OperationsEndpoints
{
    public static void AddOperations(this IServiceCollection services)
    {
        services.AddSingleton<ActivityStore>();
        services.AddSingleton<OperationsRevision>();
        services.AddSingleton<HealthProbe>();
        services.AddHostedService<HealthSampler>();
        services.AddHostedService<Invalidations>();
    }

    public static void MapOperations(this RouteGroupBuilder api)
    {
        var operations = api.MapGroup("/operations").RequireAuthorization();
        operations.MapGet("/health", (HealthProbe probe, CancellationToken token) => probe.Read(token))
            .ProducesProblem(401).ProducesProblem(403).ProducesProblem(503);
        operations.MapGet("/activity", async (string? project, string? source, DateTimeOffset? from,
            DateTimeOffset? until, int? limit, string? cursor, ActivityStore store, HttpContext ctx) =>
        {
            var query = ActivityQuery.Create(project, source, from, until, limit, cursor);
            if (query == null) return Errors.Problem(ctx, "invalid_request", 400);
            var session = ctx.Features.Get<OperatorSession>()!;
            return Results.Ok(await store.Read(session.Actor, query, ctx.RequestAborted));
        }).Produces<ActivityPage>().ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(503);
    }
}

sealed class HealthSampler(HealthProbe probe) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        do { await probe.Sample(stoppingToken); }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}

sealed class Invalidations(OperationsRevision revisions, IHubContext<Updates> hub,
    ILogger<Invalidations> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        long published = 0;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        do
        {
            try
            {
                var revision = await revisions.Read(stoppingToken);
                if (revision <= published) continue;
                await hub.Clients.All.SendAsync("Invalidate", new { revision }, stoppingToken);
                published = revision;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogWarning("Operations updates delayed ({ErrorType})", ex.GetType().Name);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
