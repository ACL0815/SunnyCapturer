using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Expression = System.Linq.Expressions.Expression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Drawing = System.Drawing;

internal static class Program
{
    private const string Root = @"C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-7f234c8e\docs\diagnostics\2026-10-22-toolbar-baseline";
    private const BindingFlags Internal = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static readonly Dictionary<string, object?> Result = new();

    [STAThread]
    private static int Main()
    {
        Window? host = null, overlay = null;
        var foreground = GetForegroundWindow();
        int exit = 1;
        Result["startedUtc"] = DateTimeOffset.UtcNow;
        Result["processId"] = Environment.ProcessId;
        Result["baselineDllSha256"] = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(Root, "bin", "KairosCapture.dll"))));
        Result["limitations"] = new[] {
            "The product overlay HWND is never created. Its visual tree is hosted in an owned nonactivating WPF window.",
            "Gestures call the product's internal pointer methods. No native pointer events, input injection, real mouse capture, or product activation are tested.",
            "One monitor and one current desktop DPI are tested. Mixed-DPI and full-desktop placement are not tested."
        };
        try
        {
            IntPtr input = OpenInputDesktop(0, false, 1);
            Require(input != IntPtr.Zero, "OpenInputDesktop failed.");
            try
            {
                string threadName = Name(GetThreadDesktop(GetCurrentThreadId()));
                Result["threadDesktop"] = threadName;
                Result["inputDesktop"] = Name(input);
                Require(Environment.UserInteractive && Process.GetCurrentProcess().SessionId > 0 &&
                    Name(GetProcessWindowStation()) == "WinSta0" && threadName == Name(input), "No accessible interactive input desktop.");
            }
            finally { CloseDesktop(input); }

            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            foreach (string resource in new[] { "Theme.xaml", "Icons.xaml", "Glass.xaml" })
                app.Resources.MergedDictionaries.Add(new ResourceDictionary {
                    Source = new Uri("pack://application:,,,/KairosCapture;component/" + resource, UriKind.Absolute)
                });
            var area = System.Windows.Forms.Screen.PrimaryScreen!.WorkingArea;
            int width = Math.Min(1024, area.Width - 64), height = Math.Min(640, area.Height - 64);
            Require(width >= 800 && height >= 540, "Insufficient room for the owned test window.");
            int left = area.Left + 24, top = area.Top + 24;
            var frozen = Pattern(width, height);
            var image = new Image { Source = frozen, Stretch = Stretch.Fill };
            host = new Window {
                Title = "Kairos owned baseline pixel probe", WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize, ShowActivated = false, ShowInTaskbar = false,
                AllowsTransparency = true,
                Focusable = false, IsHitTestVisible = false, Topmost = true,
                WindowStartupLocation = WindowStartupLocation.Manual, Left = left, Top = top,
                Width = width, Height = height, Background = Brushes.Black, Content = image
            };
            IntPtr handle = new WindowInteropHelper(host).EnsureHandle();
            var styles = GetWindowLongPtr(handle, -20).ToInt64() | 0x08000000L | 0x00000020L | 0x00000080L;
            SetWindowLongPtr(handle, -20, new IntPtr(styles));
            Require((GetWindowLongPtr(handle, -20).ToInt64() & 0x08080020L) == 0x08080020L,
                "Owned host must be layered, click-through, and nonactivating before it is shown.");
            host.Show();
            Require(SetWindowPos(handle, new IntPtr(-1), left, top, width, height, 0x0050), "Owned host placement failed.");
            Pump();
            Require(IsWindowVisible(handle) && GetClientRect(handle, out NativeRect client) && client.Right == width && client.Bottom == height,
                "Owned host is not visible at the expected physical size.");
            Require(GetForegroundWindow() == foreground, "Foreground changed during host creation.");
            Result["hostExtendedStyles"] = "0x" + GetWindowLongPtr(handle, -20).ToInt64().ToString("X");
            Result["physicalBounds"] = new { left, top, width, height };
            Result["dpi"] = VisualTreeHelper.GetDpi(host).PixelsPerInchX;
            using var calibration = Capture(left, top, width, height);
            int calibrationMatches = 0, calibrationSamples = 0;
            for (int y = 8; y < height; y += 16)
                for (int x = 8; x < width; x += 16)
                {
                    calibrationSamples++;
                    if (Near(calibration.GetPixel(x, y), Expected(x, y), 2)) calibrationMatches++;
                }
            Result["calibrationSamples"] = calibrationSamples;
            Result["calibrationMatches"] = calibrationMatches;
            Require(calibrationMatches == calibrationSamples, "Screen calibration does not show the known owned background. No screenshot was saved.");

            Type type = typeof(KairosCapture.App).Assembly.GetType("KairosCapture.Capture.RegionOverlay", true)!;
            var constructor = type.GetConstructors(Internal).Single();
            object?[] arguments = constructor.GetParameters().Select(p => p.HasDefaultValue ? p.DefaultValue : null).ToArray();
            arguments[0] = frozen;
            arguments[1] = new Drawing.Rectangle(left, top, width, height);
            Type saveDelegate = constructor.GetParameters()[6].ParameterType;
            var saveParameters = saveDelegate.GetMethod("Invoke")!.GetParameters().Select(p => Expression.Parameter(p.ParameterType)).ToArray();
            arguments[6] = Expression.Lambda(saveDelegate, Expression.Throw(Expression.New(typeof(InvalidOperationException).GetConstructor(new[] { typeof(string) })!,
                Expression.Constant("Save is forbidden in the probe.")), typeof(string)), saveParameters).Compile();
            arguments[7] = new Action<BitmapSource>(_ => throw new InvalidOperationException("Clipboard is forbidden in the probe."));
            arguments[8] = new Action<string>(_ => { });
            arguments[9] = new Func<Point?>(() => new Point(180, 160));
            arguments[10] = new Func<MouseButtonState>(() => MouseButtonState.Released);
            arguments[11] = new Func<bool>(() => true);
            arguments[12] = new Func<bool>(() => false);
            arguments[13] = new Action(() => { });
            overlay = (Window)constructor.Invoke(arguments);
            var visual = (FrameworkElement)overlay.Content;
            overlay.Content = null;
            host.Content = visual;
            host.UpdateLayout();
            Pump();
            Require(new WindowInteropHelper(overlay).Handle == IntPtr.Zero, "Product overlay unexpectedly created an HWND.");
            Invoke(overlay, "HandlePointerDown", new Point(140, 120), 1, false);
            Invoke(overlay, "HandlePointerMove", new Point(width - 140, 370), MouseButtonState.Pressed);
            Pump();
            Require(!(bool)Property(overlay, "ToolbarVisible"), "Toolbar must hide during selection.");
            using var dragging = Capture(left, top, width, height);
            Invoke(overlay, "HandlePointerMove", new Point(width - 140, 370), MouseButtonState.Released);
            Pump();
            using var ready = Capture(left, top, width, height);
            var selection = (Int32Rect)Property(overlay, "Selection");
            var toolbar = (FrameworkElement)Property(overlay, "Toolbar");
            var toolbarBounds = (Rect)Property(overlay, "ToolbarBounds");
            Result["hostContentVisible"] = visual.IsVisible;
            Result["toolbarActuallyVisible"] = toolbar.IsVisible;
            Result["hostContentRenderSize"] = visual.RenderSize.ToString();
            Result["selection"] = new { selection.X, selection.Y, selection.Width, selection.Height };
            Result["toolbarBounds"] = new { toolbarBounds.X, toolbarBounds.Y, toolbarBounds.Width, toolbarBounds.Height };
            Result["toolbarVisible"] = Property(overlay, "ToolbarVisible");
            Require(selection == new Int32Rect(140, 120, width - 280, 250) && !(bool)Property(overlay, "IsFrameGestureActive"), "Gesture selection did not settle.");
            Require((bool)Property(overlay, "ToolbarVisible") && toolbar.ActualHeight > 0, "Settled toolbar is absent.");
            Require(Near(ready.GetPixel(200, 200), Expected(200, 200), 2), "Selected background screen pixel does not match the frozen source.");
            var gold = Drawing.Color.FromArgb(211, 181, 118);
            int goldHandles = 0;
            foreach (var point in new[] {
                (140, 120), (width / 2, 120), (width - 140, 120),
                (140, 245), (width - 140, 245),
                (140, 370), (width / 2, 370), (width - 140, 370)
            }) if (Near(ready.GetPixel(point.Item1, point.Item2), gold, 3)) goldHandles++;
            Result["goldHandleCentersMatched"] = goldHandles;
            int toolbarChanged = 0;
            for (int y = (int)toolbarBounds.Top + 8; y < (int)toolbarBounds.Bottom - 8; y++)
                for (int x = (int)toolbarBounds.Left + 20; x < (int)toolbarBounds.Right - 20; x++)
                    if (!Near(ready.GetPixel(x, y), dragging.GetPixel(x, y), 8)) toolbarChanged++;
            Result["toolbarChangedPixelsAfterRelease"] = toolbarChanged;
            Result["handleScreenPixel"] = ready.GetPixel(140, 120).ToString();
            Result["toolbarScreenPixel"] = ready.GetPixel(500, 400).ToString();
            Result["foregroundUnchanged"] = GetForegroundWindow() == foreground;
            Require(Near(ready.GetPixel(200, 200), Expected(200, 200), 2) &&
                Near(dragging.GetPixel(200, 200), Expected(200, 200), 2), "Owned screenshot source marker was lost.");
            dragging.Save(Path.Combine(Root, "pixel-probe", "dragging-screen.png"), Drawing.Imaging.ImageFormat.Png);
            ready.Save(Path.Combine(Root, "pixel-probe", "ready-screen.png"), Drawing.Imaging.ImageFormat.Png);
            var rendered = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            rendered.Render(visual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(rendered));
            using (var stream = File.Create(Path.Combine(Root, "pixel-probe", "ready-render.png"))) encoder.Save(stream);
            Require(goldHandles == 8 && toolbarChanged > 500, "Native screen pixels do not show all handles and the released toolbar.");
            Require(GetForegroundWindow() == foreground && !overlay.IsActive && !host.IsActive && Mouse.Captured == null,
                "Probe acquired activation or mouse capture, or the foreground changed.");
            Result["foregroundUnchanged"] = true;
            Result["productOverlayHwndCreated"] = false;
            Result["mouseCaptured"] = false;
            exit = 0;
        }
        catch (Exception error)
        {
            Result["error"] = error.ToString();
            Console.Error.WriteLine(error);
        }
        finally
        {
            host?.Close();
            overlay?.Close();
            Result["exitCode"] = exit;
            Result["finishedUtc"] = DateTimeOffset.UtcNow;
            File.WriteAllText(Path.Combine(Root, "pixel-probe", "result.json"), JsonSerializer.Serialize(Result, new JsonSerializerOptions { WriteIndented = true }));
        }
        Console.WriteLine("Owned synthetic native-screen pixel probe exit=" + exit);
        return exit;
    }

    private static object Property(object target, string name) => target.GetType().GetProperty(name, Internal)!.GetValue(target)!;
    private static void Invoke(object target, string name, params object[] arguments) => target.GetType().GetMethod(name, Internal)!.Invoke(target, arguments);
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static bool Near(Drawing.Color actual, Drawing.Color expected, int tolerance) =>
        Math.Abs(actual.R - expected.R) <= tolerance && Math.Abs(actual.G - expected.G) <= tolerance && Math.Abs(actual.B - expected.B) <= tolerance;
    private static Drawing.Color Expected(int x, int y) => ((x / 64 + y / 64) % 2 == 0) ? Drawing.Color.FromArgb(35, 173, 119) : Drawing.Color.FromArgb(110, 54, 192);
    private static BitmapSource Pattern(int width, int height)
    {
        var pixels = new byte[width * height * 4];
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
        {
            var color = Expected(x, y);
            int index = (y * width + x) * 4;
            pixels[index] = color.B; pixels[index + 1] = color.G; pixels[index + 2] = color.R; pixels[index + 3] = 255;
        }
        var source = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        source.Freeze();
        return source;
    }
    private static Drawing.Bitmap Capture(int left, int top, int width, int height)
    {
        DwmFlush();
        var bitmap = new Drawing.Bitmap(width, height, Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var graphics = Drawing.Graphics.FromImage(bitmap);
        IntPtr screen = GetDC(IntPtr.Zero), target = graphics.GetHdc();
        try { Require(BitBlt(target, 0, 0, width, height, screen, left, top, 0x40CC0020), "Native BitBlt with CAPTUREBLT failed."); }
        finally { graphics.ReleaseHdc(target); ReleaseDC(IntPtr.Zero, screen); }
        return bitmap;
    }
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.ApplicationIdle) { Interval = TimeSpan.FromMilliseconds(140) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }
    private static string Name(IntPtr handle)
    {
        var name = new StringBuilder(256);
        Require(GetUserObjectInformation(handle, 2, name, 512, out _), "Desktop name could not be read.");
        return name.ToString();
    }
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
    [DllImport("user32.dll")] private static extern bool CloseDesktop(IntPtr desktop);
    [DllImport("user32.dll")] private static extern IntPtr GetThreadDesktop(uint thread);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern IntPtr GetProcessWindowStation();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetUserObjectInformation(IntPtr handle, int index, StringBuilder text, uint length, out uint needed);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr handle, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern IntPtr SetWindowLongPtr(IntPtr handle, int index, IntPtr value);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window, out NativeRect client);
    [DllImport("dwmapi.dll")] private static extern int DwmFlush();
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr window, IntPtr dc);
    [DllImport("gdi32.dll", SetLastError = true)] private static extern bool BitBlt(IntPtr target, int x, int y, int width, int height, IntPtr source, int sourceX, int sourceY, uint operation);
}
