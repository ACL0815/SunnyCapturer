using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace CheckReturnLive;

internal static class DetachedLaunch
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct StartupInfo
    {
        internal int Cb;
        internal string? Reserved, Desktop, Title;
        internal uint X, Y, XSize, YSize, XCountChars, YCountChars, FillAttribute, Flags;
        internal ushort ShowWindow, Reserved2Bytes;
        internal IntPtr Reserved2, StdInput, StdOutput, StdError;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInformation { internal IntPtr Process, Thread; internal uint ProcessId, ThreadId; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateProcessW(string application, StringBuilder command, IntPtr processAttributes, IntPtr threadAttributes,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandles, uint flags, IntPtr environment, string directory, ref StartupInfo startup, out ProcessInformation process);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll")] internal static extern IntPtr GetStdHandle(int kind);
    [DllImport("kernel32.dll", SetLastError = true)] internal static extern uint GetFileType(IntPtr handle);
    internal static bool HelperVariable(string name) => name.Equals("DOTNET_ROOT", StringComparison.OrdinalIgnoreCase) ||
        name.StartsWith("DOTNET_", StringComparison.OrdinalIgnoreCase) || name.Equals("KAIROS_DIAGNOSTIC_LOG_DIRECTORY", StringComparison.OrdinalIgnoreCase);
    internal static SortedDictionary<string, string> UserEnvironment()
    {
        var values = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (DictionaryEntry item in Environment.GetEnvironmentVariables()) {
            string name = (string)item.Key;
            if (!HelperVariable(name)) values[name] = item.Value?.ToString() ?? "";
        }
        return values;
    }
    private static string Quote(string value)
    {
        var text = new StringBuilder("\""); int slashes = 0;
        foreach (char c in value) {
            if (c == '\\') { slashes++; continue; }
            if (c == '"') { text.Append('\\', slashes * 2 + 1); text.Append(c); }
            else { text.Append('\\', slashes); text.Append(c); }
            slashes = 0;
        }
        text.Append('\\', slashes * 2); return text.Append('"').ToString();
    }
    internal static RetainedProcess Start(string exe, params string[] arguments)
    {
        if (!Path.IsPathFullyQualified(exe)) throw new ArgumentException("Launch requires absolute executable");
        string block = String.Join('\0', UserEnvironment().Select(pair => pair.Key + "=" + pair.Value)) + "\0\0";
        IntPtr environment = Marshal.StringToHGlobalUni(block);
        var startup = new StartupInfo { Cb = Marshal.SizeOf<StartupInfo>(), Flags = 0x00000100 };
        var command = new StringBuilder(String.Join(" ", new[] { exe }.Concat(arguments).Select(Quote)));
        try {
            // CREATE_NO_WINDOW and no handle inheritance prevent a long-lived child retaining host pipes.
            if (!CreateProcessW(exe, command, IntPtr.Zero, IntPtr.Zero, false, 0x08000000 | 0x00000400,
                environment, Path.GetDirectoryName(exe)!, ref startup, out var created)) throw new Win32Exception(Marshal.GetLastWin32Error());
            try { return new RetainedProcess(Process.GetProcessById((int)created.ProcessId)); }
            finally { CloseHandle(created.Thread); CloseHandle(created.Process); }
        } finally { Marshal.FreeHGlobal(environment); }
    }
}
