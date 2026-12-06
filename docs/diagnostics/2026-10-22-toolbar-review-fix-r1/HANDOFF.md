# Review-fix round 1 handoff

The final source passes its isolated Release build with zero warnings and zero errors, all ten self-test suites, sampled RGB parity, and the four safe native cases. Finding A remains open. Scene rendering is split, but control-site discovery still takes tens of milliseconds on the dispatcher. Stop this case under the supplied repeat-failure rule. These are implementation tests, not independent verification or permission for a commit.

The assigned checkout is C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-aa95f416. HEAD remains 4a888a07fd5bd7ab8cbe9e8f0529ae6e39ea7750. No commit, push, PR, delegated task or ordinary product window was created. Only src, tests and docs/diagnostics were written.

## Start from the frozen integrated source

[copy-manifest.json](copy-manifest.json) records eleven copied source and fixture files. Each parent worktree file matched its staged Git blob before copying. Each copied SHA-256 matched its parent source. The before directory retains those exact files. The worker did not start from the pre-feature source. The original pre-fix binaries and evidence remain in t3-ee715f40/docs/diagnostics/2026-10-22-toolbar-implementation. The separate throwaway experiment remains in t3-68e5ea87. Neither checkout was modified.

[final-manifest.json](final-manifest.json) lists exact paths, before and after SHA-256 values, binaries, commands, native outcomes and timing distributions. [fix.diff](fix.diff) contains this round's changes relative to the copied integrated source, with repository-relative headers. Additional previously unchanged files use the assigned base as their before version. The manifest marks those files explicitly.

The throughput limit is the WPF dispatcher. Native capture retains the existing single process-wide slot and one latest queued request. No WPF object crosses into the capture worker. The work remains in the agreed overlay session, reference builder and native probe modules. There is no general telemetry framework.

## Accepted correctness changes

SnapshotRequested cannot schedule an automatic request. F12 owns its manual sequence and UTC. Old in-flight work is invalidated before the new mark is registered. Lifecycle Unknowns cannot occupy the first concrete marked failure. firstMissing preserves the first automatic Missing, and firstMarkedMissing independently preserves the first marked Missing. Native facts survive later success, close and mark eviction. Verdict counters count lifecycle cancellations as Unknown. Verbose ToolbarProbed snapshots now carry the actual fixed verdict and reason in a scalar ToolbarProbe row. Schema and privacy checks cover that row.

BeginToolbarWait centrally detaches, advances generation, resets distinct frames, subscribes when a source is available and starts the deadline timer. The timer remains active between frame three and queued dispatch. Source availability and key changes restart through this method. Stale queued dispatches cannot advance a newer generation. Close, dispatcher shutdown, deadlines and superseding marks invalidate publication across asynchronous yields.

The reference builder creates three separated 32-by-32 Scene patches in separate dispatcher callbacks. The same split builder performs the acceptance recheck. It keeps the full measured Area and buffers, sparse Included mask, dimmed frozen backdrop, chip/selection/edge exclusions, two independent gold controls, all native gates and the original classifier thresholds. Every callback checks validity before expensive work and again afterward. Already stale work performs no Scene render. Content-only child opacity changes are detected by the split recheck.

Callback records contain elapsed time, completed render pixels, full buffer pixels and completion status. The terminal line keeps the latest 24 callback records, an overflow count, accumulated build/recheck cost, rendered-pixel total and maximum callback cost. These are observed costs, not preemption. No synchronous full RTB remains in dispatch or acceptance. Hover and focus remain in the validity key but are excluded from the automatic trigger key.

Close intent uses a Cancel(string) overload while preserving Cancel(). InternalsVisibleTo moved to project metadata. Constant persistence prose was removed from session rows. Independent 8 MiB verbose and 1 MiB session rotation remain unchanged and pass retention tests.

## RED, fixes and GREEN

The copied old production implementation built successfully. [red/self-test.json](red/self-test.json) records exit 1 and these four failures. The other nine suites passed.

- ManualIdleOwnership failed because lifecycle cancellation occupied the first concrete marked failure.
- AutomaticMissingSurvives failed because Missing disappeared behind lifecycle Unknown, later Drawn and Closed.
- SourceAvailability failed because Ready before source availability never attached Rendering.
- QueuedFrameRestart failed because a key change after frame three left neither observer nor deadline.

The exact old executable, arguments, SDK, environment and exits are in [red/baseline-run.json](red/baseline-run.json). The first corrected test run exposed missing verbose-schema support and interference from real Rendering callbacks in the deterministic queued-dispatch test. [first-fix-self-test.json](first-fix-self-test.json) retains that result. The deterministic test now pauses the real event only after asserting the restarted subscription and timer, so it can isolate the already queued dispatch. The safe host separately tests the actual event subscription.

The next run reached the existing summary privacy assertion, which rejected the word Pixels inside numeric work-counter names. [second-fix-self-test.json](second-fix-self-test.json) retains that result. The assertion now rejects actual pixel-buffer fields and raw handles while permitting numeric work counters. The final terminal test row is 10,377 characters. The final product build and all ten suites returned exit 0. Final commands and output are in ../2026-10-22-toolbar-implementation/baseline-run.json, build.stdout.log and self-test/self-test.json.

The existing suites additionally cover Off, duplicate frame timestamps, stale appearance/geometry, blocked capture, deadlines, close without waiting, late completion, writer suppression/failure, privacy and independent retention. The new lifecycle tests use controlled private-boundary adapters without creating an overlay HWND. They are not a claim of full native integration.

## Open performance finding A and stop evidence

[slow-prepare-result.json](slow-prepare-result.json) retains the initially integrated split implementation. Its Scene renders were small, but preparation dominated each request. [control-search-profile-before.json](control-search-profile-before.json) isolates the private site-selection method. It alone took tens of milliseconds, without any RTB or capture in the timed call. Thus this is actual discovery work, not a cheap rejection or omitted render.

One bounded correction changed traversal to the logical tree. [logical-search-parity-failure.json](logical-search-parity-failure.json) records its RGB parity failure and exit 1. That alternative was rejected. The retained final correction traverses the visual tree with one child-count query per node and stops below ButtonBase. It preserves native outcomes and sampled RGB parity, but measured discovery still dominates. This is the second inadequate correction of the callback-cost requirement. Do not reset this case's attempt budget by assigning another implementation worker.

The final normal 1024-by-640 and synthetic 7680-by-2160 distributions, isolated control-search profile and every callback are in final-manifest.json and the final fixture/result.json. The three Scene RTBs each render 1,024 pixels. Full measured buffers remain. The large Scene is displayed through a small safe viewport, so its measurements cover the reference component only. It performs no large native desktop capture. First observations include JIT, lazy WPF initialization and allocation costs. Five warm observations per size are retained. Desktop load varies and unrelated processes were never stopped. The old full renderer is retained in tests solely for RGB parity, and its nonalternating times do not establish a comparative speedup.

The current evidence does not establish the intended reduction in maximum UI callback cost or an overall product latency improvement. A further design decision could use the already owned arranged-control references rather than repeatedly discovering template controls. That is an unimplemented recommendation. No original toolbar-absence cause fix is justified.

## Reproduce from the integrated checkout

The runners derive their checkout from PSScriptRoot. ExpectedHead is optional. They record the actual HEAD and SDK. DotnetPath wins, then the existing .tools/dotnet-sdk-path.txt marker, then a PATH SDK that must satisfy global.json. This worker supplied the 10.0.401 installation explicitly because its PATH SDK is incompatible. A clean checkout with an incompatible PATH needs that explicit parameter.

~~~powershell
& .\docs\diagnostics\2026-10-22-toolbar-implementation\run-verification.ps1
& .\docs\diagnostics\2026-10-22-toolbar-implementation\run-screen-fixture.ps1
node .\docs\diagnostics\2026-10-22-toolbar-review-fix-r1\analyze-evidence.mjs
~~~

Both PowerShell scripts accept -DotnetPath and -OutputDirectory. The build runner additionally accepts -ExpectedHead. Supply the same output directory to both steps. The fixture uses the isolated product DLL built by step one through KairosAssembly. It has its own output and intermediate directories. The csproj reports the prerequisite explicitly if the DLL is absent. This documented two-step workflow avoids shared project outputs and never writes locked install binaries. The scripts work without changing an embedded base-HEAD constant after a later commit. No post-commit run is claimed because commits are prohibited in this worker.

The exact commands used here pass -DotnetPath C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe to both checkout-relative scripts. Their executable paths and argument arrays are retained in the command JSON. Future matching SDK installations can be selected explicitly without editing either runner.

## Native coverage and safety

The final native host returns Drawn, Missing with both gold controls, Ambiguous/MixedPixels for a partial toolbar and Unknown/Occluded for an owned nonactivating click-through occluder. All included sample RGB channels match the retained pre-fix full renderer. Native capture uses the unchanged CAPTUREBLT path. No cursor-flicker conclusion is drawn.

The safe host additionally drives the real CompositionTarget.Rendering adapter after Ready-before-source. It records three actual callbacks and exercises ReadDiagnosticSnapshot and CreateToolbarReferenceAsync rejecting the unshown RegionOverlay mapping as ReferenceInvalid. No capture is permitted after that rejection. It verifies adapter attachment and a negative mapping gate. Successful actual RegionOverlay HWND mapping, positive creation/acceptance through that HWND, activation, physical input, hardware compositor variants, mixed-DPI transitions, HDR and the original incident remain unverified. The static builder/native classifier cases do not close those gaps.

Before-prepare and after-prepare cancellation tests render zero Scene pixels. The child-opacity appearance case proves the split static recheck observes changed sampled appearance. These component tests do not expand the real product integration claim.

The final fixture records unchanged foreground and the pre-existing Kairos identity 64188/2026-10-21T15:31:22.6098923Z. No RegionOverlay HWND, mouse capture, input injection, clipboard, save target, personal settings or live/original/snapshot log was accessed. Save and clipboard delegates throw. Trace/session sinks are suppressed or isolated. The isolated diagnostic-log tree contains 57 synthetic test files from the explicit retention/rotation checks and application diagnostic output. They remain as test evidence. No production log directory was read or written. Final-safety.json records exited owned processes and the unchanged product identity. No user process was stopped.

## Parent gates and history

The historical cause remains OPEN. Available snapshot coverage is only 16:51:10 through 16:51:34 CEST, captures 38 through 41. The 16:49 failure and visual labels are absent. Those logs were not read in this task.

Finding A remains open under the stop rule. Parent integration, comment audit, both-family fix-diff review, a fresh independent Sol-xhigh verifier and the final disk matrix remain required before any local commit. This worker did not conduct independent review. B through F have implementation evidence with the integration gaps above.

Model the Domain kept the existing Request, explicit probe phases and independent retained pixel results. Prove It Works required the old-code RED run, real self-test apphost and actual safe native capture. Test Behavior, Not Implementation kept the principal assertions on terminal evidence and dispatched capture behavior. Private-boundary checks are explicitly limited to subscription/timer invariants.

Dispatch ledger. All work ran in-thread on codex/gpt-6.1-sol with xhigh reasoning. The worker brief prohibited delegation.
