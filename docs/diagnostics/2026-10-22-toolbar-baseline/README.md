# Baseline verification passed

The baseline Release build returned exit 0 with zero warnings and zero errors. The full existing `--self-test` suite returned exit 0. All nine suites passed. An owned synthetic WPF host also passed native screen-pixel checks for selection release, the toolbar, and all eight gold handles.

The assigned worktree is `C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-7f234c8e`.

The tested HEAD is `4a888a07fd5bd7ab8cbe9e8f0529ae6e39ea7750`.

All new files, intermediate files, packages, temporary files, and binaries are under this diagnostics directory. The final source-hash comparison passed. `git diff --name-only` was empty. The baseline binaries also retained their original hashes after the pixel probe. See [final-verification.json](final-verification.json).

## Commands and exit codes

Every operation used the assigned worktree as its working directory. The full executable paths, argument arrays, process-local environment, timestamps, output paths, exit codes, source hashes, and baseline binary hashes are in [baseline-run.json](baseline-run.json).

The baseline runner command was:

```powershell
& 'C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-7f234c8e\docs\diagnostics\2026-10-22-toolbar-baseline\run-baseline.ps1'
```

That runner performed these operations.

- The private .NET SDK `C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe --info` returned exit 0. The SDK is 10.0.401.
- `dotnet build` targeted the assigned `src\KairosCapture\KairosCapture.csproj`, Release, `win-x64`, and a framework-dependent build. `BaseIntermediateOutputPath`, `MSBuildProjectExtensionsPath`, and `OutputPath` pointed into this diagnostics directory. It returned exit 0.
- The newly built `bin\KairosCapture.exe --self-test` wrote to this directory's `self-test` subdirectory and returned exit 0.

Build output is in [build.stdout.log](build.stdout.log), [build.stderr.log](build.stderr.log), and [build.binlog](build.binlog). Self-test process output is in [self-test.stdout.log](self-test.stdout.log) and [self-test.stderr.log](self-test.stderr.log). The process output logs are empty because this GUI apphost writes its test results to JSON. Its exit code came from the waited process, not an immediate PowerShell `$LASTEXITCODE` read.

The [self-test report](self-test/self-test.json) contains nine passed suites with no errors.

- `capture` passed.
- `editor` passed.
- `overlay` passed.
- `openai` passed.
- `shell` passed.
- `settings` passed.
- `hotkey` passed.
- `ocr-result` passed.
- `tray` passed.

## Baseline binary identity

The retained executable is `bin\KairosCapture.exe`.

```text
SHA-256  345C382DE0C1666A1E3C20DA91B112BBA7202AEE52F95DF526010266B9B92F10
Bytes    262656
```

The retained assembly is `bin\KairosCapture.dll`.

```text
SHA-256  CDE485485BD929956423A0179FB128AC6995DA680CC100415D76ADE4CC731C19
Bytes    915968
```

## Actual desktop pixels were reachable safely

[desktop-preflight.ps1](desktop-preflight.ps1) returned exit 0. Its [result](desktop-preflight.json) identified interactive process session 1, window station `WinSta0`, and matching thread and input desktops named `Default`.

The product `RegionOverlay` cannot be shown under this assignment's safety constraints. Its `OnContentRendered` calls `Activate()` and `Focus()`. Its native placement also uses `SetWindowPos` without `SWP_NOACTIVATE`. These paths were inspected in `src\KairosCapture\Capture\RegionOverlay.cs` and were not executed by the synthetic probe.

[Program.cs](pixel-probe/Program.cs) creates a neutral `Application` and an owned WPF host. It loads the baseline resource dictionaries, instantiates the baseline overlay without creating its HWND, and transfers that overlay's visual tree to the host. Save and clipboard delegates throw. Logging and capture delegates are local no-ops. The host has `ShowActivated=false` and the native `WS_EX_NOACTIVATE`, `WS_EX_LAYERED`, and `WS_EX_TRANSPARENT` styles before it is shown. It accepts no desktop input. The probe injects no native input and registers no global hotkey or tray icon.

The probe calls the baseline `HandlePointerDown` and `HandlePointerMove` methods to form a 744 by 250 selection and release it. Native `BitBlt` captures only the owned 1024 by 640 rectangle at physical desktop position 24,24. Its raster operation is `SRCCOPY | CAPTUREBLT`, value `0x40CC0020`. This is screen capture rather than `RenderTargetBitmap`. A separate offscreen render is retained for comparison only.

The [final native pixel result](pixel-probe/result.json) returned exit 0 and records these observations.

- All 2,560 calibration samples matched the known frozen checkerboard within an RGB tolerance of 2.
- The selected background pixel matched that frozen source within the same tolerance.
- All eight handle-center screen pixels matched gold `#D3B576` within an RGB tolerance of 3.
- The toolbar measured 1000 by 54 physical pixels at 24,382 in the host.
- After release, 36,414 interior toolbar pixels differed from the dragging capture by more than 8 in at least one RGB channel. The comparison excludes 20 pixels at each horizontal edge and 8 pixels at each vertical edge.
- The foreground HWND stayed unchanged, neither window was active, no WPF mouse capture existed, and the product overlay HWND remained absent.
- The observed DPI was 96.

The [dragging screen capture](pixel-probe/dragging-screen.png) and [released screen capture](pixel-probe/ready-screen.png) were visually inspected. The dragging capture shows the selection border with hidden controls. The released capture shows the toolbar, size chip, and eight gold handles. [ready-render.png](pixel-probe/ready-render.png) is the separate offscreen reference.

The probe runner command was:

```powershell
& 'C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-7f234c8e\docs\diagnostics\2026-10-22-toolbar-baseline\run-pixel-probe.ps1'
```

Its final build and execution both returned exit 0. Exact commands and log paths are in [commands.json](pixel-probe/commands.json). The helper executable and copied baseline assembly hashes are in [binary-hashes.json](pixel-probe/binary-hashes.json).

## Probe development attempts are retained

The first helper build returned exit 1 because `Expression` was ambiguous between WPF and LINQ expression types. A type alias fixed that helper-only compile error. See `pixel-probe\attempt1-build.stdout.log` and `attempt1-commands.json`.

The next helper build returned exit 0. Its SourceCopy-only screen capture returned exit 1 because it did not observe the toolbar or handles. The logical selection state had settled. See `attempt2-result.json`, `attempt2-commands.json`, and the corresponding output logs. This attempt does not establish a product regression.

The following helper build returned exit 0. Its execution returned exit 1 because `Graphics.CopyFromScreen` rejected the combined `SourceCopy | CaptureBlt` enum value. See `attempt3-result.json`, `attempt3-commands.json`, and the corresponding output logs.

The final helper uses direct native `BitBlt` with `CAPTUREBLT` and passes. Only helper code changed between these attempts. The baseline source and app binaries did not change.

## Limits and retained artifacts

The native probe proves that this environment can safely capture real desktop pixels from an owned synthetic WPF host. It also proves that the tested baseline visual tree displays the toolbar and handles after the tested selection methods settle.

It does not verify the product overlay's native window lifecycle, activation, real mouse capture, routed hardware input, full-desktop placement, mixed-DPI transitions, global hotkeys, tray interaction, clipboard writes, live OCR, or the user's reported live-instance failure. The synthetic host deliberately bypasses those paths.

No ordinary Kairos instance was launched. No user instance was stopped or addressed. No live log was read. There were no clipboard writes, personal settings writes, commits, pushes, or PR operations. All temporary diagnostics and caches were redirected into this directory. No owned pixel-probe process remained at final verification.

The `bin`, `obj`, `pixel-probe\bin`, `pixel-probe\obj`, package caches, reports, and images remain in place for parent integration and verification. No cleanup or watch process is pending.

Prove It Works shaped the use of the real baseline apphost and native screen captures. Build the Lever shaped the retained rerunnable runners. Model the Domain shaped the command records that keep executable identity, arguments, exit codes, and evidence paths together.

Dispatch ledger. This assigned tester ran in-thread. The assignment prohibited delegation.
