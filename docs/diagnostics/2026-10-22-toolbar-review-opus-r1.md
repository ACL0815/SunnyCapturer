## Findings

### 1. [Warning] The one-line summary can drop an automatic `Missing` verdict
**Location**: `src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs:262-263`, `:276`, `:317-319`
**Finding**: `PublishToolbarResult` stores `FirstNonDrawn ??= result` for any result that is not Drawn, including lifecycle Unknowns from `InvalidateToolbarProbe`: `LostReady`, `Superseded`, `NoFrames`, `ReferenceInvalid` and `Deadline`. `Last` is overwritten by every later result, including `Closed` from `CloseToolbarDiagnostics:276`. Nothing counts results per verdict.
**Evidence**: Take this auto-only session:
1. The user reaches Ready and adjusts the selection while the probe waits, which produces `LostReady` and sets `firstNonDrawn`.
2. The user reaches Ready again and the probe returns `Missing`.
3. The user hovers the toolbar. `IsMouseOver` is part of the key at `:86`, so the next trace starts a new auto probe.
4. The user presses Esc and that probe ends as `Closed`, which becomes `lastProbe`.

The summary then shows `firstNonDrawn=LostReady` and `lastProbe=Closed`, and the `Missing` result is gone. The verbose `ToolbarProbed` event at `:249` records no verdict either (`data` is 0). So without an F12 mark, the session keeps no record that the screen ever showed the toolbar missing.
**Suggestion**: Keep lifecycle Unknowns out of `FirstNonDrawn`, or add `firstMissing`/`firstAmbiguous` plus per-verdict counts. Pass `(int)result.Verdict` (and the reason) as `data` on `ToolbarProbed`.

### 2. [Warning] An F12 mark can supersede its own probe and leave a false `firstMarkedNonDrawn`
**Location**: `RegionOverlay.Diagnostics.cs:89` → `TraceLiveOnly:171` → `ScheduleToolbarProbe:105-109`; then `MarkToolbarProbe:115-118`
**Finding**: The command handler first runs `TraceLiveOnly(SnapshotRequested)`, which records sequence S. If the phase is Idle and the key has changed since the last trace, `ScheduleToolbarProbe` starts an auto wait with `_probeSequence = S`. `MarkToolbarProbe` then adds mark S and calls `InvalidateToolbarProbe(Superseded)`, which publishes `Unknown(S, Superseded)`. That result matches mark S, so `FirstMarkedNonDrawn ??= Superseded` is set permanently.
**Evidence**: The key changes without any trace event whenever the pointer crosses the toolbar (`_toolbar.IsMouseOver`) or focus moves (`IsKeyboardFocusWithin`). That is likely right before someone presses Ctrl+Shift+F12 on a missing toolbar. The mark's real result later overwrites `marks[i].result`, but `firstMarkedNonDrawn` still says a marked failure happened even when the real verdict is Drawn. This breaks what the docs promise about marks. The self-check at `ToolbarProbeSelfChecks.cs:156-196` never covers it, because there a mark always meets a probe that is already in WaitingFrames.
**Suggestion**: In `MarkToolbarProbe`, invalidate silently (no publish) when `_probeSequence == sequence`. Alternatively, add the mark only after the invalidation.

### 3. [Warning] The probe can get stuck in WaitingFrames with no Rendering subscription and no deadline timer
**Location**: `RegionOverlay.ToolbarDiagnostics.cs:100-103`, `:128-133`, `:148`, `:151-158`
**Finding**: The "restart wait" logic exists three times. Only `BeginToolbarWait` subscribes to Rendering and arms the timer. After the third frame, `ObserveCompositionFrame` calls `DetachToolbarWait()`, which also stops the timer, and queues a Background callback that requires `_distinctProbeFrames >= 3`.
**Evidence**:
- **Stuck case**: a trace with a changed key can run before that Background callback, because input, layout and render all run at higher priority. Examples are `ToolChanged` from a tool click or hotkey (`RegionOverlay.cs:165`, `:431`) and `LayoutChanged`. `ScheduleToolbarProbe:102` then resets the frame count to 0 but does not resubscribe. The callback does nothing, and the phase stays WaitingFrames with no Rendering handler and no timer. Every later `ScheduleToolbarProbe` returns at `:103`, so the session gets no more auto probes. Only F12 or close can end that state.
- **Same hole in Resume/Fullscreen**: `CaptureService.cs:69-75` calls `SetRegion` before `ShowDialog`. The wait starts while `_handle` is 0, so Rendering is never subscribed. Key changes from `SourceInitialized`/`Loaded` only reset counters, so the initial Ready always ends as `NoFrames`.

None of the tests drive the real `CompositionTarget.Rendering` path; the self-checks call `ObserveCompositionFrame` directly.
**Suggestion**: Replace both inline resets (`:102`, `:148`) with `BeginToolbarWait(_probeSequence, key)`, guarding against double subscription. This removes the duplicated code and closes both holes.

### 4. [Warning] Synchronous UI-thread work per probe is unbounded in practice, and the measurements don't represent production
**Location**: `RegionOverlay.ToolbarDiagnostics.cs:205-212`, `:239-244`, `:86`; `ToolbarProbeReference.cs:40-51`
**Finding**: Each probe builds the full reference twice on the dispatcher: once at dispatch and again at accept, for `SameReference`. The 50 ms check runs only after that work and cannot preempt it. Hover and focus are in the auto-trigger key, so moving onto the toolbar and clicking a tool starts a new probe (up to 6 per session, plus marks) right while the user is interacting. Input queued behind a running Background operation waits for it to finish.
**Evidence**:
- **Scene size**: the 46.8 ms cold and 19–25 ms warm timings come from a fixture scene of about 1024×640. The `VisualBrush(scene)` → `RenderTargetBitmap` path in production renders a scene the size of the virtual desktop. The logged sessions show 7680×2160 (3840×1600 plus 3840×2160 monitors), about 25 times the pixels, including the full-desktop screenshot `Image` and the mask geometry. So the timings do not bound production cost, and with the recheck the worst case per probe is roughly 2×(cost of a reference build).
- **Recheck adds no tested safety**: the only "stale" self-check changes `Opacity` and `Canvas.Left`, which the validity key already catches. Content-only changes that `SameReference` alone would catch, such as a button hover state, cannot turn a drawn toolbar into `Missing`; they only push results toward Drawn or Ambiguous.

**Suggestion**: Delete the accept-time rebuild and `SameReference`, and rely on the key plus `_visualRevision`. Drop `IsMouseOver` and `IsKeyboardFocusWithin` from the auto-trigger key; keep them only for the staleness check. Also skip `ToolbarValidityKey` computation while Capturing (`:98` computes it before the phase check).

### 5. [Warning, unverified on this hardware] `CAPTUREBLT` can make the cursor flicker visibly
**Location**: `ToolbarScreenProbe.cs:331` (`0x40CC0020`)
**Finding**: Each probe runs three screen `BitBlt` calls with `CAPTUREBLT`: the toolbar area and two control patches. Cursor flicker during `CAPTUREBLT` screen capture is a widely reported side effect. Under DWM, the composed screen DC usually includes layered windows even without `CAPTUREBLT`.
**Evidence**: The fixture captured with the cursor elsewhere and recorded nothing about cursor behaviour, so no evidence supports or rules this out. A visible flicker on every probe would conflict with the "no noticeable" requirement.
**Suggestion**: Check once on the target machine. If plain `SRCCOPY` still captures the overlay (the Drawn and Missing fixture cases would show it), drop `CAPTUREBLT`.

### 6. [Warning] Verification cannot be reproduced after a local commit or from a clean checkout
**Location**: `tests/ToolbarProbeFixture/ToolbarProbeFixture.csproj:14`; `docs/.../run-verification.ps1:7`, `:34-40`; `run-screen-fixture.ps1:11`; `HANDOFF.md:66-67`; `2026-10-22-toolbar-missing.md` (runner block)
**Finding**: The fixture references a gitignored DLL that only `run-verification.ps1` produces. That script throws unless `HEAD == 4a888a0…`, and both runners hard-code `C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe`. The report and HANDOFF tell readers to run the scripts from worktree `t3-ee715f40`, but the code is integrated into the main checkout.
**Evidence**: Once the commit is made, `run-verification` fails before building, the `bin\` the fixture needs never exists, and the fixture cannot compile. The "fresh verifier" gate has to work around this.
**Suggestion**: Replace the HintPath with `<ProjectReference Include="..\..\src\KairosCapture\KairosCapture.csproj" />`. Replace the exact-HEAD check with recording HEAD. Resolve `dotnet` from PATH or a parameter. Fix the worktree paths in the docs.

### 7. [Warning] The production seam is never exercised, and the docs overstate what was verified
**Location**: `RegionOverlay.ToolbarDiagnostics.cs:188-203`, `:130-131`, `:239-244`; `HANDOFF.md:96`
**Finding**: Every self-check injects `createToolbarReference: Fixture(...)`. The fixture calls the static `ToolbarProbeReference.Create` with geometry it computes itself against its own host. So none of these ever run:
- `RegionOverlay.CreateToolbarReference` with its identity-mapping gate, `sceneScreen == desktop` check and chip `MeasuredScreen` exclusion;
- the `CompositionTarget.Rendering` subscription;
- the accept recheck against a real reference.

**Evidence**: If the overlay's own `SceneToClient`/`ToDevice` or scene `MeasuredScreen` fails the strict 1e-6 identity check in production, every probe ends as `Unknown/ReferenceInvalid`, and no test would show it. HANDOFF line 96 says the host "verifies production reference construction", but it verifies only the static builder.
**Suggestion**: Narrow the claim to "`ToolbarProbeReference.Create`, capture and classifier". Name the overlay gating path explicitly as unverified, since testing it requires a real RegionOverlay HWND, which this task forbids.

### 8. [Nit] Close-intent calls are scattered across existing close paths
**Location**: `RegionOverlay.cs:196`, `:305`, `:315`, `:342`, `:391`, `:414`, `:416`, `:534`, `:657`, `:678`, `:685`, `:751`
**Finding**: Twelve sites pair `ObserveCloseIntent("X")` with `Cancel()` or `Close()`, and several gained braces just to hold both calls.
**Suggestion**: Use `Cancel(string intent)`, plus one call each in the raw-accept and output close paths. That gives one feature hook per close path instead of edits scattered through input handling.

### 9. [Nit] Smaller items
- `ToolbarProbeReference.cs:11`: the assembly-level `InternalsVisibleTo` sits in an arbitrary source file. Move it to the csproj (`<InternalsVisibleTo Include="ToolbarProbeFixture" />`).
- `RegionOverlay.ToolbarDiagnostics.cs:329`: every row repeats the constant prose string `"persistence"`. It is documentation, not data; remove it.
