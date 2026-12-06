# Candidate A: one service owns Check return

Design only. This candidate changes no product code. It uses the existing source, local history, and saved baseline evidence. No product GUI, baseline script, foreground operation, or real input was run for this candidate.

## Usage (caller's view)

For the user, Check still copies the annotated selection through the existing output path. It closes only after output succeeds. Its default return gesture is `LeftAlt+Tab`. An empty setting disables Check's extra return and keyboard action. Copy, Enter, Ctrl+C, double-click, Pin, OCR, Save, and Cancel retain their current routes.

The new settings row is **Nach Fertig (Haken)**. It has one text box, the same styling and width as `HotkeyBox`, and a small **Übernehmen** button. Its hint is `Standard: LeftAlt+Tab · Leer: aus`. Text entry matters because pressing Alt+Tab can switch applications before WPF can record it. The existing global capture shortcut remains its current read-only recorder.

The consumer calls one return service at capture entry and once after teardown. The service owns the source snapshot, native return attempt, deadline, final foreground check, keyboard sequence, and cleanup. The caller does not send keys or decide whether a native return satisfied the configured action.

```csharp
// MainWindow construction, before this window can become visible.
// Diagnostics mode creates no native service or hook.
_checkReturn = diagnosticsMode ? null : CaptureReturnService.CreateRuntime(Dispatcher);

// MainWindow.CaptureAsync. This is the only maintained production caller.
CaptureSessionResult result = await CaptureService.CaptureEditedAsync(
	this, Settings, mode, _checkReturn!, _lifetime.Token);

// MainWindow.OnClosed, through its existing App.Cleanup pattern.
App.Cleanup(() => _checkReturn?.Dispose());
```

```csharp
// Inside CaptureService's guarded try, before owner.Hide.
using CaptureReturnService.Session checkReturn = returnService.BeginCapture(settings.CheckReturn);

// Existing capture, modal ShowDialog, copy, and owner cleanup remain here.
// In finally, after overlay.Cancel and the existing owner visibility handling,
// but before _capturing is released and CaptureStateChanged is published.
if (!ownerClosed && overlay is { IsClosed: true })
{
	ReturnOutcome outcome = await checkReturn.CompleteAsync(overlay.Result, lifetime.Token);
	// Optional existing diagnostic sink receives the bounded outcome, never a popup.
}
```

```csharp
// The new settings Apply handler. No global registration is involved.
if (!Settings.TrySetCheckReturnHotkey(CheckReturnHotkeyBox.Text, out string? error))
{
	SetStatus(error!);
	return;
}
CheckReturnHotkeyBox.Text = Settings.CheckReturnHotkey;
SaveSettings();
```

`CompleteAsync` is single-use. Repeated calls return the same task and outcome. Disposing an unfinished session cancels its pending action. It cannot replay on Resume. All service calls are dispatcher-confined. Its own cancellation and native errors become outcomes, with cleanup protected by `finally`. A return failure is an outcome of an already successful copy, so it cannot escape into `MainWindow.CaptureAsync`'s catch branch and reopen the settings window. Construct the session inside the capture guard's protected region so a setup failure cannot leave `_capturing` set.

## Problem and grounding

The difficult part is identifying what the configured chord means after Windows has already processed overlay destruction. A blind Alt+Tab after every Check can undo the desired return. Restoring a remembered Kairos HWND can create the very failure that a later Alt+Tab tries to repair.

The maintained code has these responsibilities.

| Owner | Observed responsibility and integration constraint |
| --- | --- |
| [RegionOverlay.cs](../../../src/KairosCapture/Capture/RegionOverlay.cs), lines 200 and 627 to 673 | Check calls `CompleteAsync(Copied, true)`. The other copy routes pass false. `ExecuteOutput` commits text, flattens the crop, calls the writer, publishes `CaptureSessionResult`, and closes. Failed writes keep the overlay open. Keep this shared path. |
| [CaptureSessionResult.cs](../../../src/KairosCapture/Capture/CaptureSessionResult.cs), line 17 | `ReturnToPreviousForeground` records successful Check intent. Keep this internal boolean for this change. It is not the output setting, native target, or delivery outcome. |
| [CaptureService.cs](../../../src/KairosCapture/Capture/CaptureService.cs), lines 28 to 129 | Captures the original foreground before hiding the owner, shows the modal overlay, then handles owner visibility in `finally`. Its final `SetForegroundWindow` condition currently combines Pin and Check. Remove only Check from that legacy condition. |
| [MainWindow.xaml.cs](../../../src/KairosCapture/MainWindow.xaml.cs), lines 156 and 341 | The global hotkey recorder immediately registers and saves a `HotkeyGesture`. `CaptureAsync` awaits capture before creating a nonactivating Pin or an OCR window. Add the output text setting without changing global registration. |
| [AppSettings.cs](../../../src/KairosCapture/AppSettings.cs), lines 33 and 49 | Owns JSON loading, defaults, normalization, and atomic save. The new wire string must preserve empty text and normalize once into a typed setting. |
| [AppDiagnostics.cs](../../../src/KairosCapture/AppDiagnostics.cs), lines 428 and 500 | Already tests settings with an explicit temporary file and tests the global hotkey parser. Add output parser and return-service checks separately. |
| [OverlaySelfChecks.cs](../../../src/KairosCapture/Capture/OverlaySelfChecks.cs), lines 1735 to 1858 | Already clicks the real Copy and Check buttons with injected copy sinks. It covers SaveOnCopy, failure, identical pixels, Resume, and stale return intent. Extend these cases instead of replacing their output path. |

The runtime flow is `MainWindow.CaptureAsync`, then `CaptureService`, then `RegionOverlay`. The return action belongs after modal teardown inside `CaptureService`, before the capture guard clears. It does not belong in a button callback or an overlay close event. Those events occur before all owner and foreground effects have settled.

Local commit `7b89714` added Check to the pre-existing Pin restore condition. Its message and the [2026-10-22 specification](../../plans/2026-10-22-overlay-copy-return-spec.md) establish the intended separation between Copy and Check. That specification explicitly accepted the own-window limitation and excluded artificial input and a foreground history. The current task changes those constraints. It does not authorize changing Pin's behavior.

The saved evidence establishes the following facts. These runs predate [USER-SAFETY.md](USER-SAFETY.md). They are evidence to read, not scripts to rerun.

| Saved run | Observed sequence | Design consequence |
| --- | --- | --- |
| [external-A.json](baseline/runs/instrumented-20261029T142914560/external-A.json) | A is foreground at capture entry, at `overlay-closed-event`, and at `capture-returned`. One copy succeeds. | Default return can already be satisfied by closing. |
| [main-foreground-1.json](baseline/runs/original-20261029T143210440/main-foreground-1.json) | Real MainWindow starts foreground. Close first exposes A. After capture returns, Kairos's now-hidden owner is foreground. | Delete the redundant Check restore to the original own HWND. Never accept an own HWND as Check's source. |
| [main-foreground-alt.json](baseline/runs/original-20261029T143210440/main-foreground-alt.json) | A appears at close, hidden Kairos is foreground after the legacy restore, and one Alt+Tab then reaches B. | A key sequence from hidden Kairos is unsafe and does not prove return to A. |
| [alt-already-A.json](baseline/runs/original-20261029T143210440/alt-already-A.json) | A is foreground before Alt+Tab and B is foreground afterward. | Suppress the default switching gesture when the source is already foreground. |

The `passed` labels in these files are fixture completion labels, not proof that the desired return behavior passed. For example, [external-A.json in the earlier 14:26 run](baseline/runs/original-20261029T142616110/external-A.json) fails while loading `GlassPanel`. It is not positive foreground evidence.

## Shape

### The setting carries the native return policy

The output parser produces one of three actions. This distinction is necessary to preserve a custom chord's meaning.

| Parsed action | Native return policy | Output decision |
| --- | --- | --- |
| Empty or whitespace | Disabled | No Check-specific activation or input. |
| Exactly `LeftAlt+Tab`, including canonical aliases | Return to source, with this chord as a fallback | If close or a native return already reaches the source, the action is satisfied. Otherwise permit one chord only from a verified external foreground. |
| Any other supported chord, such as `Ctrl+V`, `LeftAlt+Shift+Tab`, or `RightAlt+Tab` | Return to source before sending | Establish the source as foreground, then send that exact chord once. A custom chord can intentionally change foreground afterward. |

This candidate interprets the latest requirement to preserve configured chord intent as narrowing grounding.md's blanket rule about an already foreground source. That suppression applies to the default return gesture. Applying it to `Ctrl+V` would suppress the configured action in the normal successful case. This is an explicit product interpretation for arena synthesis, not a fact demonstrated by the old runtime runs.

There is no second setting, mode selector, or inference based on whatever application the chord happens to activate. The exact canonical default is the one special return gesture. An intentionally configured custom switch chord still runs once after return. An explicitly typed `LeftAlt+Tab` has the same semantics as the default.

The types below are a sketch, not compilable implementation. Bodies are intentionally absent.

```csharp
internal enum NativeReturnPolicy
{
	Disabled,
	ReturnToSource,
	ReturnThenSend
}

internal sealed record CheckReturnSetting
{
	// The private constructor enforces the policy and chord pairing.
	// Disabled has no chord. The other policies have one validated chord.
	private CheckReturnSetting(NativeReturnPolicy policy, OutputChord? chord);
	internal static CheckReturnSetting Default { get; };
	internal NativeReturnPolicy Policy { get; }
	internal OutputChord? Chord { get; }
	internal static bool TryParse(string? text,
		out CheckReturnSetting setting, out string? error);
	public override string ToString();
}

internal sealed record OutputChord
{
	private OutputChord(ImmutableArray<OutputModifier> modifiers, OutputKey key);
	internal ImmutableArray<OutputModifier> Modifiers { get; }
	internal OutputKey Key { get; }
}

// These are domain enums, not WPF Key, ModifierKeys, or INPUT flags.
internal enum OutputModifier
{
	LeftControl, RightControl, LeftAlt, RightAlt,
	LeftShift, RightShift, LeftWindows, RightWindows
}
// OutputKey is an explicit supported-key enum described below.
```

The parser accepts a single nonmodifier key with optional modifiers. Its explicit supported keys are A to Z, digits, F1 to F24, Tab, Enter, Escape, Space, Backspace, Delete, Insert, Home, End, PageUp, PageDown, and the arrow keys. This supports useful output chords without accepting arbitrary numeric WPF enum values, mouse input, macros, delays, or modifier-only input.

English and the current German modifier aliases normalize to a specified side. `Alt` and `Left Alt` normalize to `LeftAlt`. `Ctrl`, `Control`, and `Strg` normalize to `LeftControl`. Shift and Win aliases also default to the left side. Explicit right-side names remain distinct. Duplicate modifier families, empty interior tokens, two action keys, and unsupported tokens fail validation. A single key such as Tab is valid output even though it is not a valid globally registered capture hotkey.

Keep this parser in `Capture/CheckReturnSetting.cs`. Do not widen `HotkeyGesture`, inherit its mandatory Ctrl, Alt, or Win rule, reuse its `NativeModifiers`, or register the output chord with `RegisterHotKey`. Sharing a UI style does not imply sharing native semantics.

`AppSettings` stores the canonical string through a typed backing field.

```csharp
private CheckReturnSetting _checkReturn = CheckReturnSetting.Default;

// JSON property. Its setter parses stored text once and recovers invalid or null
// stored values to Default, consistent with the current global hotkey recovery.
public string CheckReturnHotkey { get; set; }

[JsonIgnore]
internal CheckReturnSetting CheckReturn => _checkReturn;

// UI boundary. Invalid edits return an error and preserve the previous value.
internal bool TrySetCheckReturnHotkey(string? text, out string? error);
```

The property body derives its getter from `_checkReturn` and its setter updates only `_checkReturn`. It must not keep an independent string cache. A missing JSON property keeps Default. An explicit empty string remains Disabled through save and reload. Save serializes the canonical getter without reparsing. Invalid stored text and null recover locally without resetting unrelated preferences. Structurally broken JSON retains the existing whole-file recovery. UI validation uses the same parser but rejects an invalid edit instead of applying storage recovery.

### One service owns Check's source and result

```csharp
internal sealed class CaptureReturnService : IDisposable
{
	internal static CaptureReturnService CreateRuntime(Dispatcher dispatcher);
	internal CaptureReturnService(Platform platform, TimeProvider clock);
	internal Session BeginCapture(CheckReturnSetting setting);
	public void Dispose();

	internal sealed class Session : IDisposable
	{
		internal Task<ReturnOutcome> CompleteAsync(
			CaptureSessionResult result, CancellationToken cancellationToken);
		public void Dispose();
	}

	// One internal test boundary. Native structs stay in the runtime adapter.
	internal abstract class Platform
	{
		internal abstract ForegroundObservation ReadForeground();
		internal abstract bool IsUsable(SourceWindow source);
		internal abstract bool TryActivate(SourceWindow source);
		internal abstract IDisposable ObserveForeground(Action<ForegroundObservation> observe);
		internal abstract InputObservation ReadInput();
		internal abstract SendReceipt Send(ReadOnlySpan<KeyTransition> batch);
		internal abstract Task YieldAfterCloseAsync(CancellationToken cancellationToken);
	}
}

// These types are internal to the return module and its test boundary.
internal sealed record SourceWindow(
	WindowIdentity Window, WindowIdentity OwnerFamily, SourceKind Kind);
internal enum SourceKind { ForegroundAtEntry, LastObservedExternal }
internal readonly record struct WindowIdentity(nint Handle, uint ProcessId, uint ThreadId);

internal enum ReturnDisposition
{
	NotRequested, Disabled, AlreadyReturned, ReturnedNatively, Sent,
	NoSource, SourceUnavailable, ForegroundUnavailable, UserInterrupted,
	KeysHeld, Cancelled, InputFailed, CleanupIncomplete
}

internal sealed record ReturnOutcome(
	ReturnDisposition Disposition,
	NativeReturnAttempt Native,
	InputDelivery? Input,
	ReturnForeground ForegroundAfter);

internal enum ReturnForeground { Unknown, None, Kairos, Source, OtherExternal }

internal readonly record struct NativeReturnAttempt(
	bool Attempted, bool? ApiAccepted, bool SourceObserved);

internal sealed record InputDelivery(
	int Requested, int? Inserted, bool CleanupAttempted, bool CleanupComplete);
```

`ForegroundObservation` distinguishes no foreground, Kairos foreground, the source window family, and another external foreground. `InputObservation` contains the held-key set, held mouse buttons, an input timestamp, and whether the input desktop can be observed safely. `KeyTransition` is one domain key and a down or up transition. `SendReceipt` carries an inserted count and optional native error code. Only the runtime adapter lowers those into `INPUT` and scan codes. No new native handle appears on `CaptureSessionResult` or in the UI API.

The service stores one last eligible external foreground observation, not a window list or history. `CreateRuntime` seeds it from the current foreground and installs `EVENT_SYSTEM_FOREGROUND` observation before MainWindow can activate. MainWindow owns and disposes this service. Diagnostics construction never starts it. The hook callback only updates the one slot and completes pending foreground observations. It never activates, injects, reads window titles, or writes settings. Hook installation failure does not break normal application startup. Mark observation unavailable, allow a directly observed external source, and fail closed whenever a later transition cannot be confirmed. Never substitute a guessed history.

`BeginCapture` freezes the current eligible external window if one exists. When Kairos is already foreground, it freezes the last observed eligible external window. Later foreground changes cannot silently replace this session's target. Thus a real MainWindow start can identify A without treating MainWindow itself as the source. If startup began with Kairos foreground and no external window has ever been observed, return `NoSource`. Do not infer an MRU target from arbitrary Z-order enumeration.

An eligible source is a visible, enabled, nonminimized, noncloaked top-level application window on the current desktop, outside Kairos. Exclude desktop, shell, taskbar, own MainWindow, overlay, Pin, and OCR windows. All windows of the current Kairos process are excluded, not merely the owner HWND. A positively identified other Kairos instance is also excluded. Unknown process identity is not positive evidence that a window is safe. Revalidate HWND, process ID, thread ID, desktop, and eligibility immediately before activation and again before input. Reject a disappeared HWND or changed identity. This reduces handle reuse risk but does not make HWNDs durable object identities. Reuse inside the same process and thread remains a native race to disclose, not a guarantee provided by this tuple.

Keep the actual foreground top-level window identity and its root-owner family for matching a source's active modal popup. Do not equate every window of one process. A different document window in the same application is not automatically the original source. This window-family detail stays private to the native adapter.

Use an out-of-context WinEvent hook with a rooted callback and a message loop on the service's dispatcher. The hook reports observations, not permission to activate. Windows documents asynchronous delivery and reentrancy, so every decision also reads the current foreground rather than trusting a queued event alone. See [SetWinEventHook](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwineventhook).

### Module map

| File | Planned change |
| --- | --- |
| `Capture/CheckReturnSetting.cs` | Own the output grammar, immutable chord, canonical text, default, disabled value, and derived native return policy. |
| `Capture/CaptureReturnService.cs` | Own the one-slot source observation, immutable session target, bounded timing, decision, outcome, sequence generation, and cleanup. Keep its small internal platform boundary here. |
| `Capture/CaptureReturnService.Native.cs` | Optional partial file for WinEvent lifecycle, input state, desktop eligibility, scan-code lowering, and SendInput declarations. It is part of the same service, not a second policy owner. Use it only if native declarations obscure the service logic. |
| `Capture/CaptureService.cs` | Add a required `CaptureReturnService` parameter to the internal capture entry point. Begin the session before hiding. Complete it after teardown. Keep the original `previousForeground` local and legacy restore condition for Pin alone. Keep the nested `finally` that always clears `_capturing`. |
| `AppSettings.cs` | Add the backed JSON string and typed accessor. Preserve empty without using `IsNullOrWhiteSpace` as a default substitution. |
| `MainWindow.xaml` and `MainWindow.xaml.cs` | Add the one text row and Apply handler. Own the runtime service in normal mode, pass it to capture, and dispose it in `OnClosed`. Diagnostics has no runtime service. |
| `Capture/CheckReturnSelfChecks.cs` and `AppDiagnostics.cs` | Add a headless return suite with a fake platform and TimeProvider. Extend existing settings and offscreen shell checks. |
| `Capture/OverlaySelfChecks.cs` | Extend existing successful Check, failed Check, Copy, and Resume checks with settings combinations. Keep synthetic images and injected clipboard sinks. |
| `tests/CheckReturnFixture` and `KairosCapture.csproj` | Plan an isolated native fixture and its friend assembly entry. No ordinary product startup. Its safety gate precedes any visible window. |

The changed capture signature is `CaptureEditedAsync(Window owner, AppSettings settings, CaptureMode mode, CaptureReturnService returnService, CancellationToken cancellationToken = default)`. There is one production callsite, in MainWindow. The fixture supplies an explicit service and fake or runtime platform as appropriate. Do not add a mutable static sender override or a second capture overload that silently creates native dependencies.

`RegionOverlay` and `CaptureSessionResult` need no new policy or native fields. The existing intent flag remains sufficient. The module concentrates decisions per Model the Domain. Parsing at the JSON and UI boundaries follows Boundary Discipline. One service with two session calls follows Minimize Reader Load. Leaving the established copy and Pin paths in place follows Laziness Protocol.

## Pseudocode and decision policy

The exact native return request is best effort. `SetForegroundWindow` may be denied even when documented eligibility conditions hold. Its boolean result is recorded alongside a fresh observation, never substituted for one. No `AttachThreadInput`, foreground-lock changes, synthetic mouse activation, temporary topmost window, fake Alt press, owner re-show, or activation loop is allowed. See [SetForegroundWindow](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setforegroundwindow).

```text
CompleteAsync(result, cancellation):
	return the cached completion task if completion has already started
	if result is not successful Copied with ReturnToPreviousForeground:
		return NotRequested without activation or input
	if setting is Disabled:
		return Disabled without activation or input
	if the frozen source is missing or no longer usable:
		return NoSource or SourceUnavailable

	read input and foreground
	if observation is unsafe, any keyboard key or mouse button is held,
	   or cancellation is requested:
		return a skipped outcome without activation or input
	remember the input timestamp before yielding
	await one dispatcher turn after modal teardown
	read input and foreground again
	if unrelated input appeared, return UserInterrupted

	if foreground is not the source family:
		attempt SetForegroundWindow(source) once
		observe foreground events until the source is observed or deadline expires
		always confirm the foreground with a fresh native read

	if policy is ReturnToSource and the source is now foreground:
		return AlreadyReturned or ReturnedNatively without sending a chord
	if foreground is Kairos, zero, inaccessible, or unclassified:
		return ForegroundUnavailable without sending a chord
	if policy is ReturnThenSend and foreground is not the source family:
		return ForegroundUnavailable without sending a chord

	if policy is ReturnToSource:
		allow exactly its LeftAlt+Tab fallback from this external foreground
	if policy is ReturnThenSend:
		allow exactly the configured chord from the verified source

	revalidate source, foreground, cancellation, input timestamp, and held keys
	if any guard changed, return a skipped outcome
	send one balanced chord through the cleanup-protected sender
	observe the resulting foreground for diagnostics within the same deadline
	return the actual delivery and native return outcome
```

Subscribe before the native attempt and read after subscription, so an event between the first read and the subscription cannot be lost. Use one monotonic 500 ms foreground budget for this operation, not 500 ms per stage. This is a proposed bound, not a measured Windows requirement. Use the service's existing foreground event observer and `TimeProvider` for the deadline. There is no focus polling loop and no idle wait. No synchronous dispatcher blocking is allowed.

During the asynchronous part, compare the pre-return input timestamp before any activation or input. Any unrelated input cancels the pending action. Immediately before injection, compare the current foreground with the foreground that was approved. A custom chord requires the source. The default fallback requires a stable, known external foreground and a still-valid source. The service cannot make the OS foreground check and global injection atomic, so keep the final read and send adjacent with no `await`, logging, callback into application code, or allocation between them.

A full inserted count means that the events entered the input stream. It does not prove that another application handled them. `Sent` means delivery, not verified return. `NativeReturnAttempt.SourceObserved` describes the native return stage, and `ReturnOutcome.ForegroundAfter` records the final observation separately. For the default fallback, record whether A was actually observed afterward. If it reaches B, do not retry or report a successful return to A. For a custom chord, a foreground change can be the requested result, so do not force A back afterward.

### Input ownership and cleanup

Before sending, read the high bit of `GetAsyncKeyState` for held keyboard keys, including both sides of all modifier families. Do not use its unreliable low bit. If any key is held, skip this action. Do not release user modifiers, borrow an existing Alt press, synthesize temporary key-up and key-down pairs around it, or wait for the user to release it. A failed desktop or key-state preflight also skips. This is a conservative policy for held user input. See [GetAsyncKeyState](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getasynckeystate).

Precompute the balanced down and up batch and its complete key-up cleanup batch before any down event can be emitted. The default batch is exactly `LeftAlt down, Tab down, Tab up, LeftAlt up`. LeftAlt is scan code 0x38 without the extended flag. RightAlt is a distinct extended key. Other keys are lowered through an explicit native mapping. Releases use the same side and native representation as their downs.

Send the whole balanced chord in one native call. Never spread modifier down and up across awaits or separate scheduled callbacks. Windows documents serial insertion within one SendInput array, existing keyboard state, an inserted-count result, and UIPI restrictions. See [SendInput](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput) and [KEYBDINPUT](https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-keybdinput).

```text
SendBalancedChord(batch, cleanupUps):
	arm cleanup for every initially-up key in the planned batch
	try:
		receipt = sender.Send(batch)
		if receipt.Inserted equals batch.Length:
			disarm cleanup
		else:
			record InputFailed, do not replay any down or action key
	catch sender exception:
		record InputFailed, assume insertion state is unknown
	finally:
		if cleanup is armed:
			attempt all planned key-ups in reverse down order
			if the cleanup batch is short or throws:
				make one further release-only attempt per planned key
				continue releasing the other keys if one attempt fails
			verify final key state and record CleanupComplete
```

Do not rely on the native count or an exception to prove that no modifier was depressed. Cleanup covers all possibly emitted keys, including the action key. Cancellation cannot bypass cleanup. The cleanup path uses prebuilt data and is independent of logging, foreground success, and the caller's cancellation token. Full successful delivery already contains all releases.

No initially held key is in this operation's ownership set. A physical press of the same key after preflight remains a concurrency risk because Windows exposes shared key state. The guaranteed ordinary behavior is to preserve keys already held at the boundary, minimize the check-to-send interval, and emit a whole balanced batch. A short input observer for the native fixture must track real key transitions and prevent abort cleanup from deliberately lifting a currently physical-held key. That key stays under physical control until its real release. If the product adapter adopts the same observer, it must expose the distinction through its internal input boundary and have the same tests. Do not claim that timestamp and held-state snapshots can prove physical ownership after an arbitrary concurrent press, or that Windows maintains two independent Alt ownership counts.

All ordinary partial and exception paths must finish with the synthetic ownership set released in injected-sender tests. An OS that permanently rejects release input cannot support an unconditional release guarantee. Such a run must produce `CleanupIncomplete`, stop further output, and fail native acceptance. It must not claim success or elevate to bypass UIPI.

## Verification design

These are planned checks, not results from this design turn. All headless tests use injected platforms, in-memory preferences or an explicit temporary settings path, synthetic bitmaps, and injected clipboard sinks. They never instantiate the runtime return service by accident.

| Check group | Required assertions |
| --- | --- |
| Parse and policy | Default and aliases normalize to `LeftAlt+Tab` and ReturnToSource. Explicit right Alt and Shift remain distinct. Ctrl+V yields ReturnThenSend. Bare Tab is valid output. Empty and whitespace are valid Disabled. Null, duplicate modifiers, numeric enum values, modifier-only input, malformed separators, and unsupported keys fail parse. |
| JSON and save | New and missing settings default correctly. Empty persists through save and reload. Canonical custom values round-trip. Explicit null and invalid stored text recover only this setting. Invalid UI edits do not mutate it. Atomic save leaves no temporary file. Capture receives the already parsed value. |
| UI boundary | Offscreen MainWindow exposes the default row, can apply empty and custom text, reports invalid text through existing status, and never registers a global output hotkey. The global recorder retains its current behavior and parser tests. New content fits the existing minimum size and scroll area. |
| Copy invariants | Existing actual Check and Copy button tests still export identical annotated pixels with SaveOnCopy on and off. A clipboard or save failure keeps the overlay open, publishes no return intent, and emits no native action. Copy, Enter, Ctrl+C, double-click, Save, OCR, Pin, and Cancel never invoke the Check sender. |
| Source ownership | External A at entry is frozen. MainWindow at entry uses previously observed external A. All Kairos windows are excluded. A later observation of B cannot replace the session's A. Missing history, destroyed HWND, reused identity, hidden source, and wrong desktop suppress output. A modal popup in A's family can satisfy return; unrelated same-process windows cannot. |
| Return sequence | Copy finishes, overlay closes, owner handling finishes, dispatcher turn occurs, then native return and input. No keys while Kairos or zero is foreground. False activation result with observed A is treated according to observation. True result with own foreground never permits input. Native denial is an outcome, not an exception that reopens MainWindow. |
| Conditional intent | A already foreground sends zero default events. Native return to A sends zero default events. A already foreground sends one custom Ctrl+V batch. A denied native return with stable external B can attempt exactly one default fallback. The same denial sends no Ctrl+V to B. Default fallback reaching B remains an unproven return, with no second switch. |
| Balance and faults | For an N-event chord, inject every insertion count 0 through N, an exception before insertion, and an exception after each simulated accepted prefix. Simulate cleanup short writes and throws. Assert reverse-side-correct releases, no replayed down events, no active synthetic keys when cleanup can succeed, and truthful CleanupIncomplete when it cannot. |
| Held input and races | Left and right modifiers, AltGr, action key, unrelated keyboard key, or held mouse button cause zero injected events. No releases touch pre-held keys. Input or foreground changes during the asynchronous wait cancel pending output. Exercise a physical press during partial-send cleanup separately from owned injected events. |
| Lifecycle | Repeated completion sends once. Dispose, owner close, application exit, deadline, and cancellation cannot leave a queued send. `_capturing` clears on all outcomes. Resume has a fresh source and setting snapshot and cannot replay an old Check. Pin retains the original restoration condition and nonactivating ShowPin route. |

The injected sender records every semantic transition and maintains a synthetic pressed-key set. It can update fake foreground and input observations between stages and simulate an exception after accepting an unknown prefix. This tests observable delivery and cleanup instead of asserting a particular private helper layout. Native ABI and side mapping can be inspected without sending input.

### Planned two-window native fixture

Use a new isolated `tests/CheckReturnFixture` executable. Reference an isolated product build, as the current [ToolbarProbeFixture project](../../../tests/ToolbarProbeFixture/ToolbarProbeFixture.csproj) already permits with `KairosAssembly`. Add only the necessary friend assembly. Initialize WPF resources directly through a plain Application, not `App.OnStartup`, and bypass normal instance startup, tray, autostart, settings load, and clipboard output.

Own two external application windows A and B in fixture processes. A control host can instantiate a diagnostics-mode real MainWindow without calling its normal CaptureAsync route. It invokes the factored service and uses synthetic overlay output. Only an allowed native acceptance run may show its product overlay. Cover external-A entry and real-MainWindow entry, default and disabled output, one custom chord received by A, and Pin separation. Observe actual HWND transitions, inserted counts, final key state, and annotated-copy hash. Do not treat a mocked foreground result as native evidence.

Before the first visible fixture window, perform this fail-closed preflight once. Install the input monitors while everything is still hidden, snapshot the original foreground identity, and call `GetLastInputInfo` immediately before visibility. Require the same interactive input desktop and at least 600 seconds of inactivity. Compute the 32-bit elapsed tick difference safely. If the API fails, the value is ambiguous, input is held, monitoring cannot start, or the threshold is not met, exit with `pending (idle window)` and `pending user acceptance`. Do not sleep, wait for idle, poll, or retry visibility. Hidden setup is not permission to show a nonactivating or topmost window.

During an allowed run, low-level keyboard and mouse observers distinguish owned injection using both the injected flag and a per-run `dwExtraInfo` marker. Only known events from the owned sequence with that marker are exempt. Real input and any unrelated injected input latch abort. Hook callbacks forward input normally and do no slow logging. Use sequence acknowledgments and the foreground observer for bounded test progress. A changed GetLastInputInfo timestamp alone is not sufficient to classify real user activity because owned SendInput also affects it. See [GetLastInputInfo](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getlastinputinfo), [KBDLLHOOKSTRUCT](https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-kbdllhookstruct), and [MSLLHOOKSTRUCT](https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-msllhookstruct).

On abort, invalidate all remaining test steps immediately. Release owned synthetic keys with the same guarded cleanup path, hide and close only fixture windows, and attempt to restore the saved original foreground. Revalidate its identity and observe the result. Restoration is best effort and cannot be forced. Record a denied restore explicitly. Do not restore A merely because it was a test target. Do not touch the running user instance or its settings. The existing ToolbarProbeFixture's older guard and baseline Run.ps1 are not substitutes for this gate.

The acceptance matrix must keep native execution `pending (idle window)` and user acceptance `pending` until this gated fixture actually runs. Headless success cannot erase those rows.

### Deployment boundary for the later implementation

This candidate prepares no release and deploys nothing. The later release can be built and verified in a separate ready directory. Only a shell deployment may replace `artifacts/KairosCapture-win-x64`.

Its deploy command must check immediately beforehand that no overlay is open and GetLastInputInfo reports at least 120 seconds of inactivity. Missing evidence means fail closed. Arm a real-input abort monitor before that check, revalidate the target process identity and capture state just before stopping it, and keep the monitor armed through backup and replacement. Prefer a staged directory swap with a timestamped backup over incremental copying into the running directory. If input resumes, stop progressing to a new mutation and restore a complete usable installation if a swap already began. Never kill the user process merely to discover whether the gate was true.

If this condition is unavailable, leave the complete ready release and provide exactly one checked deployment script command for the user to execute later. Do not wait or poll for inactivity. The current protected PID in USER-SAFETY.md is an observation to revalidate, not a PID safe to reuse indefinitely.

## Rationale

### Synthesis decision

This is Candidate A, not the arena synthesis. Its proposed base is one cohesive return service with one typed output preference. The orchestrator can compare it with another structural candidate. No other candidate was read or delegated by this runner.

### Interface depth

The two capture calls hide source selection, timing, activation denial, default satisfaction, custom output intent, and balanced input. Callers retain only the responsibilities they already own, successful output and modal teardown. A service split into foreground restoration, scheduling, and input dispatch would require CaptureService to know when it is safe to call each one. That would expose the entire policy to its sole consumer.

The one-slot observer is the cost of a source that is genuinely external when MainWindow starts foreground. A bare HWND snapshot cannot express that case. The observer has one writer on the UI dispatcher, and each session gets an immutable copy. No shared session target, persistent history, registry, generic command bus, or new global hotkey subsystem is needed.

### Tradeoffs accepted

- We accept a dispatcher-owned foreground hook in exchange for a defensible external source when capture starts from MainWindow. A cold start with no external observation fails safely rather than inventing an MRU target.
- We accept one documented semantic special case for exactly LeftAlt+Tab in exchange for avoiding the measured extra toggle while preserving custom chord intent.
- We accept skipped output when keys are held, observation fails, or Windows denies a safe handoff in exchange for preserving the user's current input. There is no deferred surprise action when a key is later released.
- We accept best-effort native activation and a bounded, observable failure in exchange for respecting Windows foreground rules. The successful clipboard result remains useful.
- We accept a dedicated internal test boundary in exchange for exhaustive partial-send checks without touching the user's desktop. Native structures and the setting grammar remain separate.
- We accept leaving Pin's small legacy restore branch in place in exchange for preserving its established behavior. Consolidating that distinct feature is outside this change.

### Alternatives considered

1. **Three independent helpers coordinated by CaptureService.** A target tracker, foreground restorer, and chord sender would each be small. Their combined caller must understand target identity, when native return satisfies the default, when custom output is mandatory, and how cleanup survives cancellation. The apparent simplicity of each helper creates a broad coordination API. It loses on interface depth and split ownership.
2. **One snapshot after hiding the owner, without a foreground observer.** This is smaller and can work when hiding immediately exposes A. It cannot identify A if hidden Kairos remains foreground or the event is delayed. Choosing the next Z-order window substitutes a guess for the source. It loses on the real MainWindow case and has no defensible failure-free source selection.
3. **Always send the configured chord after closing.** Its API is tiny, but it hides no return policy and violates the recorded A-already-foreground case. Adding SetForegroundWindow first still undoes a successful return with the default. This is rejected by runtime evidence.
4. **Always return natively and suppress every chord when A is foreground.** This avoids a default toggle but suppresses custom Ctrl+V in precisely the successful case. It cannot preserve arbitrary configured output intent. A boolean return flag plus nullable string is too weak to express the distinction.

### Design red flag check

Target selection, timing, and input have one policy owner. The session cannot be resumed or replayed. Wire text is parsed behind the settings boundary. Native input structures are private. No caller coordinates low-level return stages. There are no pass-through services, duplicated Check restoration paths, or synchronized string and typed-setting caches. The optional native partial file changes file size, not ownership.

### Open questions and risks

- Can the later gated fixture confirm that a one-slot foreground observation before MainWindow activation consistently captures the intended A on the supported desktop configurations? Until then, the native integration remains pending.
- Does the arena synthesis accept the explicit interpretation that only the exact default return gesture is satisfied by native return, while other chords retain their after-return action? If it instead makes all chords conditional, how does it preserve a configured Ctrl+V action?
- Does the 500 ms event budget cover the measured native transitions without delaying a failure unnecessarily? It is a design bound to verify, not a diagnosed magic delay.
- Can the native implementation prove release cleanup under injected partial failures without claiming to override real physical-held state or permanently denied SendInput? CleanupIncomplete must remain visible if it cannot.
- Can the later deployment implementation obtain trustworthy no-overlay state immediately before stopping the protected process and retain a complete installation if input resumes during replacement? If it cannot, delivery remains a ready release plus one command.

### Next implementation step

Implement the output setting value and fake-platform return suite first, then fill this service against the conditional-intent and partial-send cases before adding its production native adapter.

Dispatch ledger. In-thread design candidate on `codex/gpt-6.1-sol` with xhigh reasoning. No delegates, runtime test, implementation, or deployment, as required by the assignment.
