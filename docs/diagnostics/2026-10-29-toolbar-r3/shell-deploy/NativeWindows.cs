using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

public static class DeploymentWindows
{
    public delegate bool EnumProc(IntPtr hwnd, IntPtr parameter);
    [DllImport("user32.dll", SetLastError=true)] static extern bool EnumWindows(EnumProc callback, IntPtr parameter);
    [DllImport("user32.dll", SetLastError=true)] static extern bool EnumThreadWindows(uint thread, EnumProc callback, IntPtr parameter);
    [DllImport("user32.dll", SetLastError=true)] static extern bool EnumChildWindows(IntPtr parent, EnumProc callback, IntPtr parameter);
    [DllImport("user32.dll", SetLastError=true)] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint process);
    [DllImport("user32.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern int GetWindowTextW(IntPtr hwnd, StringBuilder text, int size);
    [DllImport("user32.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern int GetClassNameW(IntPtr hwnd, StringBuilder text, int size);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd, uint command);
    [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr hwnd);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);
    public sealed class Window
    {
        public long Hwnd, Owner, Parent;
        public uint Pid, Thread;
        public string Title, Class, Source;
        public bool Visible, Exists;
        public int Cloaked, CloakHresult;
    }
    public sealed class Inventory
    {
        public List<Window> Windows = new List<Window>();
        public List<string> Errors = new List<string>();
        public bool EnumWindowsCompleted;
        public List<uint> ThreadsCompleted = new List<uint>();
    }
    public static Inventory Read(uint target, uint[] threads)
    {
        var result = new Inventory();
        var seen = new HashSet<long>();
        Action<IntPtr,string> read = (hwnd, source) => {
            if (!seen.Add(hwnd.ToInt64())) return;
            var title = new StringBuilder(32768);
            var cls = new StringBuilder(1024);
            uint process;
            uint thread = GetWindowThreadProcessId(hwnd, out process);
            Marshal.SetLastPInvokeError(0);
            int textLength = GetWindowTextW(hwnd, title, title.Capacity);
            int textError = Marshal.GetLastWin32Error();
            if (textLength == 0 && textError != 0) result.Errors.Add("Window title failed: " + hwnd.ToInt64() + " error " + textError);
            if (GetClassNameW(hwnd, cls, cls.Capacity) == 0 || thread == 0 || !IsWindow(hwnd))
                result.Errors.Add("Window changed or metadata failed: " + hwnd.ToInt64());
            int cloaked;
            int hr = DwmGetWindowAttribute(hwnd, 14, out cloaked, 4);
            result.Windows.Add(new Window { Hwnd=hwnd.ToInt64(), Pid=process, Thread=thread,
                Owner=GetWindow(hwnd,4).ToInt64(), Parent=GetParent(hwnd).ToInt64(),
                Title=title.ToString(), Class=cls.ToString(), Source=source,
                Visible=IsWindowVisible(hwnd), Exists=IsWindow(hwnd), Cloaked=cloaked, CloakHresult=hr });
        };
        EnumProc top = (hwnd,p) => { try { read(hwnd,"EnumWindows"); } catch(Exception e) { result.Errors.Add(e.ToString()); } return true; };
        result.EnumWindowsCompleted = EnumWindows(top,IntPtr.Zero);
        if (!result.EnumWindowsCompleted) result.Errors.Add("EnumWindows failed: " + Marshal.GetLastWin32Error());
        foreach (uint thread in threads) {
            EnumProc perThread = (hwnd,p) => { try { read(hwnd,"EnumThreadWindows"); } catch(Exception e) { result.Errors.Add(e.ToString()); } return true; };
            // Windows returns false with error 0 when a thread has no windows.
            Marshal.SetLastPInvokeError(0);
            bool ok = EnumThreadWindows(thread,perThread,IntPtr.Zero);
            int error = Marshal.GetLastWin32Error();
            if (!ok && error != 0) result.Errors.Add("EnumThreadWindows failed: " + thread + " error " + error);
            else result.ThreadsCompleted.Add(thread);
        }
        foreach (Window window in result.Windows.ToArray()) {
            if (window.Pid != target) continue;
            EnumProc children = (hwnd,p) => { try { read(hwnd,"EnumChildWindows"); } catch(Exception e) { result.Errors.Add(e.ToString()); } return true; };
            Marshal.SetLastPInvokeError(0);
            EnumChildWindows(new IntPtr(window.Hwnd),children,IntPtr.Zero);
            int childError = Marshal.GetLastWin32Error();
            if (childError != 0) result.Errors.Add("EnumChildWindows failed: " + window.Hwnd + " error " + childError);
        }
        return result;
    }
}
