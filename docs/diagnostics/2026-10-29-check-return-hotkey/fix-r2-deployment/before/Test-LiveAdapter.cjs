'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const { spawnSync } = require('node:child_process');
const engine = require('./Deployment.Engine.cjs');
const { build, root } = require('./Build-LiveHost.cjs');
const { rpc, validateBinding } = require('./Deploy-CheckReturn.cjs');
function bridge(file) {
  const config = JSON.parse(fs.readFileSync(file));
  const sample = rpc(config, { method: 'observe' });
  engine.gate(sample, null, config.exe);
  assert.throws(() => rpc(config, { method: 'stop', identity: { ...sample.process, startTicks: '222222222' } }), /Pending stop identity mismatch/);
  assert.throws(() => rpc(config, { method: 'start', path: config.exe + '.other' }), /Pending start identity mismatch/);
  const adapter = { kind: 'retained-live', observe: () => rpc(config, { method: 'observe' }),
    stopExact: identity => rpc(config, { method: 'stop', identity }), startExact: path => rpc(config, { method: 'start', path }) };
  const transaction = engine.runTransaction({ root: config.root, target: config.target, ready: config.ready, adapter });
  assert.equal(transaction.state, 'Deployed');
  assert.deepEqual(transaction.stoppedIdentity, sample.process);
  const started = transaction.startedIdentity;
  assert.equal(started.pid, 42); assert.equal(started.path, config.exe); assert.equal(started.startTicks, '123456790');
  assert.equal(transaction.standardComplete, true); assert.equal(transaction.install, 'new');
  process.stdout.write(JSON.stringify({ status: 'pass', assertions: 8, nativeCalls: 0, realProcessEffects: 0, transport: 'current-user-only named pipe', transaction }) + '\n');
}
function runTests() {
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
  assert.equal(tests.assertions, 60); fs.writeFileSync(path.join(directory, 'transaction-tests.json'), JSON.stringify(tests, null, 2));
  const bindingRoot = path.join(directory, 'binding-fixture');
  const bindingRelease = path.join(bindingRoot, 'ready'); fs.mkdirSync(bindingRelease, { recursive: true });
  fs.writeFileSync(path.join(bindingRelease, 'KairosCapture.exe'), 'synthetic-release');
  const sources = ['src/KairosCapture/AppSettings.cs', 'src/KairosCapture/Capture/ReturnChord.cs', 'src/KairosCapture/Capture/HotkeyGesture.cs'];
  const productSources = sources.map(file => {
    const absolute = path.join(bindingRoot, file); fs.mkdirSync(path.dirname(absolute), { recursive: true }); fs.writeFileSync(absolute, 'synthetic-source');
    const bytes = fs.readFileSync(absolute); return { path: file, bytes: bytes.length, sha256: engine.sha(bytes) };
  });
  const bindingFile = path.join(bindingRoot, 'binding.json');
  const binding = { schema: 'check-return-release/v1', readyPath: bindingRelease, files: engine.manifest(bindingRelease), productSources };
  fs.writeFileSync(bindingFile, JSON.stringify(binding));
  assert.equal(validateBinding(bindingFile, bindingRoot, bindingRelease).sha256, engine.sha(fs.readFileSync(bindingFile)));
  fs.writeFileSync(path.join(bindingRelease, 'KairosCapture.exe'), 'synthetic-new-release');
  assert.throws(() => validateBinding(bindingFile, bindingRoot, bindingRelease), /release differs/);
  binding.files = engine.manifest(bindingRelease); fs.writeFileSync(bindingFile, JSON.stringify(binding));
  assert.ok(validateBinding(bindingFile, bindingRoot, bindingRelease), 'new explicit binding accepts a later fixround release');
  fs.writeFileSync(path.join(bindingRoot, sources[0]), 'changed-source');
  assert.throws(() => validateBinding(bindingFile, bindingRoot, bindingRelease), /source changed/);
  assert.throws(() => validateBinding(), /explicit --manifest/);
  const helper = build();
  const selftest = run('host-self-test', helper.dotnet, [helper.dll, '--self-test'], helper.env);
  assert.equal(selftest.status, 0);
  const tested = JSON.parse(selftest.stdout); assert.equal(tested.nativeCalls, 0); assert.equal(tested.processEffects, 0);
  const file = path.join(directory, 'mock-host.json');
  const synthetic = path.join(directory, 'bridge-fixture');
  const target = path.join(synthetic, 'KairosCapture-win-x64'), ready = path.join(synthetic, 'ready');
  fs.mkdirSync(target, { recursive: true }); fs.mkdirSync(ready);
  fs.writeFileSync(path.join(target, 'KairosCapture.exe'), 'synthetic-old');
  fs.writeFileSync(path.join(ready, 'KairosCapture.exe'), 'synthetic-new');
  const config = { exe: path.join(target, 'KairosCapture.exe'), root: synthetic, target, ready, settings: path.join(synthetic, 'fake-settings.json'),
    pipe: 'check-return-test-' + crypto.randomUUID(), node: process.execPath, worker: __filename, config: file, dotnet: helper.dotnet, helper: helper.dll };
  fs.writeFileSync(file, JSON.stringify(config, null, 2));
  const transport = run('mock-pipe-adapter', helper.dotnet, [helper.dll, '--mock-host', file], helper.env);
  assert.equal(transport.status, 0); const transported = JSON.parse(transport.stdout); assert.equal(transported.realProcessEffects, 0);
  const observations = [];
  for (const mode of ['--observe', '--preflight', '-PreflightOnly']) {
    const observed = run('query-' + mode.replaceAll('-', ''), process.execPath, [path.join(__dirname, 'Deploy-CheckReturn.cjs'), mode], process.env);
    assert.ok([0, 2].includes(observed.status));
    const value = JSON.parse(observed.stdout);
    assert.equal(value.readOnly, true); assert.equal(value.processEffects, 0);
    assert.ok(value.sample && value.sample.input && value.sample.windows && value.sample.settings);
    assert.ok(path.isAbsolute(value.sample.process.path), 'Native full path must be decoded as Unicode');
    assert.equal(typeof value.sample.process.startTicks, 'string');
    assert.equal(engine.equalPath(value.sample.process.path, path.join(root, 'artifacts/KairosCapture-win-x64/KairosCapture.exe')), true);
    observations.push({ mode, exitCode: observed.status, state: value.state, reason: value.reason, process: value.sample.process,
      idleSeconds: value.sample.input.idleSeconds, inputKnown: value.sample.input.known, settings: value.sample.settings,
      windows: { completed: value.sample.windows.completed, stable: value.sample.windows.stable, count: value.sample.windows.items.length,
        product: value.sample.windows.items.filter(w => w.pid === value.sample.process.pid), noOverlay: engine.noOverlay(value.sample.windows, value.sample.process) } });
  }
  const result = { status: 'pass', transactionAssertions: tests.assertions, hostMockAssertions: tested.assertions, transportAssertions: transported.assertions, releaseBindingAssertions: 5,
    realProcessEffects: 0, liveQueriesOnly: true, helper: helper.dll, observations, evidence: directory };
  fs.writeFileSync(path.join(directory, 'result.json'), JSON.stringify(result, null, 2));
  fs.writeFileSync(path.join(root, 'artifacts/check-return-deployment-prep/latest-live-tests.json'), JSON.stringify(result, null, 2));
  process.stdout.write(JSON.stringify({ ...result, observations: observations.map(value => ({ ...value, windows: { ...value.windows, product: value.windows.product.length } })) }, null, 2) + '\n');
}
try { if (process.argv[2] === '--bridge') bridge(process.argv[3]); else { assert.equal(process.argv.length, 2); runTests(); } }
catch (error) { process.stderr.write(error.stack + '\n'); process.exitCode = 1; }
