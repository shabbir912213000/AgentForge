using System.Security.Claims;
using System.Text.Encodings.Web;
using AgentForge.Infrastructure;
using AgentForge.Infrastructure.Persistence;
using AgentForge.Modules.Access;
using AgentForge.Modules.Runs;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;

namespace AgentForge.Api;

public static class ConsoleAccess
{
    public const string Header = "X-AgentForge";
    public const string Cookie = "AgentForge.Session";
    const string Scheme = "Operator";

    public static void Register(IServiceCollection services)
    {
        services.AddSingleton(Fixture.SessionPolicy());
        services.AddSingleton<SessionStore>();
        services.AddHttpContextAccessor();
        services.AddScoped(sp => new RunCommands(sp.GetRequiredService<RunStore>(),
            sp.GetRequiredService<IHttpContextAccessor>().HttpContext!.Features.Get<OperatorSession>()!.Actor));
        services.AddAuthentication(Scheme).AddScheme<AuthenticationSchemeOptions, SessionHandler>(Scheme, _ => { });
        services.AddAuthorization(options =>
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        // No key files in containers or the checkout. A restart requires a fresh
        // antiforgery token from GET session, without extending the session.
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        services.AddAntiforgery(options =>
        {
            options.HeaderName = Header;
            options.SuppressReadingTokenFromFormBody = true;
            options.Cookie.Name = "AgentForge.Antiforgery";
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.HttpOnly = true;
            options.Cookie.Path = "/";
        });
        services.AddSignalR();
    }

    public static void Protect(WebApplication app)
    {
        app.UseRouting();
        app.UseWebSockets();
        app.Use(async (ctx, next) =>
        {
            var request = ctx.Request;
            var origin = request.Headers.Origin.ToString();
            var expected = Origin(request);
            var write = !HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method);
            var socket = ctx.WebSockets.IsWebSocketRequest;
            if (expected is not ("http://127.0.0.1:5080" or "http://localhost:5080"
                    or "http://127.0.0.1:15080" or "http://localhost:15080")
                || (request.Headers.ContainsKey("Origin") || write || socket) && origin != expected)
            {
                await Errors.Problem(ctx, "forbidden", 403).ExecuteAsync(ctx);
                return;
            }
            await next(ctx);
        });
        app.UseAuthentication();
        app.Use(async (ctx, next) =>
        {
            var session = ctx.Features.Get<OperatorSession>();
            if (session == null && ctx.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() == null)
            {
                if (HttpMethods.IsGet(ctx.Request.Method) && ctx.Request.Path == "/")
                {
                    ctx.Response.Redirect("/sign-in" + ReceiptQuery(ctx.Request));
                    return;
                }
                await Errors.Problem(ctx, "sign_in_required", 401).ExecuteAsync(ctx);
                return;
            }
            var method = ctx.Request.Method;
            if (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method)
                && !await ctx.RequestServices.GetRequiredService<IAntiforgery>().IsRequestValidAsync(ctx))
            {
                await Errors.Problem(ctx, "forbidden", 403).ExecuteAsync(ctx);
                return;
            }
            if (session != null && ctx.WebSockets.IsWebSocketRequest)
                await WatchSession(ctx, next);
            else
                await next(ctx);
        });
        app.UseAuthorization();
    }

    public static void Map(WebApplication app, RouteGroupBuilder api)
    {
        app.MapGet("/live", () => Results.Text("up")).AllowAnonymous().ExcludeFromDescription();
        app.MapGet("/sign-in", (HttpContext ctx, IAntiforgery csrf) =>
        {
            if (ctx.User.Identity?.IsAuthenticated == true)
                return Results.Redirect("/" + ReceiptQuery(ctx.Request));
            var token = csrf.GetAndStoreTokens(ctx).RequestToken!;
            ctx.Response.Headers[Header] = token;
            return SignInPage.Render(ctx, token, ReceiptQuery(ctx.Request));
        }).AllowAnonymous().ExcludeFromDescription();

        api.MapPost("/session", async (SignIn body, [FromHeader(Name = Header)] string proof,
            HttpContext ctx, SessionStore sessions) =>
        {
            if (await sessions.Exchange(body.Code, Origin(ctx.Request)) is not { } issued)
                return Errors.Problem(ctx, "invalid_code", 401);
            ctx.Response.Cookies.Append(Cookie, issued.Token, new CookieOptions
            {
                Path = "/",
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                Expires = issued.Deadline
            });
            return Results.NoContent();
        }).AllowAnonymous().Produces(204).ProducesProblem(400).ProducesProblem(401)
            .ProducesProblem(403).ProducesProblem(503);
        api.MapGet("/session", (HttpContext ctx, IAntiforgery csrf) =>
            new SessionInfo(ctx.Features.Get<OperatorSession>()!.ExpiresAt, csrf.GetAndStoreTokens(ctx).RequestToken!))
            .ProducesProblem(401).ProducesProblem(403).ProducesProblem(503);
        api.MapDelete("/session", async ([FromHeader(Name = Header)] string proof,
            HttpContext ctx, SessionStore sessions) =>
        {
            await sessions.SignOut(ctx.Request.Cookies[Cookie]!);
            ctx.Response.Cookies.Delete(Cookie, new CookieOptions { Path = "/", HttpOnly = true, SameSite = SameSiteMode.Strict });
            return Results.NoContent();
        }).Produces(204).ProducesProblem(401).ProducesProblem(403).ProducesProblem(503);
        app.MapHub<Updates>("/api/v1/updates", options =>
        {
            options.Transports = HttpTransportType.WebSockets;
            options.CloseOnAuthenticationExpiration = true;
        }).RequireAuthorization();
    }

    // The hub sends revision hints only. End the subscription on sign-out
    // or restore even when the cookie has not reached its natural expiration.
    static async Task WatchSession(HttpContext ctx, RequestDelegate next)
    {
        var sessions = ctx.RequestServices.GetRequiredService<SessionStore>();
        var token = ctx.Request.Cookies[Cookie];
        var origin = Origin(ctx.Request);
        var cancellation = ctx.RequestAborted;
        var socket = next(ctx);
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
            while (await Task.WhenAny(socket, timer.WaitForNextTickAsync(cancellation).AsTask()) != socket)
            {
                if (await sessions.Lookup(token, origin, cancellation) == null)
                {
                    ctx.Abort();
                    break;
                }
            }
        }
        catch
        {
            ctx.Abort();
        }
        await socket;
    }

    static string ReceiptQuery(HttpRequest request) =>
        Guid.TryParse(request.Query["receipt"], out var receipt) ? $"?receipt={receipt:D}" : "";

    static string Origin(HttpRequest request) => $"{request.Scheme}://{request.Host.Value}";

    sealed class SessionHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
        UrlEncoder encoder, SessionStore sessions) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var session = await sessions.Lookup(Request.Cookies[Cookie], Origin(Request), Context.RequestAborted);
            if (session == null) return AuthenticateResult.NoResult();
            Context.Features.Set(session);
            var principal = new ClaimsPrincipal(new ClaimsIdentity([
                new Claim(ClaimTypes.Name, session.Actor.ToString("D")),
                new Claim(ClaimTypes.NameIdentifier, session.Id.ToString("D"))
            ], Scheme.Name));
            return AuthenticateResult.Success(new AuthenticationTicket(principal,
                new AuthenticationProperties { ExpiresUtc = session.ExpiresAt }, Scheme.Name));
        }
    }
}

public sealed class Updates : Hub;
public sealed class SignIn
{
    public required string Code { get; init; }
}
public sealed record SessionInfo(DateTimeOffset ExpiresAt, string RequestToken);
