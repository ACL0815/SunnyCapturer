using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Text;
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
        foreach (Action test in new Action[] { ToolbarProbeMaximumChecks.Run, EvidenceRetention, EvidenceIdentity, MissingRepeatCases, MissingRepeatInteractionDuringCapture, MissingRepeatUnavailable, EvidenceSerialization, ActionLayoutSummary, ManualIdleOwnership, AutomaticMissingSurvives, SourceAvailability, QueuedFrameRestart,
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
        internal Func<Request, Request>? ReferenceChange;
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
                createToolbarReference: sequence => { BeforeReference?.Invoke(); Request request = ToolbarProbeSelfChecks.Fixture(sequence) with
                    { Revision = (long)Field("_visualRevision").GetValue(Overlay!)! }; return ReferenceChange?.Invoke(request) ?? request; },
                runToolbarProbe: request =>
                {
                    Requests.Add(request);
                    CapturedTools.Add(Overlay!.Editor.Tool);
                    if (Capture != null) return Capture(request);
                    var observation = new Observation(Next == Verdict.Missing ? request.Absent : request.Present,
                        request.Controls.Select(c => c.Expected).ToImmutableArray(), ToolbarProbeSelfChecks.Facts(), ToolbarProbeSelfChecks.Facts(), 0, 1);
                    long ticks = Stopwatch.GetTimestamp();
                    Result result = Classify(request, observation with { StartedTicks = ticks, EndedTicks = ticks + 1, CaptureUtc = DateTimeOffset.UtcNow });
                    return Task.FromResult(Next == Verdict.Ambiguous ? result with { Verdict = Verdict.Ambiguous, Reason = Reason.MixedPixels } : result);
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

    private static void EvidenceRetention()
    {
        using var s = new Session(); Frames(s.Overlay); Drain();
        long drawn = s.Requests.Single().Sequence;
        s.Ready(110); s.Next = Verdict.Missing; Frames(s.Overlay); Drain();
        long missing = s.Requests.Last().Sequence;
        Mark(s.Overlay); Frames(s.Overlay); Drain();
        long marked = s.Requests.Last().Sequence;
        s.Next = Verdict.Drawn;
        for (int i = 0; i < 5; i++) { s.Ready(120 + i); Mark(s.Overlay); Frames(s.Overlay); Drain(); }
        s.Ready(150);
        using JsonDocument json = s.Close();
        JsonElement root = json.RootElement;
        Require(root.TryGetProperty("firstDrawn", out JsonElement firstDrawn) && firstDrawn.ValueKind == JsonValueKind.Object,
            "First Drawn must survive later revisions and Closed with its original evidence.");
        Check(root, firstDrawn, drawn, 100);
        Check(root, root.GetProperty("firstMissing"), missing, 110);
        Check(root, root.GetProperty("firstMarkedMissing"), marked, 110);
        foreach (JsonElement mark in root.GetProperty("marks").EnumerateArray())
            Require(Evidence(root, mark.GetProperty("result")).GetProperty("Sequence").GetInt64() == mark.GetProperty("seq").GetInt64(),
                "Each retained mark must keep its own evidence identity.");
        Require(root.GetProperty("marks").GetArrayLength() == 4 && root.GetProperty("markOverflow").GetInt32() == 2,
            "Evidence must retain the existing finite mark budget.");

        static void Check(JsonElement root, JsonElement probe, long sequence, int selectionX)
        {
            JsonElement evidence = Evidence(root, probe), before = evidence.GetProperty("BeforeReference"), recheck = evidence.GetProperty("BeforeRecheck");
            Require(probe.GetProperty("seq").GetInt64() == sequence && evidence.GetProperty("Sequence").GetInt64() == sequence &&
                evidence.GetProperty("Generation").GetInt64() > 0 && evidence.GetProperty("Revision").GetInt64() == probe.GetProperty("revision").GetInt64(),
                "Probe identity must bind sequence, generation and revision.");
            Require(Context(root, evidence, "BeforeReference").GetProperty("Snapshot").GetProperty("Selection")[1].GetInt32() == selectionX &&
                Context(root, evidence, "BeforeRecheck").GetProperty("Snapshot").GetProperty("Selection")[1].GetInt32() == selectionX &&
                before.GetProperty("Ticks").GetInt64() <= recheck.GetProperty("Ticks").GetInt64(),
                "Retained evidence must keep time-correct reference and recheck geometry.");
            JsonElement frames = evidence.GetProperty("Frames");
            Require(frames.GetArrayLength() == 3 && frames[0].GetProperty("RenderingTicks").GetInt64() == TimeSpan.FromMilliseconds(16).Ticks &&
                frames[0].GetProperty("CallbackTicks").GetInt64() <= before.GetProperty("Ticks").GetInt64(),
                "Evidence must retain the three observed composition times and monotonic callback times.");
            Require(Context(root, evidence, "BeforeReference").GetProperty("ChildClip").GetProperty("RadiusX")[1].GetInt32() == 24 &&
                Context(root, evidence, "BeforeReference").GetProperty("Glass").GetProperty("SourceType").GetString() == "CroppedBitmap",
                "Evidence must include the child clip and actual glass bitmap.");
        }
    }

    private static JsonElement Evidence(JsonElement root, JsonElement probe) => root.GetProperty("evidence").EnumerateArray()
        .Single(e => e.GetProperty("Generation").GetInt64() == probe.GetProperty("evidenceId").GetInt64());
    private static JsonElement Context(JsonElement root, JsonElement evidence, string phase) =>
        root.GetProperty("probeContexts")[evidence.GetProperty(phase).GetProperty("ContextId").GetInt32()];

    private static void Repeat(Session s, bool realDelay = false)
    {
        object session = Field("_toolbarSession").GetValue(s.Overlay)!;
        object repeat = session.GetType().GetField("MissingRepeat", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
        if (realDelay)
        {
            long due = (long)repeat.GetType().GetProperty("PlannedTicks")!.GetValue(repeat)!;
            while (Stopwatch.GetTimestamp() <= due) { Drain(); Thread.Sleep(5); }
            Drain();
        }
        else
        {
            repeat.GetType().GetProperty("PlannedTicks")!.SetValue(repeat, 0L);
            s.Overlay.ExpireToolbarProbe();
        }
        Frames(s.Overlay); Drain();
    }

    private static void MissingRepeatInteractionDuringCapture()
    {
        foreach (string flag in new[] { "IsMouseOverCache", "IsKeyboardFocusWithinCache" })
        {
            using var s = new Session(); s.Next = Verdict.Missing; Frames(s.Overlay); Drain();
            long original = s.Requests.Single().Sequence;
            s.Capture = request =>
            {
                MethodInfo write = typeof(UIElement).GetMethod("WriteFlag", BindingFlags.Instance | BindingFlags.NonPublic)!;
                write.Invoke(s.Overlay.Toolbar, new[] { Enum.Parse(write.GetParameters()[0].ParameterType, flag), (object)true });
                return Task.FromResult(new Result(request.Sequence, Verdict.Drawn, Reason.None, Revision: request.Revision));
            };
            Repeat(s);
            using JsonDocument json = s.Close();
            JsonElement root = json.RootElement, repeat = root.GetProperty("missingRepeat").GetProperty("observation");
            Require(s.Requests.Count == 2 && repeat.GetProperty("Status").GetString() == "Aborted" &&
                repeat.GetProperty("Abort").GetString() == "Changed" && repeat.GetProperty("Relation").GetString() == "Changed" &&
                root.GetProperty("firstMissing").GetProperty("seq").GetInt64() == original &&
                root.GetProperty("lastProbe").GetProperty("seq").GetInt64() == original &&
                !Timer(s.Overlay) && Field("_missingRepeatOriginalRequest").GetValue(s.Overlay) == null,
                "Interaction during repeat capture must remain Changed without replacing the original or retrying. " + flag);
        }
    }

    private static void MissingRepeatCases()
    {
        foreach (Verdict next in new[] { Verdict.Missing, Verdict.Drawn })
        {
            using var s = new Session(); s.Next = Verdict.Missing;
            Mark(s.Overlay); Frames(s.Overlay); Drain();
            long original = s.Requests.Single().Sequence;
            Require(Timer(s.Overlay) && !s.Overlay.ToolbarFrameWaitAttached, "Missing must wait passively on the existing timer.");
            s.Overlay.ExpireToolbarProbe(); Frames(s.Overlay);
            Require(s.Requests.Count == 1, "Early timer notification must not bypass the nominal delay.");
            s.Next = next; Repeat(s, realDelay: next == Verdict.Drawn);
            Require(s.Requests.Count == 2 && s.Requests[1].Sequence != original, "The single repeat needs its own sequence.");
            Frames(s.Overlay); Drain();
            using JsonDocument json = s.Close();
            JsonElement root = json.RootElement, repeat = root.GetProperty("missingRepeat"), observation = repeat.GetProperty("observation");
            Require(observation.GetProperty("Status").GetString() == "Completed" && observation.GetProperty("Relation").GetString() == "Same" &&
                observation.GetProperty("OriginalSequence").GetInt64() == original &&
                observation.GetProperty("Generation").GetInt64() != observation.GetProperty("OriginalGeneration").GetInt64() &&
                repeat.GetProperty("result").GetProperty("verdict").GetString() == next.ToString() &&
                root.GetProperty("firstMarkedMissing").GetProperty("seq").GetInt64() == original &&
                root.GetProperty("marks")[0].GetProperty("result").GetProperty("seq").GetInt64() == original &&
                root.GetProperty("lastProbe").GetProperty("seq").GetInt64() == original && s.Requests.Count == 2,
                "Repeat must preserve the original Missing, Last and F12 mark with separate outcome and identity.");
            if (next == Verdict.Drawn)
                Require(observation.GetProperty("CaptureIntervalTicks").GetInt64() >= Stopwatch.Frequency,
                    "Actual monotonic capture distance must include the nominal one-second passive wait.");
            Require(Field("_missingRepeatOriginalRequest").GetValue(s.Overlay) == null, "Terminal repeat must release original pixel arrays.");
        }
        foreach (string change in new[] { "geometry", "revision", "hover", "focus", "present", "absent", "mask", "controlArea", "controlPixels" })
        {
            using var s = new Session(); s.Next = Verdict.Missing; Frames(s.Overlay); Drain();
            if (change == "geometry") Canvas.SetLeft(s.Overlay.Toolbar, Canvas.GetLeft(s.Overlay.Toolbar) + 1);
            else if (change == "revision") Field("_visualRevision").SetValue(s.Overlay, (long)Field("_visualRevision").GetValue(s.Overlay)! + 1);
            else if (change is "hover" or "focus")
            {
                MethodInfo write = typeof(UIElement).GetMethod("WriteFlag", BindingFlags.Instance | BindingFlags.NonPublic)!;
                write.Invoke(s.Overlay.Toolbar, new[] { Enum.Parse(write.GetParameters()[0].ParameterType,
                    change == "hover" ? "IsMouseOverCache" : "IsKeyboardFocusWithinCache"), (object)true });
            }
            else s.ReferenceChange = r => change switch
            {
                "present" => r with { Present = r.Present with { Bgra = r.Present.Bgra.SetItem(0, 1) } },
                "absent" => r with { Absent = r.Absent with { Bgra = r.Absent.Bgra.SetItem(0, 1) } },
                "mask" => r with { Included = r.Included.SetItem(0, 0) },
                "controlArea" => r with { Controls = r.Controls.SetItem(0, r.Controls[0] with { Area = new(-1399, -700, 3, 3) }) },
                _ => r with { Controls = r.Controls.SetItem(0, r.Controls[0] with { Expected = r.Controls[0].Expected with { Bgra = r.Controls[0].Expected.Bgra.SetItem(0, 1) } }) }
            };
            Repeat(s);
            using JsonDocument json = s.Close();
            JsonElement root = json.RootElement, repeat = root.GetProperty("missingRepeat").GetProperty("observation");
            Require(s.Requests.Count == 1 && repeat.GetProperty("Abort").GetString() == "Changed" &&
                repeat.GetProperty("Relation").GetString() == "Changed" && root.GetProperty("firstMissing").GetProperty("verdict").GetString() == "Missing",
                "Repeat must terminate on the full original key or reference change without recapturing another geometry. " + change);
        }
        foreach (string stop in new[] { "busy", "close", "shutdown", "superseded", "lostReady", "deadline", "autoLimit" })
        {
            using var s = new Session(); s.Next = Verdict.Missing;
            if (stop == "autoLimit")
            {
                object session = Field("_toolbarSession").GetValue(s.Overlay)!;
                session.GetType().GetField("AutoRequests", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(session, 6);
            }
            Frames(s.Overlay); Drain();
            if (stop == "busy")
            {
                Field("_toolbarProbePhase").SetValue(s.Overlay, Enum.Parse(Field("_toolbarProbePhase").FieldType, "Preparing"));
                Invoke(s.Overlay, "StartMissingRepeat");
                Field("_toolbarProbePhase").SetValue(s.Overlay, Enum.Parse(Field("_toolbarProbePhase").FieldType, "Idle"));
            }
            else if (stop == "close") s.Overlay.Cancel();
            else if (stop == "shutdown") Invoke(s.Overlay, "OnToolbarDispatcherShutdown", null, EventArgs.Empty);
            else if (stop == "superseded") Mark(s.Overlay);
            else if (stop == "lostReady") Invoke(s.Overlay, "InvalidateToolbarProbe", Reason.LostReady, 0);
            else if (stop == "deadline")
            {
                object session = Field("_toolbarSession").GetValue(s.Overlay)!;
                object repeat = session.GetType().GetField("MissingRepeat", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(session)!;
                repeat.GetType().GetProperty("PlannedTicks")!.SetValue(repeat, 0L);
                s.Overlay.ExpireToolbarProbe(); s.Overlay.ExpireToolbarProbe();
            }
            using JsonDocument json = s.Close();
            string expected = stop switch { "autoLimit" => "AutoLimit", "lostReady" => "LostReady", _ => char.ToUpperInvariant(stop[0]) + stop[1..] };
            Require(json.RootElement.GetProperty("missingRepeat").GetProperty("observation").GetProperty("Abort").GetString() == expected && s.Requests.Count == 1 &&
                Field("_missingRepeatOriginalRequest").GetValue(s.Overlay) == null && !Timer(s.Overlay),
                "Repeat stop must be terminal and release owned data. " + stop);
        }
        foreach (bool timeout in new[] { false, true })
        {
            using var s = new Session(); s.Next = Verdict.Missing; Frames(s.Overlay); Drain();
            var pending = new TaskCompletionSource<Result>(); s.Capture = _ => pending.Task;
            Repeat(s); Require(s.Requests.Count == 2, "Late-worker case must start the repeat.");
            if (timeout) s.Overlay.ExpireToolbarProbe();
            using JsonDocument json = s.Close(); string frozen = s.Summary!;
            pending.SetResult(new(s.Requests[1].Sequence, Verdict.Missing, Reason.None)); Drain(); Frames(s.Overlay);
            Require(s.Summary == frozen && s.Requests.Count == 2 && !Timer(s.Overlay), "Late repeat worker must not publish or start follow-up work.");
        }
    }

    private static void EvidenceSerialization()
    {
        using var s = new Session(); s.Next = Verdict.Ambiguous; Frames(s.Overlay); Drain();
        s.Next = Verdict.Drawn;
        long originalRender = -1;
        s.Capture = request =>
        {
            object render = Field("_lastChromeRender").GetValue(s.Overlay)!;
            originalRender = (long)render.GetType().GetProperty("Number")!.GetValue(render)!;
            render.GetType().GetProperty("Number")!.SetValue(render, 77L);
            long ticks = Stopwatch.GetTimestamp();
            return Task.FromResult(Classify(request, new(request.Present, request.Controls.Select(c => c.Expected).ToImmutableArray(),
                ToolbarProbeSelfChecks.Facts(), ToolbarProbeSelfChecks.Facts(), 0, 1, ticks, ticks + 1, DateTimeOffset.UtcNow)));
        };
        s.Ready(110); Frames(s.Overlay); Drain(); s.Capture = null;
        s.Next = Verdict.Missing; s.Ready(120); Frames(s.Overlay); Drain();
        s.Next = Verdict.Drawn; Repeat(s);
        s.Next = Verdict.Ambiguous; Mark(s.Overlay); Frames(s.Overlay); Drain();
        s.Next = Verdict.Missing; Mark(s.Overlay); Frames(s.Overlay); Drain();
        s.Next = Verdict.Drawn;
        for (int i = 0; i < 4; i++) { Mark(s.Overlay); Frames(s.Overlay); Drain(); }
        s.Ready(130);
        using JsonDocument json = s.Close(); JsonElement root = json.RootElement;
        string? output = Environment.GetEnvironmentVariable("KAIROS_DIAGNOSTIC_LOG_DIRECTORY");
        if (output != null) File.WriteAllText(Path.Combine(output, "maximum-toolbar-summary.json"), s.Summary);
        JsonElement[] slots = new[] { "lastProbe", "firstDrawn", "firstNonDrawn", "firstMissing", "firstMarkedNonDrawn", "firstMarkedMissing" }
            .Select(root.GetProperty).Concat(root.GetProperty("marks").EnumerateArray().Select(m => m.GetProperty("result")))
            .Append(root.GetProperty("missingRepeat").GetProperty("result")).ToArray();
        Require(slots.Length == 11 && slots.Select(p => p.GetProperty("evidenceId").GetInt64()).Distinct().Count() == 11 &&
            root.GetProperty("evidence").GetArrayLength() == 11, "Maximal retention must exercise eleven distinct retained results including four marks and the repeat.");
        foreach (JsonElement slot in slots)
        {
            JsonElement evidence = Evidence(root, slot);
            Require(evidence.GetProperty("Sequence").GetInt64() == slot.GetProperty("seq").GetInt64() &&
                evidence.GetProperty("Revision").GetInt64() == slot.GetProperty("revision").GetInt64() && !slot.TryGetProperty("evidence", out _),
                "Every retained result must resolve exactly one time-correct evidence ID without embedding it again.");
        }
        JsonElement drawn = Evidence(root, root.GetProperty("firstDrawn"));
        Require(drawn.GetProperty("BeforeReference").GetProperty("ContextId").GetInt32() != drawn.GetProperty("BeforeRecheck").GetProperty("ContextId").GetInt32() &&
            Context(root, drawn, "BeforeReference").GetProperty("Snapshot").GetProperty("Render").GetProperty("Number").GetInt64() == originalRender &&
            Context(root, drawn, "BeforeRecheck").GetProperty("Snapshot").GetProperty("Render").GetProperty("Number").GetInt64() == 77,
            "Different before/after contexts must retain their own identities while equal contexts share one finite entry.");
        JsonElement rendering = Context(root, drawn, "BeforeReference").GetProperty("Rendering");
        Require(rendering.GetProperty("UsesPerPixelOpacity")[0].GetString() == "NoPresentationSource" &&
            rendering.GetProperty("MaxHardwareTextureWidth")[0].GetString() == "Known" &&
            rendering.GetProperty("MaxHardwareTextureHeight")[0].GetString() == "Known" &&
            Context(root, drawn, "BeforeReference").GetProperty("Surface").GetProperty("EffectType").GetString() == "DropShadowEffect",
            "Sparse rendering additions must include per-pixel opacity status, both hardware dimensions and the surface effect.");
        Require(!s.Summary!.Contains("\"Bgra\""), "Probe evidence must not contain raw pixels.");
    }

    private static void MissingRepeatUnavailable()
    {
        foreach (bool recheck in new[] { false, true })
        {
            using var s = new Session(); s.Next = Verdict.Missing; Frames(s.Overlay); Drain();
            long original = s.Requests.Single().Sequence;
            int calls = 0;
            s.BeforeReference = () =>
            {
                if (++calls == (recheck ? 2 : 1)) throw new InvalidOperationException("controlled reference failure");
            };
            Repeat(s);
            using JsonDocument json = s.Close();
            JsonElement root = json.RootElement, observation = root.GetProperty("missingRepeat").GetProperty("observation");
            File.WriteAllText(Path.Combine(App.DiagnosticLogDirectory, "repeat-unavailable-" + (recheck ? "recheck" : "build") + ".json"), s.Summary);
            Require(observation.GetProperty("Status").GetString() == "Aborted" &&
                observation.GetProperty("Relation").GetString() == "Unavailable" &&
                observation.GetProperty("Abort").GetString() == "Unavailable" &&
                root.GetProperty("firstMissing").GetProperty("seq").GetInt64() == original &&
                s.Requests.Count == (recheck ? 2 : 1) && !Timer(s.Overlay) &&
                root.GetProperty("missingRepeat").GetProperty("result").GetProperty("code").GetInt32() != 0 &&
                Field("_missingRepeatOriginalRequest").GetValue(s.Overlay) == null,
                "A reference exception must remain Unavailable without claiming a successful Changed comparison or retry. recheck=" + recheck);
        }
    }

    private static void EvidenceIdentity()
    {
        foreach (bool wrongSequence in new[] { false, true })
        {
            using var s = new Session();
            s.Overlay.BeginFrameGesture(new Point(100, 100));
            s.Overlay.UpdateFrameGesture(new Point(400, 300)); s.Overlay.EndFrameGesture();
            s.Capture = request => Task.FromResult(new Result(request.Sequence + (wrongSequence ? 1 : 0), Verdict.Drawn, Reason.None,
                Revision: request.Revision + (wrongSequence ? 0 : 1)));
            Frames(s.Overlay); Drain();
            using JsonDocument json = s.Close();
            JsonElement root = json.RootElement, last = root.GetProperty("lastProbe"), evidence = Evidence(root, last);
            Require(last.GetProperty("reason").GetString() == "ReferenceInvalid" && root.GetProperty("firstDrawn").ValueKind == JsonValueKind.Null &&
                last.GetProperty("seq").GetInt64() == evidence.GetProperty("Sequence").GetInt64(),
                "A mismatched worker identity must not publish a concrete verdict or steal another probe context.");
            JsonElement timing = evidence.GetProperty("Timing"), rendering = Context(root, evidence, "BeforeReference").GetProperty("Rendering");
            Require(timing.GetProperty("ReadyTicks").GetInt64() > 0 && timing.GetProperty("RevisionTicks").GetInt64() > 0 &&
                timing.GetProperty("GestureEndTicks").GetInt64() > 0 &&
                timing.GetProperty("GestureEndTicks").GetInt64() <= evidence.GetProperty("BeforeReference").GetProperty("Ticks").GetInt64(),
                "Evidence must retain observed Ready, revision and gesture-end timing before reference work.");
            Require(rendering.GetProperty("Style")[0].GetString() == "NoPresentationSource" &&
                rendering.GetProperty("ExStyle")[0].GetString() == "NoPresentationSource" &&
                rendering.GetProperty("HwndRenderMode")[0].GetString() == "NoPresentationSource",
                "Unavailable render mode, style and exstyle must retain separate statuses and codes.");
        }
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
