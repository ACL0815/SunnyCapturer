# Design B: Capture-owned return state

Design candidate only. No implementation, GUI, native input, baseline script, build or deployment was run. All proposed native validation remains pending. This candidate uses poteto-mode and architect, including the runner prompt, rationale template and red-flag checklist. No delegates were started.

## Usage (caller's view)

Check commits and flattens the same editor content, performs the same optional SaveOnCopy and clipboard write, and closes only on success. CaptureService then completes the return action after the modal overlay has closed and owner visibility has settled. Copy, Enter, Ctrl+C and double-click retain their current behavior. Pin retains its existing native restore branch.

The setting is one text field in the existing Aufnahme panel. Its default is `LeftAlt+Tab`. Empty means no Check-specific native restore or injected output. The default expresses “return if needed.” Other chords express an output action to perform once in the source application. This distinction is semantic, based on the parsed chord, not whether a user has edited a setting. Entering `Alt+Tab` canonicalizes to `LeftAlt+Tab` and retains return-if-needed behavior.

```csharp
// RegionOverlay: existing successful-output path and call site stay intact.
CompleteAsync(CaptureCompletion.Copied, returnToPreviousForeground: true);

// MainWindow: callers still know nothing about HWNDs, keys, native policy or timing.
CaptureSessionResult result = await CaptureService.CaptureEditedAsync(
    this, Settings, mode, _lifetime.Token);

// Inside CaptureService, after its final owner.Hide()/DwmFlush(), before ShowDialog().
var session = CaptureReturnSession.Begin(entryObservation, native.Observe(),
    settings.CheckOutput); // Parsed immutable setting, snapshotted for this capture.
// Existing overlay lifecycle and owner visibility cleanup.
ReturnOutcome outcome = session.Finish(overlay.Result, native);
// Finish is called only once, after close; repeated calls return the cached outcome.
```

`entryObservation` is sampled at the existing `previousForeground = GetForegroundWindow()` point. It remains separate from the unchanged raw handle used by Pin. `Finish` contains policy and effects; the caller never coordinates “restore then send then release.” Return failure is diagnostic state, not a failed clipboard operation. It cannot reopen the overlay or throw into MainWindow's capture-error path, which currently calls ShowFromTray.

## Problem and grounding

Source observations on the checked-out tree:

- `src/KairosCapture/Capture/RegionOverlay.cs:203` selects Check's return flag. `CompleteAsync` at 627 and `ExecuteOutput` at 644 publish that flag only after successful output, then close. `_copyImage` and `_saveImage` already support injected sinks. Keep this path.
- `CaptureService.CaptureEditedAsync` records foreground before hiding the owner, hides again after its existing delay, flushes compositor work, opens the overlay and restores visibility in finally. Its combined Pin/Check SetForegroundWindow branch ignores both window ownership and observed outcome. Replace only the Check portion.
- `MainWindow.CaptureAsync` is the ordinary caller and handles Pin/OCR after capture. `CaptureService.LastSession` retains editing state for Resume. Return execution state must be capture-local, never reused from LastSession.
- `AppSettings.Load(path)` and `Save(path)` already support isolated persistence tests. Missing JSON fields retain initializers. Empty needs its own valid value, not a whitespace-to-default normalization.
- `MainWindow.xaml:29` has a read-only HotkeyBox and `Hotkey_KeyDown` records a physical chord and saves immediately. Contrary to grounding.md's apply-action description, there is no existing apply button. Capturing Alt+Tab physically would switch applications, so the new field should reuse appearance and text-field placement but permit typed chord text, applying on Enter or lost keyboard focus. It must not reuse global registration behavior.
- `OverlaySelfChecks.CheckCopyButtons`, `CheckCopyFailures` and `CheckCopyRoutes` already assert copy success, failure, reentrancy, return intent and Resume behavior. `AppDiagnostics.CheckSettings` and `CheckHotkey` provide existing persistence and parser coverage. The full self-test also invokes `CheckNativePinBounds`; do not classify the full suite as safe without auditing native paths.
- `tests/ToolbarProbeFixture/Program.cs:334` calls host.Show and changes placement. Its current “owned synthetic” name is not an idle safety gate.

Read-only evidence:

- [External source trace](baseline/runs/instrumented-20261029T142914560/external-A.focus.jsonl) shows A before capture and after overlay close. The native restore changes nothing. [Already-A gesture trace](baseline/runs/instrumented-20261029T142914560/alt-already-A.json) shows Alt+Tab moving from A to B.
- [Real MainWindow trace](baseline/runs/instrumented-20261029T143102129/main-foreground.focus.jsonl) records Kairos HWND 2366590 at entry, external HWND 10552666 before ShowDialog and after it, then a successful native call making hidden Kairos foreground. This is evidence for sampling the external source after owner hiding, not evidence that focus forcing is needed.
- [MainWindow gesture trace](baseline/runs/instrumented-20261029T143102129/main-foreground-alt.json) and the supplied runtime finding show why a gesture from hidden Kairos is unsuitable. One Alt+Tab can skip A. Never use it to escape a Kairos foreground window.

The lifecycle sampling solution is intentionally narrower than a process-wide foreground tracker. Source is the valid external entry window, or, if entry belongs to Kairos, the valid external window observed after hiding and immediately before opening the overlay. If neither exists, source is unknown. Do not guess from Z-order, enumerate a random application, or retain a stale source from a preceding capture.

## Shape

The session owns immutable return intent plus a consumed outcome. The decision is pure. A small adapter owns native observations and effects. No event bus, generic workflow engine, global focus history or service registry is needed.

Sketch signatures below are contracts, not production code. Native representation stays internal. C# nested record alternatives can implement the sum types; constructors for validated values remain private.

```csharp
internal abstract record CheckOutput {
    internal sealed record Disabled : CheckOutput;
    internal sealed record ReturnIfNeeded(OutputChord Chord) : CheckOutput;
    internal sealed record EmitToSource(OutputChord Chord) : CheckOutput;
}
internal sealed class OutputChord {
    // Immutable ordered modifiers and one nonmodifier key, no INPUT exposed.
    internal static bool TryParse(string text, out OutputChord? chord, out string? error);
    internal bool IsLeftAltTab { get; }
    public override string ToString();
}
internal sealed record ExternalWindow(nint Handle, uint ProcessId, uint ThreadId);
internal enum NativeReturnPolicy { None, TrySourceOnce }
internal enum NativeReturnOutcome { NotAttempted, SourceObserved, DeniedOrUnconfirmed }
internal enum ForegroundKind { Unknown, Kairos, Source, OtherExternal }
internal sealed record ReturnObservation(
    ForegroundKind Foreground, bool SourceValid, bool UserIntervened,
    bool KeysHeld, bool OverlayClosed);
internal enum ReturnAction { Stop, RestoreSource, SendChord }
internal sealed record ReturnDecision(ReturnAction Action, ReturnStatus Reason);
internal enum ReturnStatus {
    NotRequested, Disabled, AlreadyReturned, SourceUnavailable, UserIntervened,
    KeysHeld, KairosStillForeground, TargetUnconfirmed, Sent, InputFailed,
    CleanupFailed
}
internal sealed record ReturnOutcome(
    ReturnStatus Status, NativeReturnOutcome Native,
    ForegroundKind ObservedAfter, InputOutcome? Input);
internal sealed record InputOutcome(int Requested, int Inserted,
    bool CleanupComplete, int? NativeError);

internal sealed class CaptureReturnSession {
    internal static CaptureReturnSession Begin(
        NativeObservation entry, NativeObservation beforeOverlay, CheckOutput output);
    internal ReturnOutcome Finish(CaptureSessionResult result, IReturnNative native);
    // Owns source, output, derived native policy and exactly one outcome.
}
internal static class ReturnRules {
    internal static ReturnDecision Decide(CheckOutput output,
        NativeReturnPolicy policy, NativeReturnOutcome native,
        ReturnObservation observation);
}
internal interface IReturnNative {
    NativeObservation Observe();
    bool TryRestore(ExternalWindow source);
    InputOutcome SendBalanced(OutputChord chord, ExternalWindow expectedForeground);
}
```

`NativeObservation` is adapter-private data that classifies an HWND by PID, visibility, validity and input state. In a concrete implementation, make Begin private/internal to the CaptureService integration and keep HWND types unavailable to MainWindow and RegionOverlay. The sketch names native DTOs only to define the test seam. `ExternalWindow` is created only after excluding the Kairos process, including its owner, overlay and other windows. Revalidate identity, visibility and existence before use to reduce stale-HWND reuse risk. PID/TID checks are a practical guard, not an eternal handle identity guarantee.

`NativeReturnPolicy` is derived once from enabled Check intent; it is not an additional setting. `NativeReturnOutcome` distinguishes a requested native action from confirmed source foreground. A boolean native return alone never constitutes confirmation. `ReturnStatus.Sent` means input accepted, not that an application processed it or that Alt+Tab reached the intended target. ObservedAfter records the actual immediate observation, including Unknown.

Model the Domain shapes the capture-local session and explicit return/outcome alternatives. Boundary Discipline places settings parsing and HWND/key validation at the edges while keeping ReturnRules free of WPF and P/Invoke. Both principle leaf skills were read for this candidate.

## Pure decision and execution

Priority order matters. These rules apply only after successful Check copy. Copy, cancel, save, OCR and Pin never enter this policy.

1. Disabled stops with no Check-specific native call or input.
2. Missing/invalid source, unclosed overlay or intervening user action stops. Do not recover source during close from an unrelated foreground app.
3. Held user keys stop before any native restore or injection. Include both sides of Ctrl/Alt/Shift/Win and all supported ordinary keys; conservatively any keyboard key down cancels this attempt. Never release physical keys to make room for the chord. No delayed retry on key-up.
4. If source is not foreground and native return has not been attempted, request one native restore. Observe again, irrespective of its return value.
5. If foreground is Kairos or unknown after that observation, stop. No Alt+Tab escape, AttachThreadInput, forced activation, foreground-lock manipulation or synthetic unlocking key.
6. If foreground is Source and output is ReturnIfNeeded, stop as AlreadyReturned. If output is EmitToSource, send its exact chord once.
7. If native return failed and foreground remains a valid, stable OtherExternal window, ReturnIfNeeded may send its configured LeftAlt+Tab once. This is a fallback navigation gesture, not proof of target selection. EmitToSource stops as TargetUnconfirmed rather than delivering an application command to the wrong app.

Rule 6 deliberately narrows grounding.md's overbroad “do not send while source already foreground” invariant to the default return gesture. Applying it to Ctrl+V, for example, would defeat an explicitly configured output command. The current task's configurable-output requirement takes precedence. No extra checkbox or hidden edited/default provenance bit is introduced. If literal repeated Alt+Tab regardless of destination is required later, that is a different product mode and needs an explicit setting rather than an accidental inference from JSON presence.

```text
Finish(result, native):
    if already consumed: return cached outcome
    claim consumed before any side effect
    if result is not Copied + ReturnToPreviousForeground: return NotRequested
    observe current state after overlay and owner cleanup
    decision = Decide(frozen output, policy, NotAttempted, state)
    if RestoreSource:
        call TryRestore once, catch and record adapter failure
        observe foreground again
        native outcome = SourceObserved only when observed source matches
        decision = Decide(frozen output, policy, native outcome, new state)
    if SendChord:
        revalidate source identity, foreground identity and input state
        send once through SendBalanced with the currently authorized recipient
        record insertion count, cleanup and post-send observation
    cache result; never retry the command and never undo successful copy
```

Finish executes synchronously at the tail of visibility cleanup while `_capturing` is still claimed. Do not move it to a timer, arbitrary delay or background callback. Preserve the outer finally that clears `_capturing` and raises CaptureStateChanged even when return execution fails. Pin's original `previousForeground` restore stays separate. No Check restoration should remain in a second legacy branch.

The adapter checks that foreground still matches the authorized HWND immediately before submission. It uses a short-lived input-intervention guard from Check completion through submission; the initiating Check event is the baseline, not cancellation. Any later physical event cancels the gesture. Foreground/input observations are inherently racy; do not claim an atomic “send to HWND” guarantee from global SendInput.

## Balanced input and held keys

Generate one array for the complete chord: modifiers down in fixed order, key down, key up, modifiers up in reverse order. Default is exactly VK_LMENU down, VK_TAB down, VK_TAB up, VK_LMENU up. Explicit right modifiers require correct side-specific encoding; generic Alt canonicalizes to left. Prefer a bounded supported key table over arbitrary numeric virtual keys or enum parsing. INPUT layout, cbSize and extended-key flags belong only to the native adapter.

Submit the balanced array in one SendInput call. Record the keys the call could press before crossing the boundary. In finally, if the count is short or the call throws, submit key-up cleanup for every potentially pressed owned key, key first and then modifiers in reverse order. Do not replay any downs or the whole gesture after a short write. Treat an exception as uncertain submission, not zero insertion. Each cleanup key gets an independent guarded attempt so one exception cannot prevent release of the rest; a bounded second release attempt may address a short cleanup call. No infinite cleanup loop.

The injected sender seam should sit below this algorithm, accepting generated events and returning a count or throwing. Otherwise tests would merely fake the very release behavior they need to verify. Full successful submission contains all releases and needs no duplicate cleanup. Partial count alone must not be used to assume unsupported details about which keys are down; conservative cleanup covers every attempted down from this operation.

Keys held before submission cause cancellation with zero events. Do not synthesize user key-up/down pairs to restore their state. A real press overlapping the tiny injection interval cannot be perfectly separated from the same virtual key's injected state. Record this limitation and abort further work on intervention; do not claim ownership of all keyboard state. The native fixture must exercise release cleanup and physical-input abort separately.

Windows can reject injection and cleanup. Therefore the enforceable requirement is balanced successful arrays plus attempted release of every owned key on every partial/exception path, with CleanupFailed reported when the OS does not accept release. An unconditional physical guarantee under UIPI or a desktop transition would be false. SendInput's documented count, noninterleaved array insertion and existing-key-state constraints support this design. [Microsoft SendInput documentation](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput).

## Settings and module map

- `AppSettings.cs` gains `CheckOutputGesture = "LeftAlt+Tab"` and a typed `CheckOutput` view excluded from JSON. Load and UI submission use the same output parser. Missing retains default, whitespace canonicalizes to empty/Disabled, valid chords canonicalize, and explicit null or invalid persisted text disables with a diagnostic instead of silently injecting an unexpected default. UI invalid text leaves the last valid saved value unchanged and uses existing inline status. Save/load must preserve empty exactly.
- New `Capture/CheckOutput.cs` owns the validated chord, disabled/default/custom interpretation and formatting. Accept English/German aliases for supported modifiers, Tab, letters, digits and F1-F24; reject duplicates, modifier-only strings, multiple primary keys and unsupported tokens. Keep output validation separate from HotkeyGesture's global registration constraint and MOD_NOREPEAT.
- New `Capture/CaptureReturn.cs` owns session state, pure decision, outcome and the native adapter plus balanced sender. Keep these adjacent initially so the complete return flow fits in one file. Split the native implementation only if its size justifies the extra navigation.
- `CaptureService.cs` samples lifecycle observations and invokes Finish after cleanup. Its public caller signature stays unchanged. Existing CaptureSessionResult flag remains a Check intent marker; do not turn it into native state or a second settings snapshot.
- `MainWindow.xaml` and `.xaml.cs` add the small editable field, initial text, Enter/lost-focus parsing and existing SaveSettings/status integration. Include a concise hint, “Leer = aus. Alt+Tab nur, wenn Rückkehr noch nötig.” Plain Tab remains normal field navigation. Typing text avoids intercepting the operating system's Alt+Tab shortcut. No new dialog or key recorder infrastructure.
- `Capture/CheckReturnSelfChecks.cs` plus existing AppDiagnostics/OverlaySelfChecks cover pure and offscreen paths. A separately gated native mode in a test fixture owns real-window tests. Neither product startup nor normal self-test can accidentally select it.

## Verification plan

All items here are planned, not passed.

1. Parser and settings tests cover fresh defaults, missing property migration, empty and whitespace across multiple save/load cycles, null/invalid persisted text, invalid UI value, aliases, canonical roundtrip, side-specific Alt, Tab, unmodified output keys, duplicates and unsupported keys. Use explicit temp paths or in-memory JSON, never the active user's settings. Preserve existing global-hotkey parser acceptance/rejection tests unchanged.
2. Pure decision tables cover source at entry, Kairos entry with external pre-overlay source, both observations Kairos, source destroyed/reused, natural source return, other external foreground, native false/true paired with disagreeing observation, held modifiers, intervening input, disabled, unknown foreground and duplicate Finish. Custom Ctrl+V while source already foreground must send once; default there must send zero. A native refusal while Kairos remains foreground must send zero.
3. Injected sender tests assert exact left-Alt sequence, ordering for multiple modifiers, every short insertion count from zero to N-1, exception after possible submission, cleanup throws on each key, short cleanup and no repeated keydown. Test preheld key cancellation and post-check foreground changes. Assert terminal outcome, not private helper call counts except at effect boundaries.
4. Existing synthetic-image/injected-clipboard checks prove same image/editor commit, SaveOnCopy, copy-error overlay persistence, Check intent publication only after success, Copy/Enter/Ctrl+C/double-click unchanged, cancellation and Resume not inheriting execution state. Add a lifecycle harness asserting copy before close, close/owner cleanup before restore, and external foreground validation before send. Verify Pin stays on its old restore path.
5. New native fixture owns two external windows A and B and an isolated test owner. It bypasses normal single-instance startup and uses synthetic images and injected clipboard. Test A-origin natural return, real owner-origin capture, default fallback, custom chord receipt, disabled output, native rejection, partial sender cleanup and abort. Inspect HWND/PID at each phase, native return, insertion counts and released key state. Real default Alt+Tab target selection remains a runtime acceptance requirement, not a pure-test conclusion.

Native fixture safety follows [USER-SAFETY.md](USER-SAFETY.md). Install an event-driven intervention monitor without showing any window, then check GetLastInputInfo >= 600 seconds immediately before the first visible window. Failure or unavailable state exits as `pending (idle window)` plus `pending user acceptance`; never wait or poll for idle. Mark all owned injected events with a unique extra-info tag and classify events using injected flags plus that tag. An unrelated injected event also aborts. GetLastInputInfo alone cannot distinguish own synthetic events and is session-specific, so it is the entry gate, not the sole intervention monitor. [Microsoft GetLastInputInfo documentation](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getlastinputinfo).

On intervention, stop the scenario immediately, attempt all owned-key releases, hide/close fixture windows and attempt restoration of the original foreground in finally. Record whether restoration actually succeeded; never force or loop. An OS denial remains a failed cleanup observation. SetForegroundWindow may be denied even when documented eligibility conditions appear satisfied. [Microsoft SetForegroundWindow documentation](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setforegroundwindow). Existing baseline Run.ps1 must never be reused or executed.

Deployment remains outside this design run. The implementation should prepare a complete release first. A shell-only deployment entry checks no overlay and >=120 seconds idle immediately before stopping or replacing anything; no visible prompts. Stage files and backups before that gate. Recheck intervention and overlay state across stop/copy boundaries, abort further replacement on new input, and restore a consistent release on failure. Prefer a staged directory switch with rollback to a sequence of per-file replacements. If the gate is unavailable, leave the running instance intact and return the ready-release path plus exactly one shell command invoking that gated deployment entry. No polling for an opportunity, and no invented claim that a release or command exists yet.

## Rationale and tradeoffs accepted

- We accept a capture-local unknown-source outcome in exchange for avoiding a permanent global foreground observer and stale cross-session history. The observed MainWindow failure has a source visible at the pre-overlay boundary.
- We accept that arbitrary custom output requires a confirmed source in exchange for not issuing commands to an unrelated application. Default navigation has a separate, one-shot fallback because its purpose is changing foreground.
- We accept special semantics for the exact default LeftAlt+Tab chord in exchange for avoiding the demonstrated “return then undo return” bug. Custom actions still run when source is already foreground.
- We accept a larger private adapter in exchange for a small caller API. Callers supply lifecycle facts once and consume one outcome; they do not manage native policy or key cleanup.
- We accept skipped return actions when the user holds keys or resumes activity in exchange for avoiding disturbance. Clipboard success remains useful and is never rolled back.
- We accept explicit unsuccessful native outcomes in exchange for respecting Windows focus restrictions. More activation tricks cannot make the operation reliably forceable.

## Alternatives considered

**Permanent foreground-history service.** It could preserve the last external app even when both capture samples are Kairos. It adds hook lifecycle, ordering, stale-handle policy and ownership across startup, tray activation and capture. Its public API could be small, but it hides substantially broader state than this incident requires. Reject unless gated evidence shows source sampling is insufficient in ordinary use.

**General return coordinator with separate capture, restore, send and cleanup services.** It makes each adapter easy to mock but pushes temporal ordering across interfaces and makes callers assemble policy. Reject the shallow stages. Keep a pure decision with one session owner and one effect adapter.

**Always restore source and always emit the configured chord.** It has a tiny interface but contradicts the already-A evidence for the default. Conversely, “always skip output after successful native restore” defeats custom actions. The selected shape encodes gesture intent instead of treating all chords as focus navigation.

**Gesture-only return from hidden Kairos.** Reject on supplied and recorded evidence, and because it violates the explicit external-foreground precondition.

## Red-flag screen and synthesis decision

One session owns execution state. Settings owns persisted text; the session owns an immutable typed snapshot. No synchronized cached copy of the current foreground is retained. MainWindow imports neither native types nor return stages. CaptureReturn owns both policy and native coordination; tests inject only its boundary. Pin and Check are deliberately distinct actions, not two competing implementations of Check.

This is an independent arena candidate. No other candidate was read and no synthesis winner is claimed. Its distinctive choice is using existing capture lifecycle boundaries to acquire the external source, then deriving effects from a pure decision. A synthesizer can adopt that core independently of the proposed settings UI detail.

## Open questions and risks

- Does the gated fixture confirm that the external pre-overlay sample consistently identifies the intended source when capture begins from real MainWindow, tray and global hotkey? If not, source tracking needs broader evidence before expansion.
- Does the one-shot default fallback from a different external window reach the expected source under the tested task-switcher order? If not, preserve the configured gesture but report unconfirmed return rather than add blind repeats or undo it with a later native restore.
- Can the implementation demonstrate cleanup failure reporting without claiming that OS-rejected key-up is guaranteed to release a key? This is a release criterion for the sender contract.

These are implementation/verification risks, not requests to interrupt the active user. Native checks and acceptance remain visibly deferred until the safety gate permits them.

## Next implementation step

Build the pure output parser and return decision table with injected sequence tests, then integrate the unchanged successful Check path at CaptureService's existing lifecycle boundaries.

Dispatch ledger: in-thread design candidate, Codex gpt-6-astra, no delegates by explicit instruction.
