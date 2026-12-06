# Native supplement commands

All commands ran in PowerShell from `C:/Users/Axel_desktop/.t3/projects/kapture`. Only the evidence directory and the authorized main matrix are writable outputs. Exact child commands and the isolated environment are in [commands.json](commands.json).

```powershell
# P2. Exit 0. Snapshot, prior-source identity, monitor preflight, sole cap edit, hashes and exact diff.
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File 'docs/diagnostics/2026-10-24-toolbar-r2/native-retry/prepare.ps1'

# B2. Exit 0. Explicit SDK compile only. Native attempts remain zero.
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File 'docs/diagnostics/2026-10-24-toolbar-r2/native-retry/run-native.ps1' -Phase Build

# N2. Exit 0. The single native retry. Fixture PID 88284, actual child exit 0.
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File 'docs/diagnostics/2026-10-24-toolbar-r2/native-retry/run-native.ps1' -Phase Run

# I2. Exit 0. All 196 protected files, process, source, branch, HEAD, index and stash preserved.
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File 'docs/diagnostics/2026-10-24-toolbar-r2/native-retry/snapshot.ps1' -Phase exit

# V2. Exit 0. Evidence observer, 23 checks. Does not execute native work or rerun prior suites.
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File 'docs/diagnostics/2026-10-24-toolbar-r2/native-retry/verify-evidence.ps1'

# M2. Exit 0. Serialized main-matrix supplement after the prior writer is terminal.
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File 'docs/diagnostics/2026-10-24-toolbar-r2/native-retry/update-matrix.ps1'

# F2. Exit 0. Final file, retained-evidence, matrix, local-link, artifact, and process audit.
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File 'docs/diagnostics/2026-10-24-toolbar-r2/native-retry/finalize-evidence.ps1'
```

The main matrix write is preceded by this app-owned read. The returned latest run was completed and activeRunId was null. [The terminal proof](prior-thread-terminal.json) retains the result.

```json
{
  "tool": "t3_thread_read",
  "threadId": "thread:delegated-task:command%3Amcp%3Ac18237f3-d5ee-4384-8f1e-a49c4a22e5fc%3Adelegate-task%3Atoolbar-r2-final-verifier-after-off-fix-20261024",
  "afterPosition": 80,
  "limit": 8,
  "maxCharsPerItem": 12000,
  "runLimit": 2
}
```

The original N1 command and exit 1 are retained in [the prior commands](../verifier-final/COMMANDS.md) and [native manifest](<../verifier-final/native build spaces/commands.json>). The new run is N2. All prior suite results remain attributed to their original worker. No performance loops ran. Diagnostic timestamps in unchanged raw fixture output are incidental metadata and are not a performance report.

One read-only shell inspection returned exit 1 because `Get-Process` found no terminated fixture process. That is an observation-command status, not an additional fixture run or test failure. V2 separately checks the absence of any live owned fixture process and passes.
