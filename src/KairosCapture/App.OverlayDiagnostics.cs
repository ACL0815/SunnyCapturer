using System;
using System.Collections.Immutable;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using KairosCapture.Capture;

namespace KairosCapture;

public partial class App
{
    internal const int OverlayLogLimit = 8 * 1024 * 1024;
    internal const int OverlaySessionLogLimit = 4 * 1024 * 1024;
    internal const int SessionTelemetryLogLimit = 4 * 1024 * 1024;
    private static readonly object SessionQueueGate = new();
    private static Task _sessionWrites = Task.CompletedTask;
    private static Task _telemetryWrites = Task.CompletedTask;
    private static int _pendingSessionWrites;
    private static int _pendingTelemetryWrites;
    internal static RegionOverlay.LogWriteResult LastSessionWrite { get; private set; } = new(RegionOverlay.LogWriteStatus.Suppressed);
    internal static long SessionWriteFailures, SessionWriteSuppressions;

    internal static Task<RegionOverlay.LogWriteResult> QueueOverlaySession(string row,
        Func<string, RegionOverlay.LogWriteResult>? sink = null)
    {
        lock (SessionQueueGate)
        {
            if (_pendingSessionWrites >= 64)
            {
                SessionWriteFailures++;
                LastSessionWrite = new(RegionOverlay.LogWriteStatus.Failed, 8);
                return Task.FromResult(LastSessionWrite);
            }
            _pendingSessionWrites++;
            Task<RegionOverlay.LogWriteResult> next = _sessionWrites.ContinueWith(_ =>
            {
                RegionOverlay.LogWriteResult result;
                try { result = (sink ?? TryLogOverlaySession)(row); }
                catch (Exception error) { result = new(RegionOverlay.LogWriteStatus.Failed, error.HResult); }
                lock (SessionQueueGate)
                {
                    LastSessionWrite = result;
                    if (result.Status == RegionOverlay.LogWriteStatus.Failed) SessionWriteFailures++;
                    if (result.Status == RegionOverlay.LogWriteStatus.Suppressed) SessionWriteSuppressions++;
                    _pendingSessionWrites--;
                }
                return result;
            }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
            _sessionWrites = next;
            return next;
        }
    }

    internal static bool DrainOverlaySessions(TimeSpan timeout)
    {
        Task pendingSessions, pendingTelemetry;
        lock (SessionQueueGate) { pendingSessions = _sessionWrites; pendingTelemetry = _telemetryWrites; }
        return Task.WhenAll(pendingSessions, pendingTelemetry).Wait(timeout);
    }

    internal static RegionOverlay.LogWriteResult TryLogOverlaySession(string row) => Current is App { _diagnostics: true }
        ? new(RegionOverlay.LogWriteStatus.Suppressed) : AppendOverlaySession(DiagnosticLogDirectory, row);

    internal static RegionOverlay.LogWriteResult AppendOverlaySession(string directory, string row) =>
        AppendOverlayRows(directory, ImmutableArray.Create(row), "overlay-sessions.log", OverlaySessionLogLimit, "Sessions");

    internal static Task<RegionOverlay.LogWriteResult> QueueSessionTelemetry(string row,
        Func<string, RegionOverlay.LogWriteResult>? sink = null)
    {
        lock (SessionQueueGate)
        {
            if (_pendingTelemetryWrites >= 64)
                return Task.FromResult(new RegionOverlay.LogWriteResult(RegionOverlay.LogWriteStatus.Failed, 8));
            _pendingTelemetryWrites++;
            Task<RegionOverlay.LogWriteResult> next = _telemetryWrites.ContinueWith(_ =>
            {
                RegionOverlay.LogWriteResult result;
                try { result = (sink ?? TryLogSessionTelemetry)(row); }
                catch (Exception error) { result = new(RegionOverlay.LogWriteStatus.Failed, error.HResult); }
                lock (SessionQueueGate) _pendingTelemetryWrites--;
                return result;
            }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
            _telemetryWrites = next;
            return next;
        }
    }

    internal static RegionOverlay.LogWriteResult TryLogSessionTelemetry(string row) => Current is App { _diagnostics: true }
        ? new(RegionOverlay.LogWriteStatus.Suppressed) : AppendSessionTelemetry(DiagnosticLogDirectory, row);

    internal static RegionOverlay.LogWriteResult AppendSessionTelemetry(string directory, string row) =>
        AppendOverlayRows(directory, ImmutableArray.Create(row), "session-telemetry.log", SessionTelemetryLogLimit, "Telemetry");
    internal static string DiagnosticLogDirectory => Environment.GetEnvironmentVariable("KAIROS_DIAGNOSTIC_LOG_DIRECTORY") ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KairosCapture", "logs");

    internal static RegionOverlay.LogWriteResult TryLogOverlayTraceSnapshot(ImmutableArray<string> rows)
    {
        if (Current is App { _diagnostics: true }) return new(RegionOverlay.LogWriteStatus.Suppressed);
        return AppendOverlayTraceSnapshot(DiagnosticLogDirectory, rows);
    }

    internal static RegionOverlay.LogWriteResult AppendOverlayTraceSnapshot(string directory, ImmutableArray<string> rows)
        => AppendOverlayRows(directory, rows, "overlay-diagnostics.log", OverlayLogLimit, "Log");

    private static RegionOverlay.LogWriteResult AppendOverlayRows(string directory, ImmutableArray<string> rows, string file, int limit, string lockName)
    {
        try
        {
            if (rows.IsDefaultOrEmpty) return new(RegionOverlay.LogWriteStatus.Failed, 87);
            var batch = new StringBuilder();
            long byteCount = 0;
            foreach (string row in rows)
            {
                byteCount += Encoding.UTF8.GetByteCount(row) + Environment.NewLine.Length;
                if (byteCount > limit || row.Contains('\r') || row.Contains('\n'))
                    return new(RegionOverlay.LogWriteStatus.Failed, 87);
                batch.AppendLine(row);
            }
            byte[] bytes = Encoding.UTF8.GetBytes(batch.ToString());
            if (string.IsNullOrWhiteSpace(directory)) return new(RegionOverlay.LogWriteStatus.Failed, 87);
            string target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
            string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(target.ToUpperInvariant())));
            using var gate = new Mutex(false, @"Global\KairosOverlay" + lockName + "-" + key);
            bool acquired;
            try { acquired = gate.WaitOne(100); }
            catch (AbandonedMutexException) { acquired = true; }
            if (!acquired) return new(RegionOverlay.LogWriteStatus.Failed, 1460);
            try
            {
                Directory.CreateDirectory(target);
                string path = Path.Combine(target, file);
                if (File.Exists(path) && new FileInfo(path).Length + bytes.Length > limit)
                    File.Move(path, path + ".previous", true);
                using var stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read);
                stream.Seek(0, SeekOrigin.End);
                stream.Write(bytes);
                stream.Flush();
                return new(RegionOverlay.LogWriteStatus.Written);
            }
            finally { gate.ReleaseMutex(); }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or
            System.Security.SecurityException or WaitHandleCannotBeOpenedException or System.ComponentModel.Win32Exception)
        { return new(RegionOverlay.LogWriteStatus.Failed, error.HResult); }
    }
}
