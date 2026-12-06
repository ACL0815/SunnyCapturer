using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using KairosCapture;
using KairosCapture.Capture;
using static KairosCapture.Capture.RegionOverlay;

internal static class ExtraChecks
{
    private static readonly List<object> Checks = new();
    private static void Require(bool value, string name)
    {
        Checks.Add(new { name, passed = value });
        if (!value) throw new Exception(name);
    }
    [STAThread]
    private static int Main(string[] args)
    {
        string output = Path.GetFullPath(args[0]); Directory.CreateDirectory(output);
        int exit = 1; string? error = null;
        try
        {
            var app = new HarnessApp { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            foreach (string resource in new[] { "Theme.xaml", "Icons.xaml", "Glass.xaml" })
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/KairosCapture;component/" + resource) });
            var frozen = BitmapSource.Create(900, 700, 96, 96, PixelFormats.Bgra32, null, new byte[900 * 700 * 4], 3600); frozen.Freeze();
            foreach (bool enabled in new[] { false, true })
            {
                string dir = Path.Combine(output, enabled ? "enabled" : "off");
                var overlay = new RegionOverlay(frozen, new(-1600, -900, 900, 700),
                    settings: new AppSettings { OverlayDiagnosticsEnabled = enabled },
                    saveImage: (_, _, _) => throw new Exception("Save forbidden"), copyImage: _ => throw new Exception("Copy forbidden"),
                    hasCapture: () => false, captureMouse: () => false, releaseCapture: () => throw new Exception("Release forbidden"),
                    logState: _ => { }, appendTraceSnapshot: _ => new(LogWriteStatus.Suppressed),
                    readNativeSnapshot: _ => ToolbarProbeSelfChecks.Facts().Geometry,
                    appendSessionSummary: row => App.AppendOverlaySession(dir, row));
                overlay.SetRegion(new(100, 420, 400, 240));
                overlay.PreviewRoot.Measure(new(900, 700)); overlay.PreviewRoot.Arrange(new Rect(0, 0, 900, 700)); overlay.PreviewRoot.UpdateLayout();
                double width = overlay.Toolbar.ActualWidth, height = overlay.Toolbar.ActualHeight;
                Require(overlay.ToolbarBounds.Bottom < 420, "Measured toolbar placed above a low selection, enabled=" + enabled);
                Require(new WindowInteropHelper(overlay).Handle == IntPtr.Zero, "No product HWND, enabled=" + enabled);
                overlay.ExpireToolbarProbe(); overlay.Cancel(); overlay.Cancel();
                if (!enabled)
                {
                    Require(overlay.SummaryWrite == null && !Directory.Exists(dir), "Off produces no session file or writer task");
                    continue;
                }
                Require(overlay.SummaryWrite!.Wait(3000) && overlay.SummaryWrite.Result.Status == LogWriteStatus.Written, "Actual terminal summary persisted");
                string[] lines = File.ReadAllLines(Path.Combine(dir, "overlay-sessions.log"));
                Require(lines.Length == 1, "Exactly one physical session line");
                using JsonDocument json = JsonDocument.Parse(lines[0]);
                JsonElement root = json.RootElement, ready = root.GetProperty("lastReady");
                Require(root.GetProperty("schema").GetInt32() == 1 && root.GetProperty("terminalChrome").GetString() == "Closed" &&
                    root.GetProperty("lastProbe").GetProperty("reason").GetString() == "NoFrames", "Schema and explicit terminal unknown reason");
                Require(ready.GetProperty("ActualWidth").GetDouble() == width && ready.GetProperty("ActualHeight").GetDouble() == height &&
                    ready.GetProperty("EffectiveOpacity").GetDouble() == 1 && ready.GetProperty("Visibility").GetString() == "Visible", "LastReady retains actual geometry and appearance");
                Require(root.GetProperty("capture").GetInt32() > 0 && root.GetProperty("process").GetInt32() == Environment.ProcessId &&
                    root.GetProperty("endUtc").GetDateTimeOffset() >= root.GetProperty("startUtc").GetDateTimeOffset() &&
                    root.GetProperty("nativeAtEnd").GetProperty("Monitors").GetArrayLength() == 1, "Identity times and synthetic monitor evidence retained");
                var forbidden = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Bgra", "Pixels", "WindowTitle", "Title", "HWND", "Handle", "Screenshot", "Image", "AccessToken", "Buffer" };
                void Inspect(JsonElement value)
                {
                    if (value.ValueKind == JsonValueKind.Object)
                        foreach (JsonProperty p in value.EnumerateObject()) { Require(!forbidden.Contains(p.Name), "Privacy key " + p.Name); Inspect(p.Value); }
                    else if (value.ValueKind == JsonValueKind.Array) foreach (JsonElement child in value.EnumerateArray()) Inspect(child);
                }
                Inspect(root);
            }
            IndependentChecks.Run(app, frozen, output, Require);
            using var entered = new ManualResetEventSlim(); using var release = new ManualResetEventSlim();
            var pending = new List<Task<LogWriteResult>>();
            pending.Add(App.QueueOverlaySession("{}", _ => { entered.Set(); if (!release.Wait(5000)) throw new Exception("Test release timeout"); return new(LogWriteStatus.Written); }));
            Require(entered.Wait(2000), "Queue first sink entered");
            try
            {
                for (int i = 1; i < 64; i++) pending.Add(App.QueueOverlaySession("{}", _ => new(LogWriteStatus.Written)));
                Task<LogWriteResult> overflow = App.QueueOverlaySession("{}", _ => throw new Exception("Overflow must not run"));
                Require(overflow.IsCompletedSuccessfully && overflow.Result.Status == LogWriteStatus.Failed && overflow.Result.Code == 8, "65th pending session rejected with explicit code");
                Require(!App.DrainOverlaySessions(TimeSpan.Zero), "Bounded drain does not wait for blocked sink");
            }
            finally { release.Set(); }
            Require(Task.WaitAll(pending.ToArray(), 5000) && App.DrainOverlaySessions(TimeSpan.FromSeconds(1)), "Accepted queue drains after release");
            Require(App.QueueOverlaySession("{}", _ => throw new IOException("Synthetic sink error")).Result.Status == LogWriteStatus.Failed &&
                App.QueueOverlaySession("{}", _ => new(LogWriteStatus.Written)).Result.Status == LogWriteStatus.Written, "Sink exception does not poison subsequent writes");
            string retention = Path.Combine(output, "rotation");
            Require(App.AppendOverlaySession(retention, "{\"tag\":\"first\"}").Status == LogWriteStatus.Written, "Session seed persisted");
            string file = Path.Combine(retention, "overlay-sessions.log"), seed = File.ReadAllText(file);
            Require(App.AppendOverlaySession(retention, "{}\r\n{}").Status == LogWriteStatus.Failed && File.ReadAllText(file) == seed, "Rejected multiline leaves previous evidence intact");
            Require(App.AppendOverlaySession(retention, new string('x', App.OverlaySessionLogLimit)).Status == LogWriteStatus.Failed && File.ReadAllText(file) == seed, "Oversized row rejected before mutation");
            string verbose = "{\"padding\":\"" + new string('v', 1048000) + "\"}";
            for (int i = 0; i < 18; i++) Require(App.AppendOverlayTraceSnapshot(retention, ImmutableArray.Create(verbose)).Status == LogWriteStatus.Written, "Verbose rotation write " + i);
            Require(File.ReadAllText(file) == seed && File.Exists(Path.Combine(retention, "overlay-diagnostics.log.previous")), "Verbose rotation preserves independent session seed");
            for (int i = 0; i < 110; i++) Require(App.AppendOverlaySession(retention, "{\"padding\":\"" + new string('s', 10000) + "\"}").Status == LogWriteStatus.Written, "Session rotation write " + i);
            Require(File.Exists(file + ".previous") && new FileInfo(file).Length <= 1048576 && new FileInfo(file + ".previous").Length <= 1048576, "Independent session segments bounded at one MiB");
            exit = 0;
        }
        catch (Exception exception) { error = exception.ToString(); }
        finally { App.DrainOverlaySessions(TimeSpan.FromSeconds(2)); }
        File.WriteAllText(Path.Combine(output, "result.json"), JsonSerializer.Serialize(new { exitCode=exit, error, checks=Checks,
            nativeProductWindowCreated=false, syntheticNativeFacts=true, actualFileSink=true, realScreenCapture=false }, new JsonSerializerOptions { WriteIndented=true }));
        return exit;
    }
}
