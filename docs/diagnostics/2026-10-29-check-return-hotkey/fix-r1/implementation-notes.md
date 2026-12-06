# FIXROUND1 implementation evidence

This is fix round 1 of at most 3. The input is the integrated `review-r1.patch` applied to HEAD `627f9e6165c589c5c49996d816806c66a35fddee`. The patch applied successfully before source inspection or editing. `baseline.json` records the reviewed input tree and the real index hash.

## Capture seam selected before implementation

The unchanged four-argument `CaptureEditedAsync` forwards to an internal overload. A capture-local `CaptureTestInputs` supplies a synthetic bitmap and its bounds, the copy sink, and the return desktop. An optional modal boundary replaces owner assignment and `ShowDialog` only for offscreen checks. WPF cannot attach an unshown owner to a modal HWND. With no modal override the real owner assignment and `ShowDialog` execute. The native fixture uses this default. Pin has a local restoration sink in diagnostic inputs so its separate branch can be checked without native restoration. The production branch retains its raw entry foreground and `SetForegroundWindow` behavior. The inputs retain the resulting return diagnostic for fixture evidence. There is no service container, global test override, or capture refactor.

The maintained checks exercise `CaptureService.CaptureEditedAsync` itself. They observe entry while the owner is still collapsed. A visibility listener changes the owner back to collapsed after the first hide, without creating an HWND. The frozen-source observation requires two hides and a hidden owner. The copy sink requires an open overlay. Before return settle and send, the checks require closed overlay, successful copy, hidden owner, and an active capture guard. A pending settle proves the guard rejects another capture. Success, output failure, modal failure, cancellation during return, Copy, Enter, Ctrl+C, Resume, and Pin all release the guard. All owners and overlays remain unshown and have zero HWNDs.

## Accepted findings resolved

1. All three existing self-test aliases invoke the same offscreen twelve-group suite. `OverlaySelfChecks.Run` is safe too. The ungated native Pin check and its HWND helpers were removed from the normal product suite. Its geometry-only checks remain. Native Pin acceptance is pending.
2. The fixture loads the product Theme, Icons, and Glass dictionaries. `--safe` runs the real capture core with synthetic images, an injected copy sink, and an offscreen modal substitute. It asserts successful copy, close, and zero HWNDs. It also checks delayed destination and cancellation.
3. Return starts one monotonic 500 ms engineering budget before dispatcher settle. The same cancellation token bounds pre-submit settle, stable observation, post-submit settle, and destination observation. An unresponsive settle is bounded. Input is never resent. Full insertion becomes `SubmittedConfirmed` only when the frozen source is observed. Timeout, cancellation, stale source, and observation failure retain accepted-input evidence as `SubmittedUnconfirmed` with a reason. A pre-submit observation is cleared after successful submission so it cannot be mistaken for a post-submit observation.
4. The native fixture uses the real capture method, real modal dialog, and a genuine owner. It keeps A, B, the input monitor, and the owner alive until the product destination observation completes. This native path was not run.
5. Transient Unknown and Kairos observations may settle within the shared deadline. They reset external stability and never receive input. A persistent transient state times out. Native shell and desktop windows classify as Unknown.
6. ReturnChord requires a modifier. Tests reject bare Delete, Enter, Backspace, Tab, Escape, Space, letters, digits, function keys, and arrows. Side mappings, global parser behavior, and already-source suppression for every configured chord remain checked.
7. The persistence boundary reads this setting as JsonElement. Boolean, number, object, array, null, and invalid strings disable only return and keep a diagnostic. Invalid raw values survive unrelated saves and reloads alongside other preferences. A missing property retains the default. Valid strings normalize. The UI validates before assignment and preserves its prior preference on invalid edits.
8. Every safe command alias selects logs inside its explicit output directory before settings checks. The fixture selects its own output logs before resource or overlay construction. The test launcher removes any inherited diagnostic-log override to verify this behavior. User file hashes are recorded before and after the runs.
9. The STA completion check uses `AppDiagnostics.AwaitOnDispatcher`.
10. Settings construction and the visible transition refresh the hotkey text and inline persisted diagnostic. Unapplied text does not appear active on reopening. These refresh checks stay offscreen.

## Throughput checkpoint

The reviewed input was snapshotted first. Product policy, persistence, and the narrow capture boundary were implemented together. The first safe fixture and twelve-group run passed. A stronger final-hide race check and cancellation-through-return check were then added. The final product build, fixture build, ready publish, all command aliases against the ready EXE, and the restart process fixture are recorded separately in `commands.jsonl` and `verification.json`. No fresh model review was requested by this worker. The runner owns fresh reviewers and the independent verifier.

## Safety and pending acceptance

No `--native` invocation, idle probe, visible window, desktop input, foreground or Z-order mutation, deployment, user-instance control, commit, push, PR, stash, or .gitignore change was performed. Only isolated offscreen processes were run. The protected user instance was not contacted. The standard publish directory was not written. Native return, native Pin, and user acceptance remain pending for an idle window. Passing injected checks is not native evidence.

Model the Domain shaped the capture-local input record, parsed chord, raw persisted value, and separate submission outcome. Prove It Works required executing the ready EXE and offscreen fixture while leaving unexecuted native behavior explicitly pending. All implementation and verification ran in-thread under the assigned no-delegates contract.
