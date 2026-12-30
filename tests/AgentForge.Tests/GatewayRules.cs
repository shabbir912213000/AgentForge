using AgentForge.Modules.Access;
using AgentForge.Modules.Projects;
using Xunit;

namespace AgentForge.Tests;

public sealed class GatewayRules
{
    static readonly DateTimeOffset Now = DateTimeOffset.UnixEpoch;
    readonly ReaderDefinition reader = SettingsRules.Definitions().All.Single(d => d.Id == "analyzer");

    ReadCheck Example(string policy = "Allow")
    {
        var attempt = new ReaderAttempt("storefront", reader.Id, Guid.NewGuid(), Guid.NewGuid(), reader.Digest());
        var subject = new Simulation(attempt, "v1", Now.AddMinutes(1));
        ProjectView Project(string id, string target, string grant) => new(id, id, id, 1,
            new(true, true, true, true), [new("shared", target)], new("Anyone", "Any"),
            [new(reader, [new(reader.Id, "ReadRepository", grant)])]);
        var settings = new SettingsSnapshot("v1", "fictional", Guid.NewGuid(), [new("shared", "Common")],
            [Project("finance", "main", "Deny"), Project(attempt.ProjectId, "dev", policy)]);
        return new(settings, subject, new(attempt.RunId, attempt.AttemptId, attempt.ProjectId,
            attempt.ReaderId, "RepositorySearch", "shared"), Now);
    }

    [Theory]
    [InlineData("Allow", "Allow")]
    [InlineData("Ask", "Ask")]
    [InlineData("Deny", "Deny")]
    [InlineData("Invalid", "Deny")]
    public void Shared_repository_uses_the_local_mapping_and_effective_policy(string grant, string outcome)
    {
        var check = Example(grant);
        var verdict = check.Evaluate();
        Assert.Equal(outcome, verdict.Outcome);
        Assert.Equal(new ReadTarget("storefront", "shared", "dev-v1"), verdict.Target);
    }

    [Fact]
    public void Expiry_definition_drift_and_unknown_operations_fail_closed()
    {
        var check = Example();
        var assignment = check.Assignment!;
        Assert.Equal("expired_assignment", (check with { Now = assignment.ExpiresAt }).Evaluate().Reason);
        var old = assignment with { Attempt = assignment.Attempt with { DefinitionDigest = "retired" } };
        Assert.Equal("stale_assignment", (check with { Assignment = old }).Evaluate().Reason);
        Assert.Equal("Deny", (check with { Assignment = null }).Evaluate().Outcome);
        Assert.Equal("Deny", (check with { Request = check.Request with { Operation = "Push" } }).Evaluate().Outcome);
        var ticket = check.Request with { Operation = "Ticket", ResourceId = "storefront" };
        Assert.Equal("Deny", (check with { Request = ticket }).Evaluate().Outcome);
    }
}
