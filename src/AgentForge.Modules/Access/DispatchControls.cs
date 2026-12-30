using AgentForge.Modules.Projects;

namespace AgentForge.Modules.Access;

public sealed record DispatchControl(string Id, string Scope, string Name, bool Held);
public sealed record ControlCommand(string Action, string Target, string ExpectedRevision, string? PreviewToken);
public sealed record ControlReceipt(Guid CommandId, string Action, string Target);
public sealed record ControlledRead(Guid IntentId, Guid RequestId, Guid RunId, string ProjectId, string ReaderId,
    string Workflow, string Ticket, string Operation, string Resource, string State, string Reason,
    string[] Blockers, bool Affected, bool Eligible, int Copies, bool Unresolved, bool SlotReserved, bool Advanced);
public sealed record ControlSnapshot(string Revision, DispatchControl[] Controls, int Capacity, int Reserved,
    ControlledRead[] Work, string? PreviewToken);

// Fictional workflows and capacity for the S2 simulator. A request cannot choose
// a different workflow or project to escape a pause on the trusted assignment.
public sealed record DispatchControls(string Revision, HashSet<string> Held)
{
    public const int Capacity = 3;
    public bool Emergency => Held.Contains("emergency");

    public static string Workflow(string reader) => reader switch
    {
        "analyzer" => "analysis",
        "finder" => "discovery",
        _ => "background"
    };

    public DispatchControl[] Describe(SettingsSnapshot settings)
    {
        DispatchControl Scope(string id, string scope, string name) => new(id, scope, name, Held.Contains(id));
        return [
            Scope("emergency", "Emergency", "Emergency hold"),
            Scope("installation", "Installation", "Installation"),
            .. settings.Projects.Select(p => Scope("project:" + p.Id, "Project", p.Name)),
            Scope("workflow:analysis", "Workflow", "Analysis"),
            Scope("workflow:discovery", "Workflow", "Discovery"),
            Scope("workflow:background", "Workflow", "Background")
        ];
    }

    public string[] Blockers(string project, string reader) =>
        new[] { "emergency", "installation", "project:" + project, "workflow:" + Workflow(reader) }
            .Where(Held.Contains).ToArray();

    public static string? WaitReason(string[] blockers, int reserved) =>
        blockers.Contains("emergency") ? "emergency_hold" :
        blockers.Length > 0 ? "dispatch_paused" : reserved >= Capacity ? "capacity" : null;

    public void RequireAssignment(string project, string reader)
    {
        if (WaitReason(Blockers(project, reader), 0) is { } reason) throw new SettingsConflict(reason);
    }
}
