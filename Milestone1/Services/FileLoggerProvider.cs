using Microsoft.Extensions.Logging;
using Milestone1.Data;

namespace Milestone1.Services;

/// <summary>Writes warnings and errors to a local text file.</summary>
public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly string _logFile;
    private readonly object _writeLock = new();

    public FileLoggerProvider(AppPaths paths)
    {
        _logFile = paths.LogFile;
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    public void Dispose()
    {
        // No open handle is kept, so there is nothing to release.
    }

    private void Write(string line)
    {
        lock (_writeLock)
        {
            try
            {
                File.AppendAllText(_logFile, line + Environment.NewLine);
            }
            catch (IOException)
            {
                // A logging failure must never stop the application.
            }
        }
    }

    private sealed class FileLogger(FileLoggerProvider provider, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel is >= LogLevel.Warning and not LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            provider.Write($"{DateTime.Now:s} [{logLevel}] {category}: {formatter(state, exception)} {exception}");
        }
    }
}