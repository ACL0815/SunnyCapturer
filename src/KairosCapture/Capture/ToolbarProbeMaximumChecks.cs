using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static KairosCapture.Capture.ToolbarScreenProbe;

namespace KairosCapture.Capture;

internal static class ToolbarProbeMaximumChecks
{
    internal static void Run()
    {
        string summary = RegionOverlay.MaximumToolbarSummaryForCheck();
        using JsonDocument json = JsonDocument.Parse(summary);
        JsonElement root = json.RootElement;
        Require(root.GetProperty("evidence").GetArrayLength() == 11 && root.GetProperty("probeContexts").GetArrayLength() == 22,
            "The full fixture must retain eleven different evidence and twenty-two different context bodies.");
        Require(root.GetProperty("probeContexts").EnumerateArray().Select(c => c.GetRawText()).Distinct().Count() == 22,
            "Different observed context bodies must never be merged.");
        JsonElement[] slots = new[] { "lastProbe", "firstDrawn", "firstNonDrawn", "firstMissing", "firstMarkedNonDrawn", "firstMarkedMissing" }
            .Select(root.GetProperty).Concat(root.GetProperty("marks").EnumerateArray().Select(m => m.GetProperty("result")))
            .Append(root.GetProperty("missingRepeat").GetProperty("result")).ToArray();
        Require(slots.Select(s => s.GetProperty("evidenceId").GetInt64()).Distinct().Count() == 11 &&
            root.GetProperty("referenceCallbacks").GetArrayLength() == 24 && root.GetProperty("marks").GetArrayLength() == 4,
            "Every retained slot and finite callback/mark list must be full and distinct.");
        foreach (JsonElement slot in slots)
        {
            JsonElement evidence = root.GetProperty("evidence").EnumerateArray().Single(e =>
                e.GetProperty("Generation").GetInt64() == slot.GetProperty("evidenceId").GetInt64());
            Require(evidence.GetProperty("Sequence").GetInt64() == slot.GetProperty("seq").GetInt64() &&
                evidence.GetProperty("Revision").GetInt64() == slot.GetProperty("revision").GetInt64() && !slot.TryGetProperty("evidence", out _),
                "Every result must resolve exactly one matching evidence without repeating its body.");
            long before = evidence.GetProperty("BeforeReference").GetProperty("Ticks").GetInt64();
            long after = evidence.GetProperty("BeforeRecheck").GetProperty("Ticks").GetInt64();
            Require(evidence.GetProperty("Frames").GetArrayLength() == 3 &&
                evidence.GetProperty("Frames")[2].GetProperty("CallbackTicks").GetInt64() <= before &&
                before <= slot.GetProperty("captureStartedTicks").GetInt64() &&
                slot.GetProperty("captureEndedTicks").GetInt64() <= after && after <= root.GetProperty("endTicks").GetInt64() &&
                evidence.GetProperty("BeforeReference").GetProperty("Utc").GetDateTimeOffset() <
                evidence.GetProperty("BeforeRecheck").GetProperty("Utc").GetDateTimeOffset(),
                "Frames, reference, capture and recheck must retain ordered monotonic and UTC observations.");
        }
        foreach (JsonElement context in root.GetProperty("probeContexts").EnumerateArray())
        {
            Require(context.GetProperty("Snapshot").GetProperty("Dpi").GetProperty("ToDevice")[0].GetString() == "Known" &&
                context.GetProperty("Snapshot").GetProperty("Dpi").GetProperty("SceneToClient")[0].GetString() == "Known" &&
                context.GetProperty("Rendering").EnumerateObject().All(p => p.Value[0].GetString() == "Known") &&
                context.GetProperty("Snapshot").GetProperty("Toolbar").GetProperty("Clips").GetArrayLength() == 3 &&
                context.GetProperty("Snapshot").GetProperty("Scene").GetProperty("Clips").GetArrayLength() == 2 &&
                context.GetProperty("Surface").GetProperty("CacheType").GetString() == "BitmapCache" &&
                context.GetProperty("Glass").GetProperty("CacheType").GetString() == "BitmapCache",
                "The full fixture must contain known DPI/rendering, all ancestor clips and populated effect/cache observations.");
        }
        Require(root.GetProperty("nativeAtEnd").GetProperty("Monitors").GetArrayLength() == 4 &&
            root.GetProperty("nativeAtEnd").GetProperty("WindowDpi").GetProperty("Status").GetString() == "Known" &&
            root.GetProperty("dpiAtEnd").GetProperty("ToDevice").GetProperty("Status").GetString() == "Known" &&
            !summary.Contains("\"Bgra\"") && !summary.Contains("secret", StringComparison.OrdinalIgnoreCase),
            "Known native/DPI observations must be populated without raw pixels or private content.");
        using (JsonDocument shared = JsonDocument.Parse(RegionOverlay.MaximumToolbarSummaryForCheck(equalBodies: true)))
        {
            Require(shared.RootElement.GetProperty("probeContexts").GetArrayLength() == 1 &&
                shared.RootElement.GetProperty("evidence").EnumerateArray()
                    .SelectMany(e => new[] { e.GetProperty("BeforeReference"), e.GetProperty("BeforeRecheck") })
                    .Select(c => c.GetProperty("Ticks").GetInt64()).Distinct().Count() == 22,
                "Equal context data may share a body while all twenty-two observation times remain separate.");
        }

        string directory = Path.Combine(App.DiagnosticLogDirectory, "maximum-retention-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "maximum-toolbar-summary.json"), summary);
        var expected = new Dictionary<int, string>();
        var rows = new List<object>();
        var violations = new List<string>();
        int bytes = Encoding.UTF8.GetByteCount(summary), lineBytes = bytes + Encoding.UTF8.GetByteCount(Environment.NewLine), maximumLineBytes = lineBytes;
        int perSegment = App.OverlaySessionLogLimit / lineBytes;
        int appends = 4 * (perSegment + 1) + 1, rotations = 0, minimum = int.MaxValue;
        string log = Path.Combine(directory, "overlay-sessions.log");
        for (int id = 1; id <= appends; id++)
        {
            JsonObject capture = JsonNode.Parse(summary)!.AsObject();
            capture["capture"] = id;
            string row = capture.ToJsonString();
            maximumLineBytes = Math.Max(maximumLineBytes, Encoding.UTF8.GetByteCount(row) + Encoding.UTF8.GetByteCount(Environment.NewLine));
            expected.Add(id, row);
            long beforeBytes = File.Exists(log) ? new FileInfo(log).Length : 0;
            Require(App.AppendOverlaySession(directory, row).Status == RegionOverlay.LogWriteStatus.Written, "Actual summary writer must accept the full fixture.");
            long currentBytes = new FileInfo(log).Length;
            if (currentBytes < beforeBytes) rotations++;
            string[] retained = (File.Exists(log + ".previous") ? File.ReadAllLines(log + ".previous") : Array.Empty<string>())
                .Concat(File.ReadAllLines(log)).ToArray();
            int[] ids = retained.Select(r => { using var doc = JsonDocument.Parse(r); return doc.RootElement.GetProperty("capture").GetInt32(); }).ToArray();
            int[] missing = Enumerable.Range(Math.Max(1, id - 23), Math.Min(id, 24)).Except(ids).ToArray();
            Require(ids.Distinct().Count() == ids.Length && retained.All(r =>
            {
                using var doc = JsonDocument.Parse(r);
                return expected[doc.RootElement.GetProperty("capture").GetInt32()] == r;
            }), "Every retained capture must be unique and byte-for-byte complete after each append.");
            long previousBytes = File.Exists(log + ".previous") ? new FileInfo(log + ".previous").Length : 0;
            Require(currentBytes <= App.OverlaySessionLogLimit && previousBytes <= App.OverlaySessionLogLimit, "Both segments must respect their byte bound.");
            if (missing.Length != 0) violations.Add($"append={id} missing={string.Join(',', missing)} retained={ids.Length}");
            if (id >= 24) minimum = Math.Min(minimum, ids.Length);
            rows.Add(new { append = id, rotations, currentBytes, previousBytes, ids, missing });
        }
        File.WriteAllText(Path.Combine(directory, "rotation-observations.json"), JsonSerializer.Serialize(new
        {
            bytes, lineBytes, maximumLineBytes, segmentBytes = App.OverlaySessionLogLimit, appends, rotations, minimumRetained = minimum,
            reservePerSegmentBytes = App.OverlaySessionLogLimit - 24L * maximumLineBytes, rows, violations
        }));
        Console.WriteLine($"Maximum toolbar retention bytes={bytes} evidence=11 contexts=22 appends={appends} rotations={rotations} minimumRetained={minimum} evidencePath={directory}");
        Require(rotations >= 4, "The writer check must replace previous multiple times.");
        Require(violations.Count == 0, "Last twenty-four full capture identities must survive EVERY append. " + string.Join("; ", violations.Take(4)));
        Require(26L * maximumLineBytes <= App.OverlaySessionLogLimit,
            "One segment must hold twenty-four full summaries plus two complete summaries of reserve.");
    }

    private static void Require(bool value, string message) { if (!value) throw new SelfCheckFailure(message); }
}

internal sealed partial class RegionOverlay
{
    internal static string MaximumToolbarSummaryForCheck(bool equalBodies = false)
    {
        string? summary = null;
        var bitmap = BitmapSource.Create(1024, 768, 96, 96, PixelFormats.Bgra32, null, new byte[1024 * 768 * 4], 4096);
        bitmap.Freeze();
        var native = ToolbarProbeSelfChecks.Facts().Geometry;
        native = native with { Monitors = Enumerable.Range(0, 4).Select(i => native.Monitors[0] with { Index = i,
            Bounds = new(ObservationStatus.Known, -3840 + 1920 * i, -1080, 1920, 1080),
            Workarea = new(ObservationStatus.Known, -3840 + 1920 * i, -1080, 1920, 1040) }).ToImmutableArray() };
        var overlay = new RegionOverlay(bitmap, new(-1600, -900, 1024, 768), settings: new() { OverlayDiagnosticsEnabled = true },
            logState: _ => { }, readNativeSnapshot: _ => native,
            appendTraceSnapshot: _ => new(LogWriteStatus.Written), appendSessionSummary: row => { summary = row; return new(LogWriteStatus.Written); });
        try
        {
            overlay.SetRegion(new(100, 100, 300, 200));
            overlay.PreviewRoot.Measure(new(1024, 768)); overlay.PreviewRoot.Arrange(new Rect(0, 0, 1024, 768)); overlay.PreviewRoot.UpdateLayout();
            overlay.DetachToolbarWait(); overlay._toolbarProbePhase = ToolbarProbePhase.Idle;
            OverlaySnapshot snapshot = overlay.ReadDiagnosticSnapshot();
            ProbeContext context = overlay.ReadProbeContext(snapshot);
            long end = Stopwatch.GetTimestamp(), start = end - 20 * Stopwatch.Frequency;
            DateTimeOffset utc = DateTimeOffset.UtcNow.AddSeconds(-20);
            DiagnosticRect rect = new(ObservationStatus.Known, -1234.1234567890123, -567.1234567890123, 999.1234567890123, 255.1234567890123);
            DiagnosticMatrix matrix = new(ObservationStatus.Known, 1.123456789012345, 0.123456789012345, 0.234567890123456, 1.234567890123456, -1234.1234567890123, -567.1234567890123);
            DpiObservation dpi = new(1.25, 1.5, 1.25, 1.5, matrix, matrix, rect, rect);
            var evidence = Enumerable.Range(0, 11).Select(i =>
            {
                long ticks = start + (i + 1) * 3 * Stopwatch.Frequency / 2;
                long sequence = 1000000000L + i, generation = 2000000000L + i, revision = 3000000000L;
                ProbeContext Body(int phase)
                {
                    int index = equalBodies ? 0 : 2 * i + phase;
                    long observed = ticks + phase * 3000;
                    ProbeLayout Layout(int count) => context.Snapshot.Toolbar with
                    {
                        Visibility = Visibility.Visible, IsVisible = true, Opacity = 0.9876543210123456,
                        Width = 999.1234567890123, Height = 255.1234567890123, Calculated = rect, MeasuredScreen = rect,
                        ClippedScene = rect, ToClient = matrix,
                        Clips = Enumerable.Range(0, count).Select(d => new ClipObservation(d, true, true, 0.9876543210123456, rect, rect, ClipAccuracy.BoundsOnly)).ToImmutableArray()
                    };
                    return context with
                    {
                        Ticks = observed, Utc = utc.AddSeconds((observed - start) / (double)Stopwatch.Frequency),
                        Snapshot = context.Snapshot with { Selection = rect, Desktop = rect, Dpi = dpi,
                            State = context.Snapshot.State with { Revision = revision, PointX = 123.12345678901234, PointY = 234.12345678901234 },
                            Render = new(4000000000L + index, start + index, revision, FrameChromeState.Ready, rect, 8),
                            Toolbar = Layout(3), Scene = Layout(2) },
                        ChildClip = new(ObservationStatus.Known, "RectangleGeometry", rect, ReadNumber(24), ReadNumber(24), matrix, matrix, true),
                        Glass = new("CroppedBitmap", ReadNumber(1024), ReadNumber(768), rect, "CachedBitmap", ReadNumber(1024), ReadNumber(768), true,
                            "BitmapCache", ReadNumber(1.23456789012345), "BlurEffect", ReadNumber(18.1234567890123), ReadNumber(999.1234567890123), ReadNumber(255.1234567890123), rect),
                        Rendering = new(ReadNumber(2), ReadNumber(0), ReadNumber(0), ReadNumber(0x96000000), ReadNumber(0x08080088), ReadNumber(1), ReadNumber(1), ReadNumber(16384), ReadNumber(16384)),
                        Surface = new("DropShadowEffect", ReadNumber(24.1234567890123), ReadNumber(6.12345678901234), ReadNumber(.9876543210123456), "BitmapCache", ReadNumber(1.23456789012345))
                    };
                }
                Verdict verdict = i is 0 or 4 ? Verdict.Ambiguous : i is 2 or 5 ? Verdict.Missing : Verdict.Drawn;
                var facts = ToolbarProbeSelfChecks.Facts() with { Geometry = native };
                return new ProbeEvidence(sequence, generation, revision, new(start, start, start, GestureEnd.Released),
                    Enumerable.Range(0, 3).Select(f => new CompositionObservation((3 * i + f + 1) * 160000L, ticks - 3 + f)).ToImmutableArray(), Body(0), Body(1),
                    new(sequence, verdict, verdict == Verdict.Ambiguous ? Reason.MixedPixels : Reason.None, 281600, 281600, 281600, 2,
                        facts, facts, CaptureMs: 12.12345678901234, Revision: revision, SampleArea: new(-1600, -900, 1100, 256),
                        StartedTicks: ticks + 1000, EndedTicks: ticks + 2000, CaptureUtc: utc.AddSeconds((ticks + 1000 - start) / (double)Stopwatch.Frequency)));
            }).ToArray();
            ToolbarSession session = overlay._toolbarSession!;
            session.StartTicks = start; session.StartUtc = utc; session.CloseStartedUtc = utc.AddSeconds(9);
            session.PreClose = snapshot; session.Latest = snapshot with { Native = native, Dpi = dpi };
            session.Last = evidence[10]; session.FirstDrawn = evidence[1]; session.FirstNonDrawn = evidence[0]; session.FirstMissing = evidence[2];
            session.FirstMarkedNonDrawn = evidence[4]; session.FirstMarkedMissing = evidence[5]; session.Marks.Clear();
            foreach (ProbeEvidence e in evidence.Skip(6).Take(4)) session.Marks.Add(new(e.Sequence, e.BeforeReference!.Utc, e));
            session.MissingRepeat = new(evidence[2].Sequence, evidence[2].Generation, evidence[2].Revision, evidence[2].Result!.StartedTicks,
                evidence[2].Result!.EndedTicks + Stopwatch.Frequency, evidence[3].Sequence, evidence[3].Generation, RepeatStatus.Completed,
                Relation: ReferenceRelation.Same, CaptureIntervalTicks: evidence[3].Result!.StartedTicks - evidence[2].Result!.StartedTicks,
                FinishedTicks: evidence[3].BeforeRecheck!.Ticks, Result: evidence[3]);
            session.ReferenceCallbacks.Clear();
            foreach (int i in Enumerable.Range(0, 24)) session.ReferenceCallbacks.Add(new("recheck-present-controls", 12.123456789012345, 281600, 563200));
            session.MarkOverflow = 2; session.ReferenceCallbackOverflow = 100; session.Closed = true;
            session.Started = 11; session.Completed = 11; session.AutoRequests = 5;
            foreach (ProbeEvidence e in evidence) session.VerdictCounts[(int)e.Result!.Verdict]++;
            overlay.QueueToolbarSummary();
            if (!overlay.SummaryWrite!.Wait(3000) || summary == null) throw new SelfCheckFailure("Maximum summary was not delivered.");
            return summary;
        }
        finally { overlay.Cancel(); overlay.SummaryWrite?.Wait(3000); }
    }
}
