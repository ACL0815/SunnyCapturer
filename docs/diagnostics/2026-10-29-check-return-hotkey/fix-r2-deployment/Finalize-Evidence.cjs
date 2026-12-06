'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { spawnSync } = require('node:child_process');
const engine = require('../deployment/Deployment.Engine.cjs');
const { root, build } = require('../deployment/Build-LiveHost.cjs');
const code = path.resolve(__dirname, '../deployment'), prep = path.join(root, 'artifacts/check-return-deployment-prep');
const verification = JSON.parse(fs.readFileSync(path.join(__dirname, 'verification.json')));
assert.equal(verification.status, 'pass');
const commands = [];
function run(name, file) {
  const value = spawnSync(process.execPath, [file], { cwd: root, windowsHide: true, encoding: 'utf8', timeout: 15000, maxBuffer: 8 * 1024 * 1024 });
  const stdout = path.join(__dirname, name + '.stdout.txt'), stderr = path.join(__dirname, name + '.stderr.txt');
  fs.writeFileSync(stdout, value.stdout || ''); fs.writeFileSync(stderr, value.stderr || '');
  commands.push({ name, executable: process.execPath, args: [file], cwd: root, shell: 'cmd.exe', login: false, exitCode: value.status,
    error: value.error?.message || null, stdout, stderr });
  fs.writeFileSync(path.join(__dirname, 'finalization-commands.json'), JSON.stringify(commands, null, 2) + '\n');
  assert.equal(value.error, undefined); assert.equal(value.status, 0, value.stderr);
  return value;
}
run('final-documents', path.join(__dirname, 'Write-Docs.cjs'));
const fileEntry = file => { const bytes = fs.readFileSync(file); return { path: path.relative(root, file).replaceAll('\\', '/'), bytes: bytes.length, sha256: engine.sha(bytes) }; };
const helper = build(), compilation = JSON.parse(fs.readFileSync(path.join(helper.directory, 'build.json')));
fs.writeFileSync(path.join(prep, 'live-command-manifest.json'), JSON.stringify({ files: fs.readdirSync(code).sort().map(name => fileEntry(path.join(code, name))),
  helper: { path: helper.dll, sha256: engine.sha(fs.readFileSync(helper.dll)), compiler: compilation.compiler } }, null, 2) + '\n');
run('final-handoff-hashes', path.join(code, 'Verify-LiveHandoff.cjs'));

function difference(oldText, newText) {
  const split = text => text === '' ? [] : text.replaceAll('\r\n', '\n').replace(/\n$/, '').split('\n');
  const a = split(oldText), b = split(newText), grid = Array.from({ length: a.length + 1 }, () => new Uint32Array(b.length + 1));
  for (let i = a.length - 1; i >= 0; i--) for (let j = b.length - 1; j >= 0; j--)
    grid[i][j] = a[i] === b[j] ? 1 + grid[i + 1][j + 1] : Math.max(grid[i + 1][j], grid[i][j + 1]);
  let i = 0, j = 0; const operations = [];
  while (i < a.length || j < b.length) {
    if (i < a.length && j < b.length && a[i] === b[j]) { operations.push({ kind: ' ', text: a[i++] }); j++; }
    else if (i < a.length && (j === b.length || grid[i + 1][j] >= grid[i][j + 1])) operations.push({ kind: '-', text: a[i++] });
    else operations.push({ kind: '+', text: b[j++] });
  }
  const changed = operations.map((item, index) => item.kind === ' ' ? -1 : index).filter(index => index >= 0), chunks = [];
  for (const index of changed) {
    const start = Math.max(0, index - 3), end = Math.min(operations.length, index + 4);
    if (chunks.length && chunks.at(-1).end >= start) chunks.at(-1).end = end; else chunks.push({ start, end });
  }
  return chunks.map(({ start, end }) => {
    const prefix = operations.slice(0, start), items = operations.slice(start, end);
    const oldStart = prefix.filter(item => item.kind !== '+').length, newStart = prefix.filter(item => item.kind !== '-').length;
    const oldCount = items.filter(item => item.kind !== '+').length, newCount = items.filter(item => item.kind !== '-').length;
    return '@@ -' + (oldCount ? oldStart + 1 : oldStart) + ',' + oldCount + ' +' + (newCount ? newStart + 1 : newStart) + ',' + newCount + ' @@\n' +
      items.map(item => item.kind + item.text).join('\n') + '\n';
  }).join('');
}
const before = path.join(__dirname, 'before'), changes = [];
for (const entry of JSON.parse(fs.readFileSync(path.join(__dirname, 'before-manifest.json')))) {
  const bytes = fs.readFileSync(path.join(before, entry.path)); assert.equal(bytes.length, entry.bytes); assert.equal(engine.sha(bytes), entry.sha256);
}
let patch = '';
for (const name of [...new Set([...fs.readdirSync(before), ...fs.readdirSync(code)])].sort()) {
  const oldFile = path.join(before, name), newFile = path.join(code, name);
  const oldBytes = fs.existsSync(oldFile) ? fs.readFileSync(oldFile) : null, newBytes = fs.existsSync(newFile) ? fs.readFileSync(newFile) : null;
  if (oldBytes && newBytes && oldBytes.equals(newBytes)) continue;
  const relative = path.relative(root, newFile).replaceAll('\\', '/');
  patch += 'diff --git a/' + relative + ' b/' + relative + '\n--- ' + (oldBytes ? 'a/' + relative : '/dev/null') + '\n+++ ' + (newBytes ? 'b/' + relative : '/dev/null') + '\n' +
    difference(oldBytes?.toString('utf8') || '', newBytes?.toString('utf8') || '');
  changes.push({ path: relative, beforeSha256: oldBytes ? engine.sha(oldBytes) : null, afterSha256: newBytes ? engine.sha(newBytes) : null,
    beforeBytes: oldBytes?.length || 0, afterBytes: newBytes?.length || 0 });
}
fs.writeFileSync(path.join(__dirname, 'FIXDIFF.patch'), patch);
fs.writeFileSync(path.join(__dirname, 'changed-files.json'), JSON.stringify(changes, null, 2) + '\n');
fs.writeFileSync(path.join(__dirname, 'iteration-history.json'), JSON.stringify({ scope: 'This combined fix round only. Earlier completed rounds are unchanged.',
  command: { executable: process.execPath, args: [path.join(code, 'Test-LiveAdapter.cjs')], shell: 'cmd.exe', login: false },
  attempts: [
    { exitCode: 1, result: 'A pre-stop observation-count expectation included a nonexistent sixth observation. Corrected to the actual five observations.' },
    { exitCode: 1, result: 'Owned launch test wrongly assumed null standard-handle values. Preserved failure evidence and checked actual file types plus successful captured-pipe return while child alive.' },
    { exitCode: 1, result: 'The same raw-handle assumption persisted with explicit STARTF_USESTDHANDLES. Replaced it with observable no-file/no-pipe checks.' },
    { exitCode: 0, result: 'First integrated pass covered 67 transaction, 21 C# mock, 22 transport, 35 binding, and 3 owned-launch scenarios.' },
    { exitCode: 1, result: 'Managed symbolic-link creation lacked privilege. Node creates an owned junction fixture, and the same .NET verifier must reject it.' },
    { exitCode: 0, result: '69 transaction, 22 C# mock, 22 transport, 35 binding, and 3 owned-launch scenarios passed after reserve and installation-proof checks.' },
    { exitCode: 0, result: 'Final consolidated audit passed, including Unicode environment and space-containing argument paths.', evidence: verification.evidence }
  ],
  initialShellQuoting: { failedCommands: 2, exitCode: 1, result: 'Two Node -e read/snapshot commands failed at parsing before file operations. Replaced by retained script files.' },
  liveDeploymentAttempts: 0, productStopOrStartAttempts: 0 }, null, 2) + '\n');
const operationReport = `# Operational fix round 2 result\n\nThe combined operational correction is complete for worker review. Final product verification and deployment remain pending.\n\nThe final audit passed with 69 transaction scenarios, 35 binding scenarios, 22 C# mock scenarios, 22 pipe transport assertions, and three owned-launch scenarios. Offline preparation passed five settings cases. C# compilation used warnings as errors and emitted zero warnings or errors. The read-only preflight exited ${verification.preflight.exitCode}, reported ${verification.preflight.state}, and performed zero product process effects. A Ready query is not final release authorization.\n\nThe implementation requires a final independent PASS receipt with an existing matrix and hash, freezes the initial manifest bytes/hash, binds the full source and build-config inventory, recovers complete old or verified new files after confirmed stop, and makes one mandatory restart attempt without an input gate. Stop acknowledgement uncertainty triggers one read-only Effects query. The user launch has explicit native no-inheritance and a clean environment. Missing manifests are Pending. Framework-dependent packaging is documented accurately.\n\nThe old PowerShell transaction is retired. Legacy guard commands forward to the canonical synthetic Node suite. No product source, product test source, user settings, foreground, input, or Z-order changed. No --deploy, product stop/start, commit, push, PR, stash, or .gitignore action ran.\n\n[Verification](verification.json) links exact commands, exits, compiler inputs, product input hashes, preflight receipt, and synthetic evidence. [Finalization commands](finalization-commands.json) cover final document and hash checks. [FIXDIFF](FIXDIFF.patch) is against the retained current-at-assignment deployment snapshot. [Changed files](changed-files.json) records before and after byte counts and hashes. [File hashes](file-hashes.json) covers every regular file under deployment, this fix-round directory, and deployment preparation artifacts. It records reparse links without following them and excludes its own bytes to avoid self-reference.\n\nModel the Domain shaped the immutable release value and confirmed-stopped state. Prove It Works required the actual native owned-child launch and pipe adapter. All steps ran in-thread under the explicit no-delegates instruction. Independent review is the parent runner's responsibility.\n`;
fs.writeFileSync(path.join(__dirname, 'operation-report.md'), operationReport);
const files = [];
function inventory(directory) {
  for (const name of fs.readdirSync(directory).sort()) {
    const file = path.join(directory, name);
    if (file === path.join(__dirname, 'file-hashes.json')) continue;
    const stat = fs.lstatSync(file);
    if (stat.isSymbolicLink()) files.push({ path: path.relative(root, file).replaceAll('\\', '/'), kind: 'reparse', target: fs.readlinkSync(file) });
    else if (stat.isDirectory()) inventory(file);
    else if (stat.isFile()) files.push(fileEntry(file));
    else throw Error('Unsupported evidence entry ' + file);
  }
}
for (const directory of [code, __dirname, prep]) inventory(directory);
const hashes = { schema: 'check-return-fix-r2-file-hashes/v1', generatedUtc: new Date().toISOString(),
  scope: [code, __dirname, prep], exclusion: 'file-hashes.json excludes itself', count: files.length, files };
fs.writeFileSync(path.join(__dirname, 'file-hashes.json'), JSON.stringify(hashes, null, 2) + '\n');
for (const entry of files.filter(item => item.sha256)) {
  const bytes = fs.readFileSync(path.join(root, entry.path)); assert.equal(bytes.length, entry.bytes); assert.equal(engine.sha(bytes), entry.sha256);
}
console.log(JSON.stringify({ state: 'WorkerVerified', changedDeploymentFiles: changes.length, completeHashEntries: files.length,
  fixdiff: path.join(__dirname, 'FIXDIFF.patch'), hashes: path.join(__dirname, 'file-hashes.json'), report: path.join(__dirname, 'operation-report.md'),
  productDeployment: 'not run', independentFinalProductVerification: 'pending' }, null, 2));
