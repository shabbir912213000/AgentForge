using System.Security.Claims;
using AgentForge.Infrastructure.Persistence;
using AgentForge.Modules.Access;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgentForge.Api;

static class Gateway
{
    const string Policy = "GatewayRead";

    public static void Register(IServiceCollection services)
    {
        services.AddAuthorizationBuilder().AddPolicy(Policy, policy =>
            policy.RequireAuthenticatedUser().AddRequirements(new ReadRequirement()));
        services.AddSingleton<IAuthorizationHandler, ReadHandler>();
        services.AddScoped<IReadAuthorization, ReadAuthorization>();
        services.AddScoped<GatewayStore>();
        Permissions.Register(services);
    }

    public static void Map(RouteGroupBuilder api)
    {
        var gateway = api.MapGroup("/administration/gateway").RequireAuthorization();
        Permissions.Map(gateway);
        gateway.MapGet("/controls", (string? preview, bool? summary, GatewayStore store, HttpContext ctx) =>
            Administration.Reply(ctx, actor => store.Controls(actor, preview, summary == true)))
            .Produces<ControlSnapshot>().ProducesProblem(400).ProducesProblem(401).ProducesProblem(403)
            .ProducesProblem(409).ProducesProblem(503);
        gateway.MapPost("/controls", (ControlCommand body, GatewayStore store, HttpContext ctx,
            [FromHeader(Name = ConsoleAccess.Header)] string proof, [FromHeader(Name = "Idempotency-Key")] Guid key) =>
            Administration.Reply(ctx, actor => store.Control(actor, key, body)))
            .Produces<ControlReceipt>().ProducesProblem(400).ProducesProblem(401).ProducesProblem(403)
            .ProducesProblem(409).ProducesProblem(503);
        gateway.MapPost("/simulations", (StartSimulation body, GatewayStore store, HttpContext ctx,
            [FromHeader(Name = ConsoleAccess.Header)] string proof, [FromHeader(Name = "Idempotency-Key")] Guid key) =>
            Administration.Reply(ctx, _ => store.Start(ctx.Features.Get<OperatorSession>()!, key, body)))
            .Produces<Simulation>().ProducesProblem(400).ProducesProblem(401).ProducesProblem(403)
            .ProducesProblem(409).ProducesProblem(503);
        gateway.MapPost("/reads", (ReadRequest body, GatewayStore store, HttpContext ctx,
            [FromHeader(Name = ConsoleAccess.Header)] string proof) =>
            store.Read(ctx.Features.Get<OperatorSession>()!, body))
            .ProducesProblem(400).ProducesProblem(401).ProducesProblem(403).ProducesProblem(503);
        gateway.MapGet("/decisions/{id:guid}", async (Guid id, GatewayStore store, HttpContext ctx) =>
            await store.Inspect(ctx.Features.Get<OperatorSession>()!.Actor, id) is { } decision
                ? Results.Ok(decision) : Errors.Problem(ctx, "unknown_decision", 404))
            .Produces<ReadDecision>().ProducesProblem(401).ProducesProblem(403).ProducesProblem(404).ProducesProblem(503);
    }

    sealed class ReadRequirement : IAuthorizationRequirement;
    sealed class Evaluation(ReadCheck check)
    {
        public ReadCheck Check { get; } = check;
        public ReadVerdict Verdict { get; set; } = new("Deny", "invalid_assignment");
    }

    sealed class ReadHandler : AuthorizationHandler<ReadRequirement, Evaluation>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,
            ReadRequirement requirement, Evaluation resource)
        {
            resource.Verdict = resource.Check.Evaluate();
            if (resource.Verdict.Outcome == "Allow") context.Succeed(requirement);
            else context.Fail();
            return Task.CompletedTask;
        }
    }

    sealed class ReadAuthorization(IAuthorizationService authorization) : IReadAuthorization
    {
        public async Task<ReadVerdict> Authorize(ReadCheck check)
        {
            // Operator authentication permits simulation only. The reader's
            // identity is resolved independently from the session-bound attempt.
            var identity = check.Assignment is { } assignment
                ? new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, assignment.Attempt.ReaderId)], "Simulation")
                : new ClaimsIdentity();
            var evaluation = new Evaluation(check);
            var result = await authorization.AuthorizeAsync(new ClaimsPrincipal(identity), evaluation, Policy);
            if (!result.Succeeded && evaluation.Verdict.Outcome == "Allow") return new("Deny", "policy_failed");
            return evaluation.Verdict;
        }
    }
}
