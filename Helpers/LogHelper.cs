using System.IO;
using Serilog;
using 温湿度检测系统.Common;

namespace 温湿度检测系统.Helpers;

public static class LogHelper
{
    private static ILogger? _logger;

    public static void Initialize()
    {
        if (!Directory.Exists(AppConstants.LogFolder))
        {
            Directory.CreateDirectory(AppConstants.LogFolder);
        }

        _logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File(
                Path.Combine(AppConstants.LogFolder, "log-.txt"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();
    }

    public static void Info(string message)
    {
        _logger?.Information(message);
    }

    public static void Warning(string message)
    {
        _logger?.Warning(message);
    }

    public static void Error(string message, Exception? ex = null)
    {
        if (ex != null)
            _logger?.Error(ex, message);
        else
            _logger?.Error(message);
    }

    public static void Debug(string message)
    {
        _logger?.Debug(message);
    }

    public static void Close()
    {
        (_logger as IDisposable)?.Dispose();
    }
}