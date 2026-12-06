'use strict';
const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../../../..'), directory = path.resolve(__dirname, '../deployment');
const prep = path.join(root, 'artifacts/check-return-deployment-prep');
const tests = JSON.parse(fs.readFileSync(path.join(prep, 'latest-live-tests.json')));
const command = 'node ' + path.join(directory, 'Deploy-CheckReturn.cjs') + ' --deploy --manifest ' + path.join(prep, 'verified-release.json');
fs.writeFileSync(path.join(directory, 'README.md'), `# Deploy the final Check RETURN release

Run this command after the independent final product verifier writes \`artifacts/check-return-deployment-prep/verified-release.json\` beneath the repository.

\`\`\`cmd
${command}
\`\`\`

This is an executable deployment command. It requires a final independent PASS receipt and fresh runtime safety checks. Preparation does not authorize deployment. A missing final manifest returns Pending with exit 2. No extra arming flag is required.

The command checks at least 120 seconds of inactivity, no overlay, the exact retained process identity, and unchanged settings immediately before stop. It never waits or polls for inactivity. Typing this command can reset inactivity and cause a safe refusal.

To inspect the running instance without process effects, run the query-only command.

\`\`\`cmd
node ${path.join(directory, 'Deploy-CheckReturn.cjs')} --preflight
\`\`\`

The aliases \`--observe\` and \`-PreflightOnly\` use the same read-only path. Add \`--manifest PATH\` to validate a final binding. Without a manifest, \`releaseBound=false\`. Exit 0 means the performed checks pass. Exit 2 means Pending. Exit 1 means failure. A first query can compile the helper under the preparation directory. Run \`Build-LiveHost.cjs\` first to separate compilation from observation.

To prepare a candidate for the final verifier, run the helper after the final product build.

\`\`\`cmd
node ${path.join(directory, 'Build-ReleaseCandidate.cjs')}
\`\`\`

The helper writes \`artifacts/check-return-deployment-prep/release-candidate.json\`. Its schema is \`check-return-release-candidate/v2\`, and \`preparationOnly=true\`. Deployment rejects this candidate even if someone adds a PASS field. The helper does not assert that the current ready binary came from the observed sources.

The final verifier independently verifies the final build and its matrix. It writes a new final document using [release-binding.schema.json](release-binding.schema.json) and the [binding reference](Binding-Reference.md). It uses \`schema=check-return-final-release/v2\`, \`preparationOnly=false\`, and \`verifierReceipt.kind=independent-final-verifier\` with \`status=PASS\`. The receipt identifies the verifier, verification time, an absolute existing \`matrixPath\`, and its SHA-256. Preparation never writes this final receipt.

The input inventory covers every file in \`src/KairosCapture\` except directories named \`bin\` or \`obj\`. This includes all source, XAML, projects, resources, icons, and manifests. It also covers ancestor build configuration and user and machine NuGet configuration. Deployment compares the complete ordered inventory and rejects missing, added, deleted, or changed files. It verifies the complete ready directory, not a three-source subset.

The transaction freezes the initial manifest bytes and hash before the host starts. The worker must match that hash. Every later binding, matrix, input, and ready check uses the same hash. A new binding requires a new attempt. Staged and installed bytes must match that frozen release.

Before stop, changed input or any failed check refuses the effect. After a confirmed stop, the bounded filesystem consistency transaction finishes without an input gate. It keeps the complete verified new installation or restores the complete old installation from the parked directory or full backup. It makes exactly one non-input-gated restart attempt of that complete standard installation. The host still requires the retained old process to be exited, no successor, unchanged settings, diagnostics enabled, and \`WelcomeShown=true\`. It validates the full installation immediately before launch. This preserves tray-only startup. It never launches the stage or an unverified partial directory.

An uncertain stop acknowledgement causes exactly one read-only Effects query. A confirmed stopped identity permits mandatory recovery and one restart. Unknown status does not permit a start. Stop and start are never retried after uncertain responses. A persistent failure that destroys all complete old and new reserves prevents launch and records a consistency failure.

The outer host command uses file output and a 45-second deadline. The deadline releases the caller without killing the host or its consistency transaction. A deadline receipt warns that the transaction may still be recovering. Inspect its receipt before any new action. The [launch evidence](Launch-Evidence.md) describes handle inheritance and the clean environment. The user launch uses native \`CreateProcessW\` with handle inheritance disabled, \`CREATE_NO_WINDOW\`, and a Unicode environment block. It removes helper \`DOTNET_ROOT\`, all \`DOTNET_*\`, and \`KAIROS_DIAGNOSTIC_LOG_DIRECTORY\` variables while preserving ordinary variables.

The package is a framework-dependent single-file EXE plus PDB. It requires an installed compatible .NET Windows Desktop runtime. The helper SDK at \`C:\\Users\\Axel_desktop\\.t3\\projects\\clockify\\.dotnet\` is private to the deployment helpers and is not passed to the user launch.

Receipts are retained under \`artifacts/check-return-deployment-prep/runs/live-<UTC>-<GUID>\`. They include the frozen binding copy and hash, matrix reference, old, new, and final file manifests, stopped and started identities, settings hash, effect acknowledgements, and backup path. The script never copies release settings into user preferences or deletes backups. Power loss, abrupt host termination, hostile concurrent filesystem mutation, and persistent denial of recovery moves remain outside the bounded exception-recovery guarantee.

Run the safe synthetic checks and offline preparation without deploying.

\`\`\`cmd
node ${path.join(directory, 'Test-LiveAdapter.cjs')}
node ${path.join(directory, 'Prepare-CheckReturn.cjs')}
\`\`\`

The suite uses isolated synthetic files, a fake retained lease, and owned non-GUI helper processes. It does not query or operate on live product processes or settings. The old PowerShell transaction is retired. \`Test-DeploymentGuards.ps1\`, \`Verify-Offscreen.cjs\`, and \`Verify-Hosted.cjs\` forward to this canonical suite. No PowerShell was executed in this fix round.
`);
fs.writeFileSync(path.join(directory, 'REPORT.md'), `# Check RETURN deployment fix round 2

Operational corrections A through F are implemented in one combined fix round. This worker did not run \`--deploy\`, stop or start Kairos, change its settings, show a window, or send input. Final independent product verification, the final release binding, native acceptance, and actual deployment remain pending.

\`\`\`cmd
${command}
\`\`\`

The command is executable once the independent verifier supplies the final receipt. No preparation candidate authorizes deployment. A missing manifest yields Pending. See [README.md](README.md) for the runtime contract and [Binding-Reference.md](Binding-Reference.md) for verifier fields.

| Finding | Correction | Evidence |
| --- | --- | --- |
| Candidate and three-source receipt could authorize stale code. | Final independent PASS receipt, existing matrix path and hash, complete exact product and build-config inventory. | Candidate, incomplete inventory, added, deleted, and changed input rejection cases. |
| Binding A could be installed after revalidation accepted B. | Freeze the original bytes and hash before the host. Later checks require the same hash and frozen files. | Manifest swaps before and after stage, backup, stop, park, install, and start. |
| A launched child could retain host pipes. | Native CreateProcessW disables inheritance. Outer host uses files and a non-killing deadline. | Owned child stays alive after file and captured-pipe launchers return. Deadline releases caller without kill. |
| Helper runtime and diagnostic environment leaked into startup. | Remove DOTNET_ROOT, all DOTNET_ names, and diagnostic-log override. Preserve ordinary environment. | Actual owned launch observes clean environment and ordinary Unicode sentinel. |
| Input after confirmed stop could strand Kairos. | Finish consistency without an input gate and attempt exactly one restart of complete old or verified new standard files. | Post-stop input, filesystem interruption, corrupt new install, corrupt parked reserve, full-backup recovery, and no-complete-reserve refusal. |
| Uncertain stop and missing manifest evidence was misleading. | Query Effects once after uncertain stop. Record confirmed or unknown state. Treat unavailable manifest as Pending. | Mock pipe recovery after lost acknowledgement, unknown and unavailable Effects cases, and missing-manifest CLI check. |

The original acceptance bug was reproduced against the retained before snapshot. Its output was \`actualCandidateAccepted=true\` for a preparation candidate with unbound XAML and no independent receipt. The corrected binding suite rejects that document. [Reproduce.cjs](../fix-r2-deployment/Reproduce.cjs) reruns the safe baseline trigger.

The latest integrated suite passes ${tests.transactionAssertions} transaction scenarios, ${tests.hostMockAssertions} C# mock scenarios, ${tests.transportAssertions} transport assertions, ${tests.releaseBindingAssertions} binding scenarios, and ${tests.ownedLaunchAssertions} owned-launch scenarios. These are scenario counts, not counts of every assertion within them. Their [result.json](../../../../${path.relative(root, path.join(tests.evidence, 'result.json')).replaceAll('\\', '/')}) and command receipts contain the exact execution evidence. The consolidated final verification receipt is [verification.json](../fix-r2-deployment/verification.json). Its command file records exact arguments, exits, and output paths.

The owned launch tests assert actual process liveness after the launcher returns. Standard handles resolve to character devices, not the outer host files or pipes. The clean launch tests remove helper runtime and diagnostic variables and preserve an ordinary Unicode value. The deadline fixture deliberately uses a helper environment because it tests host timeout survival, not the sanitized user-launch boundary. Every owned fixture acknowledges exit, and process liveness checks confirm cleanup.

The C# helper compiles with warnings treated as errors. Offline preparation compiles current retained copies of the settings contract and passes five missing, null, empty, valid, and invalid hotkey cases without changing fake preferences. It reports framework-dependent single-file packaging. These tests do not substitute for fresh independent verification of the final product binary.

The canonical Node engine owns the transaction. The retained C# host owns exact identity and at-most-once effects. The duplicated PowerShell engine is removed so it cannot retain the obsolete stopped-on-input behavior. Legacy verification entry points forward to the synthetic Node suite. Historical report generators cannot overwrite this handoff with earlier claims.

The [FIXDIFF](../fix-r2-deployment/FIXDIFF.patch), [file-hashes.json](../fix-r2-deployment/file-hashes.json), [before-manifest.json](../fix-r2-deployment/before-manifest.json), and retained before files make this operational diff reviewable without Git mutation. Product source and product tests were read only. Native user-input tests remain pending an idle window and user acceptance. No commits, pushes, PRs, stash changes, .gitignore changes, GUI operations, or live adapter process effects occurred.

Model the Domain shaped the immutable binding and confirmed-stopped recovery state. Prove It Works required the actual pipe host and native owned-process launch rather than source inspection alone. The [design record](../fix-r2-deployment/Design.md) records the in-thread alternatives and throughput checkpoint.

Dispatch ledger. Implementation, design, and verification ran in-thread under the explicit no-delegates instruction. This is worker verification, not an independent final product verdict.
`);
console.log(JSON.stringify({ readme: path.join(directory, 'README.md'), report: path.join(directory, 'REPORT.md') }));
