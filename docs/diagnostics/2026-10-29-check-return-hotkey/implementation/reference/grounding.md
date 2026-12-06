# Check return hotkey grounding

Base is dev at 627f9e6165c589c5c49996d816806c66a35fddee. Fetch on 2026-10-29 found HEAD two commits ahead of origin/dev and zero behind. Earlier untracked diagnostic evidence is preserved.

## Existing behavior

RegionOverlay binds Check to CompleteAsync(Copied, returnToPreviousForeground: true). Copy, Enter, Ctrl+C and double-click use false. ExecuteOutput commits editor content, flattens the selection, optionally saves and writes the clipboard. Only success publishes CaptureSessionResult and closes the overlay. Failure leaves the overlay open.

CaptureService records GetForegroundWindow before hiding the owner and opening the modal overlay. After ShowDialog returns it handles owner visibility. Its finally block calls SetForegroundWindow for Pin or the explicit return flag if the remembered handle still exists. The return value is ignored. This is a source observation, not proof of the reported runtime cause.

AppSettings owns JSON defaults and normalization. Missing properties retain initializer values. MainWindow uses a text field and apply action for the global capture HotkeyGesture. That parser accepts German and English modifiers, letters, digits and F1-F24, and requires Ctrl, Alt or Win. An output gesture must support Tab and explicitly left Alt without changing global registration semantics. Empty return gesture must remain empty across normalization and save/load.

The product --self-test <directory> runs the product suites through AppDiagnostics. Those checks alone do not prove real foreground behavior. tests/ToolbarProbeFixture supports owned synthetic windows. The baseline runtime task owns its own windows and isolated product copies. The running user instance is excluded.

## Invariants

- Preserve the shared copy/error path and Check-only return intent.
- Preserve Pin behavior unless evidence shows a necessary overlap.
- Parse the output gesture once at a clear boundary and centralize balanced input generation and cleanup.
- Do not send input while Kairos owns foreground or while the remembered source app is already foreground.
- Do not ship a focus workaround based only on SetForegroundWindow assumptions.
- Keep all tests and runtime fixtures isolated from the running user instance.

## Sources

The how explainer inspected RegionOverlay.cs, CaptureService.cs, CaptureSessionResult.cs, HotkeyGesture.cs, AppSettings.cs, MainWindow.xaml.cs, AppDiagnostics.cs, OverlaySelfChecks.cs and the 2026-10-22 overlay copy return specification. Local history traces implementation to 7b89714 and merge 13996c9. gh could not resolve PR #2 in the configured repository. The user supplied its intended scope.

Microsoft documents that SetForegroundWindow can be denied despite eligibility and returns zero on failure. https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setforegroundwindow

Microsoft documents that SendInput returns the inserted count, is subject to UIPI and does not reset existing keyboard state. https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput

## Throughput checkpoint

One scoped runtime diagnosis precedes two independent design sketches. One implementation delegate owns product changes, tests and diagnostic report. Review uses the configured GPT panel plus the explicitly required Opus independent family review. A fresh Sol verifier checks the complete integrated diff and real artifact. No more than three review fix rounds. Commit follows a passing verifier. Deployment is shell-only with a timestamped backup and no stop while an overlay is open.

Evidence and logs stay uncommitted. Source changes and maintained tests are the commit candidates. No push or PR.
