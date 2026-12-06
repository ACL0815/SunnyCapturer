using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using KairosCapture;
using KairosCapture.Capture;
using Drawing = System.Drawing;
using static KairosCapture.Capture.ToolbarScreenProbe;

internal static class Program
{
    private static readonly Dictionary<string, object?> Evidence = new();
    private static IntPtr ExpectedForeground;
    private static string[] ExpectedProducts = Array.Empty<string>();
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length != 2 || args[0] != "--owned-synthetic-only") return 2;
        string output = Path.GetFullPath(args[1]); Directory.CreateDirectory(output);
        Window? host = null, occluder = null;
        RegionOverlay? overlay = null;
        IntPtr foreground = GetForegroundWindow();
        string[] processes = ProductIdentities();
        ExpectedForeground = foreground; ExpectedProducts = processes;
        int exit = 1;
        Evidence["startedUtc"] = DateTimeOffset.UtcNow;
        using (var process = Process.GetCurrentProcess()) Evidence["fixtureIdentity"] = new { process.Id, startUtc = process.StartTime.ToUniversalTime(), path = process.MainModule!.FileName };
        Evidence["productProcessesBefore"] = processes;
        Evidence["productAssemblySha256"] = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(typeof(App).Assembly.Location)));
        Evidence["limitations"] = new[] { "No RegionOverlay HWND, native input, global hotkey, tray, clipboard, save, settings, or ordinary app startup.",
            "One monitor at the observed DPI. Mixed DPI, HDR, hardware compositor variants and the original incident remain unverified.",
            "Reference timings include prepare, three Scene RTBs, assemble and validity callbacks. The large Scene uses a small safe viewport and is only a component measurement. It is not full native desktop integration or a latency guarantee." };
        try
        {
            IntPtr input = OpenInputDesktop(0, false, 1);
            Require(input != IntPtr.Zero, "Input desktop is inaccessible.");
            try
            {
                string thread = Name(GetThreadDesktop(GetCurrentThreadId()));
                Require(Environment.UserInteractive && Process.GetCurrentProcess().SessionId > 0 && Name(GetProcessWindowStation()) == "WinSta0" &&
                    thread == Name(input), "Safe interactive desktop preflight failed.");
                Evidence["inputDesktop"] = Name(input);
            }
            finally { CloseDesktop(input); }
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            foreach (string resource in new[] { "Theme.xaml", "Icons.xaml", "Glass.xaml" })
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/KairosCapture;component/" + resource) });
            Drawing.Rectangle work = System.Windows.Forms.Screen.PrimaryScreen!.WorkingArea;
            int width = Math.Min(1024, work.Width - 64), height = Math.Min(640, work.Height - 64);
            Require(width >= 800 && height >= 540, "Insufficient room for the baseline host.");
            var bounds = new Drawing.Rectangle(work.Left + 24, work.Top + 24, width, height);
            BitmapSource frozen = Pattern(width, height);
            long setupStarted = Stopwatch.GetTimestamp();
            host = SafeHost(bounds, new Image { Source = frozen, Stretch = Stretch.Fill });
            IntPtr handle = new WindowInteropHelper(host).Handle;
            Require(GetForegroundWindow() == foreground, "Foreground changed while opening owned host.");
            overlay = NewOverlay(frozen, bounds);
            var visual = (FrameworkElement)overlay.Content;
            overlay.Content = null; host.Content = visual; host.UpdateLayout(); Pump();
            Require(new WindowInteropHelper(overlay).Handle == IntPtr.Zero, "Product overlay must never create an HWND.");
            overlay.HandlePointerDown(new Point(140, 120), 1, false);
            overlay.HandlePointerMove(new Point(width - 140, 370), MouseButtonState.Pressed);
            Pump();
            overlay.HandlePointerMove(new Point(width - 140, 370), MouseButtonState.Released);
            Pump();
            Require(overlay.ToolbarVisible && overlay.Selection == new Int32Rect(140, 120, width - 280, 250), "Baseline gesture did not settle.");
            Require(overlay.ToolbarBounds.X == Math.Clamp((double)width - 140 - overlay.ToolbarBounds.Width, 0,
                Math.Max(0, width - overlay.ToolbarBounds.Width)), "Native fixture must retain the clamped right-aligned toolbar.");
            var native = RegionOverlay.ReadNativeSnapshot(handle);
            DiagnosticGeometry(host, overlay, native, out RegionOverlay.DiagnosticRect toolbarScreen, out RegionOverlay.DiagnosticRect sceneScreen);
            Evidence["physicalBounds"] = bounds;
            Evidence["measuredToolbar"] = toolbarScreen;
            Evidence["toolbarActions"] = ActionLayout(overlay);
            Evidence["dpi"] = native.WindowDpi;
            Evidence["hostStyles"] = "0x" + GetWindowLongPtr(handle, -20).ToInt64().ToString("X");
            Evidence["initialHostAndLayoutMs"] = Stopwatch.GetElapsedTime(setupStarted).TotalMilliseconds;
            Evidence["completeCallbacks"] = CompleteCallbackMeasurement.Run(overlay, frozen, bounds, toolbarScreen, sceneScreen,
                handle, true, GuardSafety, report => Evidence["completeCallbacks"] = report);
            var samples = new List<object>();
            Request reference = BuildReference(overlay, frozen, bounds, toolbarScreen, sceneScreen, handle, samples);
            for (int i = 0; i < 5; i++) BuildReference(overlay, frozen, bounds, toolbarScreen, sceneScreen, handle, samples);
            Evidence["normalReferenceSamples"] = samples;
            var siteCosts = new List<double>();
            MethodInfo sites = typeof(ToolbarProbeReference).GetMethod("SampleSites", BindingFlags.Static | BindingFlags.NonPublic)!;
            for (int i = 0; i < 5; i++)
            {
                long begun = Stopwatch.GetTimestamp();
                sites.Invoke(null, new object[] { overlay.Toolbar, ToolbarSurface(overlay), RoundOut(toolbarScreen) });
                siteCosts.Add(Stopwatch.GetElapsedTime(begun).TotalMilliseconds);
            }
            Evidence["siteSelectionProfileMs"] = siteCosts;
            Evidence["referenceCancellation"] = ReferenceCancellation(overlay, frozen, bounds, toolbarScreen, sceneScreen, handle);
            long start;
            Evidence["includedPixels"] = reference.Included.Count(v => v != 0);
            Evidence["referenceDiscriminativePixels"] = Enumerable.Range(0, reference.Included.Length).Count(i => reference.Included[i] != 0 &&
                Enumerable.Range(0, 3).Max(c => Math.Abs(reference.Present.Bgra[i * 4 + c] - reference.Absent.Bgra[i * 4 + c])) >= Separation);
            Require(reference.Controls.Length == 2, "Baseline gold handle controls are unavailable.");
            var results = new Dictionary<string, object>(); Evidence["scenarios"] = results;
            Result drawn = Capture(reference);
            results["drawn"] = Report(drawn);
            Require(drawn.Verdict == Verdict.Drawn, "Present baseline toolbar did not classify Drawn.");
            overlay.Toolbar.Opacity = 0; Pump();
            Result missing = Capture(reference with { Sequence = 2, DeadlineTicks = DeadlineAfter(1200) });
            results["missing"] = Report(missing);
            Require(missing.Verdict == Verdict.Missing, "Absent baseline toolbar with positive handles did not classify Missing.");
            overlay.Toolbar.Opacity = 1;
            overlay.Toolbar.Clip = new RectangleGeometry(new Rect(0, 0, overlay.Toolbar.ActualWidth / 2, overlay.Toolbar.ActualHeight)); Pump();
            Result ambiguous = Capture(reference with { Sequence = 3, DeadlineTicks = DeadlineAfter(1200) });
            results["ambiguous"] = Report(ambiguous);
            Require(ambiguous.Verdict == Verdict.Ambiguous, "Partial baseline toolbar must remain ambiguous.");
            overlay.Toolbar.Clip = null; Pump();
            var occlusion = new Drawing.Rectangle(reference.Area.X + reference.Area.Width / 2, reference.Area.Y + 8, 80, 30);
            occluder = SafeHost(occlusion, new Border { Background = Brushes.White }); Pump();
            Result occluded = Capture(reference with { Sequence = 4, DeadlineTicks = DeadlineAfter(1200) });
            results["occluded"] = Report(occluded);
            Require(occluded.Verdict == Verdict.Unknown && occluded.Reason == Reason.Occluded, "Owned click-through occluder must be detected despite hit-test transparency.");
            occluder.Close(); occluder = null;
            var appearanceSamples = new List<object>();
            ((Border)overlay.Toolbar).Child.Opacity = .5;
            Request appearance = BuildReference(overlay, frozen, bounds, toolbarScreen, sceneScreen, handle, appearanceSamples);
            Require(!ToolbarProbeReference.SameReference(reference, appearance), "Content-only appearance change escaped the split reference recheck.");
            ((Border)overlay.Toolbar).Child.Opacity = 1;
            Evidence["appearanceRecheck"] = new { changed = true, appearanceSamples };
            var closeTimes = new List<double>();
            for (int i = 0; i < 6; i++)
            {
                var closing = NewOverlay(frozen, bounds, true);
                closing.SetRegion(new(140, 120, width - 280, 250));
                closing.PreviewRoot.Measure(new(width, height)); closing.PreviewRoot.Arrange(new Rect(0, 0, width, height)); closing.PreviewRoot.UpdateLayout();
                start = Stopwatch.GetTimestamp(); closing.Cancel(); closeTimes.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
                Require(closing.SummaryWrite!.Wait(3000), "Owned summary writer did not drain.");
                Require(closing.SummaryWrite.Result.Status == RegionOverlay.LogWriteStatus.Suppressed, "Injected fixture summary sink must remain isolated.");
            }
            Evidence["closeColdMs"] = closeTimes[0]; Evidence["closeWarmMs"] = closeTimes.Skip(1).ToArray();
            Evidence["productionAdapter"] = CheckProductionAdapter(host, bounds, frozen);
            Evidence["largeSceneComponent"] = LargeSceneTimings(host, bounds);
            Require(GetForegroundWindow() == foreground && !host.IsActive && !overlay.IsActive && Mouse.Captured == null, "Fixture changed activation or input capture.");
            Require(ProductIdentities().SequenceEqual(processes), "Existing Kairos process identities changed.");
            Evidence["foregroundUnchanged"] = true; Evidence["productOverlayHwndCreated"] = false; Evidence["mouseCaptured"] = false;
            exit = 0;
        }
        catch (Exception error) { Evidence["error"] = error.ToString(); }
        finally
        {
            occluder?.Close(); host?.Close(); overlay?.Close();
            Evidence["productProcessesAfter"] = ProductIdentities();
            Evidence["foregroundUnchangedAtExit"] = GetForegroundWindow() == foreground;
            Evidence["exitCode"] = exit; Evidence["finishedUtc"] = DateTimeOffset.UtcNow;
            File.WriteAllText(Path.Combine(output, "result.json"), JsonSerializer.Serialize(Evidence, Json));
        }
        return exit;
    }

    private static Request BuildReference(RegionOverlay overlay, BitmapSource frozen, Drawing.Rectangle bounds,
        RegionOverlay.DiagnosticRect measured, RegionOverlay.DiagnosticRect scene, IntPtr handle, List<object> samples,
        bool compareFull = true)
    {
        var costs = new List<ToolbarProbeReference.CallbackCost>();
        long start = Stopwatch.GetTimestamp();
        Task<Request> task = ToolbarProbeReference.CreateAsync(1, 0, handle, bounds, overlay.Toolbar, ToolbarSurface(overlay), overlay.PreviewRoot,
            frozen, measured, scene, overlay.Selection, overlay.FrameHandles().Select(h => h.Center).ToImmutableArray(), recordCost: costs.Add);
        while (!task.IsCompleted && Stopwatch.GetElapsedTime(start).TotalSeconds < 10) Pump(1);
        Require(task.IsCompletedSuccessfully, "Split reference failed or exceeded the fixture deadline. " + task.Exception);
        Request result = task.GetAwaiter().GetResult();
        double wall = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        Task<Request> old = Round1Reference.CreateAsync(1, 0, handle, bounds, overlay.Toolbar, overlay.PreviewRoot,
            frozen, measured, scene, overlay.Selection, overlay.FrameHandles().Select(h => h.Center).ToImmutableArray());
        while (!old.IsCompleted) Pump(1);
        Require(ToolbarProbeReference.SameReference(result, old.GetAwaiter().GetResult()),
            "Exact round 1 reference parity failed for Present, Absent, Included, Area, Client or Controls.");
        int differentRgb = 0;
        double? baselineMs = null;
        if (compareFull)
        {
            start = Stopwatch.GetTimestamp();
            Request baseline = FullReferenceBaseline.Create(1, 0, handle, bounds, overlay.Toolbar, overlay.PreviewRoot,
                frozen, measured, scene, overlay.Selection, overlay.FrameHandles().Select(h => h.Center).ToImmutableArray());
            baselineMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            for (int i = 0; i < result.Included.Length; i++)
                if (result.Included[i] != 0 && Enumerable.Range(0, 3).Any(c => result.Present.Bgra[i * 4 + c] != baseline.Present.Bgra[i * 4 + c])) differentRgb++;
            Require(differentRgb == 0, "Sampled RGB differs from the frozen full-reference baseline.");
        }
        Require(costs.Count == 5 && costs.Count(c => c.RenderedPixels == 1024) == 3 && result.Included.Count(v => v != 0) <= 3072,
            "Split creation did not execute three independent Scene renders with bounded sparse inclusion.");
        samples.Add(new { costs, maxCallbackMs = costs.Max(c => c.Milliseconds), computeMs = costs.Sum(c => c.Milliseconds),
            wallMs = wall, baselineMs, differentRgb, included = result.Included.Count(v => v != 0),
            presentSha256 = Convert.ToHexString(SHA256.HashData(result.Present.Bgra.AsSpan())) });
        return result;
    }

    private static object ReferenceCancellation(RegionOverlay overlay, BitmapSource frozen, Drawing.Rectangle bounds,
        RegionOverlay.DiagnosticRect measured, RegionOverlay.DiagnosticRect scene, IntPtr handle)
    {
        var outcomes = new List<object>();
        foreach (bool beforePrepare in new[] { true, false })
        {
            bool current = !beforePrepare;
            var costs = new List<ToolbarProbeReference.CallbackCost>();
            Task<Request> task = ToolbarProbeReference.CreateAsync(1, 0, handle, bounds, overlay.Toolbar, ToolbarSurface(overlay), overlay.PreviewRoot,
                frozen, measured, scene, overlay.Selection, overlay.FrameHandles().Select(h => h.Center).ToImmutableArray(),
                isCurrent: () => current, recordCost: cost => { costs.Add(cost); if (cost.Stage == "prepare") current = false; });
            while (!task.IsCompleted) Pump(1);
            Require(task.IsCanceled && costs.All(c => c.RenderedPixels == 0) && costs.Last().Completed == false,
                "Stale or cancelled reference performed Scene rendering after its yield.");
            outcomes.Add(new { beforePrepare, cancelled = task.IsCanceled, costs });
        }
        return outcomes;
    }

    private static object CheckProductionAdapter(Window host, Drawing.Rectangle bounds, BitmapSource frozen)
    {
        string? row = null;
        int captures = 0;
        var overlay = new RegionOverlay(frozen, bounds, settings: new() { OverlayDiagnosticsEnabled = true }, logState: _ => { },
            appendTraceSnapshot: _ => new(RegionOverlay.LogWriteStatus.Suppressed),
            appendSessionSummary: line => { row = line; return new(RegionOverlay.LogWriteStatus.Suppressed); },
            runToolbarProbe: _ => { captures++; throw new InvalidOperationException("Unsupported unshown product mapping cannot capture."); });
        overlay.SetRegion(new(140, 120, bounds.Width - 280, 250));
        Require(!overlay.ToolbarFrameWaitAttached, "Ready-before-source unexpectedly attached.");
        var visual = (FrameworkElement)overlay.Content; overlay.Content = null; host.Content = visual; host.UpdateLayout();
        FieldInfo field = typeof(RegionOverlay).GetField("_handle", BindingFlags.Instance | BindingFlags.NonPublic)!;
        field.SetValue(overlay, new WindowInteropHelper(host).Handle);
        object reason = Enum.Parse(typeof(RegionOverlay).GetNestedType("OverlayEvent", BindingFlags.NonPublic)!, "SourceInitialized");
        typeof(RegionOverlay).GetMethod("TraceLiveOnly", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(overlay, new[] { reason, null, (object)0, false });
        Require(overlay.ToolbarFrameWaitAttached, "Source availability did not attach the actual Rendering event.");
        Pump(250);
        overlay.Cancel(); overlay.SummaryWrite!.Wait(3000);
        using JsonDocument summary = JsonDocument.Parse(row!);
        JsonElement root = summary.RootElement;
        Require(root.GetProperty("compositionCallbacksDuringWait").GetInt64() >= 3 && captures == 0 &&
            root.GetProperty("lastProbe").GetProperty("reason").GetString() == "ReferenceInvalid",
            "Real Rendering adapter or unsupported unshown mapping gate did not run as expected.");
        Require(!overlay.ToolbarFrameWaitAttached && new WindowInteropHelper(overlay).Handle == IntPtr.Zero,
            "Adapter test leaked Rendering or created a product HWND.");
        return new { actualRenderingCallbacks = root.GetProperty("compositionCallbacksDuringWait").GetInt64(),
            result = root.GetProperty("lastProbe").Clone(), referenceCallbacks = root.GetProperty("referenceCallbacks").Clone(),
            coverage = "Actual Rendering subscription and ReadDiagnosticSnapshot/CreateToolbarReferenceAsync reject an unshown RegionOverlay mapping. Successful product HWND mapping and activation remain unverified." };
    }

    private static object LargeSceneTimings(Window host, Drawing.Rectangle viewport)
    {
        var desktop = new Drawing.Rectangle(viewport.X, viewport.Y, 7680, 2160);
        BitmapSource frozen = Pattern(desktop.Width, desktop.Height);
        var overlay = NewOverlay(frozen, desktop);
        overlay.SetRegion(new(140, 120, 744, 250));
        var root = (FrameworkElement)overlay.Content; overlay.Content = null;
        var canvas = new Canvas { Width = viewport.Width, Height = viewport.Height, ClipToBounds = true };
        canvas.Children.Add(root); host.Content = canvas;
        root.Width = desktop.Width; root.Height = desktop.Height;
        host.UpdateLayout(); Pump();
        var area = new RegionOverlay.DiagnosticRect(RegionOverlay.ObservationStatus.Known,
            desktop.X + Canvas.GetLeft(overlay.Toolbar), desktop.Y + Canvas.GetTop(overlay.Toolbar), overlay.Toolbar.ActualWidth, overlay.Toolbar.ActualHeight);
        var scene = new RegionOverlay.DiagnosticRect(RegionOverlay.ObservationStatus.Known, desktop.X, desktop.Y, desktop.Width, desktop.Height);
        var samples = new List<object>();
        object? complete = null;
        Request? reference = null;
        try
        {
            complete = CompleteCallbackMeasurement.Run(overlay, frozen, desktop, area, scene, IntPtr.Zero, false,
                GuardSafety, report => Evidence["largeCompleteCallbacks"] = report);
            for (int i = 0; i < 6; i++) reference = BuildReference(overlay, frozen, desktop, area, scene, IntPtr.Zero, samples);
            Evidence["largeToolbarActions"] = ActionLayout(overlay);
            Require(reference!.Area.Width == (int)overlay.Toolbar.ActualWidth, "Large scene did not retain measured full toolbar area.");
        }
        finally { host.Content = null; overlay.Close(); }
        return new { sceneWidth = 7680, sceneHeight = 2160, viewport.Width, viewport.Height, samples, completeCallbacks = complete,
            nativeIntegration = false, limitation = "Full-size synthetic Scene and screenshot render through a small safe viewport. No large desktop native capture or product HWND was exercised." };
    }

    private static RegionOverlay NewOverlay(BitmapSource frozen, Drawing.Rectangle bounds, bool diagnostics = false) => new(frozen, bounds,
        settings: new AppSettings { OverlayDiagnosticsEnabled = diagnostics, SaveOnCopy = false },
        saveImage: (_, _, _) => throw new InvalidOperationException("Fixture save forbidden."),
        copyImage: _ => throw new InvalidOperationException("Fixture clipboard forbidden."), logState: _ => { },
        readCursor: () => new Point(180, 160), readLeftButton: () => MouseButtonState.Released,
        captureMouse: () => true, hasCapture: () => false, releaseCapture: () => { },
        appendTraceSnapshot: _ => new(RegionOverlay.LogWriteStatus.Suppressed),
        appendSessionSummary: _ => new(RegionOverlay.LogWriteStatus.Suppressed));

    private static object Report(Result result) => new { result.Sequence, result.Verdict, result.Reason, result.Drawn,
        result.Discriminative, result.Present, result.Absent, result.ControlsMatched, result.Before, result.After, result.Code, result.CaptureMs };
    private static Result Capture(Request request)
    {
        GuardSafety();
        Task<Result> task = Queue.Submit(request with { DeadlineTicks = DeadlineAfter(1200) });
        var watch = Stopwatch.StartNew();
        while (!task.IsCompleted && watch.Elapsed < TimeSpan.FromSeconds(4)) Pump(10);
        Require(task.IsCompleted, "Production capture did not return within fixture deadline.");
        GuardSafety();
        return task.GetAwaiter().GetResult();
    }
    private static void DiagnosticGeometry(Window host, RegionOverlay overlay, RegionOverlay.NativeOverlaySnapshot native,
        out RegionOverlay.DiagnosticRect toolbar, out RegionOverlay.DiagnosticRect scene)
    {
        RegionOverlay.DiagnosticMatrix Transform(Visual visual)
        {
            GeneralTransform t = visual.TransformToAncestor(host);
            Point p = t.Transform(new(0, 0)), x = t.Transform(new(1, 0)), y = t.Transform(new(0, 1));
            return RegionOverlay.DiagnosticMatrix.Known(new Matrix(x.X - p.X, x.Y - p.Y, y.X - p.X, y.Y - p.Y, p.X, p.Y));
        }
        var device = RegionOverlay.DiagnosticMatrix.Known(PresentationSource.FromVisual(host)!.CompositionTarget!.TransformToDevice);
        toolbar = RegionOverlay.MapToScreen(new(RegionOverlay.ObservationStatus.Known, 0, 0, overlay.Toolbar.ActualWidth, overlay.Toolbar.ActualHeight),
            Transform(overlay.Toolbar), device, native.ClientScreen);
        scene = RegionOverlay.MapToScreen(new(RegionOverlay.ObservationStatus.Known, 0, 0, overlay.PreviewRoot.ActualWidth, overlay.PreviewRoot.ActualHeight),
            Transform(overlay.PreviewRoot), device, native.ClientScreen);
    }
    private static Window SafeHost(Drawing.Rectangle bounds, object content)
    {
        GuardSafety();
        var host = new Window { Title = "Owned synthetic toolbar probe", WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize, ShowActivated = false, ShowInTaskbar = false, AllowsTransparency = true,
            Focusable = false, IsHitTestVisible = false, Topmost = true, WindowStartupLocation = WindowStartupLocation.Manual,
            Left = bounds.X, Top = bounds.Y, Width = bounds.Width, Height = bounds.Height, Background = Brushes.Black, Content = content };
        IntPtr handle = new WindowInteropHelper(host).EnsureHandle();
        SetWindowLongPtr(handle, -20, new IntPtr(GetWindowLongPtr(handle, -20).ToInt64() | 0x080000A0L));
        Require((GetWindowLongPtr(handle, -20).ToInt64() & 0x08080020L) == 0x08080020L, "Host must be layered, click-through and nonactivating before Show.");
        host.Show(); Require(SetWindowPos(handle, new IntPtr(-1), bounds.X, bounds.Y, bounds.Width, bounds.Height, 0x0050), "Owned host placement failed.");
        Pump(); return host;
    }
    private static string[] ProductIdentities() => Process.GetProcessesByName("KairosCapture").Select(p =>
    {
        using (p) return p.Id + "/" + p.StartTime.ToUniversalTime().ToString("O");
    }).OrderBy(x => x, StringComparer.Ordinal).ToArray();
    private static BitmapSource Pattern(int width, int height)
    {
        var bytes = new byte[width * height * 4];
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
        {
            bool first = (x / 64 + y / 64) % 2 == 0; int i = (y * width + x) * 4;
            bytes[i] = first ? (byte)119 : (byte)192; bytes[i + 1] = first ? (byte)173 : (byte)54;
            bytes[i + 2] = first ? (byte)35 : (byte)110; bytes[i + 3] = 255;
        }
        var source = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, bytes, width * 4); source.Freeze(); return source;
    }
    private static void Pump(int milliseconds = 140)
    {
        GuardSafety();
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; }; timer.Start(); Dispatcher.PushFrame(frame);
        GuardSafety();
    }
    internal static FrameworkElement ToolbarSurface(RegionOverlay overlay) => (FrameworkElement)typeof(RegionOverlay)
        .GetField("_toolbarSurface", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(overlay)!;
    private static object ActionLayout(RegionOverlay overlay)
    {
        string[] actions = Buttons(overlay.Toolbar).Select(button => button.Tag).OfType<string>().TakeLast(6).ToArray();
        Require(actions.SequenceEqual(new[] { "Ocr", "Close", "Pin", "Save", "Copy", "Check" }),
            "Reference parity must use the current actual Copy/Check buttons.");
        return new { actions, width = overlay.Toolbar.ActualWidth, height = overlay.Toolbar.ActualHeight };
    }
    private static IEnumerable<ButtonBase> Buttons(DependencyObject root)
    {
        if (root is ButtonBase button) yield return button;
        if (root is Border border && border.Child != null) foreach (var child in Buttons(border.Child)) yield return child;
        else if (root is ContentControl { Content: DependencyObject content }) foreach (var child in Buttons(content)) yield return child;
        else if (root is Panel panel) foreach (UIElement item in panel.Children) foreach (var child in Buttons(item)) yield return child;
    }
    private static void GuardSafety()
    {
        Require(GetForegroundWindow() == ExpectedForeground, "Foreground guard failed. Stop all native fixture execution without restoration.");
        Require(ProductIdentities().SequenceEqual(ExpectedProducts), "Existing Kairos process identity guard failed.");
    }
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    private static string Name(IntPtr handle)
    {
        var text = new StringBuilder(256); Require(GetUserObjectInformation(handle, 2, text, 512, out _), "Desktop name unavailable."); return text.ToString();
    }
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
    [DllImport("user32.dll")] private static extern bool CloseDesktop(IntPtr desktop);
    [DllImport("user32.dll")] private static extern IntPtr GetThreadDesktop(uint thread);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern IntPtr GetProcessWindowStation();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetUserObjectInformation(IntPtr handle, int index, StringBuilder text, uint length, out uint needed);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr handle, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern IntPtr SetWindowLongPtr(IntPtr handle, int index, IntPtr value);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SetWindowPos(IntPtr handle, IntPtr after, int x, int y, int width, int height, uint flags);
}
