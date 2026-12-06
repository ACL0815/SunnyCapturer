### Overview

The overlay is one borderless WPF window covering a frozen bitmap of the entire virtual desktop. It keeps an `AnnotationCanvas` over that bitmap and treats the selection as a movable export crop. Resizing the selection exposes pixels from the original screenshot and preserves annotation objects and undo history. `CaptureService` owns capture and session lifetime; `RegionOverlay` owns selection, input, chrome, and output; its diagnostics partial records observations; the App partial owns log-file persistence. See [CaptureService.cs:28](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/CaptureService.cs:28), [RegionOverlay.cs:24](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:24), and [CaptureSessionResult.cs:11](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/CaptureSessionResult.cs:11).

The reported intermittent disappearance of the toolbar, size chip, and handles remains unexplained. The current diagnostic additions deliberately gather evidence without changing gesture or placement behavior. The cause ledger explicitly preserves a product-fix stop until the real cause is established. See [OVERLAY-URSACHEN-LEDGER.md:3](C:/Users/Axel_desktop/.t3/projects/kapture/docs/kairos/OVERLAY-URSACHEN-LEDGER.md:3).

I inspected checkout `4a888a07fd5bd7ab8cbe9e8f0529ae6e39ea7750`. I changed no files, ran no builds or tests, read no live logs, and did not interact with the user’s Kairos instance. The existing untracked `docs/diagnostics/` directory remained untouched.

### Key Concepts

- `Selection` is an `Int32Rect` in screenshot pixel coordinates, relative to the virtual desktop’s upper-left corner. `_bounds` supplies the physical desktop origin, which can be negative. The constructor requires screenshot pixel dimensions to match `_bounds`. See [RegionOverlay.cs:85](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:85).
- `FrameGesture` is `None`, `New`, `Move`, or `Resize`. `_before` preserves the selection for cancellation. `GestureEnd` records why the gesture finished. See [RegionOverlay.cs:27](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:27).
- `ChromeState` is derived from closed state, editing mode, gesture state, and minimum selection size. `Ready` requires editing mode, no active frame gesture, and both selection dimensions at least two pixels. Toolbar, chip, editor hit testing, and handle rendering depend on that state. See [RegionOverlay.cs:81](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:81).
- A diagnostic `OverlaySnapshot` is structured state and geometry. It contains no bitmap. `ObservationStatus` distinguishes unavailable measurements from valid zero values. See [RegionOverlay.Diagnostics.cs:21](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:21).
- Calculated geometry, observed WPF geometry, native screen geometry, and the last submitted render are separate observations. Their separation is the main architectural safeguard against logging the model’s expectation as proof of rendering. See [RegionOverlay.Diagnostics.cs:48](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:48).

### How It Works

**Capture and physical pixel mapping.**

`CaptureEditedAsync` verifies dispatcher access and uses an interlocked guard against concurrent captures. It hides the owner, waits when needed, hides it again, and calls `DwmFlush` before taking the desktop screenshot. Resume reuses the previous bitmap, desktop bounds, editor, and selection. Fullscreen preselects the monitor under the cursor. The overlay then runs through `ShowDialog`. See [CaptureService.cs:28](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/CaptureService.cs:28).

`GetVirtualBounds` requires the thread’s DPI context to equal PerMonitorV2, then reads virtual-screen metrics 76–79. `CaptureDesktop` uses `Graphics.CopyFromScreen`, copies the bitmap into a frozen `BitmapSource`, and sets its metadata to 96 DPI. Thus screenshot dimensions represent physical pixel counts without a second image-DPI scale. See [CaptureService.cs:130](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/CaptureService.cs:130). The executable manifest requests PerMonitorV2 at [app.manifest:9](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/app.manifest:9).

The scene canvas has the screenshot’s pixel dimensions. An outer `Viewbox` fills the WPF client area, compensating for WPF’s device-independent units. Layout rounding is disabled and bitmap scaling uses nearest-neighbor. The intended result is one scene unit per physical desktop pixel when native placement is correct. See [RegionOverlay.cs:125](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:125) and [RegionOverlay.cs:219](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:219).

`PlaceOverDesktop` uses `SetWindowPos` with topmost insertion and the captured physical bounds. It then checks `GetClientRect` and `ClientToScreen` against those bounds and cancels on mismatch. Placement runs during source initialization, after content rendering, and through a queued callback after DPI changes. Pointer coordinates come from `GetPhysicalCursorPos`, with `_bounds.X/Y` subtracted. See [RegionOverlay.cs:257](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:257), [RegionOverlay.cs:294](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:294), and [RegionOverlay.cs:750](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:750).

**Selection refresh and toolbar placement.**

`RefreshRegion` is the central projection of selection and gesture state into UI state. It:

1. Observes diagnostic state changes.
2. Clips the editor to the selection.
3. Enables editor hit testing only in `Ready`.
4. Sets toolbar and chip visibility from `ChromeState`.
5. Updates the dimension label.
6. Positions the controls and invalidates frame drawing.
7. Emits a trace when visibility, event reason, or relevant diagnostic revision changed.

See [RegionOverlay.cs:549](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:549).

`PositionToolbar` measures the toolbar, aligns its left edge with the selection, and tries twelve pixels below it. If that overflows, it tries above, then clamps to the full raster. The chip is measured and placed above the selection. The toolbar’s blurred backdrop is a `CroppedBitmap` from the frozen screenshot at the calculated toolbar location. The backdrop sits in a canvas so its source dimensions cannot inflate automatic toolbar height. See [RegionOverlay.cs:568](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:568) and [RegionOverlay.cs:206](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:206).

The placement constraint is the virtual desktop’s bounding rectangle. It does not constrain the controls to an actual monitor or work area. This explains the synthetic monitor-gap failure described below.

**Gesture completion and reentrancy.**

Routed mouse handlers read injected or production cursor, button, and capture functions. Toolbar and text input are excluded from selection input. A missing MouseUp can be recovered by the next move that observes the left button released. See [RegionOverlay.cs:326](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:326).

`FinishFrameGesture` implements the completion contract:

- MouseUp and released-button move use the supplied final point.
- Escape restores `_before`.
- Deactivation or capture loss with the button still pressed and capture retained leaves the gesture active.
- With the button pressed and capture lost, it restores `_before`.
- With the button released, it finishes at the current physical cursor, falling back to `_lastPoint` if the read fails.
- It normalizes selections smaller than two pixels, refreshes chrome, and then releases capture.
- A successful raw gesture closes immediately. OCR mode completes through the normal output path.

The ordering matters. `_gesture` becomes `None` before releasing capture because release can synchronously raise capture-loss and move events. See [RegionOverlay.cs:503](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:503).

Closing has similar protection. `PrepareClose` records the pre-close state, marks the overlay closed, collapses controls, records `Closed`, and clears the gesture before window destruction can release capture. `WindowClosed` is recorded after cleanup. See [RegionOverlay.cs:682](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:682).

Output calls `Editor.Flatten(Selection)`, which draws the screenshot and annotations into a crop-sized 96-DPI bitmap. Overlay masks, handles, and toolbar are outside that export path. See [RegionOverlay.cs:637](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:637) and [AnnotationCanvas.cs:212](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Editor/AnnotationCanvas.cs:212).

**Existing instrumentation and extension points.**

Diagnostics have two distinct modes.

With the option off, `TraceState` maintains a twenty-entry ring. It writes once at close only after an anomaly, including a second press during an active gesture, cursor/capture failure, interrupted completion, or inconsistent control visibility. Its handle count is derived from state. See [RegionOverlay.cs:715](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:715).

With the option on, `InitializeDiagnostics` creates an `OverlayTrace` and subscribes to load, layout, size, and visibility observations. It captures the preference once per overlay. `TraceLiveOnly` reads and formats a snapshot synchronously, suppresses unchanged values where requested, and prevents reentrant diagnostic reads. See [RegionOverlay.Diagnostics.cs:83](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:83) and [RegionOverlay.Diagnostics.cs:156](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:156).

The render instrumentation already measures actual WPF submissions. `FrameChrome.OnRender` collects each handle rectangle immediately after its drawing call. A `finally` records the render even when an early return submits no handles. The observation retains render number, monotonic time, selection, chrome state, and revision from that render. See [RegionOverlay.cs:764](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:764) and [RegionOverlay.Diagnostics.cs:143](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:143).

Element measurements include requested/effective visibility, accumulated opacity, layout validity, desired/actual/render sizes, canvas coordinates, visual transforms, and ancestor clips. Screen mapping follows this order:

1. Transform local element geometry into window client DIPs.
2. Apply `CompositionTarget.TransformToDevice`.
3. Add the native client screen origin.

Expected screen geometry independently adds the captured desktop origin to calculated scene geometry. See [RegionOverlay.Diagnostics.cs:175](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:175), [RegionOverlay.Diagnostics.cs:195](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:195), and [RegionOverlay.Diagnostics.cs:254](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:254).

Native observations currently use `GetWindowRect`, `GetClientRect`, `ClientToScreen`, `IsWindowVisible`, `IsIconic`, `GetDpiForWindow`, monitor enumeration and information, `GetDpiForMonitor`, and process/thread DPI-awareness queries. The snapshot reader has no DWM cloaking, extended-frame, occlusion, or compositor-pixel observation. See [RegionOverlay.Diagnostics.cs:421](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:421). `GlassWindow` separately uses DWM attributes and frame extension for shell window appearance; the overlay toolbar blur comes from its screenshot crop. See [GlassWindow.cs:15](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/GlassWindow.cs:15).

For diagnostic additions, the existing ownership points are concrete:

- Add typed observations to the records near the top of `RegionOverlay.Diagnostics.cs`.
- Read native values through `ReadNativeSnapshot` and its injected reader seam.
- Serialize scalar fields through `FormatSnapshot`.
- Extend the schema allowlist and behavior checks in [OverlaySelfChecks.cs:1140](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/OverlaySelfChecks.cs:1140).
- Keep filesystem handling in `App.OverlayDiagnostics.cs`.

That placement is an architectural recommendation based on the current code. It preserves independent expected, measured, and submitted observations.

**Persistence and manual snapshots.**

Ctrl+Shift+F12 is recognized in `OnPreviewKeyDown` before text and session guards, then executes a routed command. This permits a diagnostic snapshot during inline text editing or pending output. See [RegionOverlay.cs:391](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:391).

Each snapshot becomes JSONL rows with run/build/process/capture identity, sequence, timestamps, part numbers, and cumulative write failures. A final `Complete` row terminates the generated series. The sink receives the entire immutable batch once. See [RegionOverlay.Diagnostics.cs:268](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:268).

The App writer validates the full UTF-8 batch, locks a directory-specific named mutex for up to 100 ms, rotates before exceeding 8 MiB, and appends and flushes through one stream. It retains the current file and one predecessor. Diagnostic application launches suppress the production sink; explicit test sinks still exercise the real writer in isolated directories. See [App.OverlayDiagnostics.cs:13](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/App.OverlayDiagnostics.cs:13).

### Where Things Live

- [RegionOverlay.cs](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs) owns UI construction, selection gestures, toolbar placement, drawing, output, and the off-mode anomaly ring.
- [RegionOverlay.Diagnostics.cs](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs) owns snapshot types, subscriptions, geometry measurements, native queries, render observations, and JSONL formatting.
- [App.OverlayDiagnostics.cs](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/App.OverlayDiagnostics.cs) owns the diagnostic directory, production guard, batching, locking, rotation, and write results.
- [OverlaySelfChecks.cs:26](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/OverlaySelfChecks.cs:26) registers gesture, routing, rendering, measurement, retention, rotation, and privacy checks.
- [AppDiagnostics.cs:84](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/AppDiagnostics.cs:84) runs nine executable self-test suites and writes `self-test.json`. There is no separate test project in this checkout.
- [OVERLAY-DIAGNOSE.md](C:/Users/Axel_desktop/.t3/projects/kapture/docs/kairos/OVERLAY-DIAGNOSE.md) defines the diagnostic contract and limits. [OVERLAY-ABNAHME.md:5](C:/Users/Axel_desktop/.t3/projects/kapture/docs/kairos/OVERLAY-ABNAHME.md:5) defines the real interaction acceptance sequence.

I found no repository `AGENTS.md`, `CLAUDE.md`, or project-local control/verification `SKILL.md` in the relevant project search. The supplied user instructions therefore remain the explicit worker contract. The operational verification workflow is the build script, executable self-tests, offscreen previews, and documented manual acceptance.

### Gotchas

**The history explains the instrumentation’s purpose, but does not establish the real failure’s cause.**

- `706962c` introduced an intentionally failing 36-case interruption regression.
- `7b0be0f` recorded an unaccepted recovery checkpoint after an additional release-position regression failed.
- `6105c23` added observed release-position completion and explicit chrome/end states.
- `e4a4c26` added injected input functions, interruption semantics, close-order protection, and the anomaly ring.
- `864a7b7` made a second press during an active gesture an anomaly and isolated self-test logs. `66d03fe` restored the caller’s diagnostic environment after the build script.
- `95f975d` added the opt-in live stream.
- `4a888a0` corrected repeated active-pointer emissions, retention/batching, and tests of the actual keyboard adapter.

Those statements come from the inspected commit messages and diffs. The current rationale is recorded at [OVERLAY-URSACHEN-LEDGER.md:24](C:/Users/Axel_desktop/.t3/projects/kapture/docs/kairos/OVERLAY-URSACHEN-LEDGER.md:24) and [OVERLAY-URSACHEN-LEDGER.md:39](C:/Users/Axel_desktop/.t3/projects/kapture/docs/kairos/OVERLAY-URSACHEN-LEDGER.md:39).

Two synthetic mechanisms must remain separate. An unfinished `Dragging` gesture suppresses toolbar, chip, and handles. A monitor gap can contain the toolbar and chip even with `Ready` state, while all eight handles render correctly. The latter therefore does not explain the joint disappearance. Neither mechanism has been connected to the reported real session.

Other interpretation limits are explicit:

- `OnRender` proves submitted drawing commands, not visible compositor pixels.
- A revision mismatch alone does not prove stale handles. Compare selection, chrome state, and concrete rectangles.
- Rounded clip bounds are approximate and marked `BoundsOnly`.
- Native monitor DPI must be interpreted alongside the recorded awareness context.
- A logging batch is coordinated and kept within one rotation segment, but a crash or partial write can still leave incomplete evidence.
- Snapshot reads do not force layout. A pending arrange can legitimately retain an older visual transform.
- Logging is synchronous and can affect the timing of an intermittent failure.

See [OVERLAY-DIAGNOSE.md:36](C:/Users/Axel_desktop/.t3/projects/kapture/docs/kairos/OVERLAY-DIAGNOSE.md:36) and [OverlaySelfChecks.cs:953](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/OverlaySelfChecks.cs:953).

**Build and test commands without stopping the running published app.**

The repository’s supported command is `.\scripts\build.ps1 -BuildOnly`. `-BuildOnly` skips both checks of the locked publish executable and the publish operation. `-SkipChecks` separates compilation from tests. See [build.ps1:13](C:/Users/Axel_desktop/.t3/projects/kapture/scripts/build.ps1:13), [build.ps1:72](C:/Users/Axel_desktop/.t3/projects/kapture/scripts/build.ps1:72), and [build.ps1:102](C:/Users/Axel_desktop/.t3/projects/kapture/scripts/build.ps1:102).

Build only, leaving `artifacts\KairosCapture-win-x64` alone:

```powershell
Set-Location 'C:\Users\Axel_desktop\.t3\projects\kapture'
.\scripts\build.ps1 -BuildOnly -SkipChecks
```

Run tests separately against the built DLL, with a unique output and log directory:

```powershell
$kairosRoot = 'C:\Users\Axel_desktop\.t3\projects\kapture'
$kairosSdk = (Get-Content -LiteralPath (
    Join-Path $kairosRoot '.tools\dotnet-sdk-path.txt'
) -Raw).Trim()
$kairosDll = Join-Path $kairosRoot `
    'src\KairosCapture\bin\Release\net10.0-windows\win-x64\KairosCapture.dll'
$kairosRun = Join-Path $env:TEMP ('kairos-overlay-check-' + [guid]::NewGuid())
$kairosPreviousLogs = $env:KAIROS_DIAGNOSTIC_LOG_DIRECTORY

try {
    $env:KAIROS_DIAGNOSTIC_LOG_DIRECTORY = Join-Path $kairosRun 'logs'

    & $kairosSdk $kairosDll --self-test $kairosRun
    if ($LASTEXITCODE -ne 0) { throw "Self-tests failed. See $kairosRun\self-test.json" }

    & $kairosSdk $kairosDll --render-overlay-preview (
        Join-Path $kairosRun 'overlay.png'
    )
    if ($LASTEXITCODE -ne 0) { throw 'Overlay preview failed.' }
}
finally {
    $env:KAIROS_DIAGNOSTIC_LOG_DIRECTORY = $kairosPreviousLogs
}
```

The current SDK hint resolves to `C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe`, which exists. The project pins stable SDK `10.0.401` with patch roll-forward in [global.json:2](C:/Users/Axel_desktop/.t3/projects/kapture/global.json:2).

If the running instance might itself use the normal `bin` directory, use a separate build destination as well. This is a proposed isolated invocation, not a command I executed:

```powershell
$kairosBuild = Join-Path $env:TEMP ('kairos-isolated-build-' + [guid]::NewGuid())
$kairosDll = Join-Path $kairosBuild 'bin\KairosCapture.dll'

& $kairosSdk build (
    Join-Path $kairosRoot 'src\KairosCapture\KairosCapture.csproj'
) -c Release -r win-x64 --self-contained false `
    --artifacts-path (Join-Path $kairosBuild 'artifacts') `
    --output (Join-Path $kairosBuild 'bin') --nologo

if ($LASTEXITCODE -ne 0) { throw 'Isolated build failed.' }
```

Then run the same test block using that `$kairosDll`. These commands start a diagnostic process and do not launch the tray application. The nine suites include offscreen WPF rendering and hidden native pin-window checks. They do not establish real desktop capture, physical input, actual mixed-DPI placement, activation, occlusion, or composition. See [App.xaml.cs:43](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/App.xaml.cs:43), [AppDiagnostics.cs:105](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/AppDiagnostics.cs:105), and [KAIROS.md:58](C:/Users/Axel_desktop/.t3/projects/kapture/KAIROS.md:58).

Dispatch ledger. Research and explanation ran in-thread under the explicit read-only, no-delegation brief.
