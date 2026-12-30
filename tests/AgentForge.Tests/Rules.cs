using AgentForge.Infrastructure.Persistence;
using AgentForge.Infrastructure.Temporal;
using AgentForge.Modules.Access;
using AgentForge.Modules.Runs;
using Temporalio.Activities;
using Temporalio.Workflows;
using Temporalio.Worker.Interceptors;
using Xunit;

namespace AgentForge.Tests;

public class Rules
{
    [Fact]
    public void Local_session_policy_has_bounded_configurable_lifetimes()
    {
        Assert.Equal(new LocalSessions(TimeSpan.FromMinutes(5), TimeSpan.FromHours(12)), LocalSessions.Configure(null, null));
        Assert.Equal(new LocalSessions(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(7)), LocalSessions.Configure("3", "7"));
        foreach (var invalid in new[] { "-1", "0", "2592001", "12h", " " })
        {
            Assert.Throws<InvalidOperationException>(() => LocalSessions.Configure(invalid, null));
            Assert.Throws<InvalidOperationException>(() => LocalSessions.Configure(null, invalid));
        }
    }

    [Fact]
    public void Decisions_survive_replay_and_supersede_obsolete_commands()
    {
        var run = new Run { Id = Guid.NewGuid(), Label = "Fixture" };
        Command Make(ActionKind action, int? revision = null) => new()
        {
            RunId = run.Id,
            OperationId = Guid.NewGuid(),
            Actor = "test",
            Key = "test",
            Fingerprint = "test",
            Action = action,
            ExpectedRevision = revision
        };
        var now = DateTimeOffset.UnixEpoch;
        var start = Make(ActionKind.Start);
        var resume = Make(ActionKind.Resume, 1);
        var stale = Make(ActionKind.Resume, 0);
        Assert.Equal(Stage.Waiting, run.Apply(start, now));
        Assert.Equal(Stage.Waiting, run.Apply(stale, now));
        Assert.Equal(Disposition.Superseded, stale.Disposition);
        Assert.Equal(Stage.Completed, run.Apply(resume, now));
        Assert.Equal(Stage.Waiting, run.Apply(start, now.AddDays(1), true));
        Assert.Equal(Stage.Completed, run.Apply(resume, now.AddDays(1), true));
        Assert.Equal(now, resume.DecidedAt);
        Assert.Equal(2, run.Revision);
    }

    [Fact]
    public void Domain_has_only_framework_references_and_owns_the_run_tables()
    {
        Assert.All(typeof(Run).Assembly.GetReferencedAssemblies(),
            dependency => Assert.StartsWith("System.", dependency.Name));
        using var db = new RunDatabase(RunDatabase.Options("Database=fictional"));
        Assert.All(db.Model.GetEntityTypes(), entity => Assert.Equal(typeof(Run).Namespace, entity.ClrType.Namespace));
        Assert.DoesNotContain(typeof(RunDatabase).Assembly.GetReferencedAssemblies(),
            dependency => dependency.Name is "AgentForge.Api" or "AgentForge.Worker");
    }

    [Fact]
    public void Registered_activities_have_bounded_retry_policies()
    {
        var registered = typeof(Decisions).GetMethods()
            .Where(m => m.IsDefined(typeof(ActivityAttribute), false)).Select(m => m.Name);
        Assert.Equal([nameof(Decisions.Apply)], registered);
        Assert.Equal(3, Policy.Database().RetryPolicy!.MaximumAttempts);
        var guard = new RetryGuard.Outbound(null!);
        Assert.Throws<ArgumentException>(() =>
        {
            _ = guard.ScheduleActivityAsync<Stage>(
            new("MissingPolicy", [], new ActivityOptions(), null));
        });
        Assert.Throws<ArgumentException>(() =>
        {
            _ = guard.ScheduleActivityAsync<Stage>(
            new("Agent", [], Policy.Database(), null));
        });
        Assert.Throws<ArgumentException>(() => Policy.Check(new ActivityOptions { RetryPolicy = new() }));
    }
}
