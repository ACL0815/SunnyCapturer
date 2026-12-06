using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace KairosCapture.Capture;

internal sealed class NativeCheckReturnDesktop(Dispatcher dispatcher) : ICheckReturnDesktop
{
    internal static readonly UIntPtr InputTag = new(0x4B435254u);

    public ReturnForeground ObserveForeground()
    {
        IntPtr handle = GetForegroundWindow();
        uint tid = GetWindowThreadProcessId(handle, out uint pid);
        var identity = new ReturnWindow(handle, pid, tid);
        ReturnWindowKind kind = handle == IntPtr.Zero || tid == 0 ? ReturnWindowKind.Unknown : ClassifyProcess(pid);
        if (kind == ReturnWindowKind.External && !IsApplication(handle)) kind = ReturnWindowKind.Unknown;
        return new(identity, kind);
    }

    public bool IsSourceValid(ReturnWindow window) => window.Handle != IntPtr.Zero && window.ProcessId != Environment.ProcessId &&
        window.ProcessId != 0 && window.ThreadId != 0 && IsWindow(window.Handle) && IsApplication(window.Handle) &&
        GetWindowThreadProcessId(window.Handle, out uint pid) == window.ThreadId && pid == window.ProcessId && ClassifyProcess(pid) == ReturnWindowKind.External;

    private static ReturnWindowKind ClassifyProcess(uint pid)
    {
        if (pid == Environment.ProcessId) return ReturnWindowKind.Kairos;
        if (pid == 0) return ReturnWindowKind.Unknown;
        try
        {
            using Process process = Process.GetProcessById(checked((int)pid));
            return string.Equals(process.ProcessName, "KairosCapture", StringComparison.OrdinalIgnoreCase) ? ReturnWindowKind.Kairos : ReturnWindowKind.External;
        }
        catch (Exception) { return ReturnWindowKind.Unknown; }
    }

    private static bool IsApplication(IntPtr handle)
    {
        if (!IsWindowVisible(handle) || GetAncestor(handle, 2) != handle || handle == GetShellWindow() || handle == GetDesktopWindow()) return false;
        long style = GetWindowLongPtr(handle, -16).ToInt64(), extended = GetWindowLongPtr(handle, -20).ToInt64();
        if ((style & 0x40000000L) != 0 || (extended & (0x80L | 0x08000000L)) != 0) return false;
        var name = new StringBuilder(256);
        if (GetClassName(handle, name, name.Capacity) == 0 || name.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd") return false;
        return DwmGetWindowAttribute(handle, 14, out int cloaked, sizeof(int)) == 0 && cloaked == 0;
    }

    public ReturnInput? ReadInput()
    {
        var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
        if (!GetLastInputInfo(ref info)) return null;
        bool held = false;
        for (int key = 1; key < 255; key++) held |= (GetAsyncKeyState(key) & 0x8000) != 0;
        var confirm = new LastInputInfo { Size = info.Size };
        if (!GetLastInputInfo(ref confirm) || confirm.Time != info.Time) return null;
        return new(info.Time, held);
    }

    public Task SettleAsync(CancellationToken cancellationToken) => dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle, cancellationToken).Task;
    public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken) => Task.Delay(delay, cancellationToken);

    public uint Send(ReturnKeyEvent[] events)
    {
        var inputs = new NativeInput[events.Length];
        for (int i = 0; i < events.Length; i++)
            inputs[i] = new NativeInput { Type = 1, Data = new InputUnion { Keyboard = new KeyboardInput
                { VirtualKey = events[i].Key.VirtualKey, Flags = (events[i].Up ? 2u : 0u) | (events[i].Key.Extended ? 1u : 0u), ExtraInfo = InputTag } } };
        return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeInput>());
    }

    [StructLayout(LayoutKind.Sequential)] private struct LastInputInfo { internal uint Size, Time; }
    [StructLayout(LayoutKind.Sequential)] private struct NativeInput { internal uint Type; internal InputUnion Data; }
    [StructLayout(LayoutKind.Explicit)] private struct InputUnion
    {
        [FieldOffset(0)] internal KeyboardInput Keyboard;
        [FieldOffset(0)] internal MouseInput Mouse;
    }
    [StructLayout(LayoutKind.Sequential)] private struct KeyboardInput
    { internal ushort VirtualKey, ScanCode; internal uint Flags, Time; internal UIntPtr ExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] private struct MouseInput
    { internal int X, Y; internal uint MouseData, Flags, Time; internal UIntPtr ExtraInfo; }
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] private static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool IsWindow(IntPtr window);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr window, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int count);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr window, int attribute, out int value, int size);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetLastInputInfo(ref LastInputInfo info);
    [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint count, NativeInput[] inputs, int size);
}
