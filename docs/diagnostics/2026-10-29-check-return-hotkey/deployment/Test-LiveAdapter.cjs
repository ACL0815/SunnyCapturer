'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const { spawnSync } = require('node:child_process');
const engine = require('./Deployment.Engine.cjs');
const { build, root } = require('./Build-LiveHost.cjs');
const { rpc, runHost } = require('./Deploy-CheckReturn.cjs');
const { candidate, freezeBinding } = require('./Release.Binding.cjs');
function bridge(file) {
  const config = JSON.parse(fs.readFileSync(file));
  const sample = rpc(config, { method: 'observe' });
  engine.gate(sample, null, config.exe);
  assert.throws(() => rpc(config, { method: 'stop', identity: { ...sample.process, startTicks: '222222222' } }), /Pending stop identity mismatch/);
  assert.throws(() => rpc(config, { method: 'start', path: config.exe + '.other', files: [] }), /Pending start identity mismatch/);
  let effectQueries = 0;
  const adapter = { kind: 'retained-live', observe: () => rpc(config, { method: 'observe' }),
    stopExact: identity => { const result = rpc(config, { method: 'stop', identity }); if (config.uncertainStop) throw Error('Live adapter response uncertain. No retry.'); return result; },
    effects: () => { effectQueries++; return rpc(config, { method: 'effects' }); },
    startExact: (path, files) => rpc(config, { method: 'start', path, files }) };
  const frozen = freezeBinding(config.manifest, config.root, config.ready);
  const transaction = engine.runTransaction({ root: config.root, target: config.target, ready: config.ready, adapter, frozen });
  assert.equal(transaction.state, config.uncertainStop ? 'Failed' : 'Deployed');
  assert.deepEqual(transaction.stoppedIdentity, sample.process);
  const started = transaction.startedIdentity;
  assert.equal(started.pid, 42); assert.equal(started.path, config.exe); assert.equal(started.startTicks, '123456790');
  assert.equal(transaction.standardComplete, true); assert.equal(transaction.install, config.uncertainStop ? 'old' : 'new');
  assert.equal(effectQueries, config.uncertainStop ? 1 : 0);
  assert.equal(transaction.startAttempted, true); assert.equal(transaction.stopStatus, 'confirmed-stopped');
  process.stdout.write(JSON.stringify({ status: 'pass', assertions: 11, nativeCalls: 0, realProcessEffects: 0, transport: 'current-user-only named pipe', transaction }) + '\n');
}
async function runTests() {
  const directory = path.join(root, 'artifacts/check-return-deployment-prep/verification/live-' + new Date().toISOString().replace(/[:.]/g, '-') + '-' + process.pid);
  engine.requireSafePath(path.join(root, 'artifacts'), directory); fs.mkdirSync(directory, { recursive: true });
  const commands = [];
  function run(name, executable, args, env) {
    const value = spawnSync(executable, args, { windowsHide: true, encoding: 'utf8', timeout: 45000, maxBuffer: 4 * 1024 * 1024, env });
    fs.writeFileSync(path.join(directory, name + '.stdout.txt'), value.stdout || '');
    fs.writeFileSync(path.join(directory, name + '.stderr.txt'), value.stderr || '');
    commands.push({ name, executable, args, exitCode: value.status, error: value.error?.message || null });
    fs.writeFileSync(path.join(directory, 'commands.json'), JSON.stringify(commands, null, 2));
    assert.equal(value.error, undefined); return value;
  }
  const tests = require('./Test-Deployment.cjs').runTests(path.join(directory, 'synthetic'));
  fs.writeFileSync(path.join(directory, 'transaction-tests.json'), JSON.stringify(tests, null, 2));
  const bindings = require('./Test-ReleaseBinding.cjs').runTests(path.join(directory, 'binding-fixtures'));
  fs.writeFileSync(path.join(directory, 'binding-tests.json'), JSON.stringify(bindings, null, 2));
  const helper = build();
  fs.mkdirSync(path.join(directory, 'installation-proof'));
  fs.symlinkSync(path.join(directory, 'installation-proof'), path.join(directory, 'proof-junction'), 'junction');
  const selftest = run('host-self-test', helper.dotnet, [helper.dll, '--self-test', path.join(directory, 'installation-proof')], helper.env);
  assert.equal(selftest.status, 0);
  const tested = JSON.parse(selftest.stdout); assert.equal(tested.nativeCalls, 0); assert.equal(tested.processEffects, 0);
  let transportAssertions = 0;
  for (const uncertainStop of [false, true]) {
  const file = path.join(directory, 'mock-host-' + uncertainStop + '.json');
  const synthetic = path.join(directory, 'bridge-fixture-' + uncertainStop);
  const target = path.join(synthetic, 'KairosCapture-win-x64'), ready = path.join(synthetic, 'ready');
  fs.mkdirSync(target, { recursive: true }); fs.mkdirSync(ready);
  fs.writeFileSync(path.join(target, 'KairosCapture.exe'), 'synthetic-old');
  fs.writeFileSync(path.join(ready, 'KairosCapture.exe'), 'synthetic-new');
  fs.mkdirSync(path.join(synthetic, 'src/KairosCapture'), { recursive: true });
  fs.writeFileSync(path.join(synthetic, 'src/KairosCapture/Product.cs'), 'synthetic-source');
  const matrixPath = path.join(synthetic, 'matrix.json'); fs.writeFileSync(matrixPath, '{"synthetic":true,"status":"PASS"}');
  const manifest = path.join(synthetic, 'final.json');
  fs.writeFileSync(manifest, JSON.stringify({ ...candidate(synthetic, ready), schema: 'check-return-final-release/v2', preparationOnly: false,
    verifierReceipt: { kind: 'independent-final-verifier', status: 'PASS', verifier: 'synthetic-only', verifiedUtc: new Date().toISOString(),
      matrixPath, matrixSha256: engine.sha(fs.readFileSync(matrixPath)) } }));
  const config = { exe: path.join(target, 'KairosCapture.exe'), root: synthetic, target, ready, settings: path.join(synthetic, 'fake-settings.json'),
    pipe: 'check-return-test-' + crypto.randomUUID(), node: process.execPath, worker: __filename, config: file, dotnet: helper.dotnet, helper: helper.dll, manifest, uncertainStop };
  fs.writeFileSync(file, JSON.stringify(config, null, 2));
  const transport = run('mock-pipe-adapter-' + uncertainStop, helper.dotnet, [helper.dll, '--mock-host', file], helper.env);
  assert.equal(transport.status, 0); const transported = JSON.parse(transport.stdout); assert.equal(transported.realProcessEffects, 0);
  transportAssertions += transported.assertions;
  }
  const owned = await require('./Test-OwnedLaunch.cjs').runTests(directory, helper, runHost, commands);
  fs.writeFileSync(path.join(directory, 'commands.json'), JSON.stringify(commands, null, 2));
  const result = { status: 'pass', transactionAssertions: tests.assertions, hostMockAssertions: tested.assertions, transportAssertions, releaseBindingAssertions: bindings.assertions,
    ownedLaunchAssertions: owned.assertions, owned, productProcessEffects: 0, nativeUserQueries: 0, helper: helper.dll, evidence: directory };
  fs.writeFileSync(path.join(directory, 'result.json'), JSON.stringify(result, null, 2));
  fs.writeFileSync(path.join(root, 'artifacts/check-return-deployment-prep/latest-live-tests.json'), JSON.stringify(result, null, 2));
  process.stdout.write(JSON.stringify(result, null, 2) + '\n');
}
try { if (process.argv[2] === '--bridge') bridge(process.argv[3]); else { assert.equal(process.argv.length, 2); runTests().catch(error => { process.stderr.write(error.stack + '\n'); process.exitCode = 1; }); } }
catch (error) { process.stderr.write(error.stack + '\n'); process.exitCode = 1; }
