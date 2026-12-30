using AgentForge.Infrastructure;
using AgentForge.Infrastructure.Persistence;
using AgentForge.Modules.Runs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DotNet.Testcontainers.Builders;
using Testcontainers.PostgreSql;
using Xunit;

namespace AgentForge.Tests;

public class DatabaseTests
{
    // No development installation or host credentials. The random port and database
    // belong exclusively to this test, including the reset and damaged-marker cases.
    [Fact, Trait("Category", "Database")]
    public async Task Migrate_populated_fixture_and_refuse_unsafe_resets()
    {
        var id = Guid.NewGuid();
        var init = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../deploy/compose/init.sql"));
        await using var container = new PostgreSqlBuilder("postgres:16.10-alpine")
            .WithDatabase("agentforge_fictional").WithUsername("fixture_owner")
            .WithPassword(Guid.NewGuid().ToString("N"))
            .WithEnvironment("AF_SERVICE", Guid.NewGuid().ToString("N"))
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
            VALUES ({op},{run},{id},'fixture','old','Start','test',now(),now()+interval '3 seconds','Pending')
            """);
        await db.Database.MigrateAsync();
        await db.Database.MigrateAsync();
        Assert.Equal(migrations, await db.Database.GetAppliedMigrationsAsync());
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
}
