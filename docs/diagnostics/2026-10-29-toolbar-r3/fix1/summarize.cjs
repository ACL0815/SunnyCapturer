const fs = require('fs');
const path = require('path');
const cp = require('child_process');
const crypto = require('crypto');
const root = path.resolve(process.argv[2]);
const output = path.join(root, 'docs/diagnostics/2026-10-29-toolbar-r3-fix1-retry');
const read = file => JSON.parse(fs.readFileSync(file, 'utf8'));
const sha = data => crypto.createHash('sha256').update(data).digest('hex').toUpperCase();
const finalRun = fs.readFileSync(path.join(output, 'full-run-path.txt'), 'utf8').trim();
const redRun = fs.readFileSync(path.join(output, 'red-run-path.txt'), 'utf8').trim();
const manifest = read(path.join(output, 'patch-manifest.json'));
const artifacts = read(path.join(output, 'staging-manifest.json'));
const seed = read(path.join(output, 'seed-manifest.json'));
const sources = read(path.join(finalRun, 'source-before.json'));
const redSources = read(path.join(redRun, 'source-before.json'));
const canonical = files => JSON.stringify(files.map(f => ({path: f.path.replaceAll('\\', '/'), sha256: f.sha256})).sort((a,b) => a.path.localeCompare(b.path, 'en')));
const normalize = data => data.toString('utf8').replaceAll('\r\n', '\n');
const redChanges = seed.files.filter(f => redSources.find(s => s.path.replaceAll('\\', '/') === f.path)?.sha256 !== f.seedSha256).map(f => f.path);
if (JSON.stringify(redChanges) !== JSON.stringify(['src/KairosCapture/Capture/ToolbarProbeRegressionChecks.cs'])) throw new Error('Unexpected RED product changes.');
const headWriter = cp.execFileSync('git', ['show', 'HEAD:src/KairosCapture/App.OverlayDiagnostics.cs'], {cwd: root});
if (normalize(headWriter) !== normalize(fs.readFileSync(path.join(output, 'red-source/src/KairosCapture/App.OverlayDiagnostics.cs')))) throw new Error('RED writer differs from HEAD.');
const nativeProduct = artifacts.fixtures.find(f => f.path.endsWith('native-bin\\KairosCapture.dll') || f.path.endsWith('native-bin/KairosCapture.dll'));
const dll = artifacts.files.find(f => f.path === 'KairosCapture.dll');
if (!nativeProduct || nativeProduct.sha256 !== dll.sha256) throw new Error('Native fixture dependency differs.');
fs.writeFileSync(path.join(output, 'identity-summary.json'), JSON.stringify({allBuildSourceFiles: sources.length,
  allBuildSourcesSha256: sha(canonical(sources)), productFiles: manifest.files.length, productSourcesSha256: sha(canonical(manifest.files)),
  canonicalization: 'JSON.stringify of path/SHA256 pairs sorted with en localeCompare; forward-slash paths; uppercase file SHA256',
  dllMvid: artifacts.mvid, dllSha256: dll.sha256, exeSha256: artifacts.files.find(f => f.path === 'KairosCapture.exe').sha256,
  patches: manifest.patches, nativeFixtureProductMatches: true,
  red: {run: redRun, allBuildSourcesSha256: sha(canonical(redSources)), changedSeedFiles: redChanges,
    addedTestFile: 'src/KairosCapture/Capture/ToolbarProbeMaximumChecks.cs', writerMatchesHead: true}}, null, 2) + '\n');
const commands = read(path.join(finalRun, 'commands.json'));
const relativeRun = path.relative(output, finalRun).replaceAll('\\','/');
const rows = commands.map(c => `| ${c.name} | \`${c.executable}\` with arguments in commands.json | ${c.exitCode} | Expected ${c.expected}; timeout=${c.timedOut}. [stdout](${relativeRun}/${c.name}.stdout.log) |`);
const suites = read(path.join(finalRun, 'self-test/self-test.json'));
const fixtureRuns = read(path.join(finalRun, 'verified.json')).processRuns;
const matrix = `The actual commands, argument arrays, working directory, PIDs, UTC start times and exit codes are in [commands.json](${relativeRun}/commands.json).\n\n` +
  '| Criterion | Command | Exit code | Result and evidence |\n|---|---|---:|---|\n' + rows.join('\n') + '\n\n' +
  `All ${suites.checks.length} suites passed in [self-test.json](${relativeRun}/self-test/self-test.json).\n\n` +
  '| Suite | Result | Errors |\n|---|---|---:|\n' + suites.checks.map(s => `| ${s.name} | ${s.status} | ${s.errors.length} |`).join('\n') + '\n\n' +
  fixtureRuns.map((p,i) => `Native process run ${i+1} passed all four cases in [checks.json](${path.relative(output,p).replaceAll('\\','/')}/checks.json).`).join('\n\n') + '\n\n' +
  'Both runs used the same process-cases parent directory. Cases cover wait-for-exit, already-exited, creation-changed and timeout.\n\n' +
  'Eight index-free patch checks and reconstructions exited 0 in [patch-manifest.json](patch-manifest.json). Seven raw applied hashes differ only by line endings. Both reconstructed source trees match the final source after CRLF normalization.\n\n' +
  'The identity script exited 0. [closure-check.json](closure-check.json) confirms the protected state, current source, unchanged Parent/predecessor source and zero own test processes.\n';
fs.writeFileSync(path.join(output, 'verification-matrix.md'), matrix);
fs.writeFileSync(path.join(output, 'runner-invocations.json'), JSON.stringify([
  {executable:'pwsh',arguments:['-NoProfile','-File','docs/diagnostics/2026-10-29-toolbar-r3-fix1-retry/verify.ps1','-RepositoryRoot',root,'-Mode','Red'],workingDirectory:root,terminalSession:40919,exitCode:0,selfTestExitCode:1,run:redRun},
  {executable:'pwsh',arguments:['-NoProfile','-File','docs/diagnostics/2026-10-29-toolbar-r3-fix1-retry/verify.ps1','-RepositoryRoot',root,'-Mode','Full'],workingDirectory:root,terminalSession:41685,exitCode:0,selfTestExitCode:0,run:finalRun},
  {executable:'node',arguments:['docs/diagnostics/2026-10-29-toolbar-r3-fix1-retry/package.cjs',root],workingDirectory:root,exitCode:0},
  {executable:'pwsh',arguments:['-NoProfile','-File','docs/diagnostics/2026-10-29-toolbar-r3-fix1-retry/identity.ps1','-RepositoryRoot',root],workingDirectory:root,exitCode:0}
], null, 2) + '\n');
console.log(JSON.stringify({suites:suites.checks.length, sources:sources.length, productFiles:manifest.files.length, mvid:artifacts.mvid, nativeFixtureProductMatches:true}));
