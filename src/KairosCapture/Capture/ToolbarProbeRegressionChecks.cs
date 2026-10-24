using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using static KairosCapture.Capture.RegionOverlay;
using static KairosCapture.Capture.ToolbarScreenProbe;

namespace KairosCapture.Capture;

internal static class ToolbarProbeRegressionChecks
{
    internal static void Run()
    {
        var failures = new List<string>();
        foreach (Action test in new Action[] { ActionLayoutSummary, ManualIdleOwnership, AutomaticMissingSurvives, SourceAvailability, QueuedFrameRestart,
            PreparingLatestChange, PreparingClose, PreparingManualPriority, PendingRequestLimit, PendingDeadline, HoverAndFocusDoNotRetry })
        {
            try { test(); }
            catch (Exception error) { failures.Add(test.Method.Name + ": " + error.Message); }
        }
        if (failures.Count != 0) throw new SelfCheckFailure(string.Join("\n", failures));
    }

    private sealed class Session : IDisposable
    {
        internal readonly RegionOverlay Overlay;
        internal readonly List<Request> Requests = new();
        internal readonly List<string> Trace = new();
        internal Verdict Next = Verdict.Drawn;
        internal Action? BeforeReference;
        internal Func<Request, Task<Result>>? Capture;
        internal readonly List<KairosCapture.Editor.EditorTool> CapturedTools = new();
        internal string? Summary;
        internal Session()
        {
            var background = BitmapSource.Create(1024, 768, 96, 96, PixelFormats.Bgra32, null, new byte[1024 * 768 * 4], 4096);
            background.Freeze();
            Overlay = new(background, new(-1600, -900, 1024, 768), settings: new() { OverlayDiagnosticsEnabled = true },
                logState: _ => { }, readDiagnosticModifiers: () => ModifierKeys.Control | ModifierKeys.Shift,
                appendTraceSnapshot: rows => { Trace.AddRange(rows); return new(LogWriteStatus.Written); },
                readNativeSnapshot: _ => ToolbarProbeSelfChecks.Facts().Geometry,
                appendSessionSummary: row => { Summary = row; return new(LogWriteStatus.Written); },
                createToolbarReference: sequence => { BeforeReference?.Invoke(); return ToolbarProbeSelfChecks.Fixture(sequence); },
                runToolbarProbe: request =>
                {
                    Requests.Add(request);
                    CapturedTools.Add(Overlay!.Editor.Tool);
                    if (Capture != null) return Capture(request);
                    var observation = new Observation(Next == Verdict.Missing ? request.Absent : request.Present,
                        request.Controls.Select(c => c.Expected).ToImmutableArray(), ToolbarProbeSelfChecks.Facts(), ToolbarProbeSelfChecks.Facts(), 0, 1);
                    return Task.FromResult(Classify(request, observation));
                });
            Ready();
        }
        internal void Ready(int x = 100)
        {
            Overlay.SetRegion(new(x, 100, 300, 200));
            Overlay.PreviewRoot.Measure(new(1024, 768));
            Overlay.PreviewRoot.Arrange(new Rect(0, 0, 1024, 768)); Overlay.PreviewRoot.UpdateLayout();
        }
        internal JsonDocument Close()
        {
            Overlay.Cancel(); Require(Overlay.SummaryWrite!.Wait(3000), "Summary did not finish.");
            return JsonDocument.Parse(Summary!);
        }
        public void Dispose() { Overlay.Cancel(); Overlay.SummaryWrite?.Wait(3000); }
    }

    private static void ActionLayoutSummary()
    {
        using var s = new Session(); Frames(s.Overlay); Drain();
        ButtonBase[] actions = Buttons(s.Overlay.Toolbar).Where(button => button.Tag is string).TakeLast(6).ToArray();
        string[] order = actions.Select(button => (string)button.Tag).ToArray();
        Require(order.SequenceEqual(new[] { "Ocr", "Close", "Pin", "Save", "Copy", "Check" }),
            "Diagnostic layout must contain the current Copy/Check action order.");
        var panel = (Panel)actions[0].Parent;
        Require(panel.Children.Cast<FrameworkElement>().Select(child => child is Border ? "Divider" : child.Tag as string)
            .SequenceEqual(new[] { "Ocr", "Divider", "Close", "Pin", "Save", "Copy", "Check" }),
            "Diagnostic layout must retain the divider and adjacent Copy/Check buttons.");
        double width = s.Overlay.Toolbar.ActualWidth, height = s.Overlay.Toolbar.ActualHeight;
        Require(width > 0 && height > 0 && actions.All(button => button.ActualWidth > 0 && button.ActualHeight > 0),
            "Current action controls must participate in the measured layout.");
        using JsonDocument json = s.Close();
        JsonElement root = json.RootElement, ready = root.GetProperty("lastReady");
        Require(root.GetProperty("schema").GetInt32() == 1 && root.GetProperty("terminalChrome").GetString() == "Closed" &&
            ready.GetProperty("ActualWidth").GetDouble() == width && ready.GetProperty("ActualHeight").GetDouble() == height &&
            root.GetProperty("lastProbe").GetProperty("verdict").GetString() == "Drawn" &&
            !s.Overlay.ToolbarFrameWaitAttached,
            "Current action layout must preserve measured Ready geometry, probe result and terminal summary schema.");
        Console.WriteLine("Toolbar action layout=" + JsonSerializer.Serialize(new { order, width, height, nativeWindowCreated = false }));
    }

    private static IEnumerable<ButtonBase> Buttons(DependencyObject root)
    {
        if (root is ButtonBase button) yield return button;
        if (root is Border border && border.Child != null) foreach (var child in Buttons(border.Child)) yield return child;
        else if (root is ContentControl { Content: DependencyObject content }) foreach (var child in Buttons(content)) yield return child;
        else if (root is Panel panel) foreach (UIElement item in panel.Children) foreach (var child in Buttons(item)) yield return child;
    }

    private static void ManualIdleOwnership()
    {
        using var s = new Session(); Frames(s.Overlay); Drain();
        Require(s.Requests.Count == 1, "Initial automatic request did not finish.");
        s.Overlay.Toolbar.Opacity = .95;
        s.Next = Verdict.Missing; Mark(s.Overlay); Frames(s.Overlay); Drain();
        Require(s.Requests.Count == 2, "Manual request was not dispatched.");
        s.Next = Verdict.Drawn;
        for (int i = 0; i < 5; i++) { Mark(s.Overlay); Frames(s.Overlay); Drain(); }
        using JsonDocument json = s.Close();
        JsonElement root = json.RootElement;
        Require(root.GetProperty("firstMarkedNonDrawn").GetProperty("verdict").GetString() == "Missing",
            "Lifecycle cancellation occupied the first concrete marked failure.");
        Require(root.GetProperty("firstMarkedMissing").GetProperty("before").GetProperty("visible").GetDouble() == 1,
            "Evicted marked Missing lost its native facts.");
        Require(root.GetProperty("markOverflow").GetInt32() == 2 && root.GetProperty("marks").GetArrayLength() == 4,
            "Manual marks did not remain bounded.");
    }

    private static void AutomaticMissingSurvives()
    {
        using var s = new Session();
        Invoke(s.Overlay, "InvalidateToolbarProbe", Reason.LostReady, 0);
        s.Ready(110); s.Next = Verdict.Missing; Frames(s.Overlay); Drain();
        s.Ready(120); s.Next = Verdict.Drawn; Frames(s.Overlay); Drain();
        s.Ready(130);
        using JsonDocument json = s.Close();
        JsonElement root = json.RootElement;
        Require(root.TryGetProperty("firstMissing", out JsonElement missing) && missing.GetProperty("verdict").GetString() == "Missing" &&
            missing.GetProperty("before").ValueKind == JsonValueKind.Object && missing.GetProperty("controlsMatched").GetInt32() == 2,
            "Automatic Missing disappeared behind lifecycle Unknown, later Drawn and Closed.");
        Require(root.GetProperty("verdictCounts").GetProperty("Missing").GetInt32() == 1 &&
            root.GetProperty("verdictCounts").GetProperty("Drawn").GetInt32() == 1,
            "Session verdict counts lost concrete evidence.");
        Require(s.Trace.Any(row => row.Contains("ToolbarProbed") && row.Contains("Missing")),
            "Verbose ToolbarProbed omitted the actual verdict and reason.");
    }

    private static void SourceAvailability()
    {
        using var s = new Session();
        Require(!s.Overlay.ToolbarFrameWaitAttached, "Unshown overlay acquired a presentation source.");
        Field("_handle").SetValue(s.Overlay, new IntPtr(1));
        try
        {
            Trace(s.Overlay, "SourceInitialized");
            Require(s.Overlay.ToolbarFrameWaitAttached, "Ready before source availability never attached Rendering.");
            Trace(s.Overlay, "Loaded");
            Require(s.Overlay.ToolbarFrameWaitAttached && Timer(s.Overlay), "Waiting phase lost subscription or deadline.");
        }
        finally { Field("_handle").SetValue(s.Overlay, IntPtr.Zero); }
        s.Overlay.Cancel();
        Require(!s.Overlay.ToolbarFrameWaitAttached && !Timer(s.Overlay), "Close leaked the frame observer or timer.");
    }

    private static void QueuedFrameRestart()
    {
        using var s = new Session();
        Field("_handle").SetValue(s.Overlay, new IntPtr(1));
        try
        {
            Trace(s.Overlay, "SourceInitialized");
            ThreeFrames(s.Overlay);
            s.Overlay.Toolbar.Opacity = .8;
            Trace(s.Overlay, "ToolChanged");
            Require(s.Overlay.ToolbarFrameWaitAttached && Timer(s.Overlay), "Changed key after frame three left neither observer nor deadline.");
            Invoke(s.Overlay, "DetachToolbarWait", false);
            Drain();
            Require(s.Requests.Count == 0, "Stale queued dispatch ran after restarting the wait.");
            Trace(s.Overlay, "Loaded");
            Frames(s.Overlay); Drain();
            Require(s.Requests.Count == 1, "Restarted wait never dispatched a fresh request.");
        }
        finally { Field("_handle").SetValue(s.Overlay, IntPtr.Zero); }
    }

    private static void DuringPreparation(Session s, Action change)
    {
        s.BeforeReference = () =>
        {
            s.BeforeReference = null;
            var frame = new DispatcherFrame();
            s.Overlay.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                Require(Field("_toolbarProbePhase").GetValue(s.Overlay)!.ToString() == "Preparing",
                    "The controlled Background change must occur after dispatch while Preparing.");
                change(); frame.Continue = false;
            }));
            Dispatcher.PushFrame(frame);
        };
    }

    private static void PreparingLatestChange()
    {
        foreach (Key[] changes in new[] { new[] { Key.R }, new[] { Key.R, Key.E, Key.A } })
        {
            using var s = new Session();
            DuringPreparation(s, () => { foreach (Key key in changes) s.Overlay.HandleSessionKey(key); });
            Frames(s.Overlay);
            Require(s.Requests.Count == 0, "Stale preparation must not capture changed pixels.");
            Frames(s.Overlay); Drain();
            Require(s.Requests.Count == 1 && s.CapturedTools[0] == s.Overlay.Editor.Tool,
                "The latest Ready tool change during Preparing must capture once without another external trace.");
            Frames(s.Overlay); Drain();
            Require(s.Requests.Count == 1, "Pending changes must coalesce and must not create a retry loop.");
            using JsonDocument json = s.Close();
            Require(json.RootElement.GetProperty("lastProbe").GetProperty("verdict").GetString() == "Drawn" &&
                json.RootElement.GetProperty("verdictCounts").GetProperty("Unknown").GetInt32() == 1 &&
                json.RootElement.GetProperty("completed").GetInt32() == 1 &&
                s.Trace.Any(row => row.Contains("\"reason\":\"ReferenceInvalid\"")),
                "Old preparation must remain Unknown while the fresh capture reaches the terminal summary.");
        }
    }

    private static void PreparingClose()
    {
        using var s = new Session();
        DuringPreparation(s, () => { s.Overlay.HandleSessionKey(Key.R); s.Overlay.Cancel(); });
        Frames(s.Overlay); Frames(s.Overlay);
        using JsonDocument json = s.Close();
        Require(s.Requests.Count == 0 && !Timer(s.Overlay) && !s.Overlay.ToolbarFrameWaitAttached &&
            json.RootElement.GetProperty("lastProbe").GetProperty("reason").GetString() == "Closed",
            "Close must discard pending automatic work and ignore the late preparation completion.");
    }

    private static void PreparingManualPriority()
    {
        using var s = new Session(); s.Next = Verdict.Missing;
        DuringPreparation(s, () => { s.Overlay.HandleSessionKey(Key.R); Mark(s.Overlay); });
        Frames(s.Overlay); Frames(s.Overlay); Drain();
        Require(s.Requests.Count == 1, "The manual mark must own the next request without an automatic duplicate.");
        using JsonDocument json = s.Close();
        JsonElement root = json.RootElement, mark = root.GetProperty("marks")[0];
        Require(mark.GetProperty("seq").GetInt64() == s.Requests[0].Sequence &&
            mark.GetProperty("result").GetProperty("verdict").GetString() == "Missing" &&
            root.GetProperty("firstMarkedNonDrawn").GetProperty("verdict").GetString() == "Missing",
            "Pending automatic work must not take the mark sequence or its first concrete failure.");
    }

    private static void PendingRequestLimit()
    {
        using var s = new Session(); Frames(s.Overlay);
        foreach (Key key in new[] { Key.R, Key.E, Key.A, Key.P }) { s.Overlay.HandleSessionKey(key); Frames(s.Overlay); }
        Require(s.Requests.Count == 5, "Request-limit setup must complete five automatic captures.");
        s.Overlay.HandleSessionKey(Key.T);
        DuringPreparation(s, () => s.Overlay.HandleSessionKey(Key.H));
        Frames(s.Overlay); Frames(s.Overlay); Drain();
        Require(s.Requests.Count == 5, "A stale sixth automatic request must not grant a seventh request.");
        Mark(s.Overlay); Frames(s.Overlay); Drain();
        Require(s.Requests.Count == 6, "Manual capture must remain available after the automatic limit.");
        using JsonDocument json = s.Close();
        Require(json.RootElement.GetProperty("autoSuppressed").GetInt32() == 1,
            "The pending automatic request must observe the existing six-request cap exactly once.");
    }

    private static void PendingDeadline()
    {
        using var s = new Session();
        var pending = new TaskCompletionSource<Result>(); s.Capture = _ => pending.Task;
        Frames(s.Overlay); Require(s.Requests.Count == 1, "Deadline setup must enter capture.");
        s.Overlay.HandleSessionKey(Key.R); s.Overlay.HandleSessionKey(Key.E);
        s.Overlay.ExpireToolbarProbe(); s.Capture = null;
        Frames(s.Overlay); Drain();
        Require(s.Requests.Count == 2, "Deadline must drain a changed pending state once.");
        pending.SetResult(new(s.Requests[0].Sequence, Verdict.Missing, Reason.None)); Drain();
        using JsonDocument json = s.Close();
        Require(json.RootElement.GetProperty("lastProbe").GetProperty("verdict").GetString() == "Drawn" &&
            json.RootElement.GetProperty("verdictCounts").GetProperty("Missing").GetInt32() == 0,
            "A late old capture must not overwrite the fresh terminal result.");
    }

    private static void HoverAndFocusDoNotRetry()
    {
        foreach (string flag in new[] { "IsKeyboardFocusWithinCache", "IsMouseOverCache" })
        {
            using var s = new Session();
            MethodInfo writeFlag = typeof(UIElement).GetMethod("WriteFlag", BindingFlags.Instance | BindingFlags.NonPublic)!;
            object value = Enum.Parse(writeFlag.GetParameters()[0].ParameterType, flag);
            DuringPreparation(s, () =>
            {
                writeFlag.Invoke(s.Overlay.Toolbar, new[] { value, (object)true });
                Trace(s.Overlay, "Activated");
            });
            Frames(s.Overlay); Frames(s.Overlay); Drain();
            Require(flag == "IsMouseOverCache" ? s.Overlay.Toolbar.IsMouseOver : s.Overlay.Toolbar.IsKeyboardFocusWithin,
                "The offscreen appearance simulation must change the observed WPF property.");
            Require(s.Requests.Count == 0, "Hover/focus-only invalidation must not create an automatic retry.");
            s.Overlay.HandleSessionKey(Key.R); Frames(s.Overlay); Drain();
            Require(s.Requests.Count == 1, "A later real tool change must still capture.");
            using JsonDocument json = s.Close();
            Require(json.RootElement.GetProperty("completed").GetInt32() == 1, "The fresh appearance result must finish.");
        }
    }

    private static void Mark(RegionOverlay overlay) => DiagnosticSnapshotCommand.Execute(null, overlay);
    private static void Trace(RegionOverlay overlay, string reason) => Invoke(overlay, "TraceLiveOnly", Enum.Parse(typeof(RegionOverlay).GetNestedType("OverlayEvent", BindingFlags.NonPublic)!, reason), null, 0, false);
    private static bool Timer(RegionOverlay overlay) => ((DispatcherTimer?)Field("_toolbarProbeTimer").GetValue(overlay))?.IsEnabled == true;
    private static FieldInfo Field(string name) => typeof(RegionOverlay).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static void Invoke(RegionOverlay overlay, string method, params object?[] args) =>
        typeof(RegionOverlay).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(overlay, args);
    private static void ThreeFrames(RegionOverlay overlay)
    {
        foreach (int ms in new[] { 16, 32, 48 })
            Invoke(overlay, "OnToolbarComposition", null, Activator.CreateInstance(typeof(RenderingEventArgs),
                BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { TimeSpan.FromMilliseconds(ms) }, null));
    }
    private static void Frames(RegionOverlay overlay) { ThreeFrames(overlay); Drain(); }
    private static void Drain()
    {
        for (int i = 0; i < 4; i++)
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame); Thread.Sleep(1);
        }
    }
    private static void Require(bool condition, string message) { if (!condition) throw new SelfCheckFailure(message); }
}
