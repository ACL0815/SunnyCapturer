# Implementation verification matrix

The correction has implementation evidence. This is not an independent verification verdict. Finding A and the historical toolbar-missing cause remain OPEN.

| Criterion | Command or operation | Exit | Result and evidence |
| --- | --- | --- | --- |
| Integrated baseline identity | Verify all 20 root `afterSha256`, copy and hash | 0 | PASS. `copy-identity.json`, complete before directory. Surrounding tracked source matched HEAD. |
| Pre-fix Release and ten suites | Existing `run-verification.ps1`, `-OutputDirectory .../red`, explicit SDK | 0 | PASS. `red/baseline-run.json`, `red/self-test/self-test.json`. |
| Pre-fix actual cost observation | Existing screen fixture runner with extended wrapper and uncorrected product | 0 | MEASURED RED COST. `red/fixture/result.json`, `red-measurement.json`. Owned self-test overlapped this run. No comparative speedup claim uses it. |
| Corrected isolated Release | Existing `run-verification.ps1`, `-OutputDirectory .../final`, explicit SDK | 0 | PASS. Zero warnings and errors. `final/build.stdout.log`, `final/baseline-run.json`. |
| All ten suites, including prior four regressions | Final isolated apphost `--self-test .../final/self-test` | 0 | PASS. `final/self-test/self-test.json`. Four regressions and the existing counters, F12, schema, privacy and retention checks remain. |
| Fixture Release build | `run-series.ps1 -DotnetPath .../dotnet.exe -SkipProductBuild`, fixture-build | 0 | PASS. Zero warnings and errors. `final/fixture/build/stdout.log`, command manifest. |
| Native Drawn, Missing plus two gold, Ambiguous, Occluded Unknown | Same bounded series, processes 1 and 2 | 0, 0 | PASS for two complete processes. `final/run-01/result.json`, `final/run-02/result.json`. All capture codes zero. |
| Foreground safety and planned five-process completion | Same bounded series, process 3 | 1 | FAIL retained. Foreground changed at Pump after the normal ambiguous case. `final/run-03/result.json`. Series exit 1. No native retry. |
| Processes 4 and 5 | Not launched after safety stop | not run | COULD NOT RUN. The bounded series stopped as required. |
| Exact reference parity | Paired original/product, six rounds per scene in each complete process, initial and recheck | 0, 0 | PASS. Present, Absent, Included, Area, Client and both Controls. Raw complete callback rows. Partial normal pairs also retained in failed process 3. |
| Full-render sampled RGB | Actual product versus retained full renderer, normal and large, plus changed appearance | 0, 0 | PASS. Zero included RGB differences. `summary.json`. |
| Content-only appearance recheck | Child opacity changes without geometry change | 0, 0 | PASS. `appearanceRecheck.changed=true`, exact baseline and sampled RGB comparisons. |
| Cancellation | Before and after prepare validity cancellation | 0, 0 | PASS. Both cases cancelled with zero rendered Scene pixels. |
| Actual Rendering adapter and negative mapping | Existing CheckProductionAdapter on safe host, product overlay unshown | 0, 0 | PASS for actual subscription and rejection as ReferenceInvalid. No positive product mapping claim. |
| Whole dispatcher measurement | Dispatcher hooks around initial/native/recheck, normal and large | 0, 0; 1 partial | MEASURED. Setup, key checks, preparation, RTBs, assembly and native continuations included. Cold and tails retained. `summary.json` includes the failed run separately. |
| No noticeable delay | Complete callback and wall observations | unresolved | OPEN A. Corrected cold normal maximum 36.2756 ms; warm normal maximum up to 42.1052 ms and large up to 42.8089 ms in complete processes. No numeric acceptance threshold is authorized. |
| Positive RegionOverlay HWND, real success publication and sink latency | Prohibited real product window; safe component wrapper only | not run | COULD NOT RUN within the safety boundary. Remains unverified. |
| Final source and output identity | `verify-safety.ps1`, source and binary comparisons | 1 overall | Source/cleanup subcheck PASS. All measured source and root manifest hashes unchanged, binaries identified, all owned processes gone. Overall safety remains FAIL from run 3. |
| Evidence analyzer | `node .../analyze-results.mjs` | 1 | Expected incomplete-series result. Two completed of five planned, guard failure retained. No waiver. |
| Both-family fix-diff review and fresh verifier | Parent-owned follow-up | not run | COULD NOT RUN in this worker. No independent reviewer was invoked or claimed. |

All exact executable paths, argument arrays, SDK environment, fixture PIDs, start times, exits and binary hashes are in the command and final manifests. No commit, push or PR was created.
