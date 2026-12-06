The OFF shutdown lock defect is fixed by the selected one-line guard in `src/KairosCapture/App.xaml.cs`, line 216. A completed or never-used diagnostic queue now skips `DrainOverlaySessions`. Incomplete accepted writes keep the existing bounded drain call.

The only product delta is:

```diff
-        DrainOverlaySessions(TimeSpan.FromMilliseconds(250));
+        if (!_sessionWrites.IsCompleted) DrainOverlaySessions(TimeSpan.FromMilliseconds(250));
```

`single-file.diff` records the exact patch. `guard-check.json` confirms that the current file bytes equal the captured original bytes after only this replacement. No signature, source test, runner, performance machinery, or other product file changed in this round. P2 and P3 remain outside this patch.

The actual retained old DLL reproduced the defect before the patch. Both completed-queue cases failed the assertion that OnExit must return while another thread holds SessionQueueGate. Both pending-write controls passed. `RED.md` describes the proof, and `red/*.json` retains its raw results.

The same external harness binary ran against the isolated new Release DLL. All four cases passed. Both completed queues returned while the gate remained held. An accepted queued write drained before exit. A blocked accepted write retained the bounded return path. `GREEN.md` describes the results, and `green/*.json` retains the raw evidence. These are functional synchronization checks, with no latency or performance claim.

The unchanged original `run-verification.ps1` built Release with the requested SDK path, output directory, and exact expected HEAD. The build reported zero warnings and zero errors. All ten existing self-tests passed. The tests were capture, editor, overlay, toolbar-probe, openai, shell, settings, hotkey, ocr-result, and tray. Their error arrays were empty. `build/baseline-run.json` and `build/self-test/self-test.json` record the results.

`COMMANDS.md` records the exact commands and evidence setup corrections. `red/commands.json`, `green/commands.json`, `harness-build.json`, and `build/baseline-run.json` retain the executable argument arrays and process results. The harness constructs App without Run or OnStartup and invokes protected OnExit by reflection. Its synthetic sink writes no files. The original runner uses its existing diagnostics startup. No normal application startup or visible application UI was requested or driven.

`preservation.json` passed all checks. HEAD remains `b44a54a279f267f6e4c2305e6cae462c992f0665`. The git index hash is unchanged. Among the captured tracked, source, test, and runner files, only App.xaml.cs changed. Other git status entries are unchanged. All 12 files in the retained old Release bin directory kept their hashes. All recorded test processes exited. The KairosCapture process set returned to the baseline.

The live KairosCapture process remains PID 64188, with its original start instant `2026-10-21T15:31:22.6098923Z` and image path `C:/Users/Axel_desktop/.t3/projects/kapture/artifacts/KairosCapture-win-x64/KairosCapture.exe`. No tool targeted it for input, window control, startup, termination, debugging, or native screen reads. All new evidence and build outputs are under this directory.

The source hashes are:

- App.xaml.cs before. `31F0870B1C450D2BB161468C26E2069B5ECDF8E478DBFE9C30997F33B34FD4CF`.
- App.xaml.cs after. `E6A4886332961A2FE1DFC64BDDDB75730F1FDC39EB0ABE437BB68B44A41E9622`.
- Retained old KairosCapture.dll. `3911AD62B2803EF5EDE1C1229D54B720D91F765408B44AC6B8F59CA18E6883B6`.
- New Release KairosCapture.dll. `D81711C828A3D71ACC153D9B51618B5E3095CF7B953D88B9DDC014154B046C35`.

`artifact-hashes.json` records the remaining artifact hashes.

Model the Domain kept the existing Task completion state as the decision and introduced no second flag. Laziness Protocol kept the product patch to one line. Test Behavior, Not Implementation shaped the lock-ownership and accepted-write assertions. Prove It Works required the actual old and new DLLs and the unchanged product verification runner.

This was the sole authorized R2 implementation round. It ran in this worker on Codex gpt-6.1-sol with xhigh reasoning. No delegation, independent review, commit, index mutation, or pull request operation ran here. The evidence and diff are ready for the parent coordinator's review.
