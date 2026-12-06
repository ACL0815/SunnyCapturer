$ErrorActionPreference = 'Stop'
$taskRoot = 'C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-7f234c8e\docs\diagnostics\2026-10-22-toolbar-baseline'
Set-Location -LiteralPath 'C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-7f234c8e'
$env:TEMP = Join-Path $taskRoot 'temp'
$env:TMP = $env:TEMP
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class ToolbarDesktopPreflight {
    [DllImport("user32.dll", SetLastError=true)] public static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
    [DllImport("user32.dll")] public static extern bool CloseDesktop(IntPtr desktop);
    [DllImport("user32.dll")] public static extern IntPtr GetThreadDesktop(uint thread);
    [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] public static extern IntPtr GetProcessWindowStation();
    [DllImport("user32.dll", CharSet=CharSet.Unicode, SetLastError=true)] public static extern bool GetUserObjectInformation(IntPtr handle, int index, StringBuilder data, uint length, out uint needed);
    public static string Name(IntPtr handle) {
        var text = new StringBuilder(256);
        uint needed;
        return GetUserObjectInformation(handle, 2, text, 512, out needed) ? text.ToString() : "error=" + Marshal.GetLastWin32Error();
    }
}
'@
$taskInput = [ToolbarDesktopPreflight]::OpenInputDesktop(0, $false, 1)
$taskError = [Runtime.InteropServices.Marshal]::GetLastWin32Error()
$taskThread = [ToolbarDesktopPreflight]::GetThreadDesktop([ToolbarDesktopPreflight]::GetCurrentThreadId())
$taskResult = [ordered]@{
    timestampUtc = [DateTimeOffset]::UtcNow.ToString('O')
    processSessionId = [Diagnostics.Process]::GetCurrentProcess().SessionId
    userInteractive = [Environment]::UserInteractive
    windowStation = [ToolbarDesktopPreflight]::Name([ToolbarDesktopPreflight]::GetProcessWindowStation())
    threadDesktop = [ToolbarDesktopPreflight]::Name($taskThread)
    inputDesktopOpened = $taskInput -ne [IntPtr]::Zero
    inputDesktop = $null
    openInputDesktopError = $taskError
    safeToTryOwnedNonactivatingHost = $false
}
if ($taskInput -ne [IntPtr]::Zero) {
    $taskResult.inputDesktop = [ToolbarDesktopPreflight]::Name($taskInput)
    $taskResult.safeToTryOwnedNonactivatingHost = $taskResult.userInteractive -and $taskResult.processSessionId -gt 0 -and $taskResult.windowStation -eq 'WinSta0' -and $taskResult.threadDesktop -eq $taskResult.inputDesktop
    [void][ToolbarDesktopPreflight]::CloseDesktop($taskInput)
}
$taskResult | ConvertTo-Json | Tee-Object -FilePath (Join-Path $taskRoot 'desktop-preflight.json')
