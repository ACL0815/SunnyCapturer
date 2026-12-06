'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { spawnSync } = require('node:child_process');
const engine = require('../deployment/Deployment.Engine.cjs');
const { buildInputs } = require('../deployment/Release.Binding.cjs');
const { build, root } = require('../deployment/Build-LiveHost.cjs');
const prep = path.join(root, 'artifacts/check-return-deployment-prep');
const code = path.resolve(__dirname, '../deployment');
const evidence = path.join(prep, 'fix-r2-final-' + new Date().toISOString().replace(/[:.]/g, '-') + '-' + process.pid);
fs.mkdirSync(evidence, { recursive: true });
const commands = [];
const write = (name, value) => fs.writeFileSync(path.join(evidence, name), JSON.stringify(value, null, 2) + '\n');
function run(name, args, expected = [0]) {
  const result = spawnSync(process.execPath, args, { cwd: root, windowsHide: true, encoding: 'utf8', timeout: 60000, maxBuffer: 8 * 1024 * 1024 });
  const stdout = path.join(evidence, name + '.stdout.txt'), stderr = path.join(evidence, name + '.stderr.txt');
  fs.writeFileSync(stdout, result.stdout || ''); fs.writeFileSync(stderr, result.stderr || '');
  commands.push({ name, executable: process.execPath, args, cwd: root, shell: 'cmd.exe', login: false,
    exitCode: result.status, expected, error: result.error?.message || null, stdout, stderr });
  write('commands.json', commands);
  assert.equal(result.error, undefined, name); assert.ok(expected.includes(result.status), name + ' exit ' + result.status + ' ' + result.stderr);
  return result;
}
try {
  const before = buildInputs(root); write('product-inputs-before.json', before);
  for (const directory of [code, __dirname]) for (const name of fs.readdirSync(directory).filter(file => file.endsWith('.cjs')).sort())
    run('syntax-' + path.basename(directory) + '-' + name, ['--check', path.join(directory, name)]);
  JSON.parse(fs.readFileSync(path.join(code, 'release-binding.schema.json')));
  run('reproduce-before-candidate-acceptance', [path.join(__dirname, 'Reproduce.cjs')]);
  const integrated = JSON.parse(run('integrated-synthetic', [path.join(code, 'Test-LiveAdapter.cjs')]).stdout);
  assert.equal(integrated.productProcessEffects, 0); assert.equal(integrated.nativeUserQueries, 0);
  const prepared = JSON.parse(run('offline-preparation', [path.join(code, 'Prepare-CheckReturn.cjs')]).stdout);
  assert.equal(prepared.state, 'Prepared'); assert.equal(prepared.releaseFormat, 'framework-dependent single-file EXE plus PDB');
  assert.equal(prepared.userSettingsReadOrWritten, false);
  run('write-current-docs', [path.join(__dirname, 'Write-Docs.cjs')]);
  const candidateResult = JSON.parse(run('candidate-helper', [path.join(code, 'Build-ReleaseCandidate.cjs')]).stdout);
  assert.equal(candidateResult.deploymentAuthorized, false);
  const rejected = run('candidate-cli-rejection', [path.join(code, 'Deploy-CheckReturn.cjs'), '--preflight', '--manifest', candidateResult.path], [2]);
  assert.match(rejected.stdout, /preparation candidates cannot deploy/);
  const missing = run('missing-manifest-cli', [path.join(code, 'Deploy-CheckReturn.cjs'), '--preflight', '--manifest', path.join(evidence, 'absent-final.json')], [2]);
  assert.equal(JSON.parse(missing.stdout).state, 'Pending');
  const observed = run('read-only-preflight', [path.join(code, 'Deploy-CheckReturn.cjs'), '--preflight'], [0, 2]);
  const query = JSON.parse(observed.stdout); assert.equal(query.readOnly, true); assert.equal(query.processEffects, 0);
  const helper = build();
  const compilation = JSON.parse(fs.readFileSync(path.join(helper.directory, 'build.json')));
  assert.equal(compilation.compilerExit, 0); assert.equal(compilation.compiler.warningsAsErrors, true);
  assert.equal(fs.readFileSync(compilation.compiler.stdout, 'utf8'), ''); assert.equal(fs.readFileSync(compilation.compiler.stderr, 'utf8'), '');
  const fileEntries = fs.readdirSync(code).sort().map(name => {
    const file = path.join(code, name), bytes = fs.readFileSync(file);
    return { path: path.relative(root, file).replaceAll('\\', '/'), bytes: bytes.length, sha256: engine.sha(bytes) };
  });
  fs.writeFileSync(path.join(prep, 'live-command-manifest.json'), JSON.stringify({ files: fileEntries,
    helper: { path: helper.dll, sha256: engine.sha(fs.readFileSync(helper.dll)), compiler: compilation.compiler } }, null, 2) + '\n');
  const handoff = JSON.parse(run('verify-final-handoff', [path.join(code, 'Verify-LiveHandoff.cjs')]).stdout);
  assert.equal(handoff.status, 'pass');
  const after = buildInputs(root); write('product-inputs-after.json', after);
  assert.deepEqual(after, before, 'Product and build-input files changed during final verification');
  const result = { status: 'pass', combinedFixRound: 2, maxFixRounds: 3, evidence, commands: path.join(evidence, 'commands.json'),
    integrated, prepared, candidate: candidateResult, preflight: { exitCode: observed.status, ...query }, compiler: compilation,
    productInputInventorySha256: engine.sha(JSON.stringify(after)), productInputsStableDuringVerification: true,
    actualDeployExecuted: false, productProcessEffects: 0, nativeUserInputTests: 'pending (idle window), pending user acceptance',
    independentFinalProductVerification: 'pending', finalReleaseBindingProduced: false, delegates: 'none, explicit user constraint' };
  write('result.json', result);
  fs.writeFileSync(path.join(__dirname, 'verification.json'), JSON.stringify(result, null, 2) + '\n');
  console.log(JSON.stringify({ status: result.status, evidence, commands: result.commands, transactionScenarios: integrated.transactionAssertions,
    bindingScenarios: integrated.releaseBindingAssertions, hostScenarios: integrated.hostMockAssertions, transportAssertions: integrated.transportAssertions,
    ownedLaunchScenarios: integrated.ownedLaunchAssertions, compilerWarnings: 0, compilerErrors: 0, preflightExit: observed.status, deployExecuted: false }, null, 2));
} catch (error) {
  write('failure.json', { error: error.stack, commands: path.join(evidence, 'commands.json') });
  console.error(error.stack); process.exitCode = 1;
}
