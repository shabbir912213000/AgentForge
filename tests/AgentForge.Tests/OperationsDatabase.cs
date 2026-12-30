using System.Diagnostics;
using AgentForge.Infrastructure;
using AgentForge.Infrastructure.Connectors;
using AgentForge.Infrastructure.Operations;
using AgentForge.Infrastructure.Persistence;
using AgentForge.Modules.Access;
using AgentForge.Modules.Operations;
using AgentForge.Modules.Projects;
using AgentForge.Modules.Runs;
using DotNet.Testcontainers.Builders;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace AgentForge.Tests;

public sealed class OperationsDatabase
{
    sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch.AddDays(1);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact, Trait("Category", "Database")]
    public async Task Committed_activity_pages_survive_insertion_and_worker_loss()
    {
        var id = Guid.NewGuid();
        var password = Guid.NewGuid().ToString("N");
        var init = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../deploy/compose/init.sql"));
        await using var container = new PostgreSqlBuilder("postgres:16.10-alpine")
            .WithDatabase("agentforge_fictional").WithUsername("fixture_owner")
            .WithPassword(Guid.NewGuid().ToString("N"))
            .WithEnvironment("AF_SERVICE", password)
            .WithEnvironment("AF_ENGINE", Guid.NewGuid().ToString("N"))
            .WithEnvironment("AF_ID", id.ToString())
            .WithResourceMapping(FilePath.Of(init), DirectoryPath.Of("/docker-entrypoint-initdb.d/"))
            .Build();
        await container.StartAsync();
        await using var owner = new RunDatabase(RunDatabase.Options(container.GetConnectionString()));
        await owner.Database.MigrateAsync();
        var service = new Fixture(id, "hybrid", new NpgsqlConnectionStringBuilder(container.GetConnectionString())
        {
            Username = "fixture_service",
            Password = password
        }.ConnectionString, "unused");
        await using var db = new RunDatabase(RunDatabase.Options(service.Connection));
        var actor = Guid.NewGuid();
        var clock = new TestClock();
        var store = new RunStore(db, service, clock);
        var activity = new ActivityStore(service);
        var revisions = new OperationsRevision(service);
        var initial = await revisions.Read(default);
        Assert.Equal(1, initial);

        const string label = "private-run-label";
        var older = (await store.Submit(actor, new StartIntent("older", label))).Receipt!;
        clock.Now = clock.Now.AddSeconds(1);
        var newer = (await store.Submit(actor, new StartIntent("newer", label))).Receipt!;
        var stamp = await revisions.Read(default);
        Assert.True(stamp > initial);
        await using (var transaction = await owner.Database.BeginTransactionAsync())
        {
            await owner.Database.ExecuteSqlRawAsync("""UPDATE runs."Commands" SET "DecidedAt"=now()""");
            Assert.Equal(stamp, await revisions.Read(default));
            await transaction.RollbackAsync();
        }
        var query = ActivityQuery.Create(null, "Run", null, null, 1, null)!;
        var first = await activity.Read(actor, query, default);
        Assert.Equal(newer.OperationId, Assert.Single(first.Items).Id);
        Assert.DoesNotContain(label, System.Text.Json.JsonSerializer.Serialize(first));
        Assert.NotNull(first.NextCursor);

        clock.Now = clock.Now.AddSeconds(1);
        await store.Submit(actor, new StartIntent("inserted", label));
        var afterInsert = await revisions.Read(default);
        await store.Decide(older.RunId, older.OperationId);
        Assert.True(await revisions.Read(default) > afterInsert);
        var continuation = ActivityQuery.Create(null, "Run", null, null, 1, first.NextCursor)!;
        var second = await activity.Read(actor, continuation, default);
        var item = Assert.Single(second.Items);
        Assert.Equal(older.OperationId, item.Id);
        Assert.Equal("Applied", item.Outcome);
        Assert.Null(second.NextCursor);
        Assert.Empty((await activity.Read(Guid.NewGuid(), query, default)).Items);
        Assert.Empty((await activity.Read(actor, query with { Project = "storefront" }, default)).Items);
        Assert.Empty((await activity.Read(actor, query with { Until = older.SubmittedAt }, default)).Items);

        // A settings key is scoped to an action. Force equal timestamps so even
        // the UUID alone cannot distinguish the two committed records.
        var key = Guid.NewGuid();
        await owner.Database.ExecuteSqlAsync($"""
            INSERT INTO access.operators (installation,actor,host_account) VALUES ({id},{actor},'test');
            INSERT INTO access.settings_audit
                (installation,actor,operation,request_id,project,fingerprint,revision,recorded_at)
            VALUES ({id},{actor},'credential',{key},'storefront','test','2',now()),
                   ({id},{actor},'project',{key},'storefront','test','3',now())
            """);
        var settings = ActivityQuery.Create("storefront", "Settings", null, null, 1, null)!;
        var one = await activity.Read(actor, settings, default);
        Assert.Equal("project", Assert.Single(one.Items).Action);
        var next = ActivityQuery.Create("storefront", "Settings", null, null, 1, one.NextCursor)!;
        var two = await activity.Read(actor, next, default);
        Assert.Equal("credential", Assert.Single(two.Items).Action);
        Assert.Null(two.NextCursor);

        var probe = new HealthProbe(service, new LocalCredentials(new InstallationKeys(id, new byte[32])), clock);
        async Task<ServiceHealth> Worker()
        {
            await probe.Sample(default);
            var snapshot = await probe.Read(default);
            Assert.Equal(2, snapshot.PendingCommands);
            return snapshot.Services.Single(s => s.Component == "Worker");
        }
        Assert.Equal("Unavailable", (await Worker()).Status);
        await using (await service.AcquireWorker())
        {
            Assert.Equal("Healthy", (await Worker()).Status);
        }
        // The PostgreSQL backend may finish closing just after the client.
        var stopped = await Worker();
        for (var i = 0; i < 30 && stopped.Status == "Healthy"; i++)
        {
            await Task.Delay(50);
            stopped = await Worker();
        }
        Assert.Equal("Unavailable", stopped.Status);
        Assert.NotNull(stopped.LastSuccessAt);

        await VerifyPermissionActivity(service, actor, activity);
    }

    sealed class Policy : IReadAuthorization
    {
        public Task<ReadVerdict> Authorize(ReadCheck check) => Task.FromResult(check.Evaluate());
    }

    static async Task VerifyPermissionActivity(Fixture service, Guid actor, ActivityStore activity)
    {
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "AgentForge",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
        };
        ActivitySource.AddActivityListener(listener);
        var session = new OperatorSession(actor, Guid.NewGuid(), DateTimeOffset.UtcNow.AddHours(1));
        var keys = new InstallationKeys(service.Id, new byte[32]);
        var vault = new LocalCredentials(keys);
        var settings = new SettingsStore(service, SettingsRules.Definitions(), keys, vault);
        var gateway = new GatewayStore(service, settings, keys, vault, new Policy(), PermissionLimits.Configure(null, null));
        async Task<ProjectScope> Scope() => new("storefront", "STORE", "fictional", (await settings.Read()).Revision);
        await settings.Replace(actor, Guid.NewGuid(), "storefront", new()
        {
            Scope = await Scope(),
            Secret = "fictional-" + Guid.NewGuid().ToString("N")
        });
        var project = (await settings.Read()).Projects.Single(p => p.Id == "storefront");
        var edit = new ProjectChange(await Scope(), project.Mappings, project.Filter,
            project.Agents.SelectMany(a => a.Reads).Select(r =>
                r.AgentId == "analyzer" ? r with { Policy = "Ask" } : r).ToArray());
        var preview = await settings.Preview(actor, project.Id, edit);
        await settings.Save(actor, Guid.NewGuid(), project.Id, new(edit, preview.Token));

        var permissions = ActivityQuery.Create(project.Id, "Permission", null, null, null, null)!;
        var controls = permissions with { Source = "Control" };
        foreach (var choice in new[] { "Deny", "Once" })
        {
            var attempt = (await gateway.Start(session, Guid.NewGuid(), new(await Scope(), "analyzer"))).Attempt;
            var run = attempt.RunId;
            await gateway.Read(session, new(run, attempt.AttemptId, project.Id, "analyzer", "Repository", "r1"));
            var inbox = await gateway.Inbox(actor, run);
            var request = Assert.Single(Assert.Single(inbox.Groups).Requests);
            var decision = await gateway.Decide(actor, Guid.NewGuid(), new(run, inbox.Revision, choice,
                [new(request.Id, request.Current.Id)], DeferCompletion: choice == "Once"));
            if (choice == "Once")
            {
                var intent = Assert.Single(decision.Intents);
                Assert.Equal("Active", (await gateway.Dispatch(actor, intent)).Outcome);
                var state = await gateway.Controls(actor);
                var target = $"\t{intent.ToString("D").ToUpperInvariant()}\r\n";
                var key = Guid.NewGuid();
                await gateway.Control(actor, key, new("Complete", target, state.Revision, null));
                var completed = Assert.Single((await activity.Read(actor, controls, default)).Items);
                Assert.Equal(key, completed.ReceiptId);
                Assert.Equal(intent.ToString("D"), completed.Resource);
                Assert.Equal(request.Id, completed.RequestId);
                Assert.Equal(run, completed.RunId);
            }

            // Deny leaves no request to end. Once still emits a request event.
            // Both commands should have exactly one searchable result here.
            var end = Guid.NewGuid();
            var command = new PermissionCommand(run, inbox.Revision, "End", []);
            await gateway.Decide(actor, end, command);
            await gateway.Decide(actor, end, command);
            var entry = Assert.Single((await activity.Read(actor, permissions, default)).Items, i => i.ReceiptId == end);
            Assert.Equal("End", entry.Action);
            Assert.Equal("Ended", entry.Outcome);
            Assert.Equal(run, entry.RunId);
            Assert.Equal("analyzer", entry.Reader);
            Assert.Equal(choice == "Deny" ? (Guid?)null : request.Id, entry.RequestId);
            Assert.Equal(entry.Id, ActivityPosition.Parse(ActivityPosition.Encode(entry))!.Id);
        }
        foreach (var query in new[] { permissions, controls })
        {
            Assert.Empty((await activity.Read(actor, query with { Project = "finance" }, default)).Items);
            Assert.Empty((await activity.Read(Guid.NewGuid(), query, default)).Items);
        }
    }
}
