# Independent native verification supplement

The combined R2 verdict is **PASS WITH ACCEPTED LIMITATIONS** for the authorized local commit. This supplement closes the sole missing native execution. Its own gate is PASS. Exactly one native retry ran and exited 0. The original verifier's native exit 1 remains retained as a failed fixture precondition.

The two independent workers ran as `codex/gpt-6.1-sol`, xhigh. The original fresh final verifier owns the Release build, ten suites, four OFF cases, two ON controls, four exit-lock cases, 382 targeted assertions, three argument boundaries, and both controlled P2 failures. Those executions were not repeated here. Its [summary](../verifier-final/summary.json), [handoff](../verifier-final/HANDOFF.md), [source audit](../verifier-final/source-audit.md), and [commands](../verifier-final/COMMANDS.md) remain unchanged. The [supplement summary](summary.json) records the separate attribution and all gates.

The prior native failure is causally supported by its recorded geometry. X 48 plus width 1000.0000000000018 rounds outward to right 1049. Its owned desktop ends at 1048. No capture or classification was reached, and no product overlay bug was proven. The [original result](../verifier-final/native-result/result.json) remains unchanged.

The only fixture source change is line 67 in the owned Program.cs copy. `Math.Min(1024, work.Width - 64)` becomes `Math.Min(1280, work.Width - 64)`. The monitor's observed working area is 3840 by 2088 physical pixels. The owned host fits at 24,24 with size 1280 by 640. The [preflight](geometry-preflight.json), [exact diff](harness-only.diff), and [delta manifest](harness-delta.json) prove that change. Reversing that replacement reconstructs the original Program.cs byte for byte. Reference creation, native capture, classifier thresholds, controls, and positive and negative assertions are unchanged. The targets file only routes compilation to the owned source copy. Historical fixture sources and all seven active runners remain unchanged.

The actual loaded DLL produced these results in the one safe run. Pixel counts are observations from [native-result/result.json](native-result/result.json).

| Scenario | Verdict | Present | Absent | Discriminative | Controls matched |
| --- | --- | ---: | ---: | ---: | ---: |
| Present toolbar | Drawn, None | 2916 | 0 | 2926 | 0 |
| Absent toolbar | Missing, None | 0 | 2926 | 2926 | 2 |
| Partially clipped toolbar | Ambiguous, MixedPixels | 2038 | 880 | 2926 | 0 |
| Owned click-through occluder | Unknown, Occluded | 0 | 0 | 0 | 0 |

The measured toolbar is X 164, Y 406, width 1020.0000000000073, and height 53.999999999999204 at DPI 144. Unchanged outward rounding gives left 164, top 406, right 1185, and bottom 460. The entire area is inside the owned desktop ending at 1304,664. No geometry was rounded or snapped by the supplement. The original assertions also verified reference parity, two cancellation cases, appearance recheck, and rejection of the unshown product mapping by the actual Rendering adapter.

The fresh final product DLL, its fixture-local copy, and the assembly actually loaded by native PID 88284 all have SHA256 `D3CDABD63C430AB5D5A9FEEFF4200BBA6C4C0429331E71696144229F3BA9958E`. The fixture was compiled against `verifier-final/build spaces/bin/KairosCapture.dll` with the explicit clockify SDK and its own obj, bin, caches, diagnostic directory, and environment. Build warnings and errors are zero. [commands.json](commands.json) records exact executable paths, argument arrays, environments, PIDs, starts, exits, and timeout flags. [binary-identity.json](binary-identity.json) records the compiled fixture identities.

The source and fixture identities are:

- Branch `dev`, HEAD `b44a54a279f267f6e4c2305e6cae462c992f0665`.
- Entire src SHA256 at prior entry, prior exit, supplement entry, and supplement exit is `AB84B33A8EC701AD026388AAB8B7CA441BA011DA881421DD6B5C52A99EB749C0`.
- All 24 source identities match both prior snapshots. The canonical patch SHA256 remains `4B45927344310D9A5D03883AFBA844A7D547A8190421D7A6DA75007E0465D82A`.
- App.xaml.cs SHA256 remains `E6A4886332961A2FE1DFC64BDDDB75730F1FDC39EB0ABE437BB68B44A41E9622`. The exact previously authorized guard transformation was checked again. This supplement made no product patch.
- Original derived Program.cs SHA256 is `FD2E69045028F53777124AC91E8F5E01F06046F40334B4F068A65340FF8E254F`.
- Owned Program.cs SHA256 is `6577BAD9D58314C897182DD189CFD3D620143B1227EC815EADD0A04D473EEE49`.

[prior-identity.json](prior-identity.json), [patch-identity.json](patch-identity.json), [entry.json](entry.json), [exit.json](exit.json), and [preservation.json](preservation.json) retain the comparisons. All 196 protected files keep their hashes, write instants, and inventory. The prior exit and supplement entry also match. Index SHA256 remains `1BF8A9CF04C95414086E8BB38B95F164E5DEB5626549C3EF0549752349ADB76D`. Stash `2c16f5ca77ef12b9885f217b525eb44a0face0a9` remains unchanged. PID 64188 keeps its installed path and start instant `2026-10-21T15:31:22.6098923Z`.

The fixture stayed topmost, layered, click-through, and nonactivating. Its foreground guards passed before and after capture and on exit. No RegionOverlay HWND was shown or created, and no mouse capture or global input was driven. Pixel buffers stayed in memory. No capture image or user title was persisted. User logs were hashed only. No fixture process remains running. Normal app startup, clipboard, save, and foreground-return actions were not executed.

The prior verifier was confirmed terminal through `t3_thread_read` before the main matrix was written. Its latest run is completed and activeRunId is null. [prior-thread-terminal.json](prior-thread-terminal.json) retains the exact thread identity and final response. [The matrix](../../2026-10-22-toolbar-verifier-matrix.md) preserves every prior row and adds separately attributed supplement rows. Its previous content is retained in [matrix-before-native-retry.md](matrix-before-native-retry.md). [matrix-update.json](matrix-update.json) records the serialized update and row-preservation check.

[COMMANDS.md](COMMANDS.md) contains exact top-level commands and exits. The evidence observer passed all 23 checks. There was one native attempt in this supplement, one earlier failed attempt in the prior verifier, and two total across both witnesses. There is no second supplement attempt and no alternate fixture patch.

[final-audit.json](final-audit.json) records the final protected-file, retained-evidence, matrix, local-link, artifact-identity, and process checks. This read-only audit does not rerun native work or prior suites.

The accepted limitation remains exactly `Diagnosemodus kann nach Ready einmalig etwa 40 ms UI-Arbeit verursachen`. No performance experiment, timing search, or total input-latency claim was made. Both P2 and all nine P3 remain deferred. Actual positive RegionOverlay HWND mapping and publication, hardware mixed-DPI transitions, HDR, the historical cause, real input latency, actual foreground return, and summary ordering during a real visible Application.Shutdown remain UNTESTED.

Only native-retry and the authorized main matrix were written. No product, committed test, active runner, installation, user-data, branch, index, or stash write occurred. No commit, push, or PR occurred. Prove It Works required the actual native results and loaded-DLL identity. Separate Before Serializing Shared State kept evidence local and delayed the matrix write until the prior verifier was terminal. Model the Domain kept command records, checks, and provenance explicit in JSON. Dispatch was in-thread on `codex/gpt-6.1-sol`, xhigh, serviceTier default, under the explicit no-delegation instruction.
