# Parser diagnosis evidence matrix

All file writes are confined to this diagnosis directory and `artifacts/check-return-parser-diagnosis`. The harness links product source read-only. It contains no native desktop adapter or product startup entry point.

| Criterion | Command or inspection | Exit code | Result and evidence |
|---|---|---|---|
| Read role contract and diagnosis ladder | `cmd.exe`, `login=false`, `type` on the two requested config files | 0 | Fresh Sol-xhigh step. No escalation or delegation. |
| Read task safety and both Opus reviews | `type` on `USER-SAFETY.md`, `review-opus-r1.md`, and `review-opus-r2.md` | 0 | No GUI, foreground, Z-order, input, protected instance, or deployment execution. |
| Source-linked harness build | Exact `dotnet build` argument array in command receipts, final run `20261029171123128` | 0 | SDK 10.0.401, `-warnaserror`, zero warnings and errors. [Build output](../../../../artifacts/check-return-parser-diagnosis/20261029171123128-build.stdout.txt). |
| Reproduce parser admission error and compare finite candidate rule | `node docs\diagnostics\2026-10-29-check-return-hotkey\parser-diagnosis\run.cjs` | 0 | 60 named cases, 18 current false acceptances relative to the candidate rule. 486 generated cases, 30 current false acceptances. [Results](../../../../artifacts/check-return-parser-diagnosis/results.json). |
| Trace accepted chords through actual session and sender | Same harness with `MemoryDesktop` | 0 | Nine unchanged, single batches at the fake sink. Six named unsafe cases reproduce. No native calls. Fake confirmation is explicitly identified in results. |
| Existing JSON preservation and unrelated preferences | Same harness, explicit artifact-only file paths and in-memory logger | 0 | Eleven cases plus missing property pass. Eight currently invalid JSON tokens keep values and diagnostics. [Settings sandbox](../../../../artifacts/check-return-parser-diagnosis/settings-sandbox). |
| Newly invalid Shift and AltGr persistence after correction | No parser patch authorized | Not run | Required post-fix regression. Current source still enables and canonicalizes the two recorded mixed-case examples. |
| Product source unchanged during evidence run | SHA-256 before and after for nine inspected files | 0 | All match. [Identity](../../../../artifacts/check-return-parser-diagnosis/identity.json). |
| Native destination, text reception, and real UI | Forbidden by worker brief | Not run | Pending native verification and user acceptance. Diagnosis does not claim either. |
| Product correction and final independent verifier | Outside diagnosis assignment | Not run | Runner's second fixround and fresh verification remain necessary. |

[Command receipts](../../../../artifacts/check-return-parser-diagnosis/commands.json) retain initial harness build and output failures. [Diagnosis](DIAGNOSIS.md) explains those failures and the object-formatting false positive. They do not count as product fix attempts or diagnosis-ladder escalations.
