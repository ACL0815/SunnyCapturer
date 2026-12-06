# Deploy the final Check RETURN release

Run this command after the independent final product verifier writes `artifacts/check-return-deployment-prep/verified-release.json` beneath the repository.

```cmd
node C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-check-return-hotkey\deployment\Deploy-CheckReturn.cjs --deploy --manifest C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\check-return-deployment-prep\verified-release.json
```

This is an executable deployment command. It requires a final independent PASS receipt and fresh runtime safety checks. Preparation does not authorize deployment. A missing final manifest returns Pending with exit 2. No extra arming flag is required.

The command checks at least 120 seconds of inactivity, no overlay, the exact retained process identity, and unchanged settings immediately before stop. It never waits or polls for inactivity. Typing this command can reset inactivity and cause a safe refusal.

To inspect the running instance without process effects, run the query-only command.

```cmd
node C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-check-return-hotkey\deployment\Deploy-CheckReturn.cjs --preflight
```

The aliases `--observe` and `-PreflightOnly` use the same read-only path. Add `--manifest PATH` to validate a final binding. Without a manifest, `releaseBound=false`. Exit 0 means the performed checks pass. Exit 2 means Pending. Exit 1 means failure. A first query can compile the helper under the preparation directory. Run `Build-LiveHost.cjs` first to separate compilation from observation.

To prepare a candidate for the final verifier, run the helper after the final product build.

```cmd
node C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-check-return-hotkey\deployment\Build-ReleaseCandidate.cjs
```

The helper writes `artifacts/check-return-deployment-prep/release-candidate.json`. Its schema is `check-return-release-candidate/v2`, and `preparationOnly=true`. Deployment rejects this candidate even if someone adds a PASS field. The helper does not assert that the current ready binary came from the observed sources.

The final verifier independently verifies the final build and its matrix. It writes a new final document using [release-binding.schema.json](release-binding.schema.json) and the [binding reference](Binding-Reference.md). It uses `schema=check-return-final-release/v2`, `preparationOnly=false`, and `verifierReceipt.kind=independent-final-verifier` with `status=PASS`. The receipt identifies the verifier, verification time, an absolute existing `matrixPath`, and its SHA-256. Preparation never writes this final receipt.

The input inventory covers every file in `src/KairosCapture` except directories named `bin` or `obj`. This includes all source, XAML, projects, resources, icons, and manifests. It also covers ancestor build configuration and user and machine NuGet configuration. Deployment compares the complete ordered inventory and rejects missing, added, deleted, or changed files. It verifies the complete ready directory, not a three-source subset.

The transaction freezes the initial manifest bytes and hash before the host starts. The worker must match that hash. Every later binding, matrix, input, and ready check uses the same hash. A new binding requires a new attempt. Staged and installed bytes must match that frozen release.

Before stop, changed input or any failed check refuses the effect. After a confirmed stop, the bounded filesystem consistency transaction finishes without an input gate. It keeps the complete verified new installation or restores the complete old installation from the parked directory or full backup. It makes exactly one non-input-gated restart attempt of that complete standard installation. The host still requires the retained old process to be exited, no successor, unchanged settings, diagnostics enabled, and `WelcomeShown=true`. It validates the full installation immediately before launch. This preserves tray-only startup. It never launches the stage or an unverified partial directory.

An uncertain stop acknowledgement causes exactly one read-only Effects query. A confirmed stopped identity permits mandatory recovery and one restart. Unknown status does not permit a start. Stop and start are never retried after uncertain responses. A persistent failure that destroys all complete old and new reserves prevents launch and records a consistency failure.

The outer host command uses file output and a 45-second deadline. The deadline releases the caller without killing the host or its consistency transaction. A deadline receipt warns that the transaction may still be recovering. Inspect its receipt before any new action. The [launch evidence](Launch-Evidence.md) describes handle inheritance and the clean environment. The user launch uses native `CreateProcessW` with handle inheritance disabled, `CREATE_NO_WINDOW`, and a Unicode environment block. It removes helper `DOTNET_ROOT`, all `DOTNET_*`, and `KAIROS_DIAGNOSTIC_LOG_DIRECTORY` variables while preserving ordinary variables.

The package is a framework-dependent single-file EXE plus PDB. It requires an installed compatible .NET Windows Desktop runtime. The helper SDK at `C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet` is private to the deployment helpers and is not passed to the user launch.

Receipts are retained under `artifacts/check-return-deployment-prep/runs/live-<UTC>-<GUID>`. They include the frozen binding copy and hash, matrix reference, old, new, and final file manifests, stopped and started identities, settings hash, effect acknowledgements, and backup path. The script never copies release settings into user preferences or deletes backups. Power loss, abrupt host termination, hostile concurrent filesystem mutation, and persistent denial of recovery moves remain outside the bounded exception-recovery guarantee.

Run the safe synthetic checks and offline preparation without deploying.

```cmd
node C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-check-return-hotkey\deployment\Test-LiveAdapter.cjs
node C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-check-return-hotkey\deployment\Prepare-CheckReturn.cjs
```

The suite uses isolated synthetic files, a fake retained lease, and owned non-GUI helper processes. It does not query or operate on live product processes or settings. The old PowerShell transaction is retired. `Test-DeploymentGuards.ps1`, `Verify-Offscreen.cjs`, and `Verify-Hosted.cjs` forward to this canonical suite. No PowerShell was executed in this fix round.
