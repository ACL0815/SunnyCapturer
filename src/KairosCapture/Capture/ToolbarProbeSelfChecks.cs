using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;
using System.Windows;
using Canvas = System.Windows.Controls.Canvas;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Drawing = System.Drawing;
using static KairosCapture.Capture.RegionOverlay;
using static KairosCapture.Capture.ToolbarScreenProbe;

namespace KairosCapture.Capture;

internal static class ToolbarProbeSelfChecks
{
    internal static void Run()
    {
        ToolbarProbeRegressionChecks.Run();
        Classifier(); Mapping(); CaptureLifetime(); OverlayLifetime(); DeadlineAndClose(); Retention();
    }
    private static void Require(bool value, string message) { if (!value) throw new SelfCheckFailure(message); }
    internal static Pixels Solid(int width, int height, byte b, byte g, byte r) => new(width, height,
        Enumerable.Range(0, width * height).SelectMany(_ => new[] { b, g, r, (byte)255 }).ToImmutableArray());
    internal static NativeFacts Facts() => new(new(
        new(ObservationStatus.Known, -1600, -900, 1024, 768), new(ObservationStatus.Known, 0, 0, 1024, 768),
        new(ObservationStatus.Known, -1600, -900, 1024, 768), new(ObservationStatus.Known, 1), new(ObservationStatus.Known, 0),
        new(ObservationStatus.Known, 96), ObservationStatus.Known, 0,
        ImmutableArray.Create(new MonitorObservation(0, true, new(ObservationStatus.Known, -1600, -900, 1024, 768),
            new(ObservationStatus.Known, -1600, -900, 1024, 768), new(ObservationStatus.Known, 96), new(ObservationStatus.Known, 96))),
        new(ObservationStatus.Known, 2), new(ObservationStatus.Known, 2), new(ObservationStatus.Known, 1)),
        new(ObservationStatus.Known, 0), new(ObservationStatus.Known, 1), new(ObservationStatus.Known, 0),
        new(ObservationStatus.Known, 0), new(ObservationStatus.Known, 0));
    internal static Request Fixture(long sequence = 1) => new(sequence, 0, new IntPtr(1), new(-1600, -900, 1024, 768),
        new(-1500, -800, 40, 20), Solid(40, 20, 120, 160, 180), Solid(40, 20, 30, 40, 50),
        Enumerable.Repeat((byte)1, 800).ToImmutableArray(), ImmutableArray.Create(
            new Control(new(-1400, -700, 3, 3), Solid(3, 3, 118, 181, 211)),
            new Control(new(-1300, -700, 3, 3), Solid(3, 3, 118, 181, 211))), DeadlineAfter(60000));
    private static Request Fixture(long sequence, RegionOverlay overlay) => Fixture(sequence) with
    {
        Revision = (long)typeof(RegionOverlay).GetField("_visualRevision", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(overlay)!
    };
    private static Observation Observation(Request request, Pixels? screen = null) => new(screen ?? request.Present,
        request.Controls.Select(c => c.Expected).ToImmutableArray(), Facts(), Facts(), 0, 1);
    private static void Classifier()
    {
        Request r = Fixture();
        Require(Classify(r, Observation(r)).Drawn == true, "Present template must give Drawn.");
        Require(Classify(r, Observation(r, r.Absent)).Drawn == false, "Dimmed absence with two current-overlay controls must give Missing.");
        Pixels undimmed = Solid(40, 20, 200, 220, 240);
        Require(Classify(r, Observation(r, undimmed)).Verdict == Verdict.Ambiguous, "Background difference alone cannot establish Drawn.");
        Require(Classify(r with { Present = r.Absent }, Observation(r, r.Absent)).Reason == Reason.LowContrast, "Indistinguishable hypotheses must be ambiguous.");
        byte[] mixed = r.Present.Bgra.ToArray();
        r.Absent.Bgra.CopyTo(0, mixed, 0, mixed.Length / 2);
        Require(Classify(r, Observation(r, new(40, 20, mixed.ToImmutableArray()))).Verdict == Verdict.Ambiguous, "Mixed evidence must stay ambiguous.");
        Require(Classify(r, Observation(r, Solid(40, 20, 0, 0, 0))).Reason == Reason.BlackCapture, "Black captures cannot establish absence.");
        Require(Classify(r, Observation(r) with { CaptureCode = 5 }).Reason == Reason.CaptureFailed, "Capture errors must survive classification.");
        Require(Classify(r, Observation(r) with { Before = Facts() with { Cloaked = new(ObservationStatus.NativeFailure, Code: -5) } }).Reason == Reason.NativeFailure,
            "Failed cloak query must never default to uncloaked.");
        Require(Classify(r, Observation(r) with { After = Facts() with { Occluded = new(ObservationStatus.Known, 1) } }).Reason == Reason.Occluded,
            "Occluded pixels must not establish Missing.");
        Require(Classify(r, Observation(r) with { After = Facts() with { Topmost = new(ObservationStatus.Known, 0) } }).Reason == Reason.NativeChanged,
            "Native changes across capture must invalidate evidence.");
        Require(Classify(r with { Controls = ImmutableArray<Control>.Empty }, Observation(r, r.Absent)).Reason == Reason.NoControls,
            "Absent-looking pixels require independent capture controls.");
        Require(Classify(r, Observation(r, r.Absent) with { Controls = ImmutableArray.Create(Solid(3, 3, 0, 0, 0)) }).Reason == Reason.ControlsMismatch,
            "Missing controls cannot establish absence.");
        Require(ToolbarProbeReference.Dim(255, 9) == 110 && ToolbarProbeReference.Dim(0, 19) == 11, "Absence must apply alpha 150 RGB 9,14,19.");
        var monitors = ImmutableArray.Create(
            Facts().Geometry.Monitors[0] with { Bounds = new(ObservationStatus.Known, -1600, -900, 120, 768) },
            Facts().Geometry.Monitors[0] with { Index = 1, Bounds = new(ObservationStatus.Known, -1480, -900, 904, 768),
                DpiX = new(ObservationStatus.Known, 144), DpiY = new(ObservationStatus.Known, 144) });
        var mixedDpi = Facts() with { Geometry = Facts().Geometry with { Monitors = monitors } };
        Require(Classify(r, Observation(r) with { Before = mixedDpi, After = mixedDpi }).Reason == Reason.Dpi,
            "A sample crossing mixed-DPI monitors must explicitly remain Unknown.");
    }
    private static void Mapping()
    {
        var measured = MapToScreen(new(ObservationStatus.Known, 0, 0, 100, 20), DiagnosticMatrix.Known(new Matrix(2d / 3, 0, 0, 2d / 3, 100, 200)),
            DiagnosticMatrix.Known(new Matrix(1.5, 0, 0, 1.5, 0, 0)), new(ObservationStatus.Known, -1600, -900, 1024, 768));
        Require(measured.X == -1450 && measured.Y == -600 && measured.Width == 100 && measured.Height == 20,
            "Measured transforms must preserve physical negative origins at 150 percent DPI.");
        Require(RoundOut(new(ObservationStatus.Known, -10.6, -2.2, 20.3, 9.6)) == new Drawing.Rectangle(-11, -3, 21, 11), "Physical extents must round outward.");
        Require(!Covered(new(-600, -200, 100, 100), Facts().Geometry.Monitors), "Virtual desktop bounding boxes cannot establish monitor coverage.");
        var unavailable = MapToScreen(new(ObservationStatus.Known, 0, 0, 10, 10), new(ObservationStatus.TransformFailure),
            DiagnosticMatrix.Known(Matrix.Identity), Facts().Geometry.ClientScreen);
        Require(unavailable.Status == ObservationStatus.TransformFailure, "Invalid transforms cannot produce screen evidence.");
    }
    private static void CaptureLifetime()
    {
        using var entered = new ManualResetEventSlim(); using var release = new ManualResetEventSlim();
        int calls = 0, active = 0, max = 0;
        var queue = new CaptureQueue(request =>
        {
            int concurrent = Interlocked.Increment(ref active); max = Math.Max(max, concurrent);
            Interlocked.Increment(ref calls); entered.Set();
            if (request.Sequence == 1) release.Wait(TimeSpan.FromSeconds(5));
            Interlocked.Decrement(ref active);
            return Unknown(request.Sequence, Reason.CaptureFailed);
        });
        Task<Result> first = queue.Submit(Fixture());
        Require(entered.Wait(TimeSpan.FromSeconds(2)), "Blocked capture never entered.");
        Task<Result> replaced = queue.Submit(Fixture(2));
        Task<Result> latest = queue.Submit(Fixture(3));
        Require(replaced.Result.Reason == Reason.Superseded && calls == 1 && !latest.IsCompleted,
            "Native capture must retain its slot while blocked; only latest queued work survives.");
        release.Set();
        Require(Task.WaitAll(new Task[] { first, latest }, 3000) && calls == 2 && max == 1, "Capture queue exceeded single native flight.");
    }
    private sealed class KeySource : PresentationSource
    {
        public override Visual RootVisual { get; set; } = null!;
        public override bool IsDisposed => false;
        protected override CompositionTarget GetCompositionTargetCore() => null!;
    }
    private static bool Mark(RegionOverlay overlay)
    {
        var args = new KeyEventArgs(Keyboard.PrimaryDevice, new KeySource(), 0, Key.F12) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
        overlay.RaiseEvent(args); return args.Handled;
    }
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }
    private static BitmapSource Background()
    {
        var source = BitmapSource.Create(1024, 768, 96, 96, PixelFormats.Bgra32, null,
            new byte[1024 * 768 * 4], 1024 * 4); source.Freeze(); return source;
    }
    private static void Layout(RegionOverlay overlay)
    {
        overlay.PreviewRoot.Measure(new(1024, 768)); overlay.PreviewRoot.Arrange(new Rect(0, 0, 1024, 768)); overlay.PreviewRoot.UpdateLayout();
    }
    private static void Frames(RegionOverlay overlay)
    {
        overlay.ObserveCompositionFrame(TimeSpan.FromMilliseconds(16)); overlay.ObserveCompositionFrame(TimeSpan.FromMilliseconds(32));
        overlay.ObserveCompositionFrame(TimeSpan.FromMilliseconds(48));
        Pump();
    }
    private static void OverlayLifetime()
    {
        foreach (bool enabled in new[] { false, true })
        {
            var lines = new List<string>(); var requests = new List<Request>(); var pending = new List<TaskCompletionSource<Result>>();
            int writerThread = 0, uiThread = Environment.CurrentManagedThreadId;
            RegionOverlay? overlay = null;
            overlay = new RegionOverlay(Background(), new(-1600, -900, 1024, 768), settings: new() { OverlayDiagnosticsEnabled = enabled },
                logState: _ => { }, readDiagnosticModifiers: () => ModifierKeys.Control | ModifierKeys.Shift,
                appendTraceSnapshot: _ => new(LogWriteStatus.Written), readNativeSnapshot: _ => Facts().Geometry,
                appendSessionSummary: row => { writerThread = Environment.CurrentManagedThreadId; lines.Add(row); return new(LogWriteStatus.Written); },
                runToolbarProbe: request => { requests.Add(request); var tcs = new TaskCompletionSource<Result>(TaskCreationOptions.RunContinuationsAsynchronously); pending.Add(tcs); return tcs.Task; },
                createToolbarReference: sequence => Fixture(sequence, overlay!));
            overlay.SetRegion(new(100, 100, 300, 200)); Layout(overlay);
            Require(Mark(overlay) == enabled, "Manual probe must keep the real keyboard adapter's enabled gate.");
            overlay.ObserveCompositionFrame(TimeSpan.FromMilliseconds(16)); overlay.ObserveCompositionFrame(TimeSpan.FromMilliseconds(16));
            overlay.ObserveCompositionFrame(TimeSpan.FromMilliseconds(32));
            Require(requests.Count == 0, "Duplicate composition timestamps must not dispatch early.");
            overlay.ObserveCompositionFrame(TimeSpan.FromMilliseconds(48));
            Pump();
            if (!enabled)
            {
                overlay.Cancel(); Require(!overlay.ToolbarFrameWaitAttached && overlay.SummaryWrite == null && lines.Count == 0 &&
                    new[] { "_toolbarSession", "_toolbarProbeTimer", "_activeProbeEvidence", "_missingRepeatOriginalRequest", "_missingRepeatKey" }
                        .All(name => typeof(RegionOverlay).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(overlay) == null),
                    "Diagnostics off must add no capture, timer, evidence, retained repeat reference, subscription, or summary writer work."); continue;
            }
            Require(requests.Count == 1 && !overlay.ToolbarFrameWaitAttached, "Three distinct frames must dispatch once and detach Rendering.");
            overlay.Toolbar.Opacity = .75;
            Canvas.SetLeft(overlay.Toolbar, Canvas.GetLeft(overlay.Toolbar) + 1);
            pending[0].SetResult(Classify(requests[0], Observation(requests[0])));
            for (int i = 0; i < 30 && requests.Count == 1; i++) { Pump(); Thread.Sleep(1); }
            Mark(overlay); Frames(overlay);
            Require(requests.Count == 2, "Manual mark must issue a fresh probe.");
            pending[1].SetResult(Classify(requests[1], Observation(requests[1], requests[1].Absent)));
            for (int i = 0; i < 30; i++) { Pump(); Thread.Sleep(1); }
            overlay.SetRegion(new(110, 100, 300, 200)); Layout(overlay); Frames(overlay);
            Require(requests.Count == 3, "A later Ready change must issue a fresh automatic capture.");
            pending[2].SetResult(Classify(requests[2], Observation(requests[2])));
            for (int i = 0; i < 30; i++) { Pump(); Thread.Sleep(1); }
            Mark(overlay); Frames(overlay);
            Require(requests.Count == 4, "Close test needs in-flight capture.");
            overlay.HandlePointerDown(new(200, 180), 1, false);
            overlay.Cancel(); overlay.Cancel(); overlay.Close();
            Require(overlay.SummaryWrite!.Wait(3000) && lines.Count == 1 && writerThread != uiThread,
                "Terminal summary must queue exactly once and write outside the UI thread.");
            string line = lines[0];
            using JsonDocument json = JsonDocument.Parse(line);
            var root = json.RootElement;
            Require(root.GetProperty("lastReady").GetProperty("Visibility").GetString() == "Visible" &&
                root.GetProperty("lastReady").GetProperty("ActualWidth").GetDouble() > 0 && root.GetProperty("preCloseChrome").GetString() == "Dragging" &&
                root.GetProperty("terminalChrome").GetString() == "Closed", "Ready to Dragging to Close must preserve Ready metrics and distinct terminal state.");
            Require(root.GetProperty("stale").GetInt32() >= 1, "Layout and appearance changes without revision must invalidate the result.");
            Require(root.GetProperty("firstMarkedNonDrawn").GetProperty("verdict").GetString() == "Missing" &&
                root.GetProperty("marks").GetArrayLength() == 3 &&
                root.GetProperty("marks").EnumerateArray().Any(m => m.GetProperty("result").GetProperty("verdict").GetString() == "Missing"),
                "Marked failure must survive later automatic success with its sequence and UTC.");
            Console.WriteLine("Toolbar summary characters=" + line.Length);
            Require(System.Text.Encoding.UTF8.GetByteCount(line) <= 64 * 1024 && !line.Contains("\"Bgra\"") && !line.Contains("HWND"), "Summary must remain bounded and pixel-free.");
            pending[3].SetResult(Classify(requests[3], Observation(requests[3])));
            for (int i = 0; i < 10; i++) { Pump(); Thread.Sleep(1); }
            Require(lines.Count == 1 && !overlay.ToolbarFrameWaitAttached, "Late capture completion cannot republish after close.");
        }
        var noFrames = new RegionOverlay(Background(), new(-1600, -900, 1024, 768), settings: new() { OverlayDiagnosticsEnabled = true },
            appendTraceSnapshot: _ => new(LogWriteStatus.Written), readNativeSnapshot: _ => Facts().Geometry,
            appendSessionSummary: _ => new(LogWriteStatus.Suppressed), createToolbarReference: sequence => Fixture(sequence),
            runToolbarProbe: _ => throw new SelfCheckFailure("No-frame path dispatched capture."));
        noFrames.SetRegion(new(100, 100, 200, 100)); noFrames.ExpireToolbarProbe(); noFrames.Cancel();
        Require(noFrames.SummaryWrite!.Result.Status == LogWriteStatus.Suppressed, "Writer suppression must remain observable.");
        var failed = App.QueueOverlaySession("{}", _ => new(LogWriteStatus.Failed, 5)).Result;
        Require(failed.Status == LogWriteStatus.Failed && failed.Code == 5 && App.SessionWriteFailures > 0, "Actual writer failure must be observable.");
    }
    private static void DeadlineAndClose()
    {
        foreach (bool timeout in new[] { false, true })
        {
            string? summary = null;
            var pending = new TaskCompletionSource<Result>(TaskCreationOptions.RunContinuationsAsynchronously);
            int starts = 0;
            RegionOverlay? overlay = null;
            overlay = new RegionOverlay(Background(), new(-1600, -900, 1024, 768), settings: new() { OverlayDiagnosticsEnabled = true },
                appendTraceSnapshot: _ => new(LogWriteStatus.Written), readNativeSnapshot: _ => Facts().Geometry,
                appendSessionSummary: row => { summary = row; return new(LogWriteStatus.Written); },
                createToolbarReference: sequence => Fixture(sequence, overlay!), runToolbarProbe: _ => { starts++; return pending.Task; });
            overlay.SetRegion(new(100, 100, 300, 200)); Layout(overlay); Frames(overlay);
            Require(starts == 1, "Blocked-capture check must enter capture.");
            if (timeout) overlay.ExpireToolbarProbe();
            overlay.Cancel();
            Require(overlay.SummaryWrite!.Wait(3000) && !pending.Task.IsCompleted, "Close must finish and queue its summary without waiting for native capture.");
            using JsonDocument json = JsonDocument.Parse(summary!);
            Require(json.RootElement.GetProperty("lastProbe").GetProperty("reason").GetString() == (timeout ? "Deadline" : "Closed"),
                "Timeout and close must keep distinct outcomes. timeout=" + timeout + " actual=" + json.RootElement.GetProperty("lastProbe").GetProperty("reason").GetString());
            Require(json.RootElement.GetProperty("abandonedAtClose").GetInt32() == (timeout ? 0 : 1), "Close must count abandoned captures once.");
            string frozen = summary!;
            pending.SetResult(new(1, Verdict.Drawn, Reason.None));
            for (int i = 0; i < 10; i++) { Pump(); Thread.Sleep(1); }
            Require(summary == frozen && !overlay.ToolbarFrameWaitAttached, "Late completion after deadline or close cannot rewrite terminal evidence.");
        }
        string? noFramesSummary = null;
        var noFrames = new RegionOverlay(Background(), new(-1600, -900, 1024, 768), settings: new() { OverlayDiagnosticsEnabled = true },
            appendTraceSnapshot: _ => new(LogWriteStatus.Written), readNativeSnapshot: _ => Facts().Geometry,
            appendSessionSummary: row => { noFramesSummary = row; return new(LogWriteStatus.Written); },
            createToolbarReference: sequence => Fixture(sequence), runToolbarProbe: _ => throw new SelfCheckFailure("No-frame deadline dispatched capture."));
        noFrames.SetRegion(new(100, 100, 300, 200)); noFrames.ExpireToolbarProbe(); noFrames.Cancel(); noFrames.SummaryWrite!.Wait();
        using (JsonDocument json = JsonDocument.Parse(noFramesSummary!))
            Require(json.RootElement.GetProperty("lastProbe").GetProperty("reason").GetString() == "NoFrames", "No-frame deadline must survive close.");
        string? neverReadySummary = null;
        var neverReady = new RegionOverlay(Background(), new(-1600, -900, 1024, 768), settings: new() { OverlayDiagnosticsEnabled = true },
            appendTraceSnapshot: _ => new(LogWriteStatus.Written), readNativeSnapshot: _ => Facts().Geometry,
            appendSessionSummary: row => { neverReadySummary = row; return new(LogWriteStatus.Written); });
        neverReady.Cancel(); neverReady.SummaryWrite!.Wait();
        using (JsonDocument json = JsonDocument.Parse(neverReadySummary!))
            Require(json.RootElement.GetProperty("lastReady").ValueKind == JsonValueKind.Null &&
                json.RootElement.GetProperty("nativeAtEnd").GetProperty("Monitors").GetArrayLength() == 1 &&
                json.RootElement.GetProperty("lastProbe").GetProperty("reason").GetString() == "NeverReady",
                "Never-Ready sessions must still preserve monitor/DPI status and an explicit unknown reason.");
    }
    private static void Retention()
    {
        string directory = Path.Combine(Path.GetTempPath(), "toolbar-retention-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            Require(App.AppendOverlaySession(directory, "{\"session\":1}").Status == LogWriteStatus.Written, "Session write failed.");
            string path = Path.Combine(directory, "overlay-sessions.log"), before = File.ReadAllText(path);
            string verbose = "{\"padding\":\"" + new string('v', 1024 * 1024) + "\"}";
            for (int i = 0; i < 20; i++) Require(App.AppendOverlayTraceSnapshot(directory, ImmutableArray.Create(verbose)).Status == LogWriteStatus.Written, "Verbose rotation failed.");
            Require(File.ReadAllText(path) == before, "Verbose rotation must never evict summary evidence.");
            string row = "{\"padding\":\"" + new string('s', 10000) + "\"}";
            for (int i = 0; i <= App.OverlaySessionLogLimit / System.Text.Encoding.UTF8.GetByteCount(row); i++)
                Require(App.AppendOverlaySession(directory, row).Status == LogWriteStatus.Written, "Independent summary rotation failed.");
            Require(File.Exists(path + ".previous"), "Summary must have independent rotation.");
            foreach (string segment in new[] { path, path + ".previous" })
            {
                Require(new FileInfo(segment).Length <= App.OverlaySessionLogLimit, "Summary exceeded retention segment bound.");
                foreach (string line in File.ReadLines(segment)) using (JsonDocument.Parse(line)) { }
            }
            Require(App.AppendOverlaySession(directory, "{}\n{}").Status == LogWriteStatus.Failed &&
                App.TryLogOverlaySession("{}").Status == LogWriteStatus.Suppressed, "Privacy guard and diagnostic-mode suppression must apply to summaries.");
        }
        finally { Directory.Delete(directory, true); }
    }
}
