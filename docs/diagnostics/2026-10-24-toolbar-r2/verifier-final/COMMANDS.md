# Endverifier commands

All commands ran from `C:/Users/Axel_desktop/.t3/projects/kapture` in PowerShell 7. The evidence scripts are local round artifacts. The seven public active runner files are listed in `scope-check.json` and remain unchanged. JSON manifests contain exact child executable paths, argument arrays, environment values, PIDs, start times, and exits.

```powershell
$V = 'docs/diagnostics/2026-10-24-toolbar-r2/verifier-final'

# I1, exit 0.
& "$V/snapshot.ps1" -Phase entry

# B1, exit 0. Actual build and self-test child exits are both 0.
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File 'docs/diagnostics/2026-10-22-toolbar-implementation/run-verification.ps1' -DotnetPath 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe' -ExpectedHead 'b44a54a279f267f6e4c2305e6cae462c992f0665' -OutputDirectory 'C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-24-toolbar-r2/verifier-final/build spaces'

# H0, exit 0. Copies inspected harness source and prepares a functional-only fixture source under this evidence directory.
& "$V/prepare-evidence.ps1"

# O1, exit 0. Compile and six independent process scenarios exit 0.
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File "$V/run-off-harness.ps1"

# E0 and E1, exit 0. Each of the four exit-lock cases exits 0.
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File "$V/build-exit-harness.ps1"
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File "$V/run-exit-checks.ps1" -Artifact "$V/build spaces/bin/KairosCapture.dll" -Phase green

# N1, exit 1. Compile exits 0. The only native fixture process exits 1 before classification. No repeat.
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File "$V/run-native.ps1"

# T1, exit 0. Compile and targeted runtime both exit 0.
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File "$V/run-targeted.ps1"

# R1, final evidence driver exit 0. Three positive argument boundaries pass.
# Controlled negative wrappers exit 0 while their real children exit 7 and 1.
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File "$V/run-runner-probes.ps1"

# S1, exit 0. Reads the actual full dirty diff and verifies its exact scope and reviewed-source delta.
& "$V/check-scope.ps1"

# I2, exit 0. No protected content, write instant, inventory, process, index, or stash change.
& "$V/snapshot.ps1" -Phase exit

# A1, exit 0 means the aggregate accurately records BLOCKED and all other gates pass.
& "$V/write-summary.ps1"
```

`build spaces/baseline-run.json`, `harness-run.json`, `exit-harness-build.json`, `green/commands.json`, `native build spaces/commands.json`, `targeted-build/commands.json`, and `runner-probes/commands.json` record the resolved child invocations. A1 is an evidence consistency check. Its exit 0 does not override the aggregate verdict.

Three evidence setup corrections remain visible. The first runner-probe attempt copied an r3 script one directory deeper without adjusting its root calculation. It failed before invoking a runner boundary. The second attempt reproduced P2-2 but the observer incorrectly required a results file. The actual failure path omits that file. `runner-probes/attempt1` and `runner-probes/attempt2` retain those observations. The final driver accepts the observed missing results only when the controlled child failure is visible and later cases are absent. None of these corrections changes public runner control flow.

The first preservation comparison compared date representations after JSON parsing. One form had a trailing fractional zero. All hashes already matched. The corrected observer compares UTC ticks and passes. `preservation-format-attempt.json` retains the erroneous representation comparison. No protected file was restored or changed.

These corrections affect local evidence scripts only. The native fixture was compiled once and run once. Its failed result is retained without a repeat or product change.
