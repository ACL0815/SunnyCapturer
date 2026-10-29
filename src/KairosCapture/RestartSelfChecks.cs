using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading;
using KairosCapture.Capture;

namespace KairosCapture;

internal static class RestartSelfChecks
{
    internal static void Run()
    {
        GateCases(); RestartActions();
    }
    private sealed class Parent(long ticks, bool exited) : AppRestart.IParent
    {
        internal bool Disposed, Waited;
        public long CreationUtcTicks => ticks;
        public bool WaitForExit(int milliseconds) { Waited = true; return exited; }
        public void Dispose() => Disposed = true;
    }
    private sealed class UnreadableParent(bool waitFailure) : AppRestart.IParent
    {
        public long CreationUtcTicks => waitFailure ? 1 : throw new Win32Exception(5);
        public bool WaitForExit(int milliseconds) => throw new Win32Exception(6);
        public void Dispose() { }
    }
    private static void GateCases()
    {
        var identity = new AppRestart.ParentIdentity(123, DateTime.UtcNow.Ticks);
        foreach (bool exited in new[] { false, true })
        {
            var parent = new Parent(identity.CreationUtcTicks, exited);
            Require(AppRestart.WaitForParent(identity, 1, _ => parent) == (exited ? AppRestart.Gate.Ready : AppRestart.Gate.TimedOut) &&
                parent.Waited && parent.Disposed, "A matching parent must wait and dispose, with timeout denying startup.");
        }
        var reused = new Parent(identity.CreationUtcTicks + 1, false);
        Require(AppRestart.WaitForParent(identity, 1, _ => reused) == AppRestart.Gate.Ready && !reused.Waited && reused.Disposed,
            "Changed creation time must identify the original parent as gone without waiting on a reused PID.");
        Require(AppRestart.WaitForParent(identity, 1, _ => null) == AppRestart.Gate.Ready,
            "Parent gone before handle acquisition must permit startup.");
        foreach (Exception error in new Exception[] { new Win32Exception(5), new InvalidOperationException(), new Win32Exception(87) })
            Require(AppRestart.WaitForParent(identity, 1, _ => throw error) == AppRestart.Gate.Failed,
                "An unclassified open or creation-time failure must deny startup.");
        foreach (bool waitFailure in new[] { false, true })
            Require(AppRestart.WaitForParent(new(123, 1), 1, _ => new UnreadableParent(waitFailure)) == AppRestart.Gate.Failed,
                "Creation-time and wait failures must never be treated as parent exit.");
        foreach (string[] args in new[] { new[] { AppRestart.Argument }, new[] { AppRestart.Argument, "1", "bad" },
            new[] { AppRestart.Argument, "0", "1" }, new[] { "--restart-unknown" },
            new[] { AppRestart.Argument, "1", "1", "--settings" }, new[] { "--settings", AppRestart.Argument, "1", "1" },
            new[] { AppRestart.Argument, Environment.ProcessId.ToString(CultureInfo.InvariantCulture), "1" } })
            Require(AppRestart.PrepareStartup(args, out string[] rest, open: _ => throw new SelfCheckFailure("Malformed arguments opened a parent."), log: _ => { }) ==
                AppRestart.Gate.InvalidArguments && rest.Length == 0, "Invalid private arguments must not fall through to normal startup.");
        Require(AppRestart.PrepareStartup(new[] { "--self-test", "isolated" }, out string[] normal) == AppRestart.Gate.Normal && normal.Length == 2,
            "Normal diagnostic arguments must remain available.");
        var logs = new List<string>();
        Require(AppRestart.PrepareStartup(new[] { AppRestart.Argument, "private-raw-secret", "1" }, out _, log: logs.Add) == AppRestart.Gate.InvalidArguments &&
            logs.Single().Contains("gate=InvalidArguments parentPid=0") && !logs[0].Contains("private-raw-secret"),
            "Malformed startup must log only bounded gate identity without raw private arguments.");
        logs.Clear();
        Require(AppRestart.PrepareStartup(new[] { AppRestart.Argument, "123", "1" }, out _, 1, _ => new Parent(1, false), logs.Add) == AppRestart.Gate.TimedOut &&
            logs.Single().Contains("gate=TimedOut parentPid=123 creationUtcTicks=1 waitLimitMs=1 elapsedMs="),
            "Timeout must leave a gate, numeric identity and wait duration before the child exits.");
        using Process current = Process.GetCurrentProcess();
        Require(AppRestart.WaitForParent(new(Environment.ProcessId, current.StartTime.ToUniversalTime().Ticks), 1) == AppRestart.Gate.TimedOut,
            "A live real parent handle must time out without allowing startup.");
    }
    private static void RestartActions()
    {
        foreach (string failure in new[] { "none", "save", "launch", "cleanup" })
        {
            var effects = new List<string>();
            var notices = new List<string>();
            MainWindow? window = null;
            window = new MainWindow(true, null, saveForRestart: () =>
            {
                effects.Add("save");
                window!.RequestRestartAsync().GetAwaiter().GetResult();
                if (failure == "save") throw new InvalidOperationException("save");
            }, launchRestart: () =>
            {
                effects.Add("launch");
                if (failure == "launch") throw new Win32Exception(2);
            }, shutdown: () => effects.Add("shutdown"));
            window.RestartFailed += notices.Add;
            using var tray = new TrayMenu(window, _ => { });
            try
            {
                if (failure == "cleanup")
                {
                    var lifetime = (CancellationTokenSource)typeof(MainWindow).GetField("_lifetime", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(window)!;
                    lifetime.Token.Register(() => throw new InvalidOperationException("cleanup"));
                    window.Closed += (_, _) => throw new InvalidOperationException("closed");
                }
                tray.Menu.Items.OfType<System.Windows.Forms.ToolStripMenuItem>().Single(item => item.Text == "Neu starten").PerformClick();
                if (failure is "save" or "launch")
                {
                    Require(!window.IsExiting && !effects.Contains("shutdown") && notices.Count == 1 && notices[0].Contains("läuft weiter") &&
                        effects.SequenceEqual(failure == "save" ? new[] { "save" } : new[] { "save", "launch" }),
                        "Save/start failure must leave the parent active without shutdown or a duplicate launch.");
                }
                else
                {
                    window.RequestRestartAsync().GetAwaiter().GetResult(); window.RequestExitAsync().GetAwaiter().GetResult();
                    Require(window.IsExiting && notices.Count == 0 && effects.SequenceEqual(new[] { "save", "launch", "shutdown" }),
                        "Repeated and reentrant clicks must launch once, after save, and still shut down after cleanup errors.");
                }
            }
            finally { App.Cleanup(window.Close); }
        }
    }
    private static void Require(bool condition, string message) { if (!condition) throw new SelfCheckFailure(message); }
}
