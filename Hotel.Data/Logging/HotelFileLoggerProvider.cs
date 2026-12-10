using Microsoft.Extensions.Logging;

namespace Hotel.Data.Logging;

public sealed class HotelFileLoggerProvider(string logDirectory) : ILoggerProvider
{
    private readonly object _writeLock = new();

    public ILogger CreateLogger(string categoryName) => new HotelFileLogger(categoryName, logDirectory, _writeLock);

    public void Dispose() { }

    private sealed class HotelFileLogger(string category, string directory, object writeLock) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;

            var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} [{logLevel}] {category}: {formatter(state, exception)}";
            if (exception is not null) line += Environment.NewLine + exception;
            line = SensitiveLogRedactor.Redact(line);

            lock (writeLock)
            {
                Directory.CreateDirectory(directory);
                File.AppendAllText(Path.Combine(directory, $"hotel-{DateTime.Now:yyyy-MM-dd}.log"),
                    line + Environment.NewLine);
            }
        }
    }
}
