using System.Security.Cryptography;
using System.Text.Json;

namespace AgentForge.Modules.Access;

public sealed record ReaderDefinition(string Id, string Name, int Version, string Kind, string[] Actions)
{
    public string Digest() => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(this)));
}

public sealed record ReadChange(string AgentId, string Action, string Policy);
public sealed record AgentSettings(ReaderDefinition Definition, ReadChange[] Reads);
public sealed record ReaderAttempt(string ProjectId, string ReaderId, Guid RunId, Guid AttemptId, string DefinitionDigest);

public sealed class ReaderDefinitions
{
    public ReaderDefinition[] All { get; }
    public string Revision { get; }

    public ReaderDefinitions(IEnumerable<ReaderDefinition> definitions)
    {
        All = definitions.OrderBy(d => d?.Id, StringComparer.Ordinal).ToArray();
        if (All.Length == 0 || All.Any(d => d is null || d.Version < 1 ||
            d.Id is not { Length: > 0 and <= 64 } || !d.Id.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') ||
            string.IsNullOrWhiteSpace(d.Name) || d.Kind is not ("Agent" or "Background") ||
            d.Actions is not { Length: > 0 } || d.Actions.Any(a => a is not ("ReadTickets" or "ReadRepository")) ||
            d.Actions.Distinct().Count() != d.Actions.Length) ||
            All.DistinctBy(d => d.Id, StringComparer.OrdinalIgnoreCase).Count() != All.Length)
            throw new InvalidOperationException("Invalid reader definitions.");
        Revision = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(All)));
    }

    public AgentSettings[] Effective(IReadOnlyDictionary<(string Id, string Digest, string Action), string> saved) =>
        All.Select(d => new AgentSettings(d, d.Actions.Select(action =>
        {
            var policy = saved.GetValueOrDefault((d.Id, d.Digest(), action));
            return new ReadChange(d.Id, action, policy is "Allow" or "Ask" ? policy : "Deny");
        }).ToArray())).ToArray();

    public ReaderAttempt Background(string projectId, string readerId, Guid runId, Guid attemptId)
    {
        var reader = All.SingleOrDefault(d => d.Id == readerId && d.Kind == "Background");
        if (reader == null || string.IsNullOrWhiteSpace(projectId) || runId == Guid.Empty || attemptId == Guid.Empty)
            throw new InvalidOperationException("Invalid background reader scope.");
        return new(projectId, reader.Id, runId, attemptId, reader.Digest());
    }
}
