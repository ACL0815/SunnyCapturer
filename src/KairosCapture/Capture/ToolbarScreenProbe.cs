using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Drawing = System.Drawing;
using static KairosCapture.Capture.RegionOverlay;

namespace KairosCapture.Capture;

internal static class ToolbarScreenProbe
{
    internal enum Verdict { Drawn, Missing, Ambiguous, Unknown }
    internal enum Reason { None, LowContrast, MixedPixels, CaptureFailed, BlackCapture, NativeFailure, Hidden, Cloaked,
        Occluded, NativeChanged, Geometry, MonitorCoverage, Dpi, NoControls, ControlsMismatch, ReferenceInvalid,
        NoFrames, Deadline, Superseded, LostReady, Closed, DispatcherShutdown, WorkerFailure, ReferenceBudget, NeverReady, NotRequested }
    internal sealed record Pixels(int Width, int Height, ImmutableArray<byte> Bgra)
    {
        internal bool Valid => Width > 0 && Height > 0 && Bgra.Length == (long)Width * Height * 4;
    }
    internal sealed record Control(Drawing.Rectangle Area, Pixels Expected);
    internal sealed record Request(long Sequence, long Revision, IntPtr Window, Drawing.Rectangle Client, Drawing.Rectangle Area,
        Pixels Present, Pixels Absent, ImmutableArray<byte> Included, ImmutableArray<Control> Controls, long DeadlineTicks);
    internal sealed record NativeFacts(NativeOverlaySnapshot Geometry, DiagnosticNumber Cloaked, DiagnosticNumber Topmost,
        DiagnosticNumber Foreground, DiagnosticNumber ForegroundOwnProcess, DiagnosticNumber Occluded);
    internal sealed record Observation(Pixels? Screen, ImmutableArray<Pixels> Controls, NativeFacts Before, NativeFacts After, int CaptureCode, double CaptureMs,
        long StartedTicks = 0, long EndedTicks = 0, DateTimeOffset? CaptureUtc = null);
    internal sealed record Result(long Sequence, Verdict Verdict, Reason Reason, int Discriminative = 0, int Present = 0,
        int Absent = 0, int ControlsMatched = 0, NativeFacts? Before = null, NativeFacts? After = null, int Code = 0, double CaptureMs = 0,
        long Revision = 0, Drawing.Rectangle? SampleArea = null, long StartedTicks = 0, long EndedTicks = 0, DateTimeOffset? CaptureUtc = null)
    {
        public bool? Drawn => Verdict switch { Verdict.Drawn => true, Verdict.Missing => false, _ => null };
    }
    internal const int Separation = 24, PresentTolerance = 20, AbsentTolerance = 12, MinimumEvidence = 256;
    internal static readonly CaptureQueue Queue = new(Run);
    internal static long DeadlineAfter(int milliseconds) => Stopwatch.GetTimestamp() + (long)(milliseconds * Stopwatch.Frequency / 1000d);
    internal static Result Unknown(long sequence, Reason reason, int code = 0) => new(sequence, Verdict.Unknown, reason, Code: code);

    internal sealed class CaptureQueue(Func<Request, Result> capture)
    {
        private readonly object _gate = new();
        private (Request Request, TaskCompletionSource<Result> Completion)? _latest;
        private bool _running;
        internal Task<Result> Submit(Request request)
        {
            var completion = new TaskCompletionSource<Result>(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (_gate)
            {
                if (_latest is { } replaced) replaced.Completion.SetResult(Unknown(replaced.Request.Sequence, Reason.Superseded));
                _latest = (request, completion);
                if (!_running) { _running = true; _ = Task.Run(Drain); }
            }
            return completion.Task;
        }
        private void Drain()
        {
            while (true)
            {
                (Request Request, TaskCompletionSource<Result> Completion) work;
                lock (_gate)
                {
                    if (_latest == null) { _running = false; return; }
                    work = _latest.Value; _latest = null;
                }
                Result result;
                try { result = Stopwatch.GetTimestamp() > work.Request.DeadlineTicks ? Unknown(work.Request.Sequence, Reason.Deadline) : capture(work.Request); }
                catch (Exception error) { result = Unknown(work.Request.Sequence, Reason.WorkerFailure, error.HResult); }
                work.Completion.SetResult(result);
            }
        }
    }

    internal static Result Run(Request request)
    {
        if (request.Area.Width <= 0 || request.Area.Height <= 0 || request.Area.Width > ToolbarProbeReference.MaximumWidth ||
            request.Area.Height > ToolbarProbeReference.MaximumHeight || !request.Client.Contains(request.Area) ||
            request.Controls.Length > 2 || request.Controls.Any(c => c.Area.Width != 3 || c.Area.Height != 3 || !request.Client.Contains(c.Area)))
            return Unknown(request.Sequence, Reason.Geometry);
        if (Stopwatch.GetTimestamp() > request.DeadlineTicks) return Unknown(request.Sequence, Reason.Deadline);
        Result result = Classify(request, Observe(request));
        return Stopwatch.GetTimestamp() > request.DeadlineTicks ? result with { Verdict = Verdict.Unknown, Reason = Reason.Deadline } : result;
    }
    internal static Result Classify(Request request, Observation observation)
    {
        Result Finish(Verdict verdict, Reason reason, int d = 0, int p = 0, int a = 0, int controls = 0) =>
            new(request.Sequence, verdict, reason, d, p, a, controls, observation.Before, observation.After, observation.CaptureCode, observation.CaptureMs,
                request.Revision, request.Area, observation.StartedTicks, observation.EndedTicks, observation.CaptureUtc);
        if (!request.Present.Valid || !request.Absent.Valid || request.Present.Width != request.Area.Width ||
            request.Present.Height != request.Area.Height || request.Absent.Width != request.Area.Width ||
            request.Absent.Height != request.Area.Height || request.Included.Length != request.Area.Width * request.Area.Height)
            return Finish(Verdict.Unknown, Reason.ReferenceInvalid);
        foreach (NativeFacts facts in new[] { observation.Before, observation.After })
        {
            NativeOverlaySnapshot n = facts.Geometry;
            if (new[] { n.Visible, n.Iconic, n.WindowDpi, facts.Cloaked, facts.Topmost, facts.Foreground,
                facts.ForegroundOwnProcess, facts.Occluded, n.PerMonitorV2 }.Any(v => v.Status != ObservationStatus.Known))
                return Finish(Verdict.Unknown, Reason.NativeFailure);
            if (n.Visible.Value != 1 || n.Iconic.Value != 0) return Finish(Verdict.Unknown, Reason.Hidden);
            if (facts.Cloaked.Value != 0) return Finish(Verdict.Unknown, Reason.Cloaked);
            if (facts.Occluded.Value != 0) return Finish(Verdict.Unknown, Reason.Occluded);
            if (n.PerMonitorV2.Value != 1) return Finish(Verdict.Unknown, Reason.Dpi);
            if (!EqualsRect(n.ClientScreen, request.Client)) return Finish(Verdict.Unknown, Reason.Geometry);
            if (n.MonitorStatus != ObservationStatus.Known || !Covered(request.Area, n.Monitors) ||
                request.Controls.Any(c => !Covered(c.Area, n.Monitors))) return Finish(Verdict.Unknown, Reason.MonitorCoverage);
            var hits = n.Monitors.Where(m => m.Bounds.Status == ObservationStatus.Known && m.Bounds.Rectangle.IntersectsWith(
                new System.Windows.Rect(request.Area.X, request.Area.Y, request.Area.Width, request.Area.Height))).ToArray();
            if (hits.Any(m => m.DpiX.Status != ObservationStatus.Known || m.DpiY.Status != ObservationStatus.Known) ||
                hits.Select(m => (m.DpiX.Value, m.DpiY.Value)).Distinct().Count() > 1) return Finish(Verdict.Unknown, Reason.Dpi);
        }
        if (!NativeEquivalent(observation.Before, observation.After)) return Finish(Verdict.Unknown, Reason.NativeChanged);
        if (observation.CaptureCode != 0 || observation.Screen is not { Valid: true } screen ||
            screen.Width != request.Area.Width || screen.Height != request.Area.Height) return Finish(Verdict.Unknown, Reason.CaptureFailed);
        if (!screen.Bgra.Where((_, i) => i % 4 != 3).Any(v => v != 0)) return Finish(Verdict.Unknown, Reason.BlackCapture);
        int discriminative = 0, present = 0, absent = 0;
        for (int pixel = 0; pixel < request.Included.Length; pixel++)
        {
            if (request.Included[pixel] == 0) continue;
            int offset = pixel * 4;
            if (Distance(request.Present, request.Absent, offset) < Separation) continue;
            discriminative++;
            int dp = Distance(screen, request.Present, offset), da = Distance(screen, request.Absent, offset);
            if (dp <= PresentTolerance && da > AbsentTolerance) present++;
            if (da <= AbsentTolerance && dp > PresentTolerance) absent++;
        }
        if (discriminative < MinimumEvidence) return Finish(Verdict.Ambiguous, Reason.LowContrast, discriminative, present, absent);
        if (present >= discriminative * .60 && absent <= discriminative * .05)
            return Finish(Verdict.Drawn, Reason.None, discriminative, present, absent);
        if (absent < discriminative * .90) return Finish(Verdict.Ambiguous, Reason.MixedPixels, discriminative, present, absent);
        if (request.Controls.Length < 2) return Finish(Verdict.Unknown, Reason.NoControls, discriminative, present, absent);
        int matched = 0;
        for (int i = 0; i < request.Controls.Length && i < observation.Controls.Length; i++)
        {
            Pixels expected = request.Controls[i].Expected, actual = observation.Controls[i];
            if (actual.Valid && expected.Valid && actual.Width == expected.Width && actual.Height == expected.Height &&
                Enumerable.Range(0, expected.Width * expected.Height).All(p => Distance(expected, actual, p * 4) <= 12)) matched++;
        }
        return matched >= 2 ? Finish(Verdict.Missing, Reason.None, discriminative, present, absent, matched) :
            Finish(Verdict.Unknown, Reason.ControlsMismatch, discriminative, present, absent, matched);
    }

    internal static bool NativeEquivalent(NativeFacts a, NativeFacts b) =>
        a.Cloaked == b.Cloaked && a.Topmost == b.Topmost && a.Foreground == b.Foreground &&
        a.ForegroundOwnProcess == b.ForegroundOwnProcess && a.Occluded == b.Occluded &&
        a.Geometry.ClientScreen == b.Geometry.ClientScreen && a.Geometry.Window == b.Geometry.Window &&
        a.Geometry.Visible == b.Geometry.Visible && a.Geometry.Iconic == b.Geometry.Iconic &&
        a.Geometry.WindowDpi == b.Geometry.WindowDpi && a.Geometry.PerMonitorV2 == b.Geometry.PerMonitorV2 &&
        a.Geometry.Monitors.SequenceEqual(b.Geometry.Monitors);

    private static int Distance(Pixels a, Pixels b, int offset) => Math.Max(Math.Abs(a.Bgra[offset] - b.Bgra[offset]),
        Math.Max(Math.Abs(a.Bgra[offset + 1] - b.Bgra[offset + 1]), Math.Abs(a.Bgra[offset + 2] - b.Bgra[offset + 2])));
    internal static bool EqualsRect(DiagnosticRect a, Drawing.Rectangle b) => a.Status == ObservationStatus.Known &&
        a.X == b.X && a.Y == b.Y && a.Width == b.Width && a.Height == b.Height;
    internal static Drawing.Rectangle RoundOut(DiagnosticRect rect) => new((int)Math.Floor(rect.X), (int)Math.Floor(rect.Y),
        (int)Math.Ceiling(rect.X + rect.Width) - (int)Math.Floor(rect.X), (int)Math.Ceiling(rect.Y + rect.Height) - (int)Math.Floor(rect.Y));
    internal static bool Covered(Drawing.Rectangle area, ImmutableArray<MonitorObservation> monitors)
    {
        var remaining = new List<Drawing.Rectangle> { area };
        foreach (MonitorObservation monitor in monitors)
        {
            if (monitor.Bounds.Status != ObservationStatus.Known) continue;
            Drawing.Rectangle cover = RoundOut(monitor.Bounds);
            var next = new List<Drawing.Rectangle>();
            foreach (Drawing.Rectangle r in remaining)
            {
                Drawing.Rectangle hit = Drawing.Rectangle.Intersect(r, cover);
                if (hit.IsEmpty) { next.Add(r); continue; }
                if (hit.Top > r.Top) next.Add(new(r.Left, r.Top, r.Width, hit.Top - r.Top));
                if (hit.Bottom < r.Bottom) next.Add(new(r.Left, hit.Bottom, r.Width, r.Bottom - hit.Bottom));
                if (hit.Left > r.Left) next.Add(new(r.Left, hit.Top, hit.Left - r.Left, hit.Height));
                if (hit.Right < r.Right) next.Add(new(hit.Right, hit.Top, r.Right - hit.Right, hit.Height));
            }
            remaining = next;
        }
        return remaining.Count == 0;
    }

    internal static Observation Observe(Request request)
    {
        long started = Stopwatch.GetTimestamp();
        DateTimeOffset utc = DateTimeOffset.UtcNow;
        NativeFacts before = ReadFacts(request);
        Pixels? screen = null;
        var controls = ImmutableArray.CreateBuilder<Pixels>();
        int code = 0;
        try
        {
            screen = Capture(request.Area);
            foreach (Control control in request.Controls) controls.Add(Capture(control.Area));
        }
        catch (System.ComponentModel.Win32Exception error) { code = error.NativeErrorCode; }
        NativeFacts after = ReadFacts(request);
        return new(screen, controls.ToImmutable(), before, after, code, Stopwatch.GetElapsedTime(started).TotalMilliseconds,
            started, Stopwatch.GetTimestamp(), utc);
    }

    internal static NativeFacts ReadFacts(Request request)
    {
        NativeOverlaySnapshot geometry = ReadNativeSnapshot(request.Window);
        int cloakCode = DwmGetWindowAttribute(request.Window, 14, out int cloaked, sizeof(int));
        Marshal.SetLastPInvokeError(0);
        long style = GetWindowLongPtr(request.Window, -20).ToInt64();
        int styleCode = Marshal.GetLastPInvokeError();
        IntPtr foreground = GetForegroundWindow();
        uint thread = GetWindowThreadProcessId(foreground, out uint process);
        var foregroundValue = foreground != IntPtr.Zero ? new DiagnosticNumber(ObservationStatus.Known, foreground == request.Window ? 1 : 0) :
            new DiagnosticNumber(ObservationStatus.NotObserved);
        DiagnosticNumber occluded = Occlusion(request);
        return new(geometry, cloakCode == 0 ? new(ObservationStatus.Known, cloaked) : new(ObservationStatus.NativeFailure, Code: cloakCode),
            style != 0 || styleCode == 0 ? new(ObservationStatus.Known, (style & 8) != 0 ? 1 : 0) : new(ObservationStatus.NativeFailure, Code: styleCode),
            foregroundValue, thread != 0 ? new(ObservationStatus.Known, process == Environment.ProcessId ? 1 : 0) :
                new(ObservationStatus.NativeFailure, Code: Marshal.GetLastWin32Error()), occluded);
    }

    private static DiagnosticNumber Occlusion(Request request)
    {
        IntPtr window = GetTopWindow(IntPtr.Zero);
        for (int count = 0; window != IntPtr.Zero && count < 2048; count++, window = GetWindow(window, 2))
        {
            if (window == request.Window) return new(ObservationStatus.Known, 0);
            if (!IsWindowVisible(window)) continue;
            int status = DwmGetWindowAttribute(window, 14, out int cloaked, sizeof(int));
            if (status != 0) return new(ObservationStatus.NativeFailure, Code: status);
            if (cloaked != 0) continue;
            if (!GetWindowRect(window, out NativeRect rect)) return new(ObservationStatus.NativeFailure, Code: Marshal.GetLastWin32Error());
            var bounds = Drawing.Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
            if (bounds.IntersectsWith(request.Area) || request.Controls.Any(c => bounds.IntersectsWith(c.Area))) return new(ObservationStatus.Known, 1);
        }
        return new(ObservationStatus.NativeFailure, Code: 1400);
    }

    private static Pixels Capture(Drawing.Rectangle area)
    {
        using var bitmap = new Drawing.Bitmap(area.Width, area.Height, Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (Drawing.Graphics graphics = Drawing.Graphics.FromImage(bitmap))
        {
            IntPtr source = GetDC(IntPtr.Zero);
            if (source == IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            IntPtr target = graphics.GetHdc();
            try
            {
                if (!BitBlt(target, 0, 0, area.Width, area.Height, source, area.X, area.Y, 0x40CC0020))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            }
            finally { graphics.ReleaseHdc(target); ReleaseDC(IntPtr.Zero, source); }
        }
        Drawing.Imaging.BitmapData data = bitmap.LockBits(new(0, 0, area.Width, area.Height), Drawing.Imaging.ImageLockMode.ReadOnly,
            Drawing.Imaging.PixelFormat.Format32bppArgb);
        try
        {
            var bytes = new byte[area.Width * area.Height * 4];
            for (int y = 0; y < area.Height; y++) Marshal.Copy(data.Scan0 + y * data.Stride, bytes, y * area.Width * 4, area.Width * 4);
            return new(area.Width, area.Height, ImmutableArray.CreateRange(bytes));
        }
        finally { bitmap.UnlockBits(data); }
    }

    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)] private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", SetLastError = true)] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    [DllImport("user32.dll")] private static extern IntPtr GetTopWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr window, uint command);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool GetWindowRect(IntPtr window, out NativeRect rect);
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr window, IntPtr dc);
    [DllImport("gdi32.dll", SetLastError = true)] private static extern bool BitBlt(IntPtr target, int x, int y, int width, int height, IntPtr source, int sourceX, int sourceY, uint operation);
}
