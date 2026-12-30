using System.Text.Json.Serialization;

namespace AgentForge.Modules.Access;

public sealed record PermissionLimits(TimeSpan Pending, TimeSpan Once)
{
    public static PermissionLimits Configure(string? pending, string? once) =>
        new(Duration(pending, 72 * 3600), Duration(once, 30 * 60));

    static TimeSpan Duration(string? value, int fallback) =>
        value == null ? TimeSpan.FromSeconds(fallback) :
        int.TryParse(value, out var seconds) && seconds is > 0 and <= 2592000
            ? TimeSpan.FromSeconds(seconds) : throw new InvalidOperationException("Invalid permission lifetime.");
}

// An intent is created by the server, never accepted as authority from a read request.
public sealed record ReadGrant(Guid RunId, string Project, string Reader, string Action,
    ReadTarget Target, string Operation, string Revision, DateTimeOffset? Until, bool ForRun)
{
    public bool Covers(ReadCheck check, ReadTarget target) =>
        check.Request.RunId == RunId && check.Request.ReaderId == Reader &&
        check.Request.ProjectId == Project && check.Settings.Revision == Revision &&
        check.Capability?.Action == Action && (Until == null || check.Now < Until) &&
        (ForRun ? Target.ProjectId == Project ? target.ProjectId == Project : target == Target
            : check.Request.Operation == Operation && target == Target);
}

public sealed record PermissionSelection(Guid RequestId, Guid ExpectedEvent);
public sealed record PermissionCommand(Guid RunId, string ExpectedRevision, string Choice,
    PermissionSelection[] Selected,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool DeferCompletion = false);
public sealed record PermissionReceipt(Guid CommandId, Guid RunId, string Choice, Guid[] SelectedRequestIds,
    Guid[] Intents);
public sealed record DispatchReceipt(Guid IntentId, Guid RequestId, string Outcome, string Reason,
    Guid? DecisionId, Guid? AttemptId, DateTimeOffset RecordedAt);
public sealed record PermissionEvent(Guid Id, string State, string Choice, DateTimeOffset At,
    DateTimeOffset? Until, Guid? CommandId, Guid? Source, bool? ExplicitlySelected);
public sealed record PermissionItem(Guid Id, string Operation, string Action, string Resource,
    string ResourceName, string TargetProject, string Revision, string Reason, string CurrentPolicy, string Impact,
    DateTimeOffset Deadline, PermissionEvent Current, DispatchReceipt? Dispatch, PermissionEvent[] History);
public sealed record PermissionGroup(Guid RunId, string Ticket, string ReaderId, string ReaderName,
    string ProjectId, string Connection, bool Ended, bool Stale, PermissionItem[] Requests);
public sealed record PermissionInbox(string Revision, int OnceSeconds, PermissionGroup[] Groups);
