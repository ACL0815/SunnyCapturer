# Deploy the Check RETURN release

Run this standalone command after the independent verifier writes the final release binding to `C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\check-return-deployment-prep\verified-release.json`.

```cmd
node C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-check-return-hotkey\deployment\Deploy-CheckReturn.cjs --deploy --manifest C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\check-return-deployment-prep\verified-release.json
```

The command can deploy. It returns after one attempt and never waits or polls for inactivity. It requires at least 120 seconds of inactivity, a stable no-overlay inventory, the exact retained process identity, and unchanged settings immediately before process effects. Typing the command can reset inactivity and cause exit 2. An external delayed launch is optional. There is no idle bypass.

Run the product-read-only preflight from any directory.

```cmd
node C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-check-return-hotkey\deployment\Deploy-CheckReturn.cjs --preflight
```

The aliases `--observe` and `-PreflightOnly` use the same query-only native path. Add `--manifest C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\check-return-deployment-prep\verified-release.json` to check the final release binding as well. Without it, the result reports `releaseBound=false`. Exit 0 means Ready for the checks performed, exit 2 means Pending, and exit 1 means a command or consistency failure. A cached helper makes preflight file-read-only. The first invocation can compile the helper under the permitted preparation directory. To separate that build from preflight, run the build command first.

```cmd
node C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-check-return-hotkey\deployment\Build-LiveHost.cjs
```

The commands use Node and the installed .NET 10 SDK at `C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet`. They do not invoke PowerShell. The optional PowerShell wrapper forwards `-PreflightOnly` or `-ManifestPath` to the Node entry. That wrapper was not executed because PowerShell startup is blocked in this environment.

Create the binding as part of independent verification of the final product build. The JSON schema is `check-return-release/v1`. Set `readyPath` to the full MAIN `artifacts/check-return-ready` path. Set `files` to the complete ordered result of `Deployment.Engine.cjs.manifest(readyPath)`. Each file entry contains `path`, `bytes`, and `sha256`. Directory entries contain `path` and `kind=directory`. Set `productSources` to source entries with repository-relative `path`, `bytes`, and `sha256`. Include at least `AppSettings.cs`, `Capture/ReturnChord.cs`, and `Capture/HotkeyGesture.cs` beneath `src/KairosCapture`. Bind the entire product source snapshot when verifying the final release.

The preparation candidate at `C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\check-return-deployment-prep\verification\node-2026-10-29T16-26-49-906Z-53084\release-manifest.json` shows the format. It is not an independent verdict or proof that today's ready binary came from the current product source. The deployment command has no hardcoded original release hash and no adapter-verification flag. A changed ready file or bound source refuses the attempt. A later fixround build works with its new explicit verifier manifest.

Successful deployment copies and verifies a sibling stage and a timestamped full backup. It stops only the retained exact process, renames the old directory aside, installs the complete stage, and starts only the standard executable path. It never copies release settings into the installed preferences. Unknown settings fields remain untouched. Both guards check the complete preferences hash and byte count. Diagnostics and WelcomeShown must already be true.

New input prevents the next elective step. If it arrives between the directory renames, mandatory restoration finishes before returning. Restoration does not need an idle grant. If input resumes after the complete new directory is installed, the command can leave the new install stopped and return Pending. Keep the receipt and inspect it before another attempt. Stop and start are never retried after an uncertain response.

Receipts are retained below `artifacts/check-return-deployment-prep/runs/live-<UTC>-<GUID>`. They include old, new, and final manifests, the backup path, stopped and started identities, the settings hash, host effect acknowledgments, and the release-binding hash. No recursive deletion runs. Backups, parked directories, and failed stages remain for inspection. Abrupt host termination, power loss, hostile concurrent filesystem changes, or persistent denial of all recovery moves remain outside the bounded exception recovery guarantee.

Run the safe verification commands without a live deployment.

```cmd
node C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-check-return-hotkey\deployment\Prepare-CheckReturn.cjs
node C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-check-return-hotkey\deployment\Test-LiveAdapter.cjs
```

Preparation compiles retained MAIN source copies for the settings contract and returns Prepared. The adapter suite uses synthetic files and a fake process lease. The .NET `--self-test` and `--mock-host` paths make zero native queries and perform zero real process effects. Only the suite's explicitly named observe and preflight checks query the running instance. No foreground, Z-order, input injection, capture, or visible test window is involved.
