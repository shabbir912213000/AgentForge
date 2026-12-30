using System.Globalization;

namespace AgentForge.Modules.Operations;

public sealed record ActivityPage(ActivityEntry[] Items, string? NextCursor);

public sealed record ActivityEntry(Guid Id, DateTimeOffset RecordedAt, string Source, Guid Actor, string? Project,
    Guid? RunId, string? Reader, string Action, string Outcome, string? Reason, string? Revision,
    string? TargetProject, string? Resource, Guid? ReceiptId, Guid? RequestId);

// Every key component is immutable, including a run command's submission time.
// Distinguish a dispatch from its grant, and settings actions that reuse a request ID.
public sealed record ActivityPosition(DateTimeOffset At, Guid Id, string Source, string Action)
{
    public static string Encode(ActivityEntry item) =>
        FormattableString.Invariant($"{item.RecordedAt.UtcTicks}.{item.Id:N}.{item.Source}.{item.Action}");

    public static ActivityPosition? Parse(string cursor)
    {
        if (cursor.Length > 160 || cursor.Split('.') is not [var timestamp, var id, var source, var action] ||
            !long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) ||
            ticks <= 0 || ticks >= DateTimeOffset.MaxValue.Ticks || ticks % 10 != 0 ||
            !Guid.TryParseExact(id, "N", out var key) || !ActivityQuery.ValidSource(source) ||
            !ActivityQuery.ValidCode(action))
            return null;
        return new(new DateTimeOffset(ticks, TimeSpan.Zero), key, source, action);
    }
}

public sealed record ActivityQuery(string? Project, string? Source, DateTimeOffset? From, DateTimeOffset? Until,
    int Limit, ActivityPosition? Before)
{
    internal static bool ValidSource(string source) =>
        source is "Run" or "Gateway" or "Permission" or "Dispatch" or "Settings" or "Control";

    internal static bool ValidCode(string value) => value.Length is > 0 and <= 64 &&
        value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    public static ActivityQuery? Create(string? project, string? source, DateTimeOffset? from, DateTimeOffset? until,
        int? limit, string? cursor)
    {
        var position = cursor == null ? null : ActivityPosition.Parse(cursor);
        if (project != null && !ValidCode(project) || source != null && !ValidSource(source) ||
            from >= until || limit is < 1 or > 200 ||
            cursor != null && (position == null || source != null && source != position.Source))
            return null;
        return new(project, source, from?.ToUniversalTime(), until?.ToUniversalTime(), limit ?? 50, position);
    }

    public ActivityPage Page(List<ActivityEntry> rows) => rows.Count > Limit
        ? new(rows.Take(Limit).ToArray(), ActivityPosition.Encode(rows[Limit - 1]))
        : new(rows.ToArray(), null);
}
