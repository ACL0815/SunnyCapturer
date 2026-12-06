# Astra review R1

Provider codex, model gpt-6-astra, reasoningEffort high, serviceTier default. Review was read-only against the integrated 15-file change. No test, native input or deployment ran.

## Act on

1. Critical. AppDiagnostics routes only --self-test-safe to OverlaySelfChecks.RunSafe. --self-test and --self-check still invoke Run and CheckNativePinBounds, which reaches SetWindowPos(HWND_TOPMOST) without SWP_NOZORDER and without idle/abort controls. The ordinary build script invokes --self-test. Make every normal test entry use the safe suite. Native pin checking must remain separate and visibly pending until gated. Do not edit scripts/build.ps1 outside the user's write boundary.
2. Warning. CheckReturnFixture creates a plain Application without product Theme, Icons and Glass resource dictionaries. RegionOverlay.FindResource("GlassPanel") will fail in native mode. Load resources before construction. Its safe mode should build and close an unshown synthetic overlay, verify injected copy and zero HWND, instead of only writing a pending receipt.
3. Warning. The fixture checks foreground immediately after SendInput submission, then destroys target windows. Accepted events do not prove processed foreground transition. Observe destination for a bounded cancellable interval with monitors and targets still alive, no resend. Add offscreen delayed-arrival and user-abort coverage.

The runner accepts these as demonstrated source defects. They enter the first combined review fix round after the other reviewers return. Native deferral remains authorized and is not a passing native result.
