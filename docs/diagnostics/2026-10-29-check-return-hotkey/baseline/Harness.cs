using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using KairosCapture;
using KairosCapture.Capture;
using KairosCapture.Editor;
using Forms = System.Windows.Forms;

internal static class Harness
{
    static string Output = "";
    static readonly HashSet<int> Owned = new();
    static readonly List<object> Events = new();
    static readonly Stopwatch Clock = Stopwatch.StartNew();
    static IntPtr A, B, Owner;
    static string Case = "";
    static int Copies;
    [STAThread] static int Main(string[] args)
    {
        Output = args[1];
        Directory.CreateDirectory(Output);
        if (args[0] == "window")
        {
            var form = new Forms.Form { Text = "Owned check-return fixture " + args[2], Width = 650, Height = 450,
                StartPosition = Forms.FormStartPosition.Manual, Left = args[2] == "A" ? 100 : 800, Top = 160 };
            form.Controls.Add(new Forms.Label { Text = "Owned fixture " + args[2] + ". No user data. No hotkeys.", Dock = Forms.DockStyle.Fill });
            var timer = new Forms.Timer { Interval = 100 };
            timer.Tick += (_, _) => {
                string command = Path.Combine(Output, args[2] + ".command");
                if (!File.Exists(command)) return;
                var text = File.ReadAllText(command); File.Delete(command);
                if (text == "close") form.Close();
                if (text == "activate") Native.SetForegroundWindow(form.Handle);
                if (text == "hide") form.Hide();
            };
            form.Shown += (_, _) => {
                File.WriteAllText(Path.Combine(Output, args[2] + ".json"), JsonSerializer.Serialize(new { pid = Environment.ProcessId, hwnd = form.Handle.ToInt64(), path = Environment.ProcessPath }));
                timer.Start();
            };
            Forms.Application.Run(form); return 0;
        }
        Case = args[2];
        using var docA = JsonDocument.Parse(File.ReadAllText(Path.Combine(Output, "A.json")));
        using var docB = JsonDocument.Parse(File.ReadAllText(Path.Combine(Output, "B.json")));
        A = new(docA.RootElement.GetProperty("hwnd").GetInt64());
        B = new(docB.RootElement.GetProperty("hwnd").GetInt64());
        Owned.UnionWith(new[] { Environment.ProcessId, docA.RootElement.GetProperty("pid").GetInt32(), docB.RootElement.GetProperty("pid").GetInt32() });
        var app = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        foreach (string resource in new[] { "Theme.xaml", "Icons.xaml", "Glass.xaml" })
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/KairosCapture;component/" + resource) });
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        try
        {
            Log("identity", new { pid = Environment.ProcessId, path = Environment.ProcessPath, product = typeof(CaptureService).Assembly.Location, Case });
            if (Case.StartsWith("alt-")) RunAlt(); else RunCapture();
            Log("passed", new { Copies }); return 0;
        }
        catch (Exception ex) { Log("failed", new { error = ex.ToString() }); return 1; }
        finally { app.Shutdown(); Flush(); }
    }
    static void RunCapture()
    {
        bool productMain = Case.StartsWith("main-");
        Window owner = productMain ? new MainWindow(diagnosticsMode: true) : new Window { Title = "Owned Kairos main-window stand-in", Width = 600, Height = 380, Left = 250, Top = 200, Content = "Owned Kairos fixture", ShowInTaskbar = true };
        owner.Title += " [owned fixture]";
        Owner = new WindowInteropHelper(owner).EnsureHandle();
        if (Case.Contains("owner") || Case.Contains("foreground") || Case.Contains("visible")) owner.Show();
        Activate(B); Activate(A);
        if (Case.Contains("foreground")) { owner.Show(); Activate(Owner); }
        Log("before-capture", new { foreground = Foreground(), targetA = Facts(A), owner = Facts(Owner), visibility = owner.Visibility.ToString() });
        int width = Native.GetSystemMetrics(78), height = Native.GetSystemMetrics(79);
        var bytes = new byte[checked(width * height * 4)];
        for (int i = 0; i < bytes.Length; i += 4) { bytes[i] = 45; bytes[i + 1] = 55; bytes[i + 2] = 75; bytes[i + 3] = 255; }
        var image = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, bytes, width * 4); image.Freeze();
        var editor = new AnnotationCanvas(image);
        var bounds = new System.Drawing.Rectangle(Native.GetSystemMetrics(76), Native.GetSystemMetrics(77), width, height);
        CaptureService.Remember(new(CaptureCompletion.Copied, editor, new Int32Rect(220, 220, 450, 300)) { Screenshot = image, Bounds = bounds });
        RegionOverlay? overlay = null;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        int ticks = 0;
        timer.Tick += (_, _) => {
            ticks++;
            overlay ??= System.Windows.Application.Current.Windows.OfType<RegionOverlay>().FirstOrDefault();
            if (overlay == null) { if (ticks > 25) throw new Exception("No overlay."); return; }
            timer.Stop();
            try
            {
                var h = new WindowInteropHelper(overlay).Handle;
                typeof(RegionOverlay).GetField("_copyImage", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(overlay,
                    (Action<BitmapSource>)(copied => {
                        Copies++;
                        string copiedPath = Path.Combine(Output, Case + ".copied.png");
                        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(copied));
                        using (var stream = File.Create(copiedPath)) encoder.Save(stream);
                        Log("copy-sink", new { copied.PixelWidth, copied.PixelHeight, path = copiedPath, sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(copiedPath))) });
                    }));
                Log("overlay-visible", new { foreground = Foreground(), overlay = Facts(h), targetA = Facts(A), owner = Facts(Owner) });
                overlay.Closing += (_, _) => Log("overlay-closing", new { foreground = Foreground(), targetA = Facts(A), owner = Facts(Owner) });
                overlay.Closed += (_, _) => Log("overlay-closed-event", new { foreground = Foreground(), targetA = Facts(A), owner = Facts(Owner) });
                if (Case == "focus-B-before-close") Activate(B);
                var check = Buttons(overlay.Toolbar).Single(x => (x.ToolTip?.ToString() ?? "").StartsWith("Fertig"));
                Log("before-check", new { foreground = Foreground(), tooltip = check.ToolTip!.ToString(), physicalInput = true });
                var point = check.PointToScreen(new System.Windows.Point(check.ActualWidth / 2, check.ActualHeight / 2));
                ClickOwned(h, (int)point.X, (int)point.Y);
            }
            catch (Exception ex) { Log("timer-failed", new { error = ex.ToString() }); overlay.Cancel(); }
        };
        timer.Start();
        RequireOwnedForeground();
        var task = CaptureService.CaptureEditedAsync(owner, new AppSettings { SaveOnCopy = false, OverlayDiagnosticsEnabled = false }, CaptureMode.Resume);
        PumpUntil(() => task.IsCompleted, 10000);
        var result = task.GetAwaiter().GetResult();
        Log("capture-returned", new { foreground = Foreground(), completion = result.Completion.ToString(), result.ReturnToPreviousForeground, Copies, targetA = Facts(A), owner = Facts(Owner) });
        Pump(300);
        Log("after-settle", new { foreground = Foreground(), targetA = Facts(A), owner = Facts(Owner) });
        if (Copies != 1 || result.Completion != CaptureCompletion.Copied || !result.ReturnToPreviousForeground) throw new Exception("Check did not copy with return flag.");
        if (Case.EndsWith("-alt"))
        {
            if (Native.GetForegroundWindow() == A) Log("post-check-alt-skipped-already-A", new { foreground = Foreground() });
            else if (IsOwned(Native.GetForegroundWindow())) { AltTab(); Log("post-check-alt-result", new { foreground = Foreground(), A = Facts(A), B = Facts(B), owner = Facts(Owner) }); }
            else Log("post-check-alt-refused-foreign", new { foreground = Foreground() });
        }
        if (Case.EndsWith("-deactivate"))
        {
            owner.Hide(); Pump(100);
            Log("post-check-redundant-hide", new { foreground = Foreground(), owner = Facts(Owner) });
            var old = Native.SetActiveWindow(IntPtr.Zero); Pump(150);
            Log("post-check-deactivate-own-thread", new { oldActive = old.ToInt64(), foreground = Foreground(), owner = Facts(Owner) });
            Activate(A);
            Log("post-check-explicit-external-target", new { foreground = Foreground(), A = Facts(A) });
        }
        if (Case.EndsWith("-minimize"))
        {
            bool hidden = Native.ShowWindow(Owner, 0); Pump(150);
            Log("post-check-native-hide", new { previousVisible = hidden, foreground = Foreground(), owner = Facts(Owner) });
            bool minimized = Native.ShowWindow(Owner, 6); Pump(150);
            Log("post-check-native-minimize", new { previousVisible = minimized, foreground = Foreground(), owner = Facts(Owner) });
            Native.ShowWindow(Owner, 0); Pump(150);
            Log("post-check-hide-minimized", new { foreground = Foreground(), A = Facts(A), B = Facts(B), owner = Facts(Owner) });
        }
        owner.Close();
    }
    static IEnumerable<System.Windows.Controls.Primitives.ButtonBase> Buttons(DependencyObject root)
    {
        if (root is System.Windows.Controls.Primitives.ButtonBase button) yield return button;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var b in Buttons(VisualTreeHelper.GetChild(root, i))) yield return b;
    }
    static void RunAlt()
    {
        if (Case == "alt-already-A")
        {
            Activate(B); Activate(A);
            Log("already-A-before-alt-tab", new { foreground = Foreground() });
            AltTab();
            Log("already-A-after-alt-tab", new { foreground = Foreground(), A = Facts(A), B = Facts(B) });
        }
        else
        {
            Activate(B); Activate(A);
            var k = new Window { Title = "Owned Kairos foreground stand-in", Width = 450, Height = 280, Left = 200, Top = 200, ShowInTaskbar = false };
            k.Show(); Owner = new WindowInteropHelper(k).Handle; Activate(Owner);
            Log("kairos-foreground", new { foreground = Foreground(), owner = Facts(Owner) });
            if (Case == "alt-kairos-hide")
            {
                k.Hide(); Pump(150);
                Log("kairos-after-hide", new { foreground = Foreground(), A = Facts(A), owner = Facts(Owner) });
                if (Native.GetForegroundWindow() == A) Log("alt-tab-skipped-already-A", new { foreground = Foreground() });
                else if (Native.GetForegroundWindow() == B) { AltTab(); Log("kairos-hide-after-alt", new { foreground = Foreground() }); }
                else Log("input-refused-foreign-foreground", new { foreground = Foreground() });
            }
            else { AltTab(); Log("kairos-after-alt", new { foreground = Foreground(), A = Facts(A), B = Facts(B) }); }
            k.Close();
        }
    }
    static void AltTab()
    {
        RequireOwnedForeground();
        var watched = new[] { 0x12, 0x09, 0x10, 0x11, 0x5B, 0x5C };
        var deadline = Clock.ElapsedMilliseconds + 2000;
        while (watched.Any(vk => (Native.GetAsyncKeyState(vk) & 0x8000) != 0) && Clock.ElapsedMilliseconds < deadline) Pump(25);
        var held = watched.Where(vk => (Native.GetAsyncKeyState(vk) & 0x8000) != 0).ToArray();
        Log("pre-input-key-state", new { held });
        if (held.Length != 0) throw new Exception("Input refused because a modifier or Tab is already down. Keys " + string.Join(",", held));
        RequireOwnedForeground();
        try
        {
            var inputs = new[] { Key(0x12, false), Key(0x09, false), Key(0x09, true), Key(0x12, true) };
            uint sent = Native.SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Native.INPUT>());
            Log("send-input", new { sent, expected = inputs.Length, sequence = "Alt down, Tab down, Tab up, Alt up" });
            if (sent != inputs.Length) throw new Exception("Incomplete SendInput.");
        }
        finally
        {
            var release = new[] { Key(0x09, true), Key(0x12, true) };
            Native.SendInput((uint)release.Length, release, Marshal.SizeOf<Native.INPUT>());
        }
        Pump(400);
        Log("keys-released", new { altDown = (Native.GetAsyncKeyState(0x12) & 0x8000) != 0, tabDown = (Native.GetAsyncKeyState(0x09) & 0x8000) != 0 });
    }
    static Native.INPUT Key(ushort key, bool up) => new() { type = 1, data = new Native.UNION { keyboard = new() { wVk = key, dwFlags = up ? 2u : 0u } } };
    static void Activate(IntPtr h)
    {
        if (!IsOwned(h)) throw new Exception("Refuse non-owned activation target.");
        var before = Foreground(); bool result = Native.SetForegroundWindow(h); Pump(150);
        Log("activate-owned", new { target = Facts(h), before, returned = result, after = Foreground() });
        if (Native.GetForegroundWindow() != h)
        {
            Native.GetWindowRect(h, out var rect);
            ClickOwned(h, rect.left + 100, rect.top + 15);
            Pump(150);
            Log("activate-after-owned-click", new { target = Facts(h), after = Foreground() });
            if (Native.GetForegroundWindow() != h) throw new Exception("Owned foreground setup denied after owned click.");
        }
    }
    static void ClickOwned(IntPtr h, int x, int y)
    {
        if (!IsOwned(h)) throw new Exception("Refuse foreign mouse target.");
        var deadline = Clock.ElapsedMilliseconds + 2000;
        while ((Native.GetAsyncKeyState(1) & 0x8000) != 0 && Clock.ElapsedMilliseconds < deadline) Pump(25);
        if ((Native.GetAsyncKeyState(1) & 0x8000) != 0) throw new Exception("Refuse click while left button is held.");
        bool wasTopmost = (Native.GetWindowLongPtrW(h, -20).ToInt64() & 8) != 0;
        Native.SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x0013);
        Pump(50);
        if (Native.GetAncestor(Native.WindowFromPoint(new() { x = x, y = y }), 2) != h) throw new Exception("Owned point guard failed.");
        int left = Native.GetSystemMetrics(76), top = Native.GetSystemMetrics(77), width = Native.GetSystemMetrics(78), height = Native.GetSystemMetrics(79);
        var move = new Native.INPUT { type = 0, data = new Native.UNION { mouse = new() { dx = (int)((long)(x-left) * 65535 / (width-1)), dy = (int)((long)(y-top) * 65535 / (height-1)), dwFlags = 0xC001 } } };
        var down = new Native.INPUT { type = 0, data = new Native.UNION { mouse = new() { dwFlags = 2 } } };
        var up = new Native.INPUT { type = 0, data = new Native.UNION { mouse = new() { dwFlags = 4 } } };
        try
        {
            uint sent = Native.SendInput(3, new[] { move, down, up }, Marshal.SizeOf<Native.INPUT>());
            Log("owned-click", new { hwnd = h.ToInt64(), x, y, sent, expected = 3 });
            if (sent != 3) throw new Exception("Incomplete mouse SendInput.");
        }
        finally
        {
            Native.SendInput(1, new[] { up }, Marshal.SizeOf<Native.INPUT>());
            Native.SetWindowPos(h, new IntPtr(wasTopmost ? -1 : -2), 0, 0, 0, 0, 0x0013);
        }
    }
    static bool IsOwned(IntPtr h) { Native.GetWindowThreadProcessId(h, out uint p); return Owned.Contains((int)p); }
    static void RequireOwnedForeground() { if (!IsOwned(Native.GetForegroundWindow())) throw new Exception("Refuse input to non-owned foreground."); }
    static object Foreground() { var h = Native.GetForegroundWindow(); uint t = Native.GetWindowThreadProcessId(h, out uint p); return new { hwnd = h.ToInt64(), pid = p, thread = t, owned = Owned.Contains((int)p) }; }
    static object Facts(IntPtr h)
    {
        if (!IsOwned(h)) return new { hwnd = h.ToInt64(), owned = false };
        uint tid = Native.GetWindowThreadProcessId(h, out uint p);
        Native.DwmGetWindowAttribute(h, 14, out int cloaked, 4);
        return new { hwnd = h.ToInt64(), pid = p, tid, exists = Native.IsWindow(h), visible = Native.IsWindowVisible(h), enabled = Native.IsWindowEnabled(h), iconic = Native.IsIconic(h), cloaked,
            style = Native.GetWindowLongPtrW(h, -16).ToInt64(), exStyle = Native.GetWindowLongPtrW(h, -20).ToInt64(), ownerHwnd = Native.GetWindow(h, 4).ToInt64(), rootOwner = Native.GetAncestor(h, 3).ToInt64() };
    }
    static void Log(string name, object value) { Events.Add(new { name, ms = Clock.Elapsed.TotalMilliseconds, utc = DateTime.UtcNow, value }); Flush(); }
    static void Flush() => File.WriteAllText(Path.Combine(Output, Case + ".json"), JsonSerializer.Serialize(Events, new JsonSerializerOptions { WriteIndented = true }));
    static void Pump(int ms) { var until = Clock.ElapsedMilliseconds + ms; while (Clock.ElapsedMilliseconds < until) { var frame = new DispatcherFrame(); Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => frame.Continue = false)); Dispatcher.PushFrame(frame); Thread.Sleep(5); } }
    static void PumpUntil(Func<bool> done, int ms) { var until = Clock.ElapsedMilliseconds + ms; while (!done() && Clock.ElapsedMilliseconds < until) Pump(10); if (!done()) throw new Exception("Timeout."); }
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint type; public UNION data; }
        [StructLayout(LayoutKind.Explicit)] public struct UNION { [FieldOffset(0)] public KEYBDINPUT keyboard; [FieldOffset(0)] public MOUSEINPUT mouse; }
        [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public UIntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public UIntPtr dwExtraInfo; }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int left, top, right, bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr SetActiveWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindowEnabled(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetWindowLongPtrW(IntPtr h, int n);
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
        [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint cmd);
        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int n);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT rect);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT point);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll", SetLastError = true)] public static extern uint SendInput(uint n, INPUT[] inputs, int size);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, uint attr, out int value, uint size);
    }
}
