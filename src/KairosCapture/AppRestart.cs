using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;

namespace KairosCapture;

internal static class AppRestart
{
    internal const string Argument = "--restart-parent";
    internal const int WaitMilliseconds = 15000;
    internal readonly record struct ParentIdentity(int Pid, long CreationUtcTicks);
    internal enum Gate { Normal, Ready, InvalidArguments, Failed, TimedOut }
    internal interface IParent : IDisposable
    {
        long CreationUtcTicks { get; }
        bool WaitForExit(int milliseconds);
    }

    internal static Gate PrepareStartup(string[] args, out string[] remaining, int timeout = WaitMilliseconds,
        Func<int, IParent?>? open = null, Action<string>? log = null)
    {
        remaining = args;
        if (!args.Any(a => a.StartsWith("--restart", StringComparison.Ordinal))) return Gate.Normal;
        remaining = Array.Empty<string>();
        long started = Stopwatch.GetTimestamp();
        int pid = 0; long ticks = 0;
        if (args.Length != 3 || args[0] != Argument ||
            !int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out pid) || pid <= 0 || pid == Environment.ProcessId ||
            !long.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out ticks) || ticks <= 0 || ticks > DateTime.MaxValue.Ticks)
            return Finish(Gate.InvalidArguments);
        return Finish(WaitForParent(new(pid, ticks), timeout, open));

        Gate Finish(Gate gate)
        {
            if (gate is not (Gate.Normal or Gate.Ready))
                (log ?? App.LogRestartGate)(FormattableString.Invariant($"gate={gate} parentPid={Math.Max(0, pid)} creationUtcTicks={(ticks > 0 && ticks <= DateTime.MaxValue.Ticks ? ticks : 0)} waitLimitMs={Math.Clamp(timeout, 0, WaitMilliseconds)} elapsedMs={Math.Clamp((long)Stopwatch.GetElapsedTime(started).TotalMilliseconds, 0, int.MaxValue)}"));
            return gate;
        }
    }

    internal static Gate WaitForParent(ParentIdentity identity, int timeout, Func<int, IParent?>? open = null)
    {
        try
        {
            using IParent? parent = (open ?? OpenParent)(identity.Pid);
            if (parent == null || parent.CreationUtcTicks != identity.CreationUtcTicks) return Gate.Ready;
            return parent.WaitForExit(timeout) ? Gate.Ready : Gate.TimedOut;
        }
        catch (Exception ex)
        {
            App.LogException("Restart parent gate", ex);
            return Gate.Failed;
        }
    }

    private static IParent? OpenParent(int pid)
    {
        Process process;
        try { process = Process.GetProcessById(pid); }
        catch (ArgumentException) { return null; }
        try
        {
            _ = process.SafeHandle;
            return new Parent(process);
        }
        catch (InvalidOperationException) when (process.HasExited) { process.Dispose(); return null; }
        catch { process.Dispose(); throw; }
    }

    private sealed class Parent(Process process) : IParent
    {
        public long CreationUtcTicks => process.StartTime.ToUniversalTime().Ticks;
        public bool WaitForExit(int milliseconds) => process.WaitForExit(milliseconds);
        public void Dispose() => process.Dispose();
    }

    internal static ProcessStartInfo StartInfo(string? executable, ParentIdentity parent)
    {
        if (string.IsNullOrWhiteSpace(executable) || !Path.IsPathFullyQualified(executable) ||
            !string.Equals(Path.GetFileName(executable), "KairosCapture.exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(executable))
            throw new InvalidOperationException("Der Anwendungspfad ist kein KairosCapture-Apphost.");
        var info = new ProcessStartInfo(executable) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(executable)! };
        info.ArgumentList.Add(Argument);
        info.ArgumentList.Add(parent.Pid.ToString(CultureInfo.InvariantCulture));
        info.ArgumentList.Add(parent.CreationUtcTicks.ToString(CultureInfo.InvariantCulture));
        return info;
    }

    internal static void Launch()
    {
        using Process current = Process.GetCurrentProcess();
        using Process child = Process.Start(StartInfo(Environment.ProcessPath, new(Environment.ProcessId, current.StartTime.ToUniversalTime().Ticks)))
            ?? throw new InvalidOperationException("Der Neustartprozess konnte nicht erstellt werden.");
    }
}
