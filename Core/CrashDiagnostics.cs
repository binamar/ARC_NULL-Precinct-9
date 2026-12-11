using System.Text;

namespace ArcNull.Core;

public static class CrashDiagnostics
{
    private static readonly object FileLock = new();
    private static string _logDir = string.Empty;
    private static string _crashLogPath = string.Empty;
    private static string _bootTracePath = string.Empty;

    public static bool HasPendingCrashReport =>
        !string.IsNullOrEmpty(_crashLogPath) && File.Exists(_crashLogPath);

    public static void Initialize(string baseDirectory)
    {
        _logDir = baseDirectory;
        Directory.CreateDirectory(_logDir);
        _crashLogPath = Path.Combine(_logDir, "crash_log.txt");
        _bootTracePath = Path.Combine(_logDir, "boot_trace.txt");
    }

    public static void StartNewBootTrace()
    {
        if (string.IsNullOrEmpty(_bootTracePath)) return;
        lock (FileLock)
        {
            try
            {
                File.WriteAllText(
                    _bootTracePath,
                    $"=== ARC_NULL BOOT TRACE ({DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC) ==={Environment.NewLine}");
            }
            catch
            {
                // Ignore logging IO failure
            }
        }
    }

    public static void LogStep(string step)
    {
        if (string.IsNullOrEmpty(_bootTracePath)) return;
        lock (FileLock)
        {
            try
            {
                string line = $"[{DateTime.UtcNow:HH:mm:ss.fff}] {step}{Environment.NewLine}";
                File.AppendAllText(_bootTracePath, line);
#if ANDROID
                Android.Util.Log.Info("ArcNullBoot", step);
#endif
            }
            catch
            {
                // Ignore logging IO failure
            }
        }
    }

    public static void RecordException(string source, Exception? ex)
    {
        if (string.IsNullOrEmpty(_crashLogPath)) return;
        lock (FileLock)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine($"=== CRASH REPORT ({DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC) ===");
                sb.AppendLine($"Source: {source}");
                sb.AppendLine($"Exception: {ex?.GetType().FullName ?? "Unknown"}");
                sb.AppendLine($"Message: {ex?.Message ?? "No message"}");
                sb.AppendLine("--- StackTrace ---");
                sb.AppendLine(ex?.ToString() ?? "(null)");
                sb.AppendLine();

                if (File.Exists(_bootTracePath))
                {
                    sb.AppendLine("--- Last Boot Trace ---");
                    sb.AppendLine(File.ReadAllText(_bootTracePath));
                }

                File.WriteAllText(_crashLogPath, sb.ToString());
#if ANDROID
                Android.Util.Log.Error("ArcNullCrash", sb.ToString());
#endif
            }
            catch
            {
                // Ignore logging IO failure
            }
        }
    }

    public static void RecordSubsystemError(string subsystem, Exception ex)
    {
        LogStep($"[FALLBACK:{subsystem}] {ex.GetType().Name}: {ex.Message}");
    }

    public static string ReadPendingReport()
    {
        lock (FileLock)
        {
            try
            {
                if (!string.IsNullOrEmpty(_crashLogPath) && File.Exists(_crashLogPath))
                {
                    return File.ReadAllText(_crashLogPath);
                }
                if (!string.IsNullOrEmpty(_bootTracePath) && File.Exists(_bootTracePath))
                {
                    return File.ReadAllText(_bootTracePath);
                }
            }
            catch
            {
                // Ignore read failure
            }
            return "No diagnostic data available.";
        }
    }

    public static bool PreviousBootAbortedSilently()
    {
        lock (FileLock)
        {
            try
            {
                if (string.IsNullOrEmpty(_bootTracePath) || !File.Exists(_bootTracePath))
                    return false;
                string trace = File.ReadAllText(_bootTracePath);
                return trace.Length > 0 && !trace.Contains("[14] First Draw Complete", StringComparison.Ordinal);
            }
            catch
            {
                return false;
            }
        }
    }

    public static void ClearCrashReport()
    {
        lock (FileLock)
        {
            try
            {
                if (!string.IsNullOrEmpty(_crashLogPath) && File.Exists(_crashLogPath))
                {
                    File.Delete(_crashLogPath);
                }
            }
            catch
            {
                // Ignore delete failure
            }
        }
    }
}
