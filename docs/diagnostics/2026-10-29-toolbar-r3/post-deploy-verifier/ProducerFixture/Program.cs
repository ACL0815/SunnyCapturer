using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class Program
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static object? Call(Type type, object? target, string method, params object?[] args) => type.GetMethods(target == null ? Static : Instance).Single(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(target, args);

    [STAThread]
    private static int Main(string[] args)
    {
        string output = args[0];
        Directory.CreateDirectory(output);
        try
        {
            string standard = @"C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64";
            AssemblyLoadContext.Default.Resolving += (context, name) => {
                string file = Path.Combine(standard, name.Name + ".dll");
                return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
            };
            Assembly product = Assembly.LoadFrom(Path.Combine(standard, "KairosCapture.dll"));
            var app = new Application();
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            foreach (string resource in new[] { "Theme.xaml", "Icons.xaml", "Glass.xaml" })
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/KairosCapture;component/" + resource, UriKind.Relative) });
            Type checks = product.GetType("KairosCapture.Capture.ToolbarProbeRegressionChecks")!;
            Type sessionType = checks.GetNestedType("Session", BindingFlags.NonPublic)!;
            foreach (bool pending in new[] { false, true })
            {
                object session = Activator.CreateInstance(sessionType, true)!;
                try
                {
                    object overlay = sessionType.GetField("Overlay", Instance)!.GetValue(session)!;
                    var next = sessionType.GetField("Next", Instance)!;
                    next.SetValue(session, Enum.Parse(next.FieldType, "Ambiguous"));
                    Call(checks, null, "Mark", overlay);
                    Call(checks, null, "Frames", overlay);
                    if (pending) Call(sessionType, session, "Ready", 150);
                    using var summary = (JsonDocument)Call(sessionType, session, "Close")!;
                    string text = (string)sessionType.GetField("Summary", Instance)!.GetValue(session)!;
                    string name = pending ? "marked-plus-closed-last" : "completed-mark-control";
                    File.WriteAllText(Path.Combine(output, name + ".log"), text + "\r\n", new UTF8Encoding(false));
                    var trace = (List<string>)sessionType.GetField("Trace", Instance)!.GetValue(session)!;
                    File.WriteAllLines(Path.Combine(output, name + ".trace.jsonl"), trace, new UTF8Encoding(false));
                }
                finally { ((IDisposable)session).Dispose(); }
            }
            Type overlayType = product.GetType("KairosCapture.Capture.RegionOverlay")!;
            var layoutRows = new List<object>();
            foreach (int width in new[] { 480, 800, 1024, 1440, 2400 })
            {
                const int height = 768;
                var background = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, new byte[width * height * 4], width * 4);
                background.Freeze();
                ConstructorInfo constructor = overlayType.GetConstructors(Instance)[0];
                ParameterInfo[] parameters = constructor.GetParameters();
                var values = new object?[parameters.Length];
                for (int i = 0; i < values.Length; i++) values[i] = parameters[i].HasDefaultValue ? parameters[i].DefaultValue : null;
                values[0] = background;
                values[1] = new System.Drawing.Rectangle(-1600, -900, width, height);
                object overlay = constructor.Invoke(values);
                try
                {
                    foreach (var selection in new[] { new Int32Rect(10, 100, Math.Min(200, width - 20), 200), new Int32Rect(width - 220, 650, 200, 100), new Int32Rect(0, 0, width, 768) })
                    {
                        Call(overlayType, overlay, "SetRegion", selection);
                        var toolbar = (FrameworkElement)overlayType.GetProperty("Toolbar", Instance)!.GetValue(overlay)!;
                        toolbar.InvalidateMeasure();
                        Call(overlayType, overlay, "PositionToolbar");
                        var scene = (FrameworkElement)overlayType.GetProperty("PreviewRoot", Instance)!.GetValue(overlay)!;
                        scene.Measure(new Size(width, height));
                        scene.Arrange(new Rect(0, 0, width, height));
                        scene.UpdateLayout();
                        Rect bounds = (Rect)overlayType.GetProperty("ToolbarBounds", Instance)!.GetValue(overlay)!;
                        var image = (Image)overlayType.GetField("_glassImage", Instance)!.GetValue(overlay)!;
                        var crop = ((CroppedBitmap)image.Source).SourceRect;
                        layoutRows.Add(new { desktop = new[] { -1600d, -900d, width, height }, selection = new[] { (double)selection.X, selection.Y, selection.Width, selection.Height }, toolbar = new[] { bounds.X, bounds.Y, bounds.Width, bounds.Height }, crop = new[] { crop.X, crop.Y, crop.Width, crop.Height }, actualWidth = toolbar.ActualWidth, actualHeight = toolbar.ActualHeight, source = "Actual WPF layout from deployed DLL, offscreen fixture, no HWND presentation claim" });
                    }
                }
                finally { Call(overlayType, overlay, "Cancel", new object?[] { null }); }
            }
            File.WriteAllText(Path.Combine(output, "measured-layouts.json"), JsonSerializer.Serialize(layoutRows, new JsonSerializerOptions { WriteIndented = true }));
            File.WriteAllText(Path.Combine(output, "identity.json"), JsonSerializer.Serialize(new { dll = product.Location, mvid = product.ManifestModule.ModuleVersionId, fixturePid = Environment.ProcessId, guiInputs = 0, shownWindows = 0, source = "Synthetic producer and offscreen measured WPF layout only" }));
            return 0;
        }
        catch (Exception error)
        {
            File.WriteAllText(Path.Combine(output, "failure.txt"), error.ToString());
            return 1;
        }
    }
}
