using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using KairosCapture.Capture;
using Drawing = System.Drawing;
using static KairosCapture.Capture.ToolbarScreenProbe;

internal static class CompleteCallbackMeasurement
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly MethodInfo Read = typeof(RegionOverlay).GetMethod("ReadDiagnosticSnapshot", PrivateInstance)!;
    private static readonly MethodInfo Key = typeof(RegionOverlay).GetMethod("ToolbarValidityKey", PrivateInstance)!;
    private static readonly MethodInfo Current = typeof(RegionOverlay).GetMethod("ToolbarRequestCurrent", PrivateInstance)!;
    private static FieldInfo Field(string name) => typeof(RegionOverlay).GetField(name, PrivateInstance)!;
    private sealed class Operation
    {
        internal long Started;
        internal string Priority = "";
        internal readonly List<string> Stages = new();
    }

    internal static object Run(RegionOverlay overlay, BitmapSource frozen, Drawing.Rectangle bounds,
        RegionOverlay.DiagnosticRect measured, RegionOverlay.DiagnosticRect scene, IntPtr safeHost,
        bool nativeCapture, Action guard, Action<object> retain)
    {
        string[] fields = { "_toolbarSession", "_readNativeSnapshot", "_probeGeneration", "_probeDeadline", "_toolbarProbeKey" };
        var saved = fields.ToDictionary(n => n, n => Field(n).GetValue(overlay));
        var rows = new List<object>();
        var validations = new List<double>();
        var report = new
        {
            rows, nativeCapture,
            parity = "Exact full Present, Absent, Included, Area, Client and both Controls per pair.",
            coverage = "Dispatcher hooks enclose setup, private snapshot/key guards, preparation, RTBs, assembly, native submission and continuations, initial and recheck. The disconnected RegionOverlay uses native facts from the safe host. Positive product HWND mapping, real success driver, publication and real sink latency remain unverified."
        };
        retain(report);
        Field("_toolbarSession").SetValue(overlay, Activator.CreateInstance(typeof(RegionOverlay).GetNestedType("ToolbarSession", BindingFlags.NonPublic)!, true));
        Field("_readNativeSnapshot").SetValue(overlay, new Func<IntPtr, RegionOverlay.NativeOverlaySnapshot>(_ => RegionOverlay.ReadNativeSnapshot(safeHost)));
        Field("_probeGeneration").SetValue(overlay, 7L);
        Field("_probeDeadline").SetValue(overlay, DeadlineAfter(120000));
        object snapshot = Read.Invoke(overlay, null)!;
        string key = (string)Key.Invoke(overlay, new[] { snapshot, (object)true })!;
        Field("_toolbarProbeKey").SetValue(overlay, key);
        bool Validate()
        {
            long started = Stopwatch.GetTimestamp();
            bool current = (bool)Current.Invoke(overlay, new object[] { 7L })!;
            validations.Add(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            if (!current) throw new InvalidOperationException("Private state/key guard rejected the fixture reference.");
            return true;
        }
        try
        {
            string first = Environment.GetEnvironmentVariable("KAIROS_FIX_FIRST") ?? "round1";
            for (int round = 0; round < 6; round++)
            {
                Request? original = null, product = null;
                string[] order = (round % 2 == 0) == (first == "round1") ? new[] { "round1", "product" } : new[] { "product", "round1" };
                foreach (string variant in order)
                {
                    guard();
                    var dispatcher = overlay.Dispatcher;
                    var active = new Dictionary<DispatcherOperation, Operation>();
                    var stack = new Stack<DispatcherOperation>();
                    var callbacks = new List<object>();
                    var costs = new List<object>();
                    void Label(string stage)
                    {
                        if (stack.Count > 0 && active.TryGetValue(stack.Peek(), out var op)) op.Stages.Add(stage);
                    }
                    void Started(object? sender, DispatcherHookEventArgs e)
                    {
                        active[e.Operation] = new() { Started = Stopwatch.GetTimestamp(), Priority = e.Operation.Priority.ToString() };
                        stack.Push(e.Operation);
                    }
                    void Completed(object? sender, DispatcherHookEventArgs e)
                    {
                        if (active.Remove(e.Operation, out var op)) callbacks.Add(new { op.Priority, op.Stages, ms = Stopwatch.GetElapsedTime(op.Started).TotalMilliseconds });
                        if (stack.Count > 0 && stack.Peek() == e.Operation) stack.Pop();
                    }
                    dispatcher.Hooks.OperationStarted += Started;
                    dispatcher.Hooks.OperationCompleted += Completed;
                    Task<Request>? pending = null;
                    long began = Stopwatch.GetTimestamp();
                    using var process = Process.GetCurrentProcess();
                    TimeSpan cpu = process.TotalProcessorTime;
                    int validationStart = validations.Count;
                    try
                    {
                        dispatcher.InvokeAsync(() => pending = Pair(), DispatcherPriority.Background);
                        async Task<Request> Pair()
                        {
                            Label("dispatch"); Validate();
                            async Task<Request> Build(string phase)
                            {
                                Label(phase + "-setup"); Validate();
                                snapshot = Read.Invoke(overlay, null)!;
                                if ((string)Key.Invoke(overlay, new[] { snapshot, (object)true })! != key)
                                    throw new InvalidOperationException("Setup key changed.");
                                var handles = overlay.FrameHandles().Select(h => h.Center).ToImmutableArray();
                                if (!overlay.Toolbar.IsMeasureValid || !overlay.Toolbar.IsArrangeValid || !EqualsRect(scene, bounds))
                                    throw new InvalidOperationException("Layout or fixture physical mapping invalid.");
                                if (variant == "round1") return await Round1Reference.CreateAsync(1, 0, safeHost, bounds, overlay.Toolbar, overlay.PreviewRoot,
                                    frozen, measured, scene, overlay.Selection, handles, isCurrent: Validate,
                                    recordCost: c => { Label(phase + "-" + c.Stage); costs.Add(c); });
                                return await ToolbarProbeReference.CreateAsync(1, 0, safeHost, bounds, overlay.Toolbar, Program.ToolbarSurface(overlay), overlay.PreviewRoot,
                                    frozen, measured, scene, overlay.Selection, handles, isCurrent: Validate,
                                    recordCost: c => { Label(phase + "-" + c.Stage); costs.Add(c); });
                            }
                            Request built = await Build("build"); Validate(); Label("queue-native");
                            if (nativeCapture)
                            {
                                guard();
                                Result result = await Queue.Submit(built with { DeadlineTicks = DeadlineAfter(1200) });
                                guard(); Label("native-continuation");
                                if (result.Verdict != Verdict.Drawn) throw new InvalidOperationException("Complete path did not classify Drawn. " + result.Verdict + "/" + result.Reason);
                            }
                            await dispatcher.InvokeAsync(() => { }, DispatcherPriority.Background);
                            Validate(); Label("recheck-setup");
                            Request rechecked = await Build("recheck"); Validate(); Label("final-comparison");
                            if (!ToolbarProbeReference.SameReference(built, rechecked)) throw new InvalidOperationException("Appearance recheck differs.");
                            return built;
                        }
                        var frame = new DispatcherFrame();
                        var timer = new DispatcherTimer(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromMilliseconds(1) };
                        timer.Tick += (_, _) =>
                        {
                            if (pending?.IsCompleted == true || Stopwatch.GetElapsedTime(began).TotalSeconds > 15) { timer.Stop(); frame.Continue = false; }
                        };
                        timer.Start(); Dispatcher.PushFrame(frame);
                        if (pending?.IsCompletedSuccessfully != true) throw new InvalidOperationException("Complete callback measurement failed.", pending?.Exception);
                        guard();
                        Request request = pending.Result;
                        if (variant == "round1") original = request; else product = request;
                        rows.Add(new { round, variant, wallMs = Stopwatch.GetElapsedTime(began).TotalMilliseconds,
                            cpuMs = (process.TotalProcessorTime - cpu).TotalMilliseconds, callbacks, costs,
                            validationMs = validations.Skip(validationStart).ToArray(), included = request.Included.Count(x => x != 0),
                            controls = request.Controls.Length, nativeVerdict = nativeCapture ? "Drawn" : "NotRunLargeComponent",
                            presentSha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(request.Present.Bgra.AsSpan())) });
                    }
                    catch (Exception error)
                    {
                        rows.Add(new { round, variant, error = error.ToString(), callbacks, costs });
                        throw;
                    }
                    finally { dispatcher.Hooks.OperationStarted -= Started; dispatcher.Hooks.OperationCompleted -= Completed; }
                }
                if (!ToolbarProbeReference.SameReference(original!, product!)) throw new InvalidOperationException("Round 1/product reference bytes, mask, Area, Client or Controls differ.");
            }
        }
        finally { foreach (string field in fields) Field(field).SetValue(overlay, saved[field]); }
        return report;
    }
}
