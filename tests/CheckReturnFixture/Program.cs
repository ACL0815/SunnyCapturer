using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using KairosCapture;
using KairosCapture.Capture;

namespace CheckReturnFixture;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--owned-window") return OwnedWindow(args[1]);
        if (args.Length != 2 || args[0] is not ("--native" or "--safe")) return 2;
        string directory = Path.GetFullPath(args[1]);
        Directory.CreateDirectory(directory);
        AppDiagnostics.IsolateLogs(directory);
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        foreach (string resource in new[] { "Theme", "Icons", "Glass" })
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"pack://application:,,,/KairosCapture;component/{resource}.xaml") });
        int exit = 1;
        app.Dispatcher.InvokeAsync(async () =>
        {
            try { exit = args[0] == "--safe" ? await SafeAsync(directory) : await NativeAsync(directory); }
            catch (Exception ex) { Write(directory, new { status = "failed", error = ex.ToString() }); }
            finally { app.Shutdown(exit); }
        });
        app.Run();
        return exit;
    }

    private static async Task<int> SafeAsync(string directory)
    {
        await CheckReturnSelfChecks.CheckCaptureWiringAsync();
        await CheckReturnSelfChecks.CheckDelayedDestinationAsync();
        if (Application.Current.Windows.Cast<Window>().Any(window => window.IsVisible || new WindowInteropHelper(window).Handle != IntPtr.Zero))
            throw new InvalidOperationException("Safe fixture created a native window.");
        Write(directory, new { status = "passed", mode = "safe-offscreen", nativeRun = false, captureServiceWiring = "passed",
            productResources = new[] { "Theme", "Icons", "Glass" }, syntheticCopyAndClose = "passed", zeroHwnd = true,
            delayedDestinationAndAbort = "passed", nativeAcceptance = "pending (idle window)", userAcceptance = "pending" });
        return 0;
    }

    private static async Task<int> NativeAsync(string directory)
    {
        using var abort = new CancellationTokenSource();
        using var monitor = new UserInputMonitor(abort.Cancel);
        var desktop = new NativeCheckReturnDesktop(Dispatcher.CurrentDispatcher);
        var sender = new OwnedInput(desktop, abort.Token);
        var platform = new FixtureDesktop(desktop, sender);
        IntPtr original = GetForegroundWindow();
        var children = new List<Process>();
        Window? owner = null;
        Task overlayAction = Task.CompletedTask;
        bool effectsStarted = false;
        bool released = true, restored = false, childrenClosed = true;
        object evidence = new { status = "pending (idle window)", nativeRun = false };
        int exit = 0;
        try
        {
            if (!HasIdleWindow(out uint idle) || abort.IsCancellationRequested)
            {
                evidence = new { status = "pending (idle window)", nativeRun = false, idleMilliseconds = idle };
                return 0;
            }
            effectsStarted = true;
            await NativePinChecks.RunAsync(() => RequireIdle(abort.Token), abort.Token);
            (Process first, IntPtr a) = await StartWindowAsync("A", abort.Token); children.Add(first);
            (Process second, IntPtr b) = await StartWindowAsync("B", abort.Token); children.Add(second);
            owner = new Window { Title = "CheckReturnFixture owner", Width = 200, Height = 100 };
            RequireIdle(abort.Token);
            owner.Show();
            owner.Hide();
            RequireIdle(abort.Token);
            if (!SetForegroundWindow(a)) throw new InvalidOperationException("Cannot activate fixture A.");
            await desktop.SettleAsync(abort.Token).WaitAsync(TimeSpan.FromSeconds(2), abort.Token);
            if (GetForegroundWindow() != a) throw new InvalidOperationException("A did not become foreground.");
            int copies = 0;
            bool modalOwnerVerified = false, closedAfterCopy = false;
            BitmapSource image = BitmapSource.Create(160, 100, 96, 96, PixelFormats.Bgra32, null, new byte[64000], 640);
            var inputs = new CaptureTestInputs(new(40, 40, 160, 100), image, _ => copies++, platform);
            overlayAction = Dispatcher.CurrentDispatcher.InvokeAsync(new Func<Task>(async () =>
            {
                try
                {
                    RegionOverlay overlay = Application.Current.Windows.OfType<RegionOverlay>().Single(window => window.IsVisible);
                    modalOwnerVerified = overlay.Owner == owner && new WindowInteropHelper(owner).Handle != IntPtr.Zero &&
                        new WindowInteropHelper(overlay).Handle != IntPtr.Zero && CaptureService.IsCapturing;
                    overlay.SetRegion(new Int32Rect(0, 0, 160, 100));
                    RequireIdle(abort.Token);
                    if (!SetForegroundWindow(b)) throw new InvalidOperationException("Cannot activate fixture B.");
                    await desktop.SettleAsync(abort.Token).WaitAsync(TimeSpan.FromSeconds(2), abort.Token);
                    if (GetForegroundWindow() != b) throw new InvalidOperationException("B did not become foreground.");
                    abort.Token.ThrowIfCancellationRequested();
                    if (!await overlay.CompleteAsync(CaptureCompletion.Copied, returnToPreviousForeground: true)) throw new InvalidOperationException("Synthetic Check failed.");
                    closedAfterCopy = overlay.IsClosed && copies == 1;
                }
                catch { abort.Cancel(); throw; }
            }), DispatcherPriority.ContextIdle).Task.Unwrap();
            RequireIdle(abort.Token);
            CaptureSessionResult result = await CaptureService.CaptureEditedAsync(owner, new AppSettings(), CaptureMode.Region, abort.Token, inputs);
            await overlayAction.WaitAsync(TimeSpan.FromSeconds(3));
            abort.Token.ThrowIfCancellationRequested();
            CheckReturnOutcome? outcome = inputs.ReturnOutcome;
            bool passed = copies == 1 && closedAfterCopy && modalOwnerVerified && !CaptureService.IsCapturing && !owner.IsVisible &&
                result is { Completion: CaptureCompletion.Copied, ReturnToPreviousForeground: true } &&
                outcome?.Status is "AlreadyReturned" or "SubmittedConfirmed" && GetForegroundWindow() == a;
            evidence = new { status = passed ? "passed" : "failed", nativeRun = true, copies, modalOwnerVerified, closedAfterCopy, returnStatus = outcome?.Status,
                reason = outcome?.Reason, delivery = outcome?.Delivery, observedKind = outcome?.Observed?.Kind.ToString(), observed = outcome?.Observed?.Window.Handle.ToInt64(),
                source = a.ToInt64(), other = b.ToInt64(), actual = GetForegroundWindow().ToInt64(), batches = sender.Batches, nativePinBounds = "passed" };
            exit = passed ? 0 : 1;
        }
        catch (OperationCanceledException)
        { evidence = new { status = "aborted (user input)", nativeRun = effectsStarted }; exit = 3; }
        catch (Exception ex)
        { evidence = new { status = "failed", nativeRun = effectsStarted, error = ex.GetType().Name }; exit = 1; }
        finally
        {
            released = sender.ReleaseOwned();
            owner?.Close();
            try { await overlayAction.WaitAsync(TimeSpan.FromSeconds(3)); }
            catch (Exception) { childrenClosed = false; }
            foreach (Process process in children)
            {
                try
                {
                    if (!process.HasExited) process.Kill();
                    await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
                }
                catch (InvalidOperationException) { childrenClosed = false; }
                catch (System.ComponentModel.Win32Exception) { childrenClosed = false; }
                catch (TimeoutException) { childrenClosed = false; }
                finally { process.Dispose(); }
            }
            if (effectsStarted && original != IntPtr.Zero && IsWindow(original)) restored = SetForegroundWindow(original);
            Write(directory, new { result = evidence, ownedKeysReleased = released, fixtureChildrenClosed = childrenClosed, originalForegroundRestored = restored,
                limitation = "A rejected key-up or foreground restoration cannot be guaranteed by the fixture." });
        }
        return exit;
    }

    private static async Task<(Process Process, IntPtr Handle)> StartWindowAsync(string name, CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
        if (string.Equals(Path.GetFileNameWithoutExtension(Environment.ProcessPath), "dotnet", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(typeof(Program).Assembly.Location);
        start.ArgumentList.Add("--owned-window"); start.ArgumentList.Add(name);
        Process process = Process.Start(start) ?? throw new InvalidOperationException("Fixture child start failed.");
        try
        {
            string? line = await process.StandardOutput.ReadLineAsync(cancellationToken).AsTask().WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
            if (!long.TryParse(line, out long handle) || handle == 0) throw new InvalidOperationException("Fixture child did not pass its idle gate.");
            return (process, new IntPtr(handle));
        }
        catch { if (!process.HasExited) process.Kill(); process.Dispose(); throw; }
    }

    private static int OwnedWindow(string name)
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        Window? window = null;
        using var monitor = new UserInputMonitor(() => app.Dispatcher.BeginInvoke(new Action(() => { window?.Close(); app.Shutdown(3); })));
        if (!HasIdleWindow(out _) || monitor.Aborted) { Console.WriteLine(0); return 0; }
        window = new Window { Title = "CheckReturnFixture " + name, Width = 240, Height = 140, Left = name == "A" ? 40 : 300, Top = 40,
            Content = new System.Windows.Controls.TextBlock { Text = "Isoliertes Testfenster " + name, Margin = new Thickness(20) } };
        if (!HasIdleWindow(out _) || monitor.Aborted) { Console.WriteLine(0); window.Close(); return 0; }
        window.Show();
        Console.WriteLine(new WindowInteropHelper(window).Handle.ToInt64()); Console.Out.Flush();
        app.Run();
        return 0;
    }

    private static void RequireIdle(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!HasIdleWindow(out _)) throw new OperationCanceledException("Idle window ended.");
    }

    private static bool HasIdleWindow(out uint milliseconds)
    {
        var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
        bool valid = GetLastInputInfo(ref info);
        milliseconds = valid ? unchecked((uint)Environment.TickCount - info.Time) : 0;
        return valid && milliseconds >= 600_000;
    }

    private sealed class FixtureDesktop(NativeCheckReturnDesktop native, OwnedInput input) : ICheckReturnDesktop
    {
        public ReturnForeground ObserveForeground() => native.ObserveForeground();
        public bool IsSourceValid(ReturnWindow window) => native.IsSourceValid(window);
        public ReturnInput? ReadInput() => native.ReadInput();
        public Task SettleAsync(CancellationToken token) => native.SettleAsync(token);
        public Task DelayAsync(TimeSpan delay, CancellationToken token) => native.DelayAsync(delay, token);
        public uint Send(ReturnKeyEvent[] events) => input.Send(events);
    }

    private sealed class OwnedInput(NativeCheckReturnDesktop native, CancellationToken token)
    {
        private readonly HashSet<ReturnKey> _possiblyHeld = new();
        internal int Batches;
        internal uint Send(ReturnKeyEvent[] events)
        {
            if (events.Any(item => !item.Up)) token.ThrowIfCancellationRequested();
            foreach (ReturnKeyEvent item in events.Where(item => !item.Up)) _possiblyHeld.Add(item.Key);
            uint accepted = native.Send(events); Batches++;
            foreach (ReturnKeyEvent item in events.Take((int)Math.Min(accepted, (uint)events.Length)))
            { if (item.Up) _possiblyHeld.Remove(item.Key); else _possiblyHeld.Add(item.Key); }
            return accepted;
        }
        internal bool ReleaseOwned()
        {
            bool success = true;
            foreach (ReturnKey key in _possiblyHeld.ToArray())
            {
                bool released = false;
                for (int i = 0; i < 2 && !released; i++)
                { try { released = native.Send([new(key, true)]) == 1; } catch (Exception) { } }
                success &= released;
            }
            _possiblyHeld.Clear(); return success;
        }
    }

    private sealed class UserInputMonitor : IDisposable
    {
        private readonly Hook _keyboardCallback, _mouseCallback;
        private readonly Action _abort;
        private IntPtr _keyboard, _mouse;
        private bool _aborted;
        internal bool Aborted => _aborted;
        internal UserInputMonitor(Action abort)
        {
            _abort = abort;
            _keyboardCallback = Keyboard; _mouseCallback = Mouse;
            _keyboard = SetWindowsHookEx(13, _keyboardCallback, GetModuleHandle(null), 0);
            _mouse = SetWindowsHookEx(14, _mouseCallback, GetModuleHandle(null), 0);
            if (_keyboard == IntPtr.Zero || _mouse == IntPtr.Zero) { Dispose(); throw new InvalidOperationException("Input monitor unavailable."); }
        }
        private IntPtr Keyboard(int code, IntPtr message, IntPtr data)
        {
            if (code >= 0)
            {
                KeyboardHook input = Marshal.PtrToStructure<KeyboardHook>(data);
                if ((input.Flags & 0x10) == 0 || input.ExtraInfo != NativeCheckReturnDesktop.InputTag) Abort();
            }
            return CallNextHookEx(IntPtr.Zero, code, message, data);
        }
        private IntPtr Mouse(int code, IntPtr message, IntPtr data)
        {
            if (code >= 0)
            {
                MouseHook input = Marshal.PtrToStructure<MouseHook>(data);
                if ((input.Flags & 1) == 0 || input.ExtraInfo != NativeCheckReturnDesktop.InputTag) Abort();
            }
            return CallNextHookEx(IntPtr.Zero, code, message, data);
        }
        private void Abort() { if (!_aborted) { _aborted = true; _abort(); } }
        public void Dispose()
        { if (_keyboard != IntPtr.Zero) UnhookWindowsHookEx(_keyboard); if (_mouse != IntPtr.Zero) UnhookWindowsHookEx(_mouse); _keyboard = _mouse = IntPtr.Zero; }
    }

    private static void Write(string directory, object value) => File.WriteAllText(Path.Combine(directory, "checks.json"),
        JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
    private delegate IntPtr Hook(int code, IntPtr message, IntPtr data);
    [StructLayout(LayoutKind.Sequential)] private struct LastInputInfo { internal uint Size, Time; }
    [StructLayout(LayoutKind.Sequential)] private struct KeyboardHook { internal uint Key, Scan, Flags, Time; internal UIntPtr ExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] private struct MouseHook { internal int X, Y; internal uint Data, Flags, Time; internal UIntPtr ExtraInfo; }
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetLastInputInfo(ref LastInputInfo info);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr SetWindowsHookEx(int id, Hook callback, IntPtr module, uint thread);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string? module);
}
