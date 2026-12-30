using AgentForge.Modules.Operations;
using Xunit;

namespace AgentForge.Tests;

public sealed class OperationsRules
{
    static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch.AddDays(1);
    static readonly LocalState Ready = new(true, 1, Now, true, true, 0, Now.AddMinutes(-1));

    [Fact]
    public void Worker_outage_is_independent_of_the_api_and_local_permissions()
    {
        var first = HealthSnapshot.Observe(Now, Ready, true, null);
        var stopped = HealthSnapshot.Observe(Now.AddSeconds(5), Ready with { WorkerLease = false }, true, first);
        ServiceHealth Get(string service) => stopped.Services.Single(s => s.Component == service);
        Assert.Equal("Unavailable", Get("Worker").Status);
        Assert.Equal(Now, Get("Worker").LastSuccessAt);
        Assert.Equal("Delayed", Get("Outbox").Status);
        Assert.Equal("Healthy", Get("Temporal").Status);
        Assert.Equal("Healthy", Get("API").Status);
        Assert.Equal("Disabled", Get("Models").Status);
        Assert.Null(Get("Models").LastSuccessAt);
        Assert.Equal(Ready.LastConnectionCheck, Get("Connection").LastSuccessAt);
        Assert.All(stopped.Services, service =>
        {
            Assert.NotEmpty(service.AffectedWork);
            Assert.NotEmpty(service.Recovery);
        });
        var restarted = HealthSnapshot.Observe(Now.AddSeconds(10), Ready, true, stopped);
        Assert.Equal(Now.AddSeconds(10), restarted.Services.Single(s => s.Component == "Worker").LastSuccessAt);
    }

    [Fact]
    public void Storage_loss_does_not_report_an_empty_queue_or_confirm_worker_loss()
    {
        var first = HealthSnapshot.Observe(Now, Ready, true, null);
        var failure = HealthSnapshot.Observe(Now.AddSeconds(5), null, false, first);
        Assert.Null(failure.PendingCommands);
        Assert.Equal("Unavailable", failure.Services.Single(s => s.Component == "Storage").Status);
        Assert.Equal("Unavailable", failure.Services.Single(s => s.Component == "Temporal").Status);
        Assert.Equal("Unknown", failure.Services.Single(s => s.Component == "Worker").Status);
        Assert.Equal("Unknown", failure.Services.Single(s => s.Component == "Outbox").Status);
        Assert.Equal(Now, failure.Services.Single(s => s.Component == "Temporal").LastSuccessAt);
    }

    [Fact]
    public void A_lease_does_not_hide_delayed_work_or_a_missing_scoped_check()
    {
        var state = Ready with { UncheckedProjects = 1 };
        var delayed = HealthSnapshot.Observe(Now.AddMinutes(5), state, true, null);
        Assert.Equal("Delayed", delayed.Services.Single(s => s.Component == "Outbox").Status);
        Assert.Equal("Setup required", delayed.Services.Single(s => s.Component == "Connection").Status);
        var unreadable = HealthSnapshot.Observe(Now, Ready with { CredentialReadable = false }, true, null);
        Assert.Equal("Unavailable", unreadable.Services.Single(s => s.Component == "Connection").Status);
    }

    [Fact]
    public void Cursor_reuses_the_last_returned_key_even_when_times_and_request_ids_tie()
    {
        var entry = new ActivityEntry(Guid.NewGuid(), Now, "Settings", Guid.NewGuid(), "storefront",
            null, null, "project", "Applied", null, null, null, null, null, null);
        var next = entry with { Action = "credential" };
        var start = ActivityQuery.Create("storefront", "Settings", null, null, 1, null)!;
        var page = start.Page([entry, next]);
        Assert.Equal(entry, Assert.Single(page.Items));
        Assert.NotNull(page.NextCursor);
        var query = ActivityQuery.Create("storefront", "Settings", null, null, 1, page.NextCursor)!;
        Assert.Equal(new ActivityPosition(Now, entry.Id, "Settings", "project"), query.Before);
        Assert.Null(query.Page([next]).NextCursor);
        Assert.Null(ActivityQuery.Create(null, "Gateway", null, null, 1, page.NextCursor));
    }

    [Fact]
    public void Filter_bounds_and_cursor_fail_closed()
    {
        Assert.Equal(50, ActivityQuery.Create(null, null, null, null, null, null)!.Limit);
        Assert.NotNull(ActivityQuery.Create(null, null, null, null, 200, null));
        Assert.Null(ActivityQuery.Create(null, null, null, null, 201, null));
        Assert.Null(ActivityQuery.Create(null, null, null, null, 0, null));
        Assert.Null(ActivityQuery.Create(null, "Private", null, null, null, null));
        Assert.Null(ActivityQuery.Create(null, null, Now, Now, null, null));
        Assert.Null(ActivityQuery.Create("a/b", null, null, null, null, null));
        foreach (var invalid in new[] { "", "bad.cursor", new string('x', 161),
            $"{long.MaxValue}.{Guid.NewGuid():N}.Run.Start", $"1.{Guid.NewGuid():N}.Run.Start" })
            Assert.Null(ActivityQuery.Create(null, null, null, null, null, invalid));
    }
}
