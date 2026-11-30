using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.IO;

namespace BizNext.Infrastructure.Logging;

public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly string _logsDirectory;
    private readonly ConcurrentQueue<string> _queue = new();
    private readonly Thread _writer;
    private readonly CancellationTokenSource _cts = new();
    private DateTime _currentDate = DateTime.UtcNow.Date;
    private StreamWriter? _writerStream;

    public FileLoggerProvider(string logsDirectory)
    {
        _logsDirectory = logsDirectory;
        _writer = new Thread(Run) { IsBackground = true, Name = "FileLogger" };
        _writer.Start();
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(categoryName, this);

    internal void Enqueue(string line) => _queue.Enqueue(line);

    private void Run()
    {
        while (!_cts.IsCancellationRequested)
        {
            try
            {
                while (_queue.TryDequeue(out var line))
                {
                    Write(line);
                }
                Thread.Sleep(50);
            }
            catch
            {
                // swallow
            }
        }
        try
        {
            while (_queue.TryDequeue(out var line)) Write(line);
            _writerStream?.Dispose();
        }
        catch { }
    }

    private void Write(string line)
    {
        try
        {
            var today = DateTime.UtcNow.Date;
            if (today != _currentDate || _writerStream is null)
            {
                _writerStream?.Dispose();
                _currentDate = today;
                Directory.CreateDirectory(_logsDirectory);
                Cleanup();
                var path = Path.Combine(_logsDirectory, $"biznext-{today:yyyyMMdd}.log");
                _writerStream = new StreamWriter(path, append: true) { AutoFlush = true };
            }
            _writerStream.WriteLine(line);
        }
        catch
        {
            // swallow
        }
    }

    private void Cleanup()
    {
        try
        {
            var cutoff = DateTime.UtcNow.Date.AddDays(-14);
            foreach (var file in Directory.GetFiles(_logsDirectory, "biznext-*.log"))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                var datePart = name.Replace("biznext-", "");
                if (DateTime.TryParseExact(datePart, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out var d) && d < cutoff)
                {
                    File.Delete(file);
                }
            }
        }
        catch { }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _writer.Join(1000);
    }
}

internal sealed class FileLogger : ILogger
{
    private readonly string _category;
    private readonly FileLoggerProvider _provider;

    public FileLogger(string category, FileLoggerProvider provider)
    {
        _category = category;
        _provider = provider;
    }

    public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;
    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel)) return;
        try
        {
            var message = formatter(state, exception);
            var line = $"{DateTime.UtcNow:O} | {logLevel} | {_category} | {message}";
            if (exception is not null)
            {
                line += $" | {exception.GetType().FullName}: {exception.Message}\n{exception.StackTrace}";
            }
            _provider.Enqueue(line);
        }
        catch { }
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();
        public void Dispose() { }
    }
}
