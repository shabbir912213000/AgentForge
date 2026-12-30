using System.Text.Json.Serialization;
using AgentForge.Modules.Projects;

namespace AgentForge.Modules.Access;

public sealed record StartSimulation(ProjectScope Scope, string ReaderId);
public sealed record Simulation(ReaderAttempt Attempt, string Revision, DateTimeOffset ExpiresAt);
public sealed record ReadRequest(Guid RunId, Guid AttemptId, string ProjectId, string ReaderId,
    string Operation, string ResourceId);
public sealed record ReadEvidence(string ResourceId, string Revision, string Content);
public sealed record ReadDecision(Guid Id, string Outcome, string Reason, string Route, string Action,
    int AdapterCalls, string TraceId, DateTimeOffset RecordedAt);
public sealed record ReadResult(ReadDecision Decision, ReadEvidence? Evidence,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? RunGrantEventId = null);

// No transport, provider action or target revision comes from the caller.
public sealed record ReadCapability(string Operation, string Action, string Route)
{
    public static ReadCapability? Resolve(string operation) => operation switch
    {
        "Repository" => new(operation, "ReadRepository", "Native"),
        "RepositorySearch" => new(operation, "ReadRepository", "MCP"),
        "CachedRepository" => new(operation, "ReadRepository", "Cache"),
        "GraphNeighbor" => new(operation, "ReadRepository", "Graph"),
        "Ticket" => new(operation, "ReadTickets", "Native"),
        "TicketSearch" => new(operation, "ReadTickets", "MCP"),
        _ => null
    };
}

public sealed record ReadTarget(string ProjectId, string ResourceId, string Revision);
public sealed record ReadVerdict(string Outcome, string Reason, ReadTarget? Target = null);
public sealed record ReadCheck(SettingsSnapshot Settings, Simulation? Assignment, ReadRequest Request,
    DateTimeOffset Now, ReadGrant? Grant = null)
{
    public ReadCapability? Capability => ReadCapability.Resolve(Request.Operation);

    public ReadVerdict Evaluate()
    {
        if (Assignment?.Attempt is not { } subject ||
            subject.RunId != Request.RunId || subject.AttemptId != Request.AttemptId ||
            subject.ProjectId != Request.ProjectId || subject.ReaderId != Request.ReaderId)
            return new("Deny", "invalid_assignment");
        if (Assignment.ExpiresAt <= Now) return new("Deny", "expired_assignment");
        var project = Settings.Projects.SingleOrDefault(p => p.Id == subject.ProjectId);
        var agent = project?.Agents.SingleOrDefault(a => a.Definition.Id == subject.ReaderId);
        if (project == null || agent == null || agent.Definition.Digest() != subject.DefinitionDigest ||
            Settings.Revision != Assignment.Revision)
            return new("Deny", "stale_assignment");
        if (Capability == null) return new("Deny", "unknown_operation");

        var policy = agent.Reads.SingleOrDefault(r => r.AgentId == subject.ReaderId && r.Action == Capability.Action)?.Policy;
        var target = ResolveTarget(project);
        if (policy is not ("Allow" or "Ask")) return new("Deny", "action_denied", target);
        if (target == null) return new("Deny", "unmapped_resource");
        if (Grant != null)
            return Grant.Covers(this, target)
                ? new("Allow", Grant.ForRun ? "run_grant" : "approved_operation", target)
                : new("Deny", "invalid_grant", target);
        if (target.ProjectId != project.Id) return new("Ask", "outside_project", target);
        return policy == "Ask" ? new("Ask", "permission_required", target) : new("Allow", "permitted", target);
    }

    ReadTarget? ResolveTarget(ProjectView project)
    {
        // A shared resource uses the run project's mapping, including its own target.
        foreach (var owner in Settings.Projects.OrderByDescending(p => p.Id == project.Id))
        {
            if (Capability!.Action == "ReadTickets")
            {
                if (owner.TrackerScope == Request.ResourceId) return new(owner.Id, owner.TrackerScope, "ticket-v1");
                continue;
            }
            var mapping = owner.Mappings.SingleOrDefault(m => m.RepositoryId == Request.ResourceId);
            if (mapping != null && Settings.Catalog.Any(r => r.Id == mapping.RepositoryId))
                return new(owner.Id, mapping.RepositoryId, mapping.Target + "-v1");
        }
        return null;
    }
}
