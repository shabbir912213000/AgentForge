namespace AgentForge.Modules.Runs;

public enum Stage { Queued, Waiting, Completed, Failed }
public enum ActionKind { Start, Resume }
public enum Disposition { Pending, Applied, Superseded, Rejected }

public record StartRequest(string Label);
public record ResumeRequest(int ExpectedRevision);
public record Receipt(Guid OperationId, Guid RunId, ActionKind Action, Disposition Disposition,
    Stage? Decision, int? ExpectedRevision, DateTimeOffset SubmittedAt, DateTimeOffset? DecidedAt)
{
    public string StatusUrl => $"/api/v1/receipts/{OperationId}";
}

public record Snapshot(Guid Id, string Label, Stage Stage, int Revision, Receipt[] History);
public record Submission(Receipt? Receipt, string? Conflict = null);

public sealed class Run
{
    public Guid Id { get; init; }
    public required string Label { get; init; }
    public Stage Stage { get; private set; }
    public int Revision { get; private set; }
    public List<Command> History { get; } = [];

    public bool CanResume(int? revision) => Stage == Stage.Waiting && revision == Revision;

    public Stage Apply(Command command, DateTimeOffset now, bool executionLost = false)
    {
        if (command.RunId != Id) throw new InvalidOperationException("Wrong run");
        if (command.Decision is { } recorded) return recorded;

        var target = command.Action switch
        {
            ActionKind.Start when Stage == Stage.Queued => Stage.Waiting,
            ActionKind.Resume when CanResume(command.ExpectedRevision) => Stage.Completed,
            _ => (Stage?)null
        };
        if (target is null)
        {
            command.Record(Disposition.Superseded, Stage, now);
            return Stage;
        }

        Stage = executionLost ? Stage.Failed : target.Value;
        Revision++;
        command.Record(executionLost ? Disposition.Rejected : Disposition.Applied, Stage, now);
        return Stage;
    }
}

// A pending command is also its outbox entry. Only a durable decision retires it.
public sealed class Command
{
    public Guid OperationId { get; init; }
    public Guid RunId { get; init; }
    public Guid Installation { get; init; }
    public required string Actor { get; init; }
    public required string Key { get; init; }
    public ActionKind Action { get; init; }
    public required string Fingerprint { get; init; }
    public int? ExpectedRevision { get; init; }
    public DateTimeOffset SubmittedAt { get; init; }
    public DateTimeOffset NextCheck { get; set; }
    public bool StartAttempted { get; set; }
    public string? ExecutionId { get; set; }
    public Disposition Disposition { get; private set; }
    public Stage? Decision { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }

    internal void Record(Disposition outcome, Stage stage, DateTimeOffset now)
        => (Disposition, Decision, DecidedAt) = (outcome, stage, now);

    public Receipt Receipt() => new(OperationId, RunId, Action, Disposition, Decision,
        ExpectedRevision, SubmittedAt, DecidedAt);
}
