using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AgentForge.Modules.Access;

public sealed record LocalSessions(TimeSpan CodeLifetime, TimeSpan SessionLifetime)
{
    public static LocalSessions Configure(string? codeSeconds, string? sessionSeconds) => new(
        Duration(codeSeconds, TimeSpan.FromMinutes(5)), Duration(sessionSeconds, TimeSpan.FromHours(12)));

    static TimeSpan Duration(string? seconds, TimeSpan fallback) =>
        string.IsNullOrEmpty(seconds) ? fallback :
        int.TryParse(seconds, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value is > 0 and <= 2592000
            ? TimeSpan.FromSeconds(value)
            : throw new InvalidOperationException("Session durations must be 1–2592000 seconds");

    public static string NewCode() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
    public static string NewSession() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public static byte[] Digest(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}

public sealed record OperatorSession(Guid Actor, Guid Id, DateTimeOffset ExpiresAt);
