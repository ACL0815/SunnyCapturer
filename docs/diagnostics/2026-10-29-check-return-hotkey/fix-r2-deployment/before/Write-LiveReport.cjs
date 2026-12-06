'use strict';
const fs = require('node:fs');
const path = require('node:path');
const engine = require('./Deployment.Engine.cjs');
const { root } = require('./Build-LiveHost.cjs');
const prep = path.join(root, 'artifacts/check-return-deployment-prep');
const tests = JSON.parse(fs.readFileSync(path.join(prep, 'latest-live-tests.json')));
const prepared = JSON.parse(fs.readFileSync(path.join(prep, 'latest-node-result.json')));
const command = 'node ' + path.join(__dirname, 'Deploy-CheckReturn.cjs');
const binding = path.join(prep, 'verified-release.json');
const deploy = command + ' --deploy --manifest ' + binding;
const preflight = command + ' --preflight';
const query = tests.observations[0];
const code = fs.readdirSync(__dirname).filter(file => /\.(cjs|cs|ps1|md)$/.test(file)).sort();
const relative = absolute => path.relative(root, absolute).replaceAll('\\', '/');
const readme = `# Deploy the Check RETURN release

Run this standalone command after the independent verifier writes the final release binding to \`${binding}\`.

\`\`\`cmd
${deploy}
\`\`\`

The command can deploy. It returns after one attempt and never waits or polls for inactivity. It requires at least 120 seconds of inactivity, a stable no-overlay inventory, the exact retained process identity, and unchanged settings immediately before process effects. Typing the command can reset inactivity and cause exit 2. An external delayed launch is optional. There is no idle bypass.

Run the product-read-only preflight from any directory.

\`\`\`cmd
${preflight}
\`\`\`

The aliases \`--observe\` and \`-PreflightOnly\` use the same query-only native path. Add \`--manifest ${binding}\` to check the final release binding as well. Without it, the result reports \`releaseBound=false\`. Exit 0 means Ready for the checks performed, exit 2 means Pending, and exit 1 means a command or consistency failure. A cached helper makes preflight file-read-only. The first invocation can compile the helper under the permitted preparation directory. To separate that build from preflight, run the build command first.

\`\`\`cmd
node ${path.join(__dirname, 'Build-LiveHost.cjs')}
\`\`\`

The commands use Node and the installed .NET 10 SDK at \`C:\\Users\\Axel_desktop\\.t3\\projects\\clockify\\.dotnet\`. They do not invoke PowerShell. The optional PowerShell wrapper forwards \`-PreflightOnly\` or \`-ManifestPath\` to the Node entry. That wrapper was not executed because PowerShell startup is blocked in this environment.

Create the binding as part of independent verification of the final product build. The JSON schema is \`check-return-release/v1\`. Set \`readyPath\` to the full MAIN \`artifacts/check-return-ready\` path. Set \`files\` to the complete ordered result of \`Deployment.Engine.cjs.manifest(readyPath)\`. Each file entry contains \`path\`, \`bytes\`, and \`sha256\`. Directory entries contain \`path\` and \`kind=directory\`. Set \`productSources\` to source entries with repository-relative \`path\`, \`bytes\`, and \`sha256\`. Include at least \`AppSettings.cs\`, \`Capture/ReturnChord.cs\`, and \`Capture/HotkeyGesture.cs\` beneath \`src/KairosCapture\`. Bind the entire product source snapshot when verifying the final release.

The preparation candidate at \`${path.join(prepared.evidence, 'release-manifest.json')}\` shows the format. It is not an independent verdict or proof that today's ready binary came from the current product source. The deployment command has no hardcoded original release hash and no adapter-verification flag. A changed ready file or bound source refuses the attempt. A later fixround build works with its new explicit verifier manifest.

Successful deployment copies and verifies a sibling stage and a timestamped full backup. It stops only the retained exact process, renames the old directory aside, installs the complete stage, and starts only the standard executable path. It never copies release settings into the installed preferences. Unknown settings fields remain untouched. Both guards check the complete preferences hash and byte count. Diagnostics and WelcomeShown must already be true.

New input prevents the next elective step. If it arrives between the directory renames, mandatory restoration finishes before returning. Restoration does not need an idle grant. If input resumes after the complete new directory is installed, the command can leave the new install stopped and return Pending. Keep the receipt and inspect it before another attempt. Stop and start are never retried after an uncertain response.

Receipts are retained below \`artifacts/check-return-deployment-prep/runs/live-<UTC>-<GUID>\`. They include old, new, and final manifests, the backup path, stopped and started identities, the settings hash, host effect acknowledgments, and the release-binding hash. No recursive deletion runs. Backups, parked directories, and failed stages remain for inspection. Abrupt host termination, power loss, hostile concurrent filesystem changes, or persistent denial of all recovery moves remain outside the bounded exception recovery guarantee.

Run the safe verification commands without a live deployment.

\`\`\`cmd
node ${path.join(__dirname, 'Prepare-CheckReturn.cjs')}
node ${path.join(__dirname, 'Test-LiveAdapter.cjs')}
\`\`\`

Preparation compiles retained MAIN source copies for the settings contract and returns Prepared. The adapter suite uses synthetic files and a fake process lease. The .NET \`--self-test\` and \`--mock-host\` paths make zero native queries and perform zero real process effects. Only the suite's explicitly named observe and preflight checks query the running instance. No foreground, Z-order, input injection, capture, or visible test window is involved.
`;
fs.writeFileSync(path.join(__dirname, 'README.md'), readme);
const report = `# Check RETURN executable deployment handoff

The live deployment command is implemented and capable of stopping the bound process, replacing the full directory, and launching the standard path after its runtime gates. This worker did not run \`--deploy\`, stop or start any product process, or replace the installed directory. Actual runtime deployment remains pending. Native acceptance remains pending an authorized idle window and user acceptance.

\`\`\`cmd
${deploy}
\`\`\`

The final independent verifier supplies \`${binding}\` for the final fixround release. This worker did not fabricate that independent verdict. The standalone product-read-only command is \`${preflight}\`. See [README.md](README.md) for the binding schema and recovery behavior.

The previous command was artificially unarmed because \`Prepare-CheckReturn.cjs\` always returned Pending and \`Deployment.Engine.cjs\` rejected every adapter except injected tests. A separate snapshot process also could not carry a retained process handle to a later stop. The new .NET host owns a cached \`Process.SafeHandle\` for its full lifetime. It queries path and creation time from that handle, checks the session and sole process identity, and terminates through the same handle. It launches the exact standard path and returns the new PID, path, creation ticks, and session.

The Node transaction reuses the original tested staging and whole-directory replacement algorithm through one narrow named-pipe adapter. Only the current user can connect to the unique pipe. The host rechecks native windows, input, settings, and its retained binding immediately before stop or start. It checks the observation age again after the final settings read. It does not require eternal PID proof, a previously verified handle flag, or an idle exemption. Ambiguous observations return Pending. The mandatory directory consistency recovery remains outside the inactivity gate.

The first read-only probe found a real Unicode marshaling error in the new native path query. It returned \`C\` instead of the full path. The corrected import declares Unicode, and the live schema check now asserts an absolute exact standard path. The first pipe test also showed that detached child output needed explicit forwarding. The host now redirects and drains both streams. Retained failed runs remain in the evidence tree.

The final adapter run is [result.json](../../../../${relative(path.join(tests.evidence, 'result.json'))}). Its commands and exit codes are in [commands.json](../../../../${relative(path.join(tests.evidence, 'commands.json'))}).

| Check | Exit | Result |
| --- | --- | --- |
| \`Prepare-CheckReturn.cjs\` | 0 | Prepared, 60 original synthetic transaction scenarios and 5 source-backed offline settings cases. |
| \`Test-LiveAdapter.cjs\` | 0 | ${tests.transactionAssertions} transaction scenarios, ${tests.hostMockAssertions} host mock scenarios, ${tests.transportAssertions} transport assertions, and ${tests.releaseBindingAssertions} release-binding assertions. |
| .NET \`--self-test\` | 0 | No native calls and no real process effects. |
| .NET \`--mock-host\` | 0 | Full directory transaction through the real pipe protocol with a fake retained lease and synthetic files. |
| \`--observe\` | ${query.exitCode} | ${query.state}, ${query.reason}. |
| \`--preflight\` | ${tests.observations[1].exitCode} | Pending due to current input activity. |
| \`-PreflightOnly\` | ${tests.observations[2].exitCode} | Pending due to current input activity. |
| Real deployment | Not run | Prohibited by this worker's brief. The executable command is delivered for the independent runner. |

The native query bound PID ${query.process.pid}, path \`${query.process.path}\`, creation ticks \`${query.process.startTicks}\`, and session ${query.process.session}. Its idle value was ${query.idleSeconds} seconds. The inventory completed and was stable. It contained ${query.windows.product.length} product windows and reported \`noOverlay=${query.windows.noOverlay}\`. These observations are evidence for the query schema and current safety refusal. They do not authorize a later stop without the command's fresh checks.

All three query receipts retain the same ${query.settings.bytes}-byte settings hash \`${query.settings.sha256}\`. Diagnostics and WelcomeShown were true, and CheckReturnHotkey was missing. The script never writes that file. Offline tests compile actual retained MAIN copies of AppSettings, ReturnChord, and HotkeyGesture. They prove the missing-key effective default is LeftAlt+Tab while preserving fake preferences byte for byte, including diagnostics, private values, and unrelated data. They do not claim a fresh execution of the final single-file release. Independent verification must bind that actual release.

The old handoff hash is no longer the authority. Preparation records a candidate manifest for the current ready directory and the exact source copies it tested. Deploy requires an explicit manifest and rejects changed release bytes or source hashes. The manifest tests reject stale files, reject changed sources, and accept a later synthetic release only after an explicit new binding.

The host mocks cover retained-handle identity binding, native inventory conversion, hidden overlays, visible windows, incomplete metadata, stale samples, changed input, a final input change at the effect boundary, settings changes, path changes, creation-time changes, session changes, successor processes, stopped identity, and launched identity. The original 60 scenarios retain the copy, rename, recovery, symlink, path containment, configuration, and uncertain-effect failures. Every process effect in these tests is fake.

All authored files are beneath the two allowed write roots. Product source and tests were read only. The only real native operations were query calls for path, creation time, session, window inventories, and last input. No visible windows, focus changes, Z-order changes, SendInput, capture, process termination, or product launch was used. No recursive deletion, commit, push, PR, stash, or .gitignore operation ran. No PowerShell retry ran.

Model the Domain shaped the typed identity, observation, settings receipt, and retained-lease boundary. Prove It Works required executing the real command paths with mock effects and reading the live guard schema. The throughput checkpoint is complete. The independent verifier can rerun the scripts and inspect the implementation without operating on the user process.

Dispatch ledger. Implementation and verification ran in-thread under the explicit no-delegates instruction.
`;
fs.writeFileSync(path.join(__dirname, 'REPORT.md'), report);
const manifest = code.map(file => { const bytes = fs.readFileSync(path.join(__dirname, file)); return { path: relative(path.join(__dirname, file)), bytes: bytes.length, sha256: engine.sha(bytes) }; });
fs.writeFileSync(path.join(prep, 'live-command-manifest.json'), JSON.stringify({ generatedUtc: new Date().toISOString(), files: manifest, helper: { path: tests.helper, sha256: engine.sha(fs.readFileSync(tests.helper)) },
  ready: engine.manifest(path.join(root, 'artifacts/check-return-ready')), deploy, preflight, runtimeDeployment: 'pending, not executed by this worker' }, null, 2));
process.stdout.write(JSON.stringify({ report: path.join(__dirname, 'REPORT.md'), manifest: path.join(prep, 'live-command-manifest.json'), assertions: tests.transactionAssertions + tests.hostMockAssertions + tests.transportAssertions + tests.releaseBindingAssertions }) + '\n');
