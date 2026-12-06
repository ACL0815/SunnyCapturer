using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using KairosCapture;
using KairosCapture.Capture;
using static KairosCapture.Capture.RegionOverlay;

internal sealed class HarnessApp : App
{
    protected override void OnStartup(StartupEventArgs e) { }
}

internal static class IndependentChecks
{
    internal static void Run(App app, BitmapSource frozen, string output, Action<bool, string> require)
    {
        var observations = new List<object>();
        foreach (bool initial in new[] { false, true })
        {
            var settings = new AppSettings { OverlayDiagnosticsEnabled = initial, SaveOnCopy = false };
            int traces = 0, sessions = 0;
            var overlay = new RegionOverlay(frozen, new(-1600, -900, 900, 700), settings: settings,
                logState: _ => { }, hasCapture: () => false,
                appendTraceSnapshot: _ => { traces++; return new(LogWriteStatus.Written); },
                readNativeSnapshot: _ => ToolbarProbeSelfChecks.Facts().Geometry,
                appendSessionSummary: _ => { sessions++; return new(LogWriteStatus.Written); });
            settings.OverlayDiagnosticsEnabled = !initial;
            overlay.SetRegion(new(100, 100, 400, 240));
            overlay.PreviewRoot.Measure(new(900, 700));
            overlay.PreviewRoot.Arrange(new Rect(0, 0, 900, 700)); overlay.PreviewRoot.UpdateLayout();
            bool command = DiagnosticSnapshotCommand.CanExecute(null, overlay);
            require(command == initial, "An existing overlay keeps its constructor diagnostic setting after the settings object changes, initial=" + initial);
            overlay.ExpireToolbarProbe(); overlay.Cancel(); overlay.SummaryWrite?.Wait(3000);
            require((sessions == 1 && traces > 0) == initial && (overlay.SummaryWrite != null) == initial,
                "Diagnostic session and terminal effects follow the constructor setting, initial=" + initial);
            observations.Add(new { initial, changedSetting = settings.OverlayDiagnosticsEnabled, command, traces, sessions });
        }
        foreach (string action in new[] { "Copy", "Check" })
        {
            int copies = 0;
            var overlay = new RegionOverlay(frozen, new(-1600, -900, 900, 700), settings: new() { SaveOnCopy = false },
                copyImage: _ => copies++, saveImage: (_, _, _) => throw new Exception("Unexpected disk save"),
                logState: _ => { }, hasCapture: () => false);
            overlay.SetRegion(new(100, 100, 400, 240));
            overlay.PreviewRoot.Measure(new(900, 700));
            overlay.PreviewRoot.Arrange(new Rect(0, 0, 900, 700)); overlay.PreviewRoot.UpdateLayout();
            ButtonBase button = Buttons(overlay.Toolbar).Single(b => Equals(b.Tag, action));
            require(new WindowInteropHelper(overlay).Handle == IntPtr.Zero, "No product HWND before " + action);
            button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            require(copies == 1 && overlay.IsClosed && overlay.Result.Completion == CaptureCompletion.Copied &&
                overlay.Result.ReturnToPreviousForeground == (action == "Check"), "Actual " + action + " button copies once, closes and preserves its return intent");
            observations.Add(new { action, copies, completion = overlay.Result.Completion.ToString(), overlay.Result.ReturnToPreviousForeground });
        }
        require(App.DrainOverlaySessions(TimeSpan.FromSeconds(2)), "Session tasks complete before testing App.OnExit");
        TaskIdentity(out object before, out int pendingBefore);
        var exitArgs = (ExitEventArgs)Activator.CreateInstance(typeof(ExitEventArgs), BindingFlags.Instance | BindingFlags.NonPublic,
            null, new object[] { 0 }, null)!;
        typeof(App).GetMethod("OnExit", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(app, new object[] { exitArgs });
        TaskIdentity(out object after, out int pendingAfter);
        require(app.IsExiting && ReferenceEquals(before, after) && pendingBefore == 0 && pendingAfter == 0,
            "Actual App.OnExit drains an already completed session task without adding queue work");
        observations.Add(new { onExit = "actual protected App.OnExit invoked without ordinary startup", completedTaskIdentityUnchanged = ReferenceEquals(before, after), pendingBefore, pendingAfter,
            limit = "Does not prove summary ordering for a real open overlay during Application.Shutdown" });
        File.WriteAllText(Path.Combine(output, "independent.json"), JsonSerializer.Serialize(new {
            observations, assembly = typeof(App).Assembly.Location,
            sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(typeof(App).Assembly.Location))),
            mvid = typeof(App).Assembly.ManifestModule.ModuleVersionId,
            clipboardWritten = false, foregroundActivated = false, nativeProductWindowCreated = false
        }, new JsonSerializerOptions { WriteIndented = true }));
    }
    private static void TaskIdentity(out object task, out int pending)
    {
        task = typeof(App).GetField("_sessionWrites", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        pending = (int)typeof(App).GetField("_pendingSessionWrites", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
    }
    private static IEnumerable<ButtonBase> Buttons(DependencyObject root)
    {
        if (root is ButtonBase button) yield return button;
        if (root is Border { Child: { } child }) foreach (var b in Buttons(child)) yield return b;
        else if (root is ContentControl { Content: DependencyObject content }) foreach (var b in Buttons(content)) yield return b;
        else if (root is Panel panel) foreach (UIElement item in panel.Children) foreach (var b in Buttons(item)) yield return b;
    }
}
