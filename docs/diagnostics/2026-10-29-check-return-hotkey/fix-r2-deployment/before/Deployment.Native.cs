using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace CheckReturnDeployment
{
    // This type observes windows and input. It has no activation or input APIs.
    public static class Native
    {
        private delegate bool EnumProc(IntPtr hwnd, IntPtr parameter);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool EnumWindows(EnumProc callback, IntPtr parameter);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool EnumThreadWindows(uint thread, EnumProc callback, IntPtr parameter);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool EnumChildWindows(IntPtr parent, EnumProc callback, IntPtr parameter);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint process);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern int GetWindowTextW(IntPtr hwnd, StringBuilder text, int size);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern int GetClassNameW(IntPtr hwnd, StringBuilder text, int size);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr hwnd, uint command);
        [DllImport("user32.dll")] private static extern IntPtr GetParent(IntPtr hwnd);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfo info);
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool GetLastInputInfo(ref LastInput info);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr GetThreadDesktop(uint thread);
        [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
        [DllImport("user32.dll")] private static extern IntPtr GetProcessWindowStation();
        [DllImport("user32.dll", SetLastError = true)] private static extern bool CloseDesktop(IntPtr desktop);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool GetUserObjectInformationW(IntPtr handle, int index, StringBuilder data, uint size, out uint needed);

        [StructLayout(LayoutKind.Sequential)] private struct LastInput { public uint Size, Tick; }
        [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo { public int Size; public Rect Monitor, Work; public uint Flags; }

        public sealed class InputSample
        {
            public bool Known;
            public uint Token;
            public double IdleSeconds;
            public string Desktop = "";
            public long SampleTick;
            public string Error = "";
        }

        private static string ObjectName(IntPtr handle)
        {
            var name = new StringBuilder(512);
            uint needed;
            if (handle == IntPtr.Zero || !GetUserObjectInformationW(handle, 2, name, 1024, out needed))
                throw new InvalidOperationException("Cannot establish the desktop or window station.");
            return name.ToString();
        }

        public static InputSample ReadInput()
        {
            var sample = new InputSample();
            IntPtr inputDesktop = IntPtr.Zero;
            try
            {
                inputDesktop = OpenInputDesktop(0, false, 1);
                string input = ObjectName(inputDesktop);
                string thread = ObjectName(GetThreadDesktop(GetCurrentThreadId()));
                string station = ObjectName(GetProcessWindowStation());
                sample.Desktop = station + "/" + thread + "/" + input;
                if (!String.Equals(station, "WinSta0", StringComparison.OrdinalIgnoreCase) ||
                    !String.Equals(input, "Default", StringComparison.OrdinalIgnoreCase) ||
                    !String.Equals(thread, input, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("An unlocked default input desktop is not established.");
                var info = new LastInput { Size = (uint)Marshal.SizeOf<LastInput>() };
                if (!GetLastInputInfo(ref info)) throw new InvalidOperationException("GetLastInputInfo failed.");
                sample.Token = info.Tick;
                uint elapsed = unchecked((uint)Environment.TickCount - info.Tick);
                if (elapsed > Int32.MaxValue) throw new InvalidOperationException("Last-input timestamp is ambiguous or in the future.");
                sample.IdleSeconds = elapsed / 1000.0;
                sample.SampleTick = Environment.TickCount64;
                sample.Known = true;
            }
            catch (Exception error) { sample.Error = error.Message; }
            finally { if (inputDesktop != IntPtr.Zero) CloseDesktop(inputDesktop); }
            return sample;
        }

        public sealed class Window
        {
            public long Hwnd, Owner, Parent;
            public uint Pid, Thread;
            public string Title = "", Class = "", Source = "";
            public bool Visible, Exists, MetadataKnown, FullScreen;
            public int CloakHresult;
        }

        public sealed class Inventory
        {
            public bool Completed;
            public List<Window> Windows = new List<Window>();
            public List<string> Errors = new List<string>();
        }

        public static Inventory Read(uint target, uint[] threads)
        {
            var inventory = new Inventory();
            var seen = new HashSet<long>();
            Action<IntPtr, string> read = (hwnd, source) =>
            {
                if (!seen.Add(hwnd.ToInt64())) return;
                uint pid;
                var window = new Window {
                    Hwnd = hwnd.ToInt64(), Thread = GetWindowThreadProcessId(hwnd, out pid), Pid = pid,
                    Owner = GetWindow(hwnd, 4).ToInt64(), Parent = GetParent(hwnd).ToInt64(),
                    Visible = IsWindowVisible(hwnd), Exists = IsWindow(hwnd), Source = source
                };
                if (window.Thread == 0 || !window.Exists)
                    inventory.Errors.Add("A window changed during enumeration.");
                if (pid == target && target != 0)
                {
                    var title = new StringBuilder(32768);
                    var cls = new StringBuilder(1024);
                    Marshal.SetLastPInvokeError(0);
                    int length = GetWindowTextW(hwnd, title, title.Capacity);
                    int titleError = Marshal.GetLastWin32Error();
                    int classLength = GetClassNameW(hwnd, cls, cls.Capacity);
                    Rect rect;
                    bool rectKnown = GetWindowRect(hwnd, out rect);
                    var monitor = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
                    bool monitorKnown = GetMonitorInfoW(MonitorFromWindow(hwnd, 2), ref monitor);
                    int cloaked;
                    window.CloakHresult = DwmGetWindowAttribute(hwnd, 14, out cloaked, 4);
                    window.Title = title.ToString();
                    window.Class = cls.ToString();
                    window.MetadataKnown = (length > 0 || titleError == 0) && classLength > 0 && rectKnown && monitorKnown;
                    window.FullScreen = rectKnown && monitorKnown &&
                        rect.Left <= monitor.Monitor.Left + 2 && rect.Top <= monitor.Monitor.Top + 2 &&
                        rect.Right >= monitor.Monitor.Right - 2 && rect.Bottom >= monitor.Monitor.Bottom - 2;
                    if (!window.MetadataKnown) inventory.Errors.Add("Product window metadata is incomplete.");
                }
                uint finalPid;
                uint finalThread = GetWindowThreadProcessId(hwnd, out finalPid);
                if (finalPid != window.Pid || finalThread != window.Thread || !IsWindow(hwnd) || IsWindowVisible(hwnd) != window.Visible)
                    inventory.Errors.Add("Window identity or visibility changed during observation.");
                inventory.Windows.Add(window);
            };
            EnumProc top = (hwnd, _) => { try { read(hwnd, "EnumWindows"); } catch (Exception e) { inventory.Errors.Add(e.Message); } return true; };
            bool topComplete = EnumWindows(top, IntPtr.Zero);
            if (!topComplete) inventory.Errors.Add("EnumWindows did not complete.");
            foreach (uint thread in threads)
            {
                EnumProc perThread = (hwnd, _) => { try { read(hwnd, "EnumThreadWindows"); } catch (Exception e) { inventory.Errors.Add(e.Message); } return true; };
                Marshal.SetLastPInvokeError(0);
                bool complete = EnumThreadWindows(thread, perThread, IntPtr.Zero);
                if (!complete && Marshal.GetLastWin32Error() != 0) inventory.Errors.Add("EnumThreadWindows did not complete.");
            }
            foreach (Window window in inventory.Windows.ToArray())
            {
                if (window.Pid != target || target == 0) continue;
                EnumProc child = (hwnd, _) => { try { read(hwnd, "EnumChildWindows"); } catch (Exception e) { inventory.Errors.Add(e.Message); } return true; };
                Marshal.SetLastPInvokeError(0);
                EnumChildWindows(new IntPtr(window.Hwnd), child, IntPtr.Zero);
                if (Marshal.GetLastWin32Error() != 0) inventory.Errors.Add("EnumChildWindows metadata is uncertain.");
            }
            inventory.Completed = topComplete && inventory.Errors.Count == 0;
            return inventory;
        }
    }
}
