using AgentForge.Infrastructure.Persistence;
using AgentForge.Modules.Access;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using OpenTelemetry.Trace;
using System.Diagnostics;

namespace AgentForge.Infrastructure;

public sealed record Fixture(Guid Id, string Profile, string Connection, string Temporal)
{
    public override string ToString() => $"Fictional installation {Id} ({Profile})";
    public string Queue => $"fictional-{Id:N}";
    public static readonly ActivitySource Trace = new("AgentForge");
    public static LocalSessions SessionPolicy() => LocalSessions.Configure(
        Environment.GetEnvironmentVariable("AF_CODE_SECONDS"), Environment.GetEnvironmentVariable("AF_SESSION_SECONDS"));
    public static string Required(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
            ? value : throw new InvalidOperationException($"Missing {name}");

    public static async Task<Fixture> LoadAsync(bool admin = false)
    {
        string profile = Required("AF_PROFILE");
        if (profile is not ("compose" or "hybrid") || admin && profile != "hybrid")
            throw new InvalidOperationException("Fictional host only");
        if (admin && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AF_SERVICE")))
            throw new InvalidOperationException("Service processes cannot administer the host");
        var role = admin ? "fixture_owner" : "fixture_service";
        var config = new NpgsqlConnectionStringBuilder
        {
            Host = profile == "compose" ? "db" : "127.0.0.1",
            Port = profile == "compose" ? 5432 : 55432,
            Database = "agentforge_fictional",
            Username = role,
            Password = Required(admin ? "AF_OWNER" : "AF_SERVICE"),
            Timeout = 5
        };
        await using var connection = new NpgsqlConnection(config.ConnectionString);
        await connection.OpenAsync();
        var id = Guid.Parse(Required("AF_ID"));
        await VerifyInstallation(connection, id);
        if (!admin)
        {
            await using var db = new RunDatabase(RunDatabase.Options(config.ConnectionString));
            if (!(await db.Database.GetAppliedMigrationsAsync()).SequenceEqual(db.Database.GetMigrations()))
                throw new InvalidOperationException("Incompatible schema. Run host migrate.");
            await db.Commands.Take(1).ToListAsync();
            await db.Runs.Take(1).ToListAsync();
        }
        return new(id, profile, config.ConnectionString,
            profile == "compose" ? "temporal:7233" : "127.0.0.1:57233");
    }

    public static async Task VerifyInstallation(NpgsqlConnection connection, Guid expected)
    {
        await using var marker = new NpgsqlCommand("""
            SELECT count(*) = 1 AND bool_and(kind = 'fictional' AND id = $1)
                AND current_database() = 'agentforge_fictional' FROM public.installation
            """, connection);
        marker.Parameters.AddWithValue(expected);
        if (await marker.ExecuteScalarAsync() is not true)
            throw new InvalidOperationException("Wrong fictional installation");
    }

    public void Register(IServiceCollection services)
    {
        services.AddSingleton(this);
        services.AddSingleton(TimeProvider.System);
        services.AddDbContext<RunDatabase>(o => o.UseNpgsql(Connection));
        services.AddScoped<RunStore>();
        // ASP.NET can supply an unsampled parent even on loopback. S1 must retain
        // each locally generated command span regardless of incoming trace flags.
        services.AddOpenTelemetry().WithTracing(b => b.AddSource(Trace.Name)
            .SetSampler(new AlwaysOnSampler())
            .AddProcessor(sp => new RunTelemetry(sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<RunTelemetry>>())));
    }

    public async Task<NpgsqlConnection> AcquireWorker() => await AcquireLease("SELECT pg_try_advisory_lock(7411001)");
    public async Task<NpgsqlConnection> AcquireApi() => await AcquireLease("SELECT pg_try_advisory_lock_shared(7411002)");

    public async Task<NpgsqlConnection> AcquireMaintenance() => await AcquireLease(
        "SELECT pg_try_advisory_lock(7411001) AND pg_try_advisory_lock(7411002)");

    async Task<NpgsqlConnection> AcquireLease(string sql)
    {
        // Closing a pooled connection need not immediately end its server session.
        var connection = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(Connection) { Pooling = false }.ConnectionString);
        try
        {
            await connection.OpenAsync();
            await using var cmd = new NpgsqlCommand(sql, connection);
            if (await cmd.ExecuteScalarAsync() is true) return connection;
            throw new InvalidOperationException("A service or maintenance process already owns this installation");
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}

public static class Maintenance
{
    public static async Task ResetFictional(RunDatabase db, Guid expected)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("LOCK TABLE public.installation IN SHARE MODE");
        await Fixture.VerifyInstallation((NpgsqlConnection)db.Database.GetDbConnection(), expected);
        await db.Database.ExecuteSqlRawAsync("LOCK TABLE runs.\"Runs\", runs.\"Commands\" IN ACCESS EXCLUSIVE MODE");
        if (await db.Runs.AnyAsync(r => r.Stage == Modules.Runs.Stage.Queued || r.Stage == Modules.Runs.Stage.Waiting) ||
            await db.Commands.AnyAsync(c => c.Installation != expected))
            throw new InvalidOperationException("Unfinished runs or foreign commands prevent fixture reset");
        await db.Database.ExecuteSqlRawAsync("TRUNCATE runs.\"Commands\", runs.\"Runs\", access.sessions, access.codes");
        await tx.CommitAsync();
    }

    public static async Task<int> Execute(string[] args)
    {
        try
        {
            if (args is not (["preflight"] or ["migrate"] or ["reset", "--fictional"] or ["sign-in"] or ["sign-out-all"]))
                throw new InvalidOperationException("Unknown command");
            if (!Directory.Exists(Fixture.Required("AF_MOUNT")))
                throw new InvalidOperationException("Missing mount");
            var fixture = await Fixture.LoadAsync(admin: true);
            if (args[0] is "sign-in" or "sign-out-all")
            {
                // Shared with running services, exclusive against migration and reset.
                await using var lease = await fixture.AcquireApi();
                if (args[0] == "sign-in")
                    Console.WriteLine(await HostOperator.IssueCode(lease, fixture.Id, Fixture.SessionPolicy()));
                else
                    await HostOperator.RevokeAll(lease, fixture.Id);
            }
            else if (args[0] != "preflight")
            {
                await using var lease = await fixture.AcquireMaintenance();
                await using var db = new RunDatabase(new DbContextOptionsBuilder<RunDatabase>().UseNpgsql(lease).Options);
                if (args[0] == "migrate")
                {
                    var pending = (await db.Database.GetPendingMigrationsAsync()).ToArray();
                    await db.Database.MigrateAsync();
                    await HostOperator.Enroll(lease, fixture.Id);
                    Console.WriteLine($"Migrations applied: {pending.Length}");
                }
                else
                {
                    await ResetFictional(db, fixture.Id);
                }
            }
            Console.WriteLine($"{args[0]} succeeded for fictional installation {fixture.Id}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex is InvalidOperationException ? ex.Message : $"Host command failed ({ex.GetType().Name})");
            return 1;
        }
    }
}
