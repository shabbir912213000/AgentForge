using AgentForge.Infrastructure;
using AgentForge.Infrastructure.Persistence;
using AgentForge.Modules.Access;
using AgentForge.Modules.Runs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DotNet.Testcontainers.Builders;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace AgentForge.Tests;

public partial class DatabaseTests
{
    // No development installation or host credentials. The random port and database
    // belong exclusively to this test, including the reset and damaged-marker cases.
    [Fact, Trait("Category", "Database")]
    public async Task Migrate_populated_fixture_and_refuse_unsafe_resets()
    {
        var id = Guid.NewGuid();
        var servicePassword = Guid.NewGuid().ToString("N");
        var init = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../deploy/compose/init.sql"));
        await using var container = new PostgreSqlBuilder("postgres:16.10-alpine")
            .WithDatabase("agentforge_fictional").WithUsername("fixture_owner")
            .WithPassword(Guid.NewGuid().ToString("N"))
            .WithEnvironment("AF_SERVICE", servicePassword)
            .WithEnvironment("AF_ENGINE", Guid.NewGuid().ToString("N"))
            .WithEnvironment("AF_ID", id.ToString())
            .WithResourceMapping(FilePath.Of(init), DirectoryPath.Of("/docker-entrypoint-initdb.d/"))
            .Build();
        await container.StartAsync();
        var fixture = new Fixture(id, "hybrid", container.GetConnectionString(), "unused");
        await using var db = new RunDatabase(RunDatabase.Options(fixture.Connection));
        var migrations = db.Database.GetMigrations().ToArray();
        await db.GetService<IMigrator>().MigrateAsync(migrations.First());
        // Original sender crashed after advancing NextCheck but before saving the execution ID.
        var run = Guid.NewGuid();
        var op = Guid.NewGuid();
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO runs."Runs" VALUES ({run}, 'Existing', 'Queued', 0);
            INSERT INTO runs."Commands" ("OperationId","RunId","Installation","Actor","Key","Action",
                "Fingerprint","SubmittedAt","NextCheck","Disposition")
            VALUES ({op},{run},{id},'fictional-operator','old','Start','test',now(),now()+interval '3 seconds','Pending')
            """);
        await db.Database.MigrateAsync();
        await db.Database.MigrateAsync();
        Assert.Equal(migrations, await db.Database.GetAppliedMigrationsAsync());
        await VerifySessions(fixture, servicePassword, db);
        Assert.True((await db.Commands.AsNoTracking().SingleAsync()).StartAttempted);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Maintenance.ResetFictional(db, id));
        var store = new RunStore(db, fixture, TimeProvider.System);
        Assert.Equal(Stage.Failed, await store.Decide(run, op, lost: true));
        Assert.Equal(Disposition.Rejected, (await store.Lookup(op))!.Disposition);
        await db.Database.ExecuteSqlRawAsync("UPDATE public.installation SET kind = 'live'");
        await Assert.ThrowsAsync<InvalidOperationException>(() => Maintenance.ResetFictional(db, id));
        await db.Database.ExecuteSqlRawAsync("UPDATE public.installation SET kind = 'fictional'");
        await Assert.ThrowsAsync<InvalidOperationException>(() => Maintenance.ResetFictional(db, Guid.NewGuid()));
        Assert.Single(await db.Commands.AsNoTracking().ToListAsync());
        await Maintenance.ResetFictional(db, id);
        Assert.Empty(await db.Runs.AsNoTracking().ToListAsync());
        Assert.Empty(await db.Commands.AsNoTracking().ToListAsync());
        await using var lease = await fixture.AcquireApi();
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.AcquireMaintenance());
    }

    static async Task VerifySessions(Fixture fixture, string password, RunDatabase db)
    {
        const string origin = "http://127.0.0.1:5080";
        await using var host = new NpgsqlConnection(fixture.Connection);
        await host.OpenAsync();
        var id = fixture.Id;
        await HostOperator.Enroll(host, id);
        await HostOperator.Enroll(host, id);
        var service = fixture with
        {
            Connection = new NpgsqlConnectionStringBuilder(fixture.Connection)
            {
                Username = "fixture_service",
                Password = password
            }.ConnectionString
        };
        await using var limited = new NpgsqlConnection(service.Connection);
        await limited.OpenAsync();
        var policy = LocalSessions.Configure(null, null);
        var store = new SessionStore(service, policy);
        var denied = await Assert.ThrowsAsync<PostgresException>(() => HostOperator.IssueCode(limited, id, policy));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, denied.SqlState);

        var code = await HostOperator.IssueCode(host, id, policy);
        await using var readCode = new NpgsqlCommand("SELECT digest FROM access.codes", host);
        var codeHash = (byte[])(await readCode.ExecuteScalarAsync())!;
        Assert.True(LocalSessions.Digest(code).SequenceEqual(codeHash));
        var race = await Task.WhenAll(store.Exchange(code, origin), store.Exchange(code, origin));
        Assert.Equal(1, race.Count(result => result.HasValue));
        var token = race.First(result => result.HasValue)!.Value.Token;
        await using var readSession = new NpgsqlCommand("SELECT digest FROM access.sessions", host);
        var tokenHash = (byte[])(await readSession.ExecuteScalarAsync())!;
        Assert.True(LocalSessions.Digest(token).SequenceEqual(tokenHash));
        var active = await store.Lookup(token, origin, default);
        Assert.NotNull(active);
        await VerifySettings(service, active.Actor);
        await VerifyPermissions(service, active);
        await VerifyControls(service, active);
        Assert.Equal((await db.Commands.AsNoTracking().SingleAsync()).Actor, active.Actor.ToString("D"));
        Assert.Null(await store.Lookup(token, "http://127.0.0.1:15080", default));

        var second = await HostOperator.IssueCode(host, id, policy);
        await Task.WhenAll(store.Exchange(second, origin), HostOperator.RevokeAll(host, id));
        Assert.Null(await store.Lookup(token, origin, default));
        Assert.Null(await store.Exchange(second, origin));
        Assert.Null(await readSession.ExecuteScalarAsync());

        await db.Database.ExecuteSqlRawAsync("UPDATE access.operators SET host_account = 'foreign'::bytea");
        await Assert.ThrowsAsync<InvalidOperationException>(() => HostOperator.IssueCode(host, id, policy));
        await Assert.ThrowsAsync<InvalidOperationException>(() => HostOperator.Enroll(host, id));
        await Assert.ThrowsAsync<InvalidOperationException>(() => HostOperator.RevokeAll(host, id));
    }
}
