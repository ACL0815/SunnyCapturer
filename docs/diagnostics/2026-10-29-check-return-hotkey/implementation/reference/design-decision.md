# Selected implementation contract

The independent cross-judge selected B as the structural base, scoring A 17/30 and B 20/30. Both candidates' restore-first and custom-command semantics are rejected. The runner agrees on each criterion in design-rubric.md. B has smaller capture-local ownership. A contributes an immutable parsed setting, cached asynchronous completion and exhaustive uncertain-submission cleanup cases.

## Scope and shape

One configurable RETURN chord, default LeftAlt+Tab. Empty disables. Every chord is suppressed when the source is already foreground. No return-then-command mode and no Check-specific SetForegroundWindow call. Pin keeps its existing raw previousForeground and native restoration branch. Existing successful copy and error semantics remain unchanged.

Persist CheckReturnHotkey with a typed immutable chord behind it. Missing property retains default. Whitespace or empty becomes disabled. Invalid or explicit null persisted text disables and records a diagnostic. Invalid UI edits leave the last valid setting unchanged. Reuse existing hotkey field styling with editable text, Apply and inline error. Do not capture real Alt+Tab to edit it. Keep global HotkeyGesture behavior unchanged.

The return module owns one capture-local source, parsed chord snapshot, asynchronous single-use completion, native observation and balanced input. No permanent foreground hook or history service. No new native state in CaptureSessionResult. The existing Check-only intent is sufficient. CaptureEditedAsync's maintained caller signature may remain unchanged.

Within the capture guard's protected region, observe entry foreground and foreground after final owner hide and compositor flush, before ShowDialog. Prefer an eligible external entry window, else an eligible external pre-overlay window. Exclude Kairos, shell/desktop and invalid or nonapplication windows. Freeze the identity, including HWND and PID/TID, for this capture. Never infer a source from Z-order or replace it after close.

After successful Copied plus Check intent, close and owner visibility cleanup complete. Await a dispatcher settle before deciding. Use a bounded monotonic budget of at most 500 ms for necessary re-observation, an engineering bound rather than a measured Windows requirement. Skip with diagnostic on unknown/stale source, cancellation, held input, intervening input, unknown foreground or persistent Kairos foreground. Return outcomes never reopen the overlay or settings and do not undo copy success. Always release _capturing in the outer finally.

If source is foreground, return AlreadyReturned for EVERY chord. Otherwise require a valid source and stable external foreground. Recheck identity, input and current foreground immediately before submission, without yielding between final check and send. Send the exact configured chord once. No native restore, hardcoded fallback, retry, or compensating switch. Full insertion is delivery evidence, not destination proof. Distinguish observed foreground result from accepted input count.

## Sender contract

Generate one balanced batch. Modifiers down in fixed order, main key down/up, modifiers up in reverse order. Default is VK_LMENU down, VK_TAB down, VK_TAB up, VK_LMENU up. Side mapping and extended flags must match. Preflight held user keys; skip without releasing them. The raw injected sender sits BELOW cleanup so tests exercise the actual cleanup logic.

On partial count or thrown sender failure, release all potentially pressed owned keys in finally. Continue independent release attempts even if one cleanup fails. No down replay. Bounded cleanup retries only. Tests cover every accepted prefix, including exception after acceptance and cleanup shorts/throws. Report impossible native cleanup explicitly rather than claiming OS-rejected key-ups must succeed.

## Verification and operations

USER-SAFETY.md is binding. safe-test-audit.md proves current full self-test is unsafe because CheckNativePinBounds mutates Z-order. Add a safe offscreen suite entry that executes all product groups but excludes that native check and reports it separately pending. No hidden topmost operations, real SendInput or visible windows in the safe path. Keep actual Copy/Check button checks with synthetic images and injected sinks. Add parser, settings/UI and return policy/sender tests to maintained product checks.

Required behavior cases include missing/default/null/invalid/empty JSON roundtrips, aliases and left/right modifiers, malformed chords and unchanged global parser; external A at entry, Kairos entry then external A before overlay, missing/stale source and distinct same-PID windows; already-A suppression for ALL chords; persistent Kairos and input/foreground changes; single batch only; no intent/cancel/failure/Resume replay; exact releases across all partial/exception paths. Pin remains separate.

An isolated native fixture must bypass user startup/mutex/settings/clipboard and own A/B windows plus synthetic overlay. Its entry gate precedes any visible window, native activation or Z-order effect. Check GetLastInputInfo >=600 seconds immediately beforehand, no wait/poll. If unavailable, write pending (idle window), exit without disturbance. During a permitted native run, monitor keyboard/mouse input, distinguish owned tagged injection, abort immediately on user input, release owned keys, close only fixture windows and restore prior foreground best effort. Do not execute the old baseline scripts.

The implementation builds and publishes to an isolated artifacts ready directory, never the standard install. A later deployment step owns timestamped backup and shell-only replacement. It may stop the user process only after immediate no-overlay and >=120s-idle checks. Otherwise deliver ready release plus one gated command. No waiting for idle. User acceptance of the real Check remains pending.

## Delivery boundaries

Source and maintained tests are commit candidates. All evidence and this report remain uncommitted. No commit until a fresh independent Sol-xhigh verifier passes the integrated patch. Native idle deferral is authorized and visible, not a pass. Maximum three review fix rounds. Opus review uses claudeAgent/claude-opus-5-5 effort=high fastMode=false. No push or PR. Allowed content paths are src/**, tests/**, docs/diagnostics/** and artifacts/**. No stash or .gitignore changes.

Model the Domain shaped the immutable chord and capture-local state. Separate Before Serializing Shared State shaped independent design outputs and isolated implementation. Prove It Works keeps real native behavior pending until actually observed under the idle gate.
