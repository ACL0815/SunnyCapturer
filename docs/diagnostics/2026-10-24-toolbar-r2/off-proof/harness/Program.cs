using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using KairosCapture;
using KairosCapture.Capture;
using static KairosCapture.Capture.RegionOverlay;
using static KairosCapture.Capture.ToolbarScreenProbe;

internal static class Program
{
    private sealed record Check(string Name, bool Passed);
    private sealed record Post(int Id, string Status, string Callback, bool Diagnostic, string[] Frames);
    private sealed record Sample(string Stage, Dictionary<string, object?> State);
    private static readonly List<Check> Checks = new();
    private static readonly List<Post> Posts = new();
    private static readonly List<Sample> Samples = new();
    private static readonly Dictionary<string, int> Calls = new();
    private static readonly List<string> Summaries = new();
    private static readonly object Gate = new();
    private static readonly string[] NullFields = { "_liveTrace", "_toolbarSession", "_readNativeSnapshot", "_runToolbarProbe",
        "_createToolbarReference", "_appendSessionSummary", "_toolbarProbeTimer", "_pendingToolbarRequest", "_pendingAutoProbeKey",
        "_toolbarProbeKey", "_lastAutoProbeKey", "_lastCompositionTime", "_lastDiagnosticValues", "_lastRegionObservation" };
    private static readonly string[] ZeroFields = { "_probeGeneration", "_probeSequence", "_probeDeadline", "_distinctProbeFrames", "_visualRevision" };
    private static object InitialSessionTask = null!;
    private static string? CurrentStage;

    [STAThread]
    private static int Main(string[] args)
    {
        string mode = args[0], output = Path.GetFullPath(args[1]);
        bool enabled = mode.StartsWith("on-", StringComparison.Ordinal);
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        int exit = 1;
        string? error = null;
        var dispatcher = Dispatcher.CurrentDispatcher;
        RegionOverlay? overlay = null;
        dispatcher.Hooks.OperationPosted += OnPost;
        try
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            foreach (string resource in new[] { "Theme.xaml", "Icons.xaml", "Glass.xaml" })
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/KairosCapture;component/" + resource) });
            InitialSessionTask = StaticField("_sessionWrites");
            var screenshot = BitmapSource.Create(1024, 768, 96, 96, PixelFormats.Bgra32, null, new byte[1024 * 768 * 4], 4096);
            screenshot.Freeze();
            CurrentStage = "constructor";
            overlay = new RegionOverlay(screenshot, new(-1600, -900, 1024, 768),
                settings: new() { OverlayDiagnosticsEnabled = enabled },
                logState: _ => Count("legacyAnomalyLog"),
                saveImage: (_, _, _) => throw new Exception("Unexpected save"), copyImage: _ => throw new Exception("Unexpected clipboard write"),
                readCursor: () => new Point(300, 260), readLeftButton: () => MouseButtonState.Released,
                captureMouse: () => throw new Exception("Unexpected mouse capture"), hasCapture: () => false,
                releaseCapture: () => throw new Exception("Unexpected mouse release"),
                readDiagnosticModifiers: () => { Count("modifierGuardRead"); return ModifierKeys.Control | ModifierKeys.Shift; },
                readNativeSnapshot: _ => { DiagnosticCall("nativeSnapshot", enabled); return ToolbarProbeSelfChecks.Facts().Geometry; },
                appendTraceSnapshot: _ => { DiagnosticCall("traceSink", enabled); return new(LogWriteStatus.Written); },
                createToolbarReference: sequence => { DiagnosticCall("referenceFactory", enabled); return ToolbarProbeSelfChecks.Fixture(sequence); },
                runToolbarProbe: request => { DiagnosticCall("captureRunner", enabled); return Task.FromResult(Unknown(request.Sequence, Reason.CaptureFailed)); },
                appendSessionSummary: row => { DiagnosticCall("sessionSink", enabled); lock (Gate) Summaries.Add(row); return new(LogWriteStatus.Written); });
            Snapshot(overlay, "constructed", enabled);
            if (mode != "off-never-ready")
            {
                overlay.SetRegion(new(100, 100, 300, 200)); Layout(overlay); Render(overlay);
                Require(overlay.ToolbarVisible && Chrome(overlay) == "Ready", "The actual overlay reaches Ready");
                Snapshot(overlay, "ready", enabled);
                Field("_handle").SetValue(overlay, new IntPtr(1));
                try
                {
                    Trace(overlay, "SourceInitialized"); Snapshot(overlay, "synthetic-source", enabled);
                    if (enabled)
                        Require(overlay.ToolbarFrameWaitAttached && OwnedDelegates(MediaContext(), overlay) > 0,
                            "Enabled control attaches the actual CompositionTarget.Rendering handler without an HWND");
                }
                finally { Field("_handle").SetValue(overlay, IntPtr.Zero); }
                overlay.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                foreach (Key key in new[] { Key.R, Key.E, Key.A, Key.P, Key.T, Key.H, Key.B, Key.V })
                {
                    Require(overlay.HandleSessionKey(key), "The tool route accepts " + key);
                    Layout(overlay);
                    Snapshot(overlay, "tool-" + key, enabled);
                }
                overlay.Editor.Thickness = 12;
                overlay.Editor.Stroke = Brushes.Orange;
                overlay.SetRegion(Int32Rect.Empty); Layout(overlay);
                Snapshot(overlay, "empty", enabled);
                overlay.SetRegion(new(120, 140, 340, 240)); Layout(overlay);
                Require(overlay.BeginFrameGesture(new Point(220, 220), true), "The injected component gesture starts");
                overlay.UpdateFrameGesture(new Point(230, 230)); Layout(overlay);
                Require(Chrome(overlay) == "Dragging", "The actual overlay reaches Dragging");
                Snapshot(overlay, "dragging", enabled);
                overlay.EndFrameGesture(); Layout(overlay); Render(overlay);
                Snapshot(overlay, "ready-again", enabled);
                CurrentStage = "manual-command";
                bool canExecute = DiagnosticSnapshotCommand.CanExecute(null, overlay.Editor);
                Require(canExecute == enabled, "The routed snapshot command follows the captured setting");
                DiagnosticSnapshotCommand.Execute(null, overlay.Editor);
                var keyArgs = new KeyEventArgs(Keyboard.PrimaryDevice, new KeySource(), 0, Key.F12) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
                overlay.RaiseEvent(keyArgs);
                Require(keyArgs.Handled == enabled, "The real PreviewKeyDown adapter follows the captured setting");
                Snapshot(overlay, "manual-command", enabled);
                CurrentStage = "frames-and-drain";
                foreach (int ms in new[] { 16, 16, 32, 48 }) overlay.ObserveCompositionFrame(TimeSpan.FromMilliseconds(ms));
                Pump();
                Snapshot(overlay, "after-frames-and-drain", enabled);
                if (enabled)
                    Require(CallCount("referenceFactory") > 0 && CallCount("captureRunner") > 0,
                        "Enabled control reaches the constructor-injected reference and capture hooks");
                else
                {
                    Thread.Sleep(550);
                    Pump();
                    Snapshot(overlay, "after-deadline-window", false);
                }
            }
            if (mode.EndsWith("shutdown", StringComparison.Ordinal))
            {
                if (enabled)
                {
                    overlay.SetRegion(new(130, 150, 340, 240)); Layout(overlay);
                    Snapshot(overlay, "waiting-before-shutdown", true);
                    Require(((DispatcherTimer)Field("_toolbarProbeTimer").GetValue(overlay)!).IsEnabled,
                        "Enabled shutdown control begins with a live diagnostic deadline");
                }
                CurrentStage = "dispatcher-shutdown-open";
                dispatcher.InvokeShutdown();
                Require(dispatcher.HasShutdownStarted && dispatcher.HasShutdownFinished, "The actual dispatcher shuts down while the overlay is open");
                Snapshot(overlay, "shutdown-open", enabled);
                if (enabled)
                    Require(!((DispatcherTimer)Field("_toolbarProbeTimer").GetValue(overlay)!).IsEnabled && !overlay.ToolbarFrameWaitAttached &&
                        Field("_toolbarProbePhase").GetValue(overlay)!.ToString() == "Idle", "Enabled actual shutdown detaches the waiting probe");
            }
            if (mode == "off-close-dragging")
            {
                Require(overlay.BeginFrameGesture(new Point(220, 220), true), "The close fixture starts a frame gesture");
                Snapshot(overlay, "dragging-before-close", false);
            }
            CurrentStage = "close";
            overlay.Closing += (_, _) => Snapshot(overlay, "closing-event", enabled);
            overlay.Closed += (_, _) => Snapshot(overlay, "closed-event", enabled);
            overlay.Cancel(); overlay.Cancel(); overlay.Close();
            Require(overlay.IsClosed, "The actual close lifecycle completes");
            overlay.SummaryWrite?.Wait(3000);
            if (!dispatcher.HasShutdownStarted) Pump();
            Snapshot(overlay, "after-close-and-drain", enabled);
            if (enabled)
                Require(CallCount("sessionSink") == 1 && overlay.SummaryWrite?.IsCompletedSuccessfully == true,
                    "Enabled control detects exactly one terminal session write");
            if (!dispatcher.HasShutdownStarted)
            {
                CurrentStage = "dispatcher-shutdown-closed";
                dispatcher.InvokeShutdown();
                Snapshot(overlay, "shutdown-closed", enabled);
            }
            if (!enabled)
            {
                foreach (string hook in new[] { "nativeSnapshot", "traceSink", "referenceFactory", "captureRunner", "sessionSink" })
                    Require(CallCount(hook) == 0, "OFF never calls " + hook);
                Require(Posts.All(post => !post.Diagnostic), "OFF posts no dispatcher operation from toolbar diagnostics");
            }
            else Require(Posts.Any(post => post.Diagnostic), "Enabled control detects diagnostic dispatcher posts");
            if (mode == "off-close-dragging")
                Require(CallCount("legacyAnomalyLog") == 1, "The existing anomaly logger is distinct from the new diagnostic sinks");
            exit = 0;
        }
        catch (Exception exception) { error = exception.ToString(); }
        finally
        {
            dispatcher.Hooks.OperationPosted -= OnPost;
            File.WriteAllText(output, JsonSerializer.Serialize(new {
                mode, enabled, exitCode = exit, error, processId = Environment.ProcessId,
                assembly = typeof(RegionOverlay).Assembly.Location,
                assemblySha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(typeof(RegionOverlay).Assembly.Location))),
                moduleVersionId = typeof(RegionOverlay).Assembly.ManifestModule.ModuleVersionId,
                checks = Checks, calls = Calls, samples = Samples, dispatcherPosts = Posts, summaries = Summaries,
                realScreenCapture = false, productWindowShown = false, globalInput = false,
                coverage = "Actual Release assembly. Unshown WPF objects. Synthetic reference, native facts and capture runner. Read-only reflection."
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        Console.WriteLine(mode + " exit=" + exit + " checks=" + Checks.Count + " result=" + output);
        if (error != null) Console.Error.WriteLine(error);
        return exit;
    }

    private static void Snapshot(RegionOverlay overlay, string stage, bool enabled)
    {
        CurrentStage = stage;
        var state = new Dictionary<string, object?>();
        foreach (string name in NullFields.Concat(ZeroFields).Concat(new[] { "_toolbarProbePhase", "_renderingSubscribed", "_diagnosticReading" }))
        {
            object? value = Field(name).GetValue(overlay);
            state[name] = value == null ? null : value.GetType().IsPrimitive ? value : value.ToString();
            if (!enabled && NullFields.Contains(name)) Require(value == null, stage + " leaves " + name + " null");
            if (!enabled && ZeroFields.Contains(name)) Require(Convert.ToInt64(value) == 0, stage + " leaves " + name + " zero");
        }
        state["chrome"] = Chrome(overlay);
        state["summaryTask"] = overlay.SummaryWrite?.Status.ToString();
        state["hwnd"] = new WindowInteropHelper(overlay).Handle.ToInt64();
        state["isVisible"] = overlay.IsVisible;
        state["shutdownOwnedHandlers"] = OwnedDelegates(overlay.Dispatcher, overlay);
        state["compositionOwnedHandlers"] = OwnedDelegates(MediaContext(), overlay);
        state["sessionQueuePending"] = StaticField("_pendingSessionWrites");
        state["sessionQueueTaskUnchanged"] = ReferenceEquals(InitialSessionTask, StaticField("_sessionWrites"));
        state["timerEnabled"] = ((DispatcherTimer?)Field("_toolbarProbeTimer").GetValue(overlay))?.IsEnabled == true;
        Samples.Add(new(stage, state));
        Require((long)state["hwnd"]! == 0 && !overlay.IsVisible, stage + " has no product HWND and remains unshown");
        if (!enabled)
        {
            Require(overlay.SummaryWrite == null && !overlay.ToolbarFrameWaitAttached && state["_toolbarProbePhase"]?.ToString() == "Idle",
                stage + " has no summary task or frame wait");
            Require((int)state["shutdownOwnedHandlers"]! == 0 && (int)state["compositionOwnedHandlers"]! == 0,
                stage + " has no dispatcher shutdown or composition subscription");
            Require((int)state["sessionQueuePending"]! == 0 && (bool)state["sessionQueueTaskUnchanged"]!,
                stage + " does not touch the session queue");
        }
        else if (stage == "constructed")
            Require(state["_toolbarSession"] != null && (int)state["shutdownOwnedHandlers"]! > 0,
                "Enabled constructor creates a session and attaches the actual shutdown handler");
        else if (stage == "ready")
            Require((bool)state["timerEnabled"]!, "Enabled Ready control starts the diagnostic timer");
    }

    private static void OnPost(object? sender, DispatcherHookEventArgs args)
    {
        var frames = new StackTrace(true).GetFrames().Select(frame => {
            MethodBase? method = frame.GetMethod();
            return method?.DeclaringType?.FullName + "." + method?.Name + " @ " + frame.GetFileName() + ":" + frame.GetFileLineNumber();
        }).ToArray();
        bool diagnostic = frames.Any(frame => frame.Contains("RegionOverlay.ToolbarDiagnostics.cs", StringComparison.Ordinal) ||
            frame.Contains("RegionOverlay+<RunToolbarProbeAsync>", StringComparison.Ordinal) ||
            frame.Contains("RegionOverlay.ObserveCompositionFrame", StringComparison.Ordinal) || frame.Contains("RegionOverlay.ArmToolbarDeadline", StringComparison.Ordinal));
        string callback = string.Join(";", Fields(args.Operation.GetType()).Where(field => typeof(Delegate).IsAssignableFrom(field.FieldType))
            .Select(field => field.GetValue(args.Operation) as Delegate).Where(value => value != null)
            .Select(value => value!.Method.DeclaringType?.FullName + "." + value.Method.Name));
        Posts.Add(new(args.Operation.GetHashCode(), CurrentStage ?? "initial", callback, diagnostic, frames));
    }
    private static IEnumerable<FieldInfo> Fields(Type type)
    {
        for (Type? current = type; current != null; current = current.BaseType)
            foreach (var field in current.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly)) yield return field;
    }
    private static int OwnedDelegates(object owner, RegionOverlay overlay) => Fields(owner.GetType())
        .Where(field => typeof(Delegate).IsAssignableFrom(field.FieldType)).Select(field => field.GetValue(owner) as Delegate)
        .Where(value => value != null).Sum(value => value!.GetInvocationList().Count(handler => ReferenceEquals(handler.Target, overlay)));
    private static object MediaContext() => typeof(Visual).Assembly.GetType("System.Windows.Media.MediaContext", true)!
        .GetMethod("From", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!.Invoke(null, new object[] { Dispatcher.CurrentDispatcher })!;
    private static FieldInfo Field(string name) => typeof(RegionOverlay).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!;
    private static object StaticField(string name) => typeof(App).GetField(name, BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
    private static string Chrome(RegionOverlay overlay) => typeof(RegionOverlay).GetProperty("ChromeState", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(overlay)!.ToString()!;
    private static void Trace(RegionOverlay overlay, string reason) => typeof(RegionOverlay).GetMethod("TraceLiveOnly", BindingFlags.Instance | BindingFlags.NonPublic)!
        .Invoke(overlay, new object?[] { Enum.Parse(typeof(RegionOverlay).GetNestedType("OverlayEvent", BindingFlags.NonPublic)!, reason), null, 0, false });
    private static void Layout(RegionOverlay overlay)
    {
        overlay.PreviewRoot.Measure(new(1024, 768));
        overlay.PreviewRoot.Arrange(new Rect(0, 0, 1024, 768));
        overlay.PreviewRoot.UpdateLayout();
    }
    private static void Render(RegionOverlay overlay)
    {
        var target = new RenderTargetBitmap(1024, 768, 96, 96, PixelFormats.Pbgra32);
        target.Render(overlay.PreviewRoot);
    }
    private static void Pump()
    {
        for (int i = 0; i < 8; i++)
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.SystemIdle, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
        }
    }
    private static void Count(string hook) { lock (Gate) Calls[hook] = CallCount(hook) + 1; }
    private static int CallCount(string hook) { lock (Gate) return Calls.TryGetValue(hook, out int count) ? count : 0; }
    private static void DiagnosticCall(string hook, bool enabled)
    {
        Count(hook);
        if (!enabled) throw new Exception("OFF diagnostic hook called " + hook);
    }
    private static void Require(bool value, string name)
    {
        Checks.Add(new(name, value));
        if (!value) throw new Exception(name);
    }
    private sealed class KeySource : PresentationSource
    {
        public override Visual RootVisual { get; set; } = null!;
        public override bool IsDisposed => false;
        protected override CompositionTarget GetCompositionTargetCore() => null!;
    }
}
