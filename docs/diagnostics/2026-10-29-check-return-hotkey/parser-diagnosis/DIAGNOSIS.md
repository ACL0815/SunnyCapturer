# RETURN parser diagnosis before fixround 2

The root cause is established at the first fresh Sol-xhigh diagnosis step. The parser treats every syntactically valid modifier as sufficient evidence of a shortcut. Shift and RightAlt satisfy that test while remaining character or editing modifiers. The correction belongs in `ReturnChord.TryParse`, before it constructs an executable chord.

This is a diagnosis, not a product fix or a release verdict. No product source or tests changed. No delegates or model escalations ran. The native desktop adapter, product application, windows, keyboard input, foreground operations, and Z-order operations were excluded from execution. The runner owns the case ledger and the remaining fixround budget.

The repository is on `dev` at HEAD `627f9e6165c589c5c49996d816806c66a35fddee`. The checkout already contained the integrated, uncommitted product work. The evidence is bound to the inspected file hashes, not HEAD alone.

The worker read `rollenvertrag.md`, the Diagnoseleiter and Fallledger section of `pilot-und-ledger.md`, task `USER-SAFETY.md`, and both Opus reviews. The explicit worker brief overrides delegation steps in the Investigation and How skills.

throughput checkpoint: n/a, read-only investigation

## The causal chain begins at modifier eligibility

1. [The R1 patch](../fix-r1/fix-r1.patch) changes the parser's terminal-key check to `modifiers.Count == 0 || !TryKey(...)`. The relevant hunk starts at patch line 784. This directly implements R1 finding 5's request for at least one modifier, but that request did not distinguish shortcut modifiers from typing modifiers.
2. [ReturnChord.cs](../../../../src/KairosCapture/Capture/ReturnChord.cs) lines 39 through 53 assign Ctrl to family 0, both Alt sides to family 1, Shift to family 2, and Win to family 3. Line 55 checks only whether this dictionary is nonempty. One Shift entry or one RightAlt entry therefore passes. `TryKey` deliberately supports letters, digits, Enter, Delete, and other navigation keys.
3. The parser constructs an executable `ReturnChord` at lines 56 through 57. `CreateBatch` at lines 24 through 29 turns it into modifier downs, a terminal down and up, and reverse-order modifier ups. It preserves the virtual key and extended flag. It does not reinterpret the chord as a return operation.
4. [AppSettings.cs](../../../../src/KairosCapture/AppSettings.cs) lines 55 through 58 trust the parse result. Currently `sHiFt + a` becomes `LeftShift+A`, executes, and has no diagnostic. The UI uses the same parser in [MainWindow.xaml.cs](../../../../src/KairosCapture/MainWindow.xaml.cs) lines 171 through 181. It currently accepts and saves the same unsafe class.
5. [CaptureService.cs](../../../../src/KairosCapture/Capture/CaptureService.cs) line 62 snapshots that chord into a `CheckReturnSession`. Its final cleanup calls completion only for a successful Check copy with return intent, at lines 138 through 145. The lifecycle conditions do not evaluate chord semantics.
6. [CheckReturnSession.cs](../../../../src/KairosCapture/Capture/CheckReturnSession.cs) checks intent, source identity, stable external foreground, and user input before calling `ReturnInputSender.Send`. It intentionally suppresses all chords when the source is already foreground. When another external window remains foreground, an accepted Shift or RightAlt chord reaches the sender unchanged. Those checks determine whether to submit, not whether the submitted keys are a shortcut.
7. [NativeCheckReturnDesktop.cs](../../../../src/KairosCapture/Capture/NativeCheckReturnDesktop.cs) lines 65 through 71 translate those events directly into virtual-key `SendInput` entries. There is no text filter between parsing and submission. This adapter was read, never compiled into or invoked by the harness.

The failed premise is that the presence of any modifier makes a RETURN chord a shortcut. The memory-sender reproduction disproves that premise without exercising Windows input. Sender cleanup, an extra foreground check, or a longer observation budget cannot correct this grammar error.

## Pure observations bind the diagnosis to current source

Run the diagnostic from the repository root with this command.

```text
node docs\diagnostics\2026-10-29-check-return-hotkey\parser-diagnosis\run.cjs
```

[ParserDiagnosis.csproj](ParserDiagnosis.csproj) links the actual `ReturnChord`, `HotkeyGesture`, `CheckReturnSession`, and `AppSettings` source files. It does not reference the product project. `App.LogCheckReturn` is an in-memory list. `CaptureSessionResult` is a minimal completion-data stub. `ICheckReturnDesktop` is a memory-only fake. WPF supplies the real global-hotkey enum types, but the program constructs no `Window`, `Application`, dispatcher, or native adapter.

[Results](../../../../artifacts/check-return-parser-diagnosis/results.json), [command receipts](../../../../artifacts/check-return-parser-diagnosis/commands.json), [source snapshots with line numbers](../../../../artifacts/check-return-parser-diagnosis/source-evidence.json), and [source identity](../../../../artifacts/check-return-parser-diagnosis/identity.json) are recorded separately. The final run ID is `20261029171123128`. SDK 10.0.401 built the harness with `-warnaserror`, exit 0, zero warnings and zero errors. The pure harness exited 0.

| Observation | Measured result | Meaning |
|---|---|---|
| Named regression inputs | 60 inputs, 18 currently accepted despite failing the proposed eligibility rule | Includes all six requested R2 repro cases and aliases. |
| Generated input set | 486 inputs from 81 side-aware modifier sets and six terminal keys | Every family chooses absent, left, or right. Terminal keys are A, 7, Enter, Delete, Tab, and F8. |
| Current generated acceptances | 480 | Only the six unmodified keys fail. |
| Candidate generated acceptances | 450 | A separate predicate over the actual generated modifiers excludes 30 cases. This is not a patched parser result. |
| Excluded modifier sets | LeftShift, RightShift, RightAlt, RightAlt with LeftShift, RightAlt with RightShift | Five sets times six terminal keys explain all 30 differences. |
| Actual session flow to memory sender | Nine cases each submit exactly one unchanged batch | Six unsafe examples plus LeftAlt+Tab, Ctrl+Tab, and Win+Tab. The fake reports the source after recording the batch, so `SubmittedConfirmed` here is not a Windows destination measurement. |
| Existing persistence behavior | Eleven JSON cases plus a missing-property case pass | Eight currently invalid tokens preserve their JSON value and diagnostic. Known unrelated preferences survive an unrelated save and reload. |
| Source stability | All nine inspected product files have identical before and after SHA-256 hashes | `ReturnChord.cs` SHA-256 is `5d6a757e6deae732ceeb375dd24c329fc525ef4458c2a88ca3ea3554117eb02b`. |

For `Shift+A`, the actual generated sequence is `A0 down, 41 down, 41 up, A0 up`. For `RightAlt+Q` and `AltGr+Q`, it is `A5 extended down, 51 down, 51 up, A5 extended up`. No explicit Ctrl appears in either AltGr batch. For the default it is `A4 down, 09 down, 09 up, A4 up`.

The runner evaluates the proposed predicate from the actual batch's modifier prefix. It does not replace or modify parser code. Successful candidate assertions prove the proposed classification against these finite cases. They do not prove a future product patch or its persistence behavior.

Harness-development failures remain in the command history. The first build lacked `using System.IO`. The first runtime assertion wrongly required object display whitespace to survive pretty serialization. The next run reached JSON output but failed to serialize a fake `IntPtr`. These were harness defects, corrected only inside this diagnosis directory. JSON object formatting is not a product data-loss finding. The final run passed all assertions.

## RightAlt is not interchangeable with explicit LeftAlt

The source resolves `Alt`, `LeftAlt`, and `LAlt` to `0xA4`, with `Extended=false`. It resolves `RightAlt`, `RAlt`, and `AltGr` to `0xA5`, with `Extended=true`, canonicalized as `RightAlt`. These aliases produce identical batches. Microsoft's [virtual-key table](https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes) identifies those values as left and right Alt.

An AltGr label in this parser means the right-Alt virtual key. It does not discover the destination keyboard layout or manufacture an explicit Ctrl token. On many international layouts right Alt is AltGr. The German-layout example maps AltGr+Q and Ctrl+Alt+Q to `@`, as documented by [Microsoft's explanation of Ctrl+Alt and AltGr](https://devblogs.microsoft.com/oldnewthing/20040329-00/?p=40003/). This is documented layout behavior, not a character observed on the user's desktop.

Microsoft's [keyboard input documentation](https://learn.microsoft.com/en-us/windows/win32/learnwin32/keyboard-input) separately demonstrates Shift+A producing a character message and distinguishes Alt system commands from ordinary text. An extended-key flag identifies a physical key variant. It does not certify nontext behavior.

Keep `ReturnChord.Default` exactly `LeftAlt+Tab`. Keep `Alt+Tab` canonicalizing to that same explicit left-Alt sequence. Do not substitute generic `VK_MENU`, RightAlt, a layout-dependent side, or an automatically chosen fallback.

## Existing global hotkeys provide the modifier principle, not a reusable parser

[HotkeyGesture.cs](../../../../src/KairosCapture/Capture/HotkeyGesture.cs) lines 13 through 17 require Control, Alt, or Windows. Shift can accompany them but cannot qualify alone. This is stronger than `modifiers.Count > 0`.

Its grammar is nevertheless different. It uses side-neutral `ModifierKeys`, accepts only letters, digits, and F1 through F24 as terminal keys, and recognizes no RightAlt or AltGr token. Therefore `Shift+A`, `AltGr+Q`, `Alt+Tab`, `LeftAlt+Tab`, and `Win+Right` all fail the global parser for different reasons. `Ctrl+Alt+A` and `Ctrl+A` pass. The RETURN parser must continue accepting its sided tokens and navigation keys.

[GlobalHotkey.cs](../../../../src/KairosCapture/Capture/GlobalHotkey.cs) registers a listener with `RegisterHotKey`. RETURN synthesizes a chord into the current input stream. Registration semantics do not validate the consequences of replaying that chord elsewhere. Copying the global parser or widening its terminal keys would change an unrelated preference and break the explicit left-Alt default.

## The minimum correction is a modifier-eligibility predicate

Replace the count-only guard at `ReturnChord.cs:55`. A nonempty RETURN value must contain at least one explicitly parsed LeftCtrl, RightCtrl, LeftAlt, LeftWin, or RightWin. Shift and RightAlt remain supported additional modifiers but cannot qualify a chord by themselves or together.

The proposed condition can use the already resolved virtual keys.

```csharp
bool hasShortcutModifier = modifiers.Values.Any(modifier =>
    modifier.Key.VirtualKey is 0xA2 or 0xA3 or 0xA4 or 0x5B or 0x5C);
if (!hasShortcutModifier || !TryKey(parts[^1], out ReturnKey key, out string keyName))
    return false;
```

This is recommendation text only. An equivalent inline check needs no helper, signature change, new domain type, new native call, or runtime allowlist. Checking merely for Alt family 1 would retain the bug, because both Alt sides share that family.

Preserve the current null failure, intentional blank disable, side mapping, duplicate-family rejection, canonical order, terminal-key grammar, and fail-closed `out chord = Disabled` behavior. Put the rule at parsing so both interactive Apply and persisted configuration use it.

| Choice | Consequence |
|---|---|
| Recommended modifier predicate | Fixes the repeated Shift and RightAlt-only admission error while retaining custom Ctrl, left-Alt, and Win chords. |
| Ban letters or editing terminal keys | Misses the actual modifier classification error and rejects legitimate user shortcuts such as Ctrl+A or Ctrl+Delete. |
| Allow only a fixed list of known return commands | Prevents the requested configurable combinations. Outside this task. |
| Guard the sender or force focus | Leaves the parser accepting the wrong values and changes lifecycle behavior. Outside this task. |

## Finite regressions and exact patch locations

The named 60-case table and generated 486-case table in `results.json` specify the complete diagnostic input sets. The following subset is mandatory for the product correction.

| Expected after correction | Inputs or required behavior |
|---|---|
| Accept and preserve normal navigation | `Ctrl+Tab`, `RightCtrl+RightShift+Tab`, `LeftAlt+Tab`, `Alt+Shift+Tab`, `LeftAlt+Escape`, `Win+Tab`, `Win+Right`, `RightWin+Shift+Left`. |
| Accept custom user shortcuts | `Strg+Umschalt+F8`, `Ctrl+A`, `Ctrl+Delete`, `LeftAlt+A`. They remain user-selected commands. |
| Retain sided combinations and extended flags | `RightCtrl+RightAlt+RightShift+RightWin+Delete` and the existing reordered right-side case. Ctrl and Win qualify these chords. |
| Reject Shift-only grammar | `Shift+A`, `Shift+7`, `Shift+Enter`, `Shift+Delete`, `Shift+Backspace`, `Shift+Space`, `Shift+Tab`, `Shift+F8`, `RightShift+A`, `Umschalt+Enter`. |
| Reject RightAlt-only grammar including optional Shift | `RightAlt+Q`, `RAlt+Q`, `AltGr+Q`, `RightAlt+Shift+Q`, `AltGr+RightShift+7`, `RightAlt+Tab`. Include mixed case and surrounding whitespace. |
| Keep existing malformed and bare-key rejection | Null, bare A, 7, Enter, Delete, F8, Left, repeated families, empty segments, unknown keys, F0, F25, F01, and extra terminal keys. |
| Preserve blank and default semantics | Missing preference stays `LeftAlt+Tab`. Empty or whitespace intentionally disables. Default batch stays A4/09 down and reverse up. |
| Fail closed before mock submission | Every newly rejected parse returns Disabled and an empty batch. A session created from that disabled chord returns Disabled with zero fake sends. |
| Preserve newly invalid persisted strings | Load `sHiFt + a` and ` aLtGr + q ` with other preferences. Expect Disabled, an inline diagnostic, and the exact original string value after unrelated save and reload. Current source still canonicalizes and enables these two cases. This post-fix behavior is not yet measured. |

Apply source and test changes only in the runner's authorized fixround.

1. `src/KairosCapture/Capture/ReturnChord.cs:55` owns the production correction. Lines 14 through 15, 24 through 29, and 43 through 50 preserve blank/default and side mappings.
2. `src/KairosCapture/Capture/CheckReturnSelfChecks.cs:36` owns parser acceptance, rejection, batch, and roundtrip cases. Keep the global-grammar assertion at line 54 unchanged in meaning.
3. `src/KairosCapture/Capture/CheckReturnSelfChecks.cs:58` owns persisted JSON cases. Extend its existing save/reload loop with newly invalid mixed-case strings and known unrelated preferences. Preserve existing null, object, array, Boolean, number, blank, and missing-property coverage.
4. `src/KairosCapture/Capture/CheckReturnSelfChecks.cs:95` owns safe UI checks. Its current positive `RAlt+Tab` at line 106 and expected `RightAlt+Tab` at lines 108, 111, and 113 conflict with the proposed policy. Replace that positive example with a qualifying custom navigation chord, such as `RCtrl+Shift+Tab`. Add an invalid Shift or AltGr Apply case that retains the last preference and does not save. Preserve its no-HWND contract.
5. `CheckReturnSelfChecks.cs:180` owns lifecycle checks. Add a zero-send disabled-chord result from a newly rejected parse using the existing injected desktop. It must not invoke the native adapter.
6. `MainWindow.xaml.cs:175` and `MainWindow.xaml:32` are optional wording locations if the fix explains the qualifying modifier requirement. Their parser wiring and persistence behavior already use the correct boundary. No implementation change is needed in `AppSettings`, `CheckReturnSession`, `CaptureService`, `NativeCheckReturnDesktop`, `HotkeyGesture`, or `GlobalHotkey` for this correction.

The current `AppSettings` setter already preserves an invalid string by serializing the original value when `TryParse` fails. Its JsonElement property preserves invalid nonstring values and disables only RETURN. An unrelated save serializes that retained token, not the disabled chord getter. Keep that separation. For objects and arrays, preservation means JSON value preservation, not original whitespace or escaping. Do not replace an invalid value with an empty string or reconstruct the settings object with defaults. Known preferences such as the capture hotkey, save flags, model, account key, and recent files must survive.

## Scope and false-positive limits remain explicit

R2's finding is supported as a claim that Shift-only and RightAlt-only chords can emit text or editing operations. It is not a claim that every such combination always types. `Shift+Tab` is navigation and right-Alt shortcuts can work on layouts without AltGr. Rejecting them is the conservative grammar tradeoff requested by R2. It is not empirical proof that each rejected chord is destructive.

The recommended rule also does not prove that every accepted user-defined chord is harmless or returns to the source. `Ctrl+Delete` can edit text by user choice. `Ctrl+Alt+Q` and `Ctrl+AltGr+Q` still pass because an explicit Ctrl qualifies them, and can overlap with AltGr text on some layouts. Those are intentional residual limitations of the minimal eligibility rule, documented by the Microsoft AltGr source above. Global `HotkeyGesture` has the same Ctrl+Alt ambiguity. Do not describe the correction as a universal nontext guarantee. A universal guarantee would require a different, much narrower configuration contract, outside this task.

No native behavior, actual character reception, UI interaction, protected-user settings, deployment, or final release acceptance was tested. Native verification remains deferred under `USER-SAFETY.md` and was absolutely forbidden by this worker brief.

Attack the Premise determined the tested statement about any modifier. Fix Root Causes placed the recommendation before chord construction. Build the Lever produced a rerunnable source-linked harness. Model the Domain kept finite input cases and expected classifications as explicit data rather than changing runtime architecture.

Dispatch ledger. Investigation and diagnosis ran in-thread on Codex `gpt-6.1-sol`, xhigh. The user explicitly prohibited delegation and model escalation.
