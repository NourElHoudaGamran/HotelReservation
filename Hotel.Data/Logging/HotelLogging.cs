using Serilog;
using Serilog.Events;

namespace Hotel.Data.Logging;

public static class HotelLogging
{
    public static Serilog.ILogger CreateFileLogger(string logDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logDirectory);

        return new LoggerConfiguration()
            .MinimumLevel.Information()
            .Enrich.FromLogContext()
            .WriteTo.File(
                new SensitiveLogTextFormatter(),
                Path.Combine(logDirectory, "hotel-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14,
                shared: true)
            .CreateLogger();
    }
}
