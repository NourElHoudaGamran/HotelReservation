using System.Text.RegularExpressions;

namespace Hotel.Data.Logging;

internal static partial class SensitiveLogRedactor
{
    private static readonly Regex KeyValueSecret = new(
        "(?<key>\\\"?[A-Za-z0-9_.-]*(?:password|pwd|secret|token|api[_-]?key)\\\"?)(?<separator>\\s*[:=]\\s*)(?<value>\\\"[^\\\"]*\\\"|'[^']*'|[^;\\s,}\\r\\n]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex CommandLineSecret = new(
        "(?<key>--(?:password|pwd|token|secret|api-key))(?<separator>\\s+)(?<value>\\\"[^\\\"]*\\\"|'[^']*'|[^\\s]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static string Redact(string value)
    {
        var redacted = KeyValueSecret.Replace(value, "${key}${separator}[REDACTED]");
        return CommandLineSecret.Replace(redacted, "${key}${separator}[REDACTED]");
    }

    public static bool IsSensitiveKey(string key)
    {
        var normalized = key.Replace("_", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);
        return normalized.Contains("password", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("pwd", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("secret", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("token", StringComparison.OrdinalIgnoreCase) ||
               normalized.Contains("apikey", StringComparison.OrdinalIgnoreCase);
    }
}
