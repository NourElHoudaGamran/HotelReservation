using System.Globalization;
using Serilog.Events;
using Serilog.Formatting;

namespace Hotel.Data.Logging;

public sealed class SensitiveLogTextFormatter : ITextFormatter
{
    public void Format(LogEvent logEvent, TextWriter output)
    {
        var safeProperties = logEvent.Properties.Select(property =>
            new LogEventProperty(property.Key,
                SensitiveLogRedactor.IsSensitiveKey(property.Key)
                    ? new ScalarValue("[REDACTED]")
                    : property.Value));
        var safeEvent = new LogEvent(logEvent.Timestamp, logEvent.Level, null,
            logEvent.MessageTemplate, safeProperties);

        var source = logEvent.Properties.TryGetValue("SourceContext", out var sourceValue)
            ? sourceValue.ToString().Trim('"')
            : "Application";
        var line = $"{logEvent.Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture)} " +
                   $"[{logEvent.Level}] {source}: {safeEvent.RenderMessage(CultureInfo.InvariantCulture)}";
        if (logEvent.Exception is not null)
            line += Environment.NewLine + logEvent.Exception;

        output.WriteLine(SensitiveLogRedactor.Redact(line));
    }
}
