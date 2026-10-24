using System;
using System.Collections.Immutable;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drawing = System.Drawing;
using static KairosCapture.Capture.RegionOverlay;
using static KairosCapture.Capture.ToolbarScreenProbe;

namespace KairosCapture.Capture;

internal static class FullReferenceBaseline
{
    internal const int MaximumWidth = 1100, MaximumHeight = 256;
    internal static Request Create(long sequence, long revision, IntPtr window, Drawing.Rectangle desktop,
        FrameworkElement toolbar, FrameworkElement scene, BitmapSource frozen, DiagnosticRect measured, DiagnosticRect sceneScreen,
        Int32Rect selection, ImmutableArray<Point> handles, DiagnosticRect? excludedChrome = null)
    {
        if (measured.Status != ObservationStatus.Known || !EqualsRect(sceneScreen, desktop) ||
            measured.Width <= 0 || measured.Height <= 0 || measured.Width > MaximumWidth || measured.Height > MaximumHeight)
            throw new InvalidOperationException("Measured reference geometry is unavailable or unsupported.");
        Drawing.Rectangle area = RoundOut(measured);
        if (!desktop.Contains(area) || toolbar.ActualWidth <= 0 || toolbar.ActualHeight <= 0 ||
            !toolbar.IsMeasureValid || !toolbar.IsArrangeValid) throw new InvalidOperationException("Reference layout is not valid.");
        var converted = frozen.Format == PixelFormats.Bgra32 ? frozen : new FormatConvertedBitmap(frozen, PixelFormats.Bgra32, null, 0);
        var absentBytes = new byte[area.Width * area.Height * 4];
        converted.CopyPixels(new(area.X - desktop.X, area.Y - desktop.Y, area.Width, area.Height), absentBytes, area.Width * 4, 0);
        for (int i = 0; i < absentBytes.Length; i += 4)
        {
            absentBytes[i] = Dim(absentBytes[i], 19);
            absentBytes[i + 1] = Dim(absentBytes[i + 1], 14);
            absentBytes[i + 2] = Dim(absentBytes[i + 2], 9);
            absentBytes[i + 3] = 255;
        }
        var absent = new Pixels(area.Width, area.Height, ImmutableArray.CreateRange(absentBytes));
        var expectedAbsent = BitmapSource.Create(area.Width, area.Height, 96, 96, PixelFormats.Bgra32, null, absentBytes, area.Width * 4);
        var visual = new DrawingVisual();
        using (DrawingContext drawing = visual.RenderOpen())
        {
            drawing.DrawImage(expectedAbsent, new Rect(0, 0, area.Width, area.Height));
            var brush = new VisualBrush(scene) { AutoLayoutContent = false, Stretch = Stretch.Fill,
                ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(area.X - desktop.X, area.Y - desktop.Y, area.Width, area.Height) };
            drawing.DrawRectangle(brush, null, new Rect(0, 0, area.Width, area.Height));
        }
        var render = new RenderTargetBitmap(area.Width, area.Height, 96, 96, PixelFormats.Pbgra32);
        render.Render(visual);
        var presentBytes = new byte[absentBytes.Length];
        render.CopyPixels(presentBytes, area.Width * 4, 0);
        var included = ImmutableArray.CreateBuilder<byte>(area.Width * area.Height);
        var excludedSelection = new Rect(desktop.X + selection.X - 6, desktop.Y + selection.Y - 6, selection.Width + 12, selection.Height + 12);
        for (int y = 0; y < area.Height; y++) for (int x = 0; x < area.Width; x++)
        {
            bool edge = x < 24 || x >= area.Width - 24 || y < 4 || y >= area.Height - 4;
            bool chrome = excludedChrome is { Status: ObservationStatus.Known } chip &&
                new Rect(chip.X - 24, chip.Y - 24, chip.Width + 48, chip.Height + 48).Contains(area.X + x, area.Y + y);
            included.Add(!edge && !chrome && !excludedSelection.Contains(area.X + x, area.Y + y) ? (byte)1 : (byte)0);
        }
        var controls = ImmutableArray.CreateBuilder<Control>();
        foreach (Point center in handles)
        {
            if (controls.Count == 2) break;
            var patch = new Drawing.Rectangle(desktop.X + (int)Math.Round(center.X) - 1, desktop.Y + (int)Math.Round(center.Y) - 1, 3, 3);
            if (!desktop.Contains(patch) || area.IntersectsWith(patch)) continue;
            var source = new byte[36];
            converted.CopyPixels(new(patch.X - desktop.X, patch.Y - desktop.Y, 3, 3), source, 12, 0);
            bool distinguishable = true;
            for (int i = 0; i < source.Length; i += 4)
            {
                int raw = Math.Max(Math.Abs(source[i] - 118), Math.Max(Math.Abs(source[i + 1] - 181), Math.Abs(source[i + 2] - 211)));
                int dim = Math.Max(Math.Abs(Dim(source[i], 19) - 118), Math.Max(Math.Abs(Dim(source[i + 1], 14) - 181), Math.Abs(Dim(source[i + 2], 9) - 211)));
                if (raw < Separation || dim < Separation) distinguishable = false;
                source[i] = 118; source[i + 1] = 181; source[i + 2] = 211; source[i + 3] = 255;
            }
            if (distinguishable) controls.Add(new(patch, new(3, 3, ImmutableArray.CreateRange(source))));
        }
        return new(sequence, revision, window, desktop, area, new(area.Width, area.Height, ImmutableArray.CreateRange(presentBytes)),
            absent, included.MoveToImmutable(), controls.ToImmutable(), DeadlineAfter(1200));
    }

    internal static byte Dim(byte channel, int mask) => (byte)((channel * 105 + mask * 150 + 127) / 255);
    internal static bool SameReference(Request a, Request b) => a.Area == b.Area && a.Client == b.Client &&
        a.Present.Bgra.SequenceEqual(b.Present.Bgra) && a.Absent.Bgra.SequenceEqual(b.Absent.Bgra) &&
        a.Included.SequenceEqual(b.Included) && a.Controls.Length == b.Controls.Length &&
        a.Controls.Zip(b.Controls).All(pair => pair.First.Area == pair.Second.Area && pair.First.Expected.Bgra.SequenceEqual(pair.Second.Expected.Bgra));
}
