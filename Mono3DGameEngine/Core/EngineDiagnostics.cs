using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Mono3DGameEngine.Core;

public enum LogLevel
{
    Trace = 0,
    Debug = 1,
    Info = 2,
    Warning = 3,
    Error = 4,
    Critical = 5
}

public sealed record EngineLogEntry(DateTimeOffset Timestamp, LogLevel Level, string Category, string Message, Exception Exception = null);

public interface IEngineLogSink
{
    void Write(EngineLogEntry entry);
}

public sealed class ConsoleEngineLogSink : IEngineLogSink
{
    public void Write(EngineLogEntry entry)
    {
        TextWriter writer = entry.Level >= LogLevel.Error ? Console.Error : Console.Out;
        string exception = entry.Exception == null ? string.Empty : $" | {entry.Exception.GetType().Name}: {entry.Exception.Message}";
        writer.WriteLine($"[{entry.Timestamp:O}] [{entry.Level}] [{entry.Category}] {entry.Message}{exception}");
    }
}

public sealed class EngineLogger
{
    private readonly object _gate = new();
    private readonly List<IEngineLogSink> _sinks = new();
    private readonly List<EngineLogEntry> _history = new();

    public LogLevel MinimumLevel { get; set; } = LogLevel.Info;
    public int MaxHistoryEntries { get; set; } = 10_000;

    public EngineLogger(params IEngineLogSink[] sinks)
    {
        if (sinks != null)
        {
            foreach (IEngineLogSink sink in sinks)
            {
                if (sink != null)
                    _sinks.Add(sink);
            }
        }
    }

    public void AddSink(IEngineLogSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        lock (_gate)
            _sinks.Add(sink);
    }

    public void RemoveSink(IEngineLogSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        lock (_gate)
            _sinks.Remove(sink);
    }

    public void Log(LogLevel level, string category, string message, Exception exception = null)
    {
        if (string.IsNullOrWhiteSpace(category))
            throw new ArgumentException("Log category cannot be empty.", nameof(category));
        if (message == null)
            throw new ArgumentNullException(nameof(message));

        EngineLogEntry entry;
        lock (_gate)
        {
            if (level < MinimumLevel)
                return;

            entry = new EngineLogEntry(DateTimeOffset.UtcNow, level, category, message, exception);
            _history.Add(entry);
            if (_history.Count > MaxHistoryEntries)
                _history.RemoveRange(0, _history.Count - MaxHistoryEntries);

            foreach (IEngineLogSink sink in _sinks)
                sink.Write(entry);
        }
    }

    public void Trace(string category, string message) => Log(LogLevel.Trace, category, message);
    public void Debug(string category, string message) => Log(LogLevel.Debug, category, message);
    public void Info(string category, string message) => Log(LogLevel.Info, category, message);
    public void Warning(string category, string message, Exception exception = null) => Log(LogLevel.Warning, category, message, exception);
    public void Error(string category, string message, Exception exception = null) => Log(LogLevel.Error, category, message, exception);
    public void Critical(string category, string message, Exception exception = null) => Log(LogLevel.Critical, category, message, exception);

    public IReadOnlyList<EngineLogEntry> GetHistory()
    {
        lock (_gate)
            return _history.ToArray();
    }

    public void ClearHistory()
    {
        lock (_gate)
            _history.Clear();
    }
}

public sealed class EngineConfiguration
{
    private LogLevel _minimumLogLevel = LogLevel.Info;

    public LogLevel MinimumLogLevel
    {
        get => _minimumLogLevel;
        set
        {
            if (!Enum.IsDefined(typeof(LogLevel), value))
                throw new ArgumentOutOfRangeException(nameof(value));
            _minimumLogLevel = value;
        }
    }

    private int _targetFps = 60;

    public int TargetFps
    {
        get => _targetFps;
        set
        {
            if (value <= 0 || value > 240)
                throw new ArgumentOutOfRangeException(nameof(value), "Target FPS must be between 1 and 240.");
            _targetFps = value;
        }
    }
    public bool IsMultiThreadedPhysics { get; set; }
    public string EnvironmentName { get; set; } = "Development";
}

public sealed class EngineDiagnostics
{
    public EngineConfiguration Configuration { get; } = new();
    public EngineLogger Logger { get; }
    public EngineApiRegistry ApiRegistry { get; } = new EngineApiRegistry("1.0.0");

    public EngineDiagnostics(EngineLogger logger = null)
    {
        Logger = logger ?? new EngineLogger(new ConsoleEngineLogSink());
    }

    public void CaptureCrash(Exception exception, string context = "Unhandled")
    {
        ArgumentNullException.ThrowIfNull(exception);
        Logger.Critical("Crash", context, exception);
    }

    public void RegisterUnhandledExceptionHandler()
    {
        AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
    }

    public void UnregisterUnhandledExceptionHandler()
    {
        AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
    }

    private void OnUnhandledException(object sender, UnhandledExceptionEventArgs eventArgs)
    {
        if (eventArgs.ExceptionObject is Exception exception)
            CaptureCrash(exception, eventArgs.IsTerminating ? "UnhandledTerminating" : "Unhandled");
    }

    public string ExportHistoryJson()
    {
        var entries = new List<object>();
        foreach (EngineLogEntry entry in Logger.GetHistory())
        {
            entries.Add(new
            {
                timestamp = entry.Timestamp,
                level = entry.Level.ToString(),
                category = entry.Category,
                message = entry.Message,
                exceptionType = entry.Exception?.GetType().FullName,
                exceptionMessage = entry.Exception?.Message
            });
        }
        return JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true });
    }
}
