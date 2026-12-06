using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace KairosCapture.Capture;

internal static class FocusProbe
{
    internal static void Record(string stage, IntPtr target, bool? returned = null)
    {
        string? path = Environment.GetEnvironmentVariable("KAIROS_FOCUS_PROBE");
        if (string.IsNullOrEmpty(path)) return;
        IntPtr foreground = GetForegroundWindow();
        uint foregroundThread = GetWindowThreadProcessId(foreground, out uint foregroundPid);
        uint targetThread = GetWindowThreadProcessId(target, out uint targetPid);
        var last = new LASTINPUTINFO { cbSize = (uint)Marshal.SizeOf<LASTINPUTINFO>() };
        bool lastKnown = GetLastInputInfo(ref last);
        var gui = new GUITHREADINFO { cbSize = (uint)Marshal.SizeOf<GUITHREADINFO>() };
        bool guiKnown = GetGUIThreadInfo(GetCurrentThreadId(), ref gui);
        File.AppendAllText(path, JsonSerializer.Serialize(new { utc = DateTime.UtcNow, stage, returned, callerPid = Environment.ProcessId, callerThread = GetCurrentThreadId(),
            foreground = new { hwnd = foreground.ToInt64(), pid = foregroundPid, tid = foregroundThread },
            target = new { hwnd = target.ToInt64(), pid = targetPid, tid = targetThread, exists = IsWindow(target), visible = IsWindowVisible(target), enabled = IsWindowEnabled(target), iconic = IsIconic(target) },
            callerGui = new { known = guiKnown, gui.flags, active = gui.hwndActive.ToInt64(), focus = gui.hwndFocus.ToInt64(), menuOwner = gui.hwndMenuOwner.ToInt64() },
            lastInput = new { known = lastKnown, tick = last.dwTime, tickNow = Environment.TickCount64 },
            limitation = "SetForegroundWindow does not provide a documented extended error reason. Last-input recipient and foreground lock are not queried." }) + Environment.NewLine);
    }
    [StructLayout(LayoutKind.Sequential)] struct LASTINPUTINFO { public uint cbSize, dwTime; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int left, top, right, bottom; }
    [StructLayout(LayoutKind.Sequential)] struct GUITHREADINFO { public uint cbSize, flags; public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret; public RECT rcCaret; }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint id, ref GUITHREADINFO info);
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUTINFO info);
}
