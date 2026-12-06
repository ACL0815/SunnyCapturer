All commands ran from `C:/Users/Axel_desktop/.t3/projects/kapture`. This file records the execution sequence. The baseline and patch commands are one-time steps against the original working tree.

The initial read-only inspection used `git status --porcelain=v1`, `git rev-parse HEAD`, `rg`, `Get-Content`, `Get-FileHash`, and `Get-Process`. The live-process inspection read PID, name, image path, and start time. No screen reads, input, or process control targeted the live application.

```powershell
& 'docs/diagnostics/2026-10-24-toolbar-r2/off-exit-fix/capture-baseline.ps1'

& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File 'docs/diagnostics/2026-10-24-toolbar-r2/off-exit-fix/build-harness.ps1'

& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File 'docs/diagnostics/2026-10-24-toolbar-r2/off-exit-fix/run-lock-checks.ps1' -Artifact 'docs/diagnostics/2026-10-24-toolbar-r2/off-proof/build/bin/KairosCapture.dll' -Phase red

& 'docs/diagnostics/2026-10-24-toolbar-r2/off-exit-fix/apply-guard.ps1'

& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File 'docs/diagnostics/2026-10-22-toolbar-implementation/run-verification.ps1' -DotnetPath 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe' -OutputDirectory 'C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-24-toolbar-r2/off-exit-fix/build' -ExpectedHead 'b44a54a279f267f6e4c2305e6cae462c992f0665'

& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File 'docs/diagnostics/2026-10-24-toolbar-r2/off-exit-fix/run-lock-checks.ps1' -Artifact 'docs/diagnostics/2026-10-24-toolbar-r2/off-exit-fix/build/bin/KairosCapture.dll' -Phase green

& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File 'docs/diagnostics/2026-10-24-toolbar-r2/off-exit-fix/verify-preservation.ps1'
```

`harness-build.json`, `red/commands.json`, `green/commands.json`, and `build/baseline-run.json` retain executable paths, exact argument arrays, environment overrides, process identities, exit codes, and output paths. The original product runner was unchanged.

The first harness build failed before execution because `ExitEventArgs` has no public constructor with an integer argument, and WPF made `Expression` ambiguous. The evidence-only correction invokes the internal constructor by reflection and uses a type alias. The second build passed with zero warnings and zero errors. `attempt1-harness-build.*` retains the failed build evidence. The same successful harness binary ran every RED and GREEN scenario.

The first preservation script run counted forward-slash and backslash spellings of the same App.xaml.cs path separately. It also compared a JSON DateTime with a formatted string. The second run corrected the path count. The third run compares process start instants as DateTimeOffset values and passed. `attempt1-preservation.json` and `attempt2-preservation.json` retain those script failures. These corrections changed only the external evidence script. They required no product edits or test reruns.

A later read-only preservation recheck recorded a transient process-set mismatch. The protected live process identity, unchanged files, unchanged index, and all owned-process exit checks still passed. `attempt4-preservation.json` retains that observation. The immediate process inventory contained only the original PID 64188. The following preservation run passed without a script or product change. No unrelated process was stopped.
