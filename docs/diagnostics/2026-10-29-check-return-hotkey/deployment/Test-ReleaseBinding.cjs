'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const engine = require('./Deployment.Engine.cjs');
const { candidate, validateBinding, freezeBinding, buildInputs } = require('./Release.Binding.cjs');
function runTests(output) {
  const results = [];
  const test = (name, action) => { action(); results.push({ name, status: 'pass' }); };
  function fixture(name) {
    const base = path.join(output, name), ready = path.join(base, 'ready'), target = path.join(base, 'installed');
    const put = (relative, value = 'synthetic-' + relative) => {
      const file = path.join(base, relative); fs.mkdirSync(path.dirname(file), { recursive: true }); fs.writeFileSync(file, value); return file;
    };
    for (const file of ['AppSettings.cs', 'Capture/ReturnChord.cs', 'Capture/HotkeyGesture.cs', 'App.xaml', 'KairosCapture.csproj',
      'Icons/toolbar.ico', 'Resources/label.resx', 'app.manifest', 'Capture/Other.cs']) put('src/KairosCapture/' + file);
    put('global.json', '{}'); put('Directory.Build.props', '<Project/>'); put('src/Directory.Build.targets', '<Project/>');
    put('ready/KairosCapture.exe'); put('ready/resources/asset.bin'); put('installed/KairosCapture.exe', 'old'); put('installed/old.dat', 'old-resource');
    const matrixPath = put('matrix.json', '{"status":"PASS","synthetic":true}');
    const value = { ...candidate(base, ready), schema: 'check-return-final-release/v2', preparationOnly: false,
      verifierReceipt: { kind: 'independent-final-verifier', status: 'PASS', verifier: 'synthetic-fixture-only',
        verifiedUtc: new Date().toISOString(), matrixPath, matrixSha256: engine.sha(fs.readFileSync(matrixPath)) } };
    const file = path.join(base, 'final.json');
    const write = () => fs.writeFileSync(file, JSON.stringify(value, null, 2)); write();
    return { base, ready, target, file, value, put, write };
  }
  test('exact final receipt binds all source XAML resources icons project manifest and ancestor configs', () => {
    const f = fixture('complete'); const binding = validateBinding(f.file, f.base, f.ready);
    assert.equal(binding.sha256, engine.sha(fs.readFileSync(f.file))); assert.ok(Object.isFrozen(binding.buildInputs));
    assert.deepEqual(binding.buildInputs, buildInputs(f.base));
    for (const part of ['App.xaml', '.ico', '.resx', 'app.manifest', '.csproj', 'global.json', 'Directory.Build.props', 'src/Directory.Build.targets'])
      assert.ok(binding.buildInputs.some(item => item.path.endsWith(part)), part);
  });
  for (const change of ['candidate', 'legacy', 'not-independent', 'not-pass', 'no-matrix', 'matrix-changed', 'missing-file', 'incomplete-inventory',
    'added-source', 'deleted-source', 'changed-source', 'added-xaml', 'changed-icon', 'changed-project', 'added-config', 'changed-config', 'changed-ready', 'added-ready', 'deleted-ready']) test('refuses ' + change, () => {
    const f = fixture(change);
    switch (change) {
      case 'candidate': f.value.schema = 'check-return-release-candidate/v2'; f.value.preparationOnly = true; f.write(); break;
      case 'legacy': f.value.schema = 'check-return-release/v1'; f.write(); break;
      case 'not-independent': f.value.verifierReceipt.kind = 'preparation'; f.write(); break;
      case 'not-pass': f.value.verifierReceipt.status = 'Pending'; f.write(); break;
      case 'no-matrix': f.value.verifierReceipt.matrixPath += '.missing'; f.write(); break;
      case 'matrix-changed': f.put('matrix.json', 'changed'); break;
      case 'missing-file': fs.unlinkSync(f.file); break;
      case 'incomplete-inventory': f.value.buildInputs = f.value.buildInputs.filter(item => !item.path.endsWith('Other.cs')); f.write(); break;
      case 'added-source': f.put('src/KairosCapture/New.cs'); break;
      case 'deleted-source': fs.unlinkSync(path.join(f.base, 'src/KairosCapture/Capture/Other.cs')); break;
      case 'changed-source': f.put('src/KairosCapture/Capture/Other.cs', 'changed'); break;
      case 'added-xaml': f.put('src/KairosCapture/New.xaml'); break;
      case 'changed-icon': f.put('src/KairosCapture/Icons/toolbar.ico', 'changed'); break;
      case 'changed-project': f.put('src/KairosCapture/KairosCapture.csproj', 'changed'); break;
      case 'added-config': f.put('src/Directory.Build.props'); break;
      case 'changed-config': f.put('global.json', 'changed'); break;
      case 'changed-ready': f.put('ready/KairosCapture.exe', 'changed'); break;
      case 'added-ready': f.put('ready/new.dll'); break;
      case 'deleted-ready': fs.unlinkSync(path.join(f.ready, 'resources/asset.bin')); break;
    }
    assert.throws(() => validateBinding(f.file, f.base, f.ready), /^Error: Pending/);
  });
  test('project root bin and obj directories are excluded but a resource file named bin is bound', () => {
    const f = fixture('generated'); f.put('src/KairosCapture/Capture/bin', 'resource');
    assert.throws(() => validateBinding(f.file, f.base, f.ready), /complete build-input inventory/);
    f.value.buildInputs = buildInputs(f.base); f.write();
    f.put('src/KairosCapture/bin/noise.cs'); f.put('src/KairosCapture/obj/noise.xaml');
    assert.ok(validateBinding(f.file, f.base, f.ready));
  });
  for (const directory of ['bin', 'obj']) for (const change of ['added', 'changed', 'removed'])
    test('nested ' + directory + ' source ' + change + ' invalidates final binding', () => {
      const f = fixture('nested-' + directory + '-' + change);
      const relative = 'src/KairosCapture/Capture/' + directory + '/Extra.cs';
      if (change !== 'added') { f.put(relative, 'initial'); f.value.buildInputs = buildInputs(f.base); f.write(); }
      if (change === 'removed') fs.unlinkSync(path.join(f.base, relative)); else f.put(relative, 'changed');
      assert.throws(() => validateBinding(f.file, f.base, f.ready), /complete build-input inventory/);
    });
  test('new independent final binding accepts a later release only as a new transaction', () => {
    const f = fixture('new-explicit'); const frozen = freezeBinding(f.file, f.base, f.ready);
    f.put('ready/KairosCapture.exe', 'later-release'); f.value.files = engine.manifest(f.ready); f.write();
    assert.ok(validateBinding(f.file, f.base, f.ready)); assert.throws(frozen.revalidate, /immutable release binding changed/);
  });
  for (const operation of ['stage', 'backup', 'stop-exact', 'park-old', 'install-new', 'start-exact']) for (const when of ['before', 'after']) test('immutable manifest swap at ' + operation + ' ' + when, () => {
    const f = fixture('swap-' + operation + '-' + when), frozen = freezeBinding(f.file, f.base, f.ready);
    const original = fs.readFileSync(f.file); const calls = [];
    const settings = engine.settingsSnapshot(Buffer.from('{"OverlayDiagnosticsEnabled":true,"WelcomeShown":true}'));
    const identity = { pid: 17, path: path.join(f.target, 'KairosCapture.exe'), startTicks: '123456789', session: 1 };
    const adapter = { kind: 'injected-test', observe: () => ({ observedAt: Date.now(), input: { known: true, token: 3, idleSeconds: 120, desktop: 'WinSta0/Default/Default' },
      process: identity, processCount: 1, identityStable: true, settings, windows: { completed: true, stable: true, items: [] } }),
      stopExact: () => { calls.push('stop'); }, startExact: (exe, files) => {
        assert.equal(exe, identity.path); assert.deepEqual(engine.manifest(f.target), files);
        assert.ok(engine.sameManifest(files, frozen.binding.files) || files.some(item => item.path === 'old.dat'));
        calls.push('start');
      } };
    const result = engine.runInjectedTransaction({ root: f.base, target: f.target, ready: f.ready, adapter, frozen,
      checkpoint: (name, timing) => { if (name === operation && timing === when) fs.writeFileSync(f.file, Buffer.concat([original, Buffer.from('\n')])); } });
    assert.equal(result.state, 'Pending'); assert.match(result.error, /immutable release binding changed/);
    assert.equal(result.releaseBindingHash, frozen.binding.sha256); assert.equal(result.standardComplete, true);
    const afterStop = ['park-old', 'install-new', 'start-exact'].includes(operation) || operation === 'stop-exact' && when === 'after';
    assert.deepEqual(calls, afterStop ? ['stop', 'start'] : []);
    assert.deepEqual(Buffer.from(frozen.binding.bytesBase64, 'base64'), original);
  });
  test('missing manifest is Pending before any product observation', () => assert.throws(() => validateBinding(), /Pending explicit --manifest/));
  return { status: 'pass', assertions: results.length, productProcessEffects: 0, nativeQueries: 0, results };
}
module.exports = { runTests };
