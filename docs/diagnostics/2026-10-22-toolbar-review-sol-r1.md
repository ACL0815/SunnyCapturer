## Findings

### 1. [warning] The reference budget does not bound UI-thread stalls

**Location**: [RegionOverlay.ToolbarDiagnostics.cs:209](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs:209), especially lines 209–212 and 239–244.

**Finding**: Automatic diagnostics synchronously construct a full reference on the overlay dispatcher, then construct it again when accepting the capture. The 50 ms check rejects results only after that work has blocked input and rendering. This conflicts with the explicit requirement for diagnostics without noticeable delay.

**Evidence**: `ObserveCompositionFrame` schedules `DispatchToolbarProbe` on the UI dispatcher. `CreateToolbarReference` performs WPF rendering, pixel copies, allocations, and mask construction before checking elapsed time. `AcceptToolbarProbe` repeats the construction on the same dispatcher. Its `current &= ...` expression also rebuilds the reference when the preceding geometry/state check has already established that the result is stale.

The retained [fixture timing evidence](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-22-toolbar-implementation/fixture/result.json:48) reports 46.8167 ms cold and 19.2468–25.2228 ms warm for one construction. These are synthetic-host measurements, not measured product input latency. Nevertheless, the execution path places that synchronous work directly on the interactive dispatcher. Background priority does not make a running callback preemptible, and returning `Unknown/ReferenceBudget` cannot undo the stall.

**Suggestion**: Return immediately when the state/key check already fails. Reduce or divide reference construction so a single dispatcher callback has a substantially smaller work limit. Assess both construction and acceptance when verifying responsiveness.

### 2. [warning] F12 can permanently record a synthetic failure for its own fresh sample

**Location**: [RegionOverlay.Diagnostics.cs:89](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:89) and [RegionOverlay.ToolbarDiagnostics.cs:118](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs:118).

**Finding**: The snapshot recorded by F12 can start an automatic probe with the manual mark's sequence. `MarkToolbarProbe` then cancels that automatic probe after adding the mark. The cancellation becomes `firstMarkedNonDrawn`, even if the actual manual sample subsequently reports `Drawn`.

**Evidence**: A normal reachable sequence is:

1. An automatic probe finishes while the pointer is outside the toolbar.
2. The pointer enters the toolbar. `_toolbar.IsMouseOver` changes the validity key, but ordinary movement over controls does not record a snapshot.
3. F12 calls `TraceLiveOnly(SnapshotRequested)`. Its unconditional scheduling path sees the new key and calls `BeginToolbarWait` using this snapshot's sequence.
4. `MarkToolbarProbe` adds a mark with that same sequence, then invalidates the newly started wait as `Superseded`.
5. `PublishToolbarResult` finds the matching mark and assigns the synthetic `Unknown/Superseded` to `FirstMarkedNonDrawn` using `??=`.

The fresh manual result can replace `mark.Result`, but cannot replace that first marked result. If the manual sample instead reports `Missing`, followed by automatic success, its native facts are also lost from the preserved marked evidence. The `marks` array omits native facts, while `firstMarkedNonDrawn` still contains the synthetic cancellation.

**Suggestion**: Exclude `SnapshotRequested` from automatic scheduling and let `MarkToolbarProbe` own that request. Add coverage for a manual mark that first observes a changed validity key while the probe phase is idle.

### 3. [warning] Ready sessions started before HWND creation never attach the frame observer

**Location**: [RegionOverlay.ToolbarDiagnostics.cs:128](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs:128), together with its waiting-phase handling at line 100.

**Finding**: Fullscreen and resumed captures can enter `WaitingFrames` before the overlay has an HWND. Once the window exists, the waiting phase never attaches `CompositionTarget.Rendering`. These sessions therefore time out as `NoFrames` despite rendering normally.

**Evidence**: [CaptureService.cs:68](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/CaptureService.cs:68) constructs the overlay and calls `SetRegion` for Resume or Fullscreen before `ShowDialog`. This reaches Ready and starts the toolbar wait while `_handle == IntPtr.Zero`. `BeginToolbarWait` starts the deadline but skips the rendering subscription.

Subsequent source initialization, visibility, and layout snapshots enter the existing `WaitingFrames` branch. That branch updates the key and counters but never attaches the observer. Only the 500 ms timeout can advance the request unless the user manually requests another probe.

The lifecycle tests call `ObserveCompositionFrame` directly on overlays without an HWND, so they bypass the missing subscription. The native fixture does not exercise this production initialization path.

**Suggestion**: Defer the frame wait until a presentation source exists, or attach and restart it when source initialization completes.

### 4. [nit] The retained implementation runner stops working after the intended local commit

**Location**: [run-verification.ps1:42](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-22-toolbar-implementation/run-verification.ps1:42).

**Finding**: The implementation verification runner requires HEAD to equal the original base commit. After the reviewed change is committed locally, the retained command throws before building or testing the committed artifact.

**Evidence**: `expectedHead` is fixed to `4a888a07fd5bd7ab8cbe9e8f0529ae6e39ea7750`, and line 42 rejects every other HEAD. This permits the pending pre-commit verifier but prevents later reproduction against the accepted commit. The SDK executable is also fixed to another project's private installation at line 7.

**Suggestion**: Parameterize the expected HEAD and SDK path while recording their resolved values. Keep the historical baseline runner pinned to its original base.

Read-only inspection only. No files changed, tests rerun, delegation, or interaction with the running Kairos instance. This review does not satisfy the pending fresh-verifier gate.
