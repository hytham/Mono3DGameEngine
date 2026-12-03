using Mono3DGameEngine.Core;
using Xunit;

namespace Mono3DGameEngine.GamePackage.Tests;

public class RuntimeDiagnosticsTests
{
    private sealed class CapturingSink : IEngineLogSink
    {
        public List<EngineLogEntry> Entries { get; } = new();
        public void Write(EngineLogEntry entry) => Entries.Add(entry);
    }

    [Fact]
    public void LoggerFiltersLevelsAndRetainsStructuredHistory()
    {
        var sink = new CapturingSink();
        var logger = new EngineLogger(sink)
        {
            MinimumLevel = LogLevel.Warning
        };

        logger.Info("Physics", "ignored");
        logger.Warning("Physics", "collision stopped", new InvalidOperationException("bad state"));

        Assert.Empty(logger.GetHistory().Where(entry => entry.Level == LogLevel.Info));
        Assert.Single(sink.Entries);
        Assert.Equal(LogLevel.Warning, sink.Entries[0].Level);
        Assert.Equal("Physics", sink.Entries[0].Category);
        Assert.IsType<InvalidOperationException>(sink.Entries[0].Exception);

        logger.ClearHistory();
        Assert.Empty(logger.GetHistory());
    }

    [Fact]
    public void LoggerValidatesCategoryAndHistoryLimit()
    {
        var logger = new EngineLogger
        {
            MinimumLevel = LogLevel.Trace,
            MaxHistoryEntries = 2
        };

        Assert.Throws<ArgumentException>(() => logger.Info(" ", "message"));
        logger.Info("Runtime", "one");
        logger.Info("Runtime", "two");
        logger.Info("Runtime", "three");

        Assert.Equal(2, logger.GetHistory().Count);
        Assert.Equal("two", logger.GetHistory()[0].Message);
        Assert.Equal("three", logger.GetHistory()[1].Message);
    }

    [Fact]
    public void EngineConfigurationRejectsInvalidValues()
    {
        var configuration = new EngineConfiguration();

        Assert.Throws<ArgumentOutOfRangeException>(() => configuration.TargetFps = 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => configuration.TargetFps = 241);
        Assert.Throws<ArgumentOutOfRangeException>(() => configuration.MinimumLogLevel = (LogLevel)999);

        configuration.TargetFps = 120;
        configuration.EnvironmentName = "Production";
        Assert.Equal(120, configuration.TargetFps);
        Assert.Equal("Production", configuration.EnvironmentName);
    }
}
