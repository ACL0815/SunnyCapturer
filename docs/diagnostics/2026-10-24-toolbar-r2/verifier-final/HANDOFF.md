# Independent final verifier

Overall verdict is **BLOCKED** for the authorized local commit. The only unresolved required execution is the fresh native functional fixture. Its single run exited 1 before capture/classification. All other required checks passed. [summary.json](summary.json) is the machine-readable aggregate. [The matrix](../../2026-10-22-toolbar-verifier-matrix.md) records each criterion and its evidence.

N1's reference builder rejected `Reference layout is not valid.` The measured toolbar has X 48 and width 1000.0000000000018. Its outward-rounded right edge is 1049, outside the fixture desktop ending at 1048. The observed host DPI is 144. [native-result/result.json](native-result/result.json) retains the exact error, source stack, process identity, measured geometry, and unchanged foreground. This explains a failing fixture precondition. It does not prove a product-overlay bug or the historical cause. No fresh Drawn, Missing, Ambiguous, or Occluded classification was reached. The native run was not repeated, and no product or runner fix was made.

The executed checks are:

| Check | Command | Exit | Evidence |
| --- | --- | --- | --- |
| Fresh Release and ten self-test suites | B1 in COMMANDS.md | 0 | [baseline-run.json](<build spaces/baseline-run.json>), [self-test.json](<build spaces/self-test/self-test.json>). Three child commands, ten passed suites, zero build warnings/errors. |
| Four OFF scenarios and two ON controls | O1 | 0 | [harness-run.json](harness-run.json). Assertions 122, 503, 528, 504, 40, and 44. OFF effect counters and diagnostic posts stay zero. ON detects actual diagnostic effects. |
| OnExit completed-queue lock bypass and pending controls | E0 and E1 | 0 | [green/commands.json](green/commands.json). All four separate STA processes passed. Completed queues return while the gate remains held. Pending writes drain or retain bounded return. |
| Session file, retention, rotation, queue, privacy, Copy/Check | T1 | 0 | [targeted-result/result.json](targeted-result/result.json). All 382 assertions passed. Both buttons use injected sinks in OFF and ON, including failure and retry. |
| Three literal argument boundaries | R1 | 0 | [runner-probes/summary.json](runner-probes/summary.json). All three cases and actual manifests checked, including stdout/stderr byte counts. |
| Controlled known P2 failures | R1 | Observer 0. Negative wrappers 0, children 7 and 1. | P2-2 omits its results and later cases despite wrapper exit 0. P2-1 omits fixture-compile.json despite actual build exit 1 and wrapper exit 0. Both remain intentionally deferred. |
| Single native functional attempt | N1 | 1 | [native commands](<native build spaces/commands.json>), [result](native-result/result.json). Blocked before classification. |
| Full 24-file scope and exact reviewed-source delta | S1 | 0 | [scope-check.json](scope-check.json), [source audit](source-audit.md). +2817/-20. Exactly the authorized App.xaml.cs guard differs from the reviewed source. |
| Source, installation, user data, process, index, stash preservation | I1 and I2 | 0 | [entry.json](entry.json), [exit.json](exit.json), [preservation.json](preservation.json). All 196 protected file hashes and write instants match. |

[COMMANDS.md](COMMANDS.md) gives exact top-level invocations. Linked JSON manifests record the actual executable paths, argument arrays, environments, PIDs, start times, and child exits. Local evidence observer corrections are disclosed there. No prior build or test result was reused as proof. The OFF and exit-lock harness sources were inspected and independently compiled into this verifier's directories. The native preparation source was inspected and copied from the interrupted verifier, then compiled against this fresh artifact.

The source and artifact identities are:

- Branch `dev`, HEAD `b44a54a279f267f6e4c2305e6cae462c992f0665`.
- Current 24-path canonical patch SHA256 `4B45927344310D9A5D03883AFBA844A7D547A8190421D7A6DA75007E0465D82A`.
- App.xaml.cs SHA256 `E6A4886332961A2FE1DFC64BDDDB75730F1FDC39EB0ABE437BB68B44A41E9622`.
- Entire src identity at entry and exit `AB84B33A8EC701AD026388AAB8B7CA441BA011DA881421DD6B5C52A99EB749C0`. The digest algorithm and component hashes are in summary.json and the entry/exit snapshots.
- Fresh DLL SHA256 `D3CDABD63C430AB5D5A9FEEFF4200BBA6C4C0429331E71696144229F3BA9958E`, MVID `170ad169-fb48-4f2d-a750-f55a1b37c6ce`.
- Apphost SHA256 `09E37CA315E0B8DC5D6EEE7AD033D003272BF35A4E98AD6CE81727280BCDF031`.
- PDB SHA256 `2BA1A9B7C2B23D7523D06AFCD9BA0F0D984D4553121D7384302C76384C6F3663`.
- Index SHA256 at entry and exit `1BF8A9CF04C95414086E8BB38B95F164E5DEB5626549C3EF0549752349ADB76D`. Stash `2c16f5ca77ef12b9885f217b525eb44a0face0a9` remains present and unchanged.

The fresh source is byte-identical at entry and exit. The only difference from the Opus-reviewed 24-file scope is the authorized OnExit line. The full source audit and exact one-line transformation check pass. The full Opus review found no P0/P1 before that guard. Its two P2 and nine P3 remain unfixed. T3 confirms the Opus review ran as `claudeAgent/claude-opus-5-5`, high, fastMode=false. The earlier authorized unstaging of 49 files is understood and is not treated as a product failure.

PID 64188 remains the same installed KairosCapture process with start instant `2026-10-21T15:31:22.6098923Z` at `artifacts/KairosCapture-win-x64/KairosCapture.exe`. No protected file was added, removed, or changed. User logs were hashed only for preservation. Their contents were not read. The native fixture recorded the same foreground at exit and the same pre-existing product process identity. No verifier artifact process remains running. Clipboard, foreground activation, and global input were not driven.

Gate A's OFF condition passes for the tested component lifecycles and exit guard. The accepted limitation remains exactly `Diagnosemodus kann nach Ready einmalig etwa 40 ms UI-Arbeit verursachen`. This is not a total input-latency bound. No performance work was done.

Positive native RegionOverlay-HWND mapping/publication, hardware mixed-DPI transitions, HDR, historical cause, real input latency, real foreground-return action, and summary ordering for a real open overlay during Application.Shutdown remain **UNTESTED**. These are accepted existing limits. This run additionally lacks fresh safe-host native classifications because N1 aborted. That new missing proof prevents PASS WITH ACCEPTED LIMITATIONS unless the lead specifically accepts it or authorizes a valid fresh proof.

Only this evidence directory and the required matrix were written. No src/test/active-runner edits, staging, branch changes, stash changes, commit, push, or PR occurred. Parent-owned missing.md and final-handoff.md were not edited.

Prove It Works changed the choice to use actual fresh DLLs and persisted rows. Test Behavior, Not Implementation changed the checks to observe effects, lock ownership, write order, and injected output results. Dispatch was in-thread on `codex/gpt-6.1-sol`, xhigh, as the explicitly independent end verifier. No delegation occurred.
