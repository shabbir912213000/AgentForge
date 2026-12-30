using System.Security.Cryptography;
using System.Text;

namespace AgentForge.Modules.Runs;

public interface ICommandStore
{
    Task<Submission> Submit(Guid actor, SubmissionIntent intent);
}

public sealed class RunCommands(ICommandStore store, Guid actor)
{
    public Task<Submission> Start(string key, StartRequest request)
    {
        if (!ValidKey(key) || string.IsNullOrWhiteSpace(request.Label) ||
            request.Label.Length > 80 || request.Label.Any(char.IsControl))
            return Invalid();

        return store.Submit(actor, new StartIntent(key, request.Label));
    }

    public Task<Submission> Resume(string key, Guid runId, ResumeRequest request) =>
        ValidKey(key) ? store.Submit(actor, new ResumeIntent(key, runId, request.ExpectedRevision)) : Invalid();

    static Task<Submission> Invalid() => Task.FromResult(new Submission(null, "invalid_request"));

    static bool ValidKey(string key) => key.Length is > 0 and <= 128 &&
        key.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}

public abstract class SubmissionIntent(string key, ActionKind action, string payload)
{
    public string Key { get; } = key;
    public ActionKind Action { get; } = action;
    public string Fingerprint { get; } = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));

    public Submission Replay(Command previous) => previous.Fingerprint == Fingerprint
        ? new(previous.Receipt()) : new(null, "key_conflict");

    public Command Create(Guid installation, string actor, Guid runId, DateTimeOffset now) => new()
    {
        OperationId = Guid.NewGuid(),
        Installation = installation,
        Actor = actor,
        Key = Key,
        Fingerprint = Fingerprint,
        RunId = runId,
        Action = Action,
        ExpectedRevision = (this as ResumeIntent)?.Revision,
        SubmittedAt = now,
        NextCheck = now
    };
}

public sealed class StartIntent(string key, string label) : SubmissionIntent(key, ActionKind.Start, label)
{
    readonly string runLabel = label;
    public Run NewRun() => new() { Id = Guid.NewGuid(), Label = runLabel };
}

public sealed class ResumeIntent(string key, Guid id, int revision) :
    SubmissionIntent(key, ActionKind.Resume, FormattableString.Invariant($"{id:D}/{revision}"))
{
    public Guid RunId { get; } = id;
    public int Revision { get; } = revision;

    public string? Conflict(Run run, bool pending) =>
        !run.CanResume(Revision) ? "stale_revision" : pending ? "resume_pending" : null;
}
