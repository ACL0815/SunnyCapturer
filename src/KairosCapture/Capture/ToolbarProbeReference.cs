using System;
using System.Collections.Immutable;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drawing = System.Drawing;
using static KairosCapture.Capture.RegionOverlay;
using static KairosCapture.Capture.ToolbarScreenProbe;

namespace KairosCapture.Capture;

internal static class ToolbarProbeReference
{
    internal const int MaximumWidth = 1100, MaximumHeight = 256;
    internal sealed record CallbackCost(string Stage, double Milliseconds, int RenderedPixels, int BufferedPixels, bool Completed = true);

    internal static async Task<Request> CreateAsync(long sequence, long revision, IntPtr window, Drawing.Rectangle desktop,
        FrameworkElement toolbar, FrameworkElement surface, FrameworkElement scene, BitmapSource frozen, DiagnosticRect measured, DiagnosticRect sceneScreen,
        Int32Rect selection, ImmutableArray<Point> handles, DiagnosticRect? excludedChrome = null,
        Func<bool>? isCurrent = null, Action<CallbackCost>? recordCost = null)
    {
        scene.Dispatcher.VerifyAccess();
        Builder? builder = null;
        async Task Step(string stage, Action action, int renderedPixels = 0)
        {
            await scene.Dispatcher.InvokeAsync(() =>
            {
                long started = Stopwatch.GetTimestamp();
                bool completed = false;
                try
                {
                    if (isCurrent?.Invoke() == false) throw new OperationCanceledException();
                    action(); completed = true;
                    if (isCurrent?.Invoke() == false) throw new OperationCanceledException();
                }
                finally
                {
                    recordCost?.Invoke(new(stage, Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                        completed ? renderedPixels : 0, builder == null ? 0 : builder.Area.Width * builder.Area.Height, completed));
                }
            }, DispatcherPriority.Background);
        }
        await Step("prepare", () => builder = new(desktop, toolbar, surface, frozen, measured, sceneScreen, selection, handles, excludedChrome));
        for (int i = 0; i < builder!.Patches.Length; i++)
        {
            int index = i;
            await Step("scene-patch-" + index, () => builder.RenderPatch(scene, desktop, builder.Patches[index]), 32 * 32);
        }
        Request? request = null;
        await Step("assemble", () => request = new(sequence, revision, window, desktop, builder.Area,
            new(builder.Area.Width, builder.Area.Height, ImmutableArray.CreateRange(builder.Present)),
            new(builder.Area.Width, builder.Area.Height, ImmutableArray.CreateRange(builder.Absent)),
            ImmutableArray.CreateRange(builder.Included), builder.Controls, DeadlineAfter(1200)));
        return request!;
    }

    private sealed class Builder
    {
        internal readonly Drawing.Rectangle Area;
        internal readonly Drawing.Rectangle[] Patches;
        internal readonly byte[] Absent, Present, Included;
        internal readonly ImmutableArray<Control> Controls;
        private readonly BitmapSource _converted;

        internal Builder(Drawing.Rectangle desktop, FrameworkElement toolbar, FrameworkElement surface, BitmapSource frozen, DiagnosticRect measured,
            DiagnosticRect sceneScreen, Int32Rect selection, ImmutableArray<Point> handles, DiagnosticRect? excludedChrome)
        {
            if (measured.Status != ObservationStatus.Known || !EqualsRect(sceneScreen, desktop) ||
                measured.Width <= 0 || measured.Height <= 0 || measured.Width > MaximumWidth || measured.Height > MaximumHeight)
                throw new InvalidOperationException("Measured reference geometry is unavailable or unsupported.");
            Drawing.Rectangle area = Area = RoundOut(measured);
            if (!desktop.Contains(area) || toolbar.ActualWidth <= 0 || toolbar.ActualHeight <= 0 ||
                !toolbar.IsMeasureValid || !toolbar.IsArrangeValid)
                throw new InvalidOperationException("Reference layout is not valid.");
            _converted = EnsureBgraCompatible(frozen);
            Absent = new byte[area.Width * area.Height * 4];
            _converted.CopyPixels(new(area.X - desktop.X, area.Y - desktop.Y, area.Width, area.Height), Absent, area.Width * 4, 0);
            for (int i = 0; i < Absent.Length; i += 4)
            {
                Absent[i] = Dim(Absent[i], 19); Absent[i + 1] = Dim(Absent[i + 1], 14);
                Absent[i + 2] = Dim(Absent[i + 2], 9); Absent[i + 3] = 255;
            }
            Present = (byte[])Absent.Clone(); Included = new byte[area.Width * area.Height];
            Patches = SampleSites(toolbar, surface, area);
            var excludedSelection = new Rect(desktop.X + selection.X - 6, desktop.Y + selection.Y - 6, selection.Width + 12, selection.Height + 12);
            foreach (Drawing.Rectangle patch in Patches)
                for (int y = patch.Top; y < patch.Bottom; y++) for (int x = patch.Left; x < patch.Right; x++)
                {
                    bool edge = x < 24 || x >= area.Width - 24 || y < 4 || y >= area.Height - 4;
                    bool chrome = excludedChrome is { Status: ObservationStatus.Known } chip &&
                        new Rect(chip.X - 24, chip.Y - 24, chip.Width + 48, chip.Height + 48).Contains(area.X + x, area.Y + y);
                    if (!edge && !chrome && !excludedSelection.Contains(area.X + x, area.Y + y)) Included[y * area.Width + x] = 1;
                }
            var controls = ImmutableArray.CreateBuilder<Control>();
            foreach (Point center in handles)
            {
                if (controls.Count == 2) break;
                var patch = new Drawing.Rectangle(desktop.X + (int)Math.Round(center.X) - 1, desktop.Y + (int)Math.Round(center.Y) - 1, 3, 3);
                if (!desktop.Contains(patch) || area.IntersectsWith(patch)) continue;
                var source = new byte[36];
                _converted.CopyPixels(new(patch.X - desktop.X, patch.Y - desktop.Y, 3, 3), source, 12, 0);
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

            Controls = controls.ToImmutable();
        }

        internal void RenderPatch(FrameworkElement scene, Drawing.Rectangle desktop, Drawing.Rectangle patch)
        {
            var source = new byte[patch.Width * patch.Height * 4];
            for (int y = 0; y < patch.Height; y++) Buffer.BlockCopy(Absent,
                ((patch.Y + y) * Area.Width + patch.X) * 4, source, y * patch.Width * 4, patch.Width * 4);
            var expectedAbsent = BitmapSource.Create(patch.Width, patch.Height, 96, 96, PixelFormats.Bgra32, null, source, patch.Width * 4);
            var visual = new DrawingVisual();
            using (DrawingContext drawing = visual.RenderOpen())
            {
                drawing.DrawImage(expectedAbsent, new Rect(0, 0, patch.Width, patch.Height));
                var brush = new VisualBrush(scene) { AutoLayoutContent = false, Stretch = Stretch.Fill,
                    ViewboxUnits = BrushMappingMode.Absolute,
                    Viewbox = new Rect(Area.X - desktop.X + patch.X, Area.Y - desktop.Y + patch.Y, patch.Width, patch.Height) };
                drawing.DrawRectangle(brush, null, new Rect(0, 0, patch.Width, patch.Height));
            }
            var render = new RenderTargetBitmap(patch.Width, patch.Height, 96, 96, PixelFormats.Pbgra32);
            render.Render(visual); render.CopyPixels(source, patch.Width * 4, 0);
            for (int y = 0; y < patch.Height; y++) Buffer.BlockCopy(source, y * patch.Width * 4,
                Present, ((patch.Y + y) * Area.Width + patch.X) * 4, patch.Width * 4);
        }
    }

    private static Drawing.Rectangle[] SampleSites(FrameworkElement toolbar, FrameworkElement surface, Drawing.Rectangle area)
    {
        GeneralTransform surfaceToToolbar = surface.TransformToAncestor(toolbar);
        var centers = Descendants(toolbar).OfType<ButtonBase>().Where(b => b.IsVisible && b.IsEnabled &&
            b.ActualWidth >= 30 && b.ActualHeight >= 30).Select(b =>
                surfaceToToolbar.Transform(b.TransformToAncestor(surface).Transform(new Point(b.ActualWidth / 2, b.ActualHeight / 2)))).OrderBy(p => p.X).ToArray();
        if (centers.Length < 3 || area.Width < 104 || area.Height < 40)
            throw new InvalidOperationException("Separated control sites are unavailable.");
        var sites = new[] { centers.First(), centers.OrderBy(p => Math.Abs(p.X - area.Width / 2d)).First(), centers.Last() }
            .Select(p => new Drawing.Rectangle(Math.Clamp((int)Math.Round(p.X) - 16, 24, area.Width - 56),
                Math.Clamp((int)Math.Round(p.Y) - 16, 4, area.Height - 36), 32, 32)).ToArray();
        if (sites.Where((site, i) => sites.Skip(i + 1).Any(site.IntersectsWith)).Any())
            throw new InvalidOperationException("Control sample sites overlap.");
        return sites;
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            if (child is ButtonBase) continue;
            foreach (DependencyObject descendant in Descendants(child)) yield return descendant;
        }
    }

    internal static BitmapSource EnsureBgraCompatible(BitmapSource frozen) =>
        frozen.Format == PixelFormats.Bgra32 || frozen.Format == PixelFormats.Bgr32
            ? frozen : new FormatConvertedBitmap(frozen, PixelFormats.Bgra32, null, 0);

    internal static byte Dim(byte channel, int mask) => (byte)((channel * 105 + mask * 150 + 127) / 255);
    internal static bool SameReference(Request a, Request b) => a.Area == b.Area && a.Client == b.Client &&
        a.Present.Bgra.SequenceEqual(b.Present.Bgra) && a.Absent.Bgra.SequenceEqual(b.Absent.Bgra) &&
        a.Included.SequenceEqual(b.Included) && a.Controls.Length == b.Controls.Length &&
        a.Controls.Zip(b.Controls).All(pair => pair.First.Area == pair.Second.Area && pair.First.Expected.Bgra.SequenceEqual(pair.Second.Expected.Bgra));
}
