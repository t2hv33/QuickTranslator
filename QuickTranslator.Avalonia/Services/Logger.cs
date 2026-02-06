using System;
using System.IO;

namespace QuickTranslator.Avalonia.Services;

/// <summary>
/// Simple logger that writes to both console and file
/// </summary>
public static class Logger
{
    private static readonly string LogFilePath;
    private static readonly object LockObj = new object();

    static Logger()
    {
        // Create Logs directory in app folder
        var logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
        Directory.CreateDirectory(logDir);

        // Create log file with timestamp
        var fileName = $"QuickTranslator_{DateTime.Now:yyyyMMdd}.log";
        LogFilePath = Path.Combine(logDir, fileName);

        // Clean old logs (keep last 7 days)
        CleanOldLogs(logDir, 7);
    }

    public static string GetLogFilePath() => LogFilePath;

    public static void Info(string message)
    {
        WriteLog("INFO", message);
    }

    public static void Warning(string message)
    {
        WriteLog("WARN", message);
    }

    public static void Error(string message, Exception? ex = null)
    {
        var fullMessage = ex != null ? $"{message}\n{ex}" : message;
        WriteLog("ERROR", fullMessage);
    }

    public static void Debug(string message)
    {
        WriteLog("DEBUG", message);
    }

    private static void WriteLog(string level, string message)
    {
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        var logEntry = $"[{timestamp}] [{level}] {message}";

        // Write to console
        Console.WriteLine(logEntry);

        // Write to file
        lock (LockObj)
        {
            try
            {
                File.AppendAllText(LogFilePath, logEntry + Environment.NewLine);
            }
            catch
            {
                // Ignore file write errors
            }
        }
    }

    private static void CleanOldLogs(string logDir, int keepDays)
    {
        try
        {
            var cutoffDate = DateTime.Now.AddDays(-keepDays);
            var files = Directory.GetFiles(logDir, "QuickTranslator_*.log");

            foreach (var file in files)
            {
                var fileInfo = new FileInfo(file);
                if (fileInfo.CreationTime < cutoffDate)
                {
                    fileInfo.Delete();
                }
            }
        }
        catch
        {
            // Ignore cleanup errors
        }
    }

    public static string GetLogSummary()
    {
        try
        {
            if (!File.Exists(LogFilePath))
                return "No logs available";

            var lines = File.ReadAllLines(LogFilePath);
            var errorCount = 0;
            var warningCount = 0;

            foreach (var line in lines)
            {
                if (line.Contains("[ERROR]")) errorCount++;
                if (line.Contains("[WARN]")) warningCount++;
            }

            return $"Total lines: {lines.Length}\nErrors: {errorCount}\nWarnings: {warningCount}";
        }
        catch (Exception ex)
        {
            return $"Error reading log: {ex.Message}";
        }
    }
}
