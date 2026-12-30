using AgentForge.Modules.Access;

namespace AgentForge.Modules.Projects;

public sealed record Repository(string Id, string Name);
public sealed record RepositoryMapping(string RepositoryId, string Target);
public sealed record DiscoveryFilter(string Assignee, string Status);
public sealed record SetupChecklist(bool CredentialSaved, bool ConnectionVerified, bool MappingsPresent, bool SettingsReviewed);
public sealed record ProjectView(string Id, string Name, string TrackerScope, int Revision, SetupChecklist Setup,
    RepositoryMapping[] Mappings, DiscoveryFilter Filter, AgentSettings[] Agents);
public sealed record SettingsSnapshot(string Revision, string ConnectionId, Guid? CredentialReference,
    Repository[] Catalog, ProjectView[] Projects);

public sealed record ProjectScope(string ProjectId, string TrackerScope, string ConnectionId, string ExpectedRevision);
public sealed record ProjectChange(ProjectScope Scope, RepositoryMapping[] Mappings, DiscoveryFilter Filter, ReadChange[] Reads);
public sealed record AffectedAgent(string AgentId, string Name, string Before, string After);
public sealed record SettingsPreview(string Token, AffectedAgent[] AffectedAgents, int SampleMatches);
public sealed record SaveProject(ProjectChange Change, string PreviewToken);
public sealed record SettingsReceipt(string Revision);

public sealed class CredentialInput
{
    public required ProjectScope Scope { get; init; }
    public required string Secret { get; init; }
}

public sealed class SettingsConflict(string code) : Exception(code)
{
    public string Code { get; } = code;
}

public static class ProjectSettings
{
    public static ProjectView RequireScope(SettingsSnapshot current, string project, ProjectScope? scope)
    {
        var selected = current.Projects.SingleOrDefault(p => p.Id == project);
        if (selected == null || scope == null || project != scope.ProjectId ||
            selected.TrackerScope != scope.TrackerScope || current.ConnectionId != scope.ConnectionId)
            throw new SettingsConflict("scope_mismatch");
        if (current.Revision != scope.ExpectedRevision) throw new SettingsConflict("settings_stale");
        return selected;
    }

    public static AffectedAgent[] Review(ProjectView project, Repository[] catalog, ProjectChange change)
    {
        if (change.Filter is not { Assignee: "AssignedToMe" or "Anyone", Status: "Open" or "InProgress" or "Any" } ||
            change.Mappings is not { Length: > 0 } || change.Mappings.Any(m => m == null ||
                m.Target is not ("main" or "dev") || !catalog.Any(r => r.Id == m.RepositoryId)) ||
            change.Mappings.DistinctBy(m => m.RepositoryId).Count() != change.Mappings.Length)
            throw new SettingsConflict("invalid_settings");

        // A full set prevents accidental removals and duplicate/conflicting grants.
        var current = project.Agents.SelectMany(a => a.Reads).ToDictionary(r => (r.AgentId, r.Action));
        if (change.Reads == null || change.Reads.Length != current.Count ||
            change.Reads.Any(r => r == null || r.Policy is not ("Allow" or "Ask" or "Deny") ||
                !current.ContainsKey((r.AgentId, r.Action))) ||
            change.Reads.DistinctBy(r => (r.AgentId, r.Action)).Count() != change.Reads.Length)
            throw new SettingsConflict("invalid_settings");

        var remapped = !project.Mappings.ToHashSet().SetEquals(change.Mappings);
        return change.Reads.Where(r => r.Action == "ReadRepository")
            .Select(r => new AffectedAgent(r.AgentId,
                project.Agents.Single(a => a.Definition.Id == r.AgentId).Definition.Name,
                current[(r.AgentId, r.Action)].Policy, r.Policy))
            .Where(a => a.Before != a.After || remapped && a.After != "Deny").ToArray();
    }
}
