'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { gate, runInjectedTransaction, settingsSnapshot, manifest, sameManifest, requireSafePath } = require('./Deployment.Engine.cjs');

function runTests(output) {
  const results = [];
  function test(name, action) { action(); results.push({ name, status: 'pass' }); }
  function fixture(name) {
    const root = path.join(output, name);
    const target = path.join(root, 'KairosCapture-win-x64'), ready = path.join(root, 'check-return-ready');
    fs.mkdirSync(path.join(target, 'old-nested'), { recursive: true });
    fs.mkdirSync(ready, { recursive: true });
    fs.writeFileSync(path.join(target, 'KairosCapture.exe'), 'complete-old-exe');
    fs.writeFileSync(path.join(target, 'old-nested', 'resource'), 'complete-old-resource');
    fs.writeFileSync(path.join(ready, 'KairosCapture.exe'), 'complete-new-single-exe');
    fs.writeFileSync(path.join(ready, 'KairosCapture.pdb'), 'complete-new-pdb');
    const settingsFile = path.join(root, 'fake-settings.json');
    const raw = Buffer.from('{"OverlayDiagnosticsEnabled":true,"WelcomeShown":true,"AccountKey":"fake-secret","RecentFiles":["fake"],"Unrelated":{"nested":42}}');
    fs.writeFileSync(settingsFile, raw);
    const sample = { observedAt: Date.now(), input: { known: true, idleSeconds: 120, token: 1234, desktop: 'WinSta0/Default/Default' },
      process: { pid: 10101, path: path.join(target, 'KairosCapture.exe'), startTicks: '123456789', session: 1 }, processCount: 1, identityStable: true,
      settings: settingsSnapshot(raw), windows: { completed: true, stable: true, items: [
        { hwnd: 1, pid: 10101, thread: 2, owner: 0, parent: 0, exists: true, visible: false, metadataKnown: true, fullScreen: false, title: '', class: 'HwndWrapper' }
      ] } };
    const calls = [];
    let running = true;
    const identity = structuredClone(sample.process);
    const adapter = { kind: 'injected-test', observe: () => {
      const s = { ...structuredClone(sample), observedAt: Date.now() };
      if (!running) { s.process = null; s.processCount = 0; s.windows.items = []; }
      return s;
    },
      stopExact: p => { assert.deepEqual(p, identity); running = false; calls.push({ operation: 'stop', identity: p }); },
      startExact: exe => { assert.equal(exe, identity.path); running = true; calls.push({ operation: 'start', path: exe }); } };
    return { root, target, ready, sample, adapter, calls, raw, settingsFile };
  }
  test('single-file release succeeds with exact injected process target and preserved settings', () => {
    const f = fixture('success');
    const old = manifest(f.target);
    const result = runInjectedTransaction(f);
    assert.equal(result.state, 'InjectedDeployed'); assert.equal(result.install, 'new');
    assert.match(result.backup, /before-check-return-\d{4}-\d{2}-\d{2}T/);
    assert.ok(sameManifest(manifest(result.backup), old));
    assert.deepEqual(f.calls.map(c => c.operation), ['stop', 'start']);
    assert.deepEqual(fs.readFileSync(f.settingsFile), f.raw);
    assert.equal(settingsSnapshot(f.raw).diagnostics, true);
  });
  const invalid = [
    ['unknown-input', s => { s.input.known = false; }], ['short-idle', s => { s.input.idleSeconds = 119.999; }],
    ['nan-idle', s => { s.input.idleSeconds = NaN; }], ['input-token-unknown', s => { s.input.token = null; }],
    ['desktop', s => { s.input.desktop = 'WinSta0/Default/Winlogon'; }],
    ['stale-observation', s => { s.observedAt -= 2001; }], ['future-observation', s => { s.observedAt += 2001; }],
    ['wrong-exe-path', s => { s.process.path += '.other'; }], ['zero-pid', s => { s.process.pid = 0; }],
    ['missing-start-time', s => { s.process.startTicks = ''; }], ['unknown-session', s => { s.process.session = -1; }],
    ['multiple-processes', s => { s.processCount = 2; }], ['unstable-identity', s => { s.identityStable = false; }],
    ['incomplete-windows', s => { s.windows.completed = false; }], ['unstable-windows', s => { s.windows.stable = false; }],
    ['visible-window', s => { s.windows.items[0].visible = true; }], ['hidden-region-overlay', s => { s.windows.items[0].title = 'RegionOverlay'; }],
    ['localized-editor', s => { s.windows.items[0].title = 'Bild bearbeiten'; }], ['save-dialog', s => { s.windows.items[0].title = 'Save'; }],
    ['fullscreen-window', s => { s.windows.items[0].fullScreen = true; }], ['unknown-window-metadata', s => { s.windows.items[0].metadataKnown = false; }],
    ['missing-owner', s => { delete s.windows.items[0].owner; }], ['vanished-window', s => { s.windows.items[0].exists = false; }],
    ['associated-foreign-window', s => { s.windows.items.push({ hwnd: 3, owner: 1, parent: 0, pid: 99999, thread: 4, exists: true }); }],
    ['diagnostics-disabled', s => { s.settings.diagnostics = false; }], ['welcome-not-shown', s => { s.settings.welcomeShown = false; }],
    ['unknown-settings', s => { s.settings.sha256 = ''; }]
  ];
  for (const [name, change] of invalid) test('gate rejects ' + name, () => {
    const f = fixture('gate-' + name); const before = manifest(f.target);
    const original = f.adapter.observe;
    f.adapter.observe = () => { const s = original(); change(s); return s; };
    assert.throws(() => runInjectedTransaction(f), /Pending/);
    assert.deepEqual(f.calls, []); assert.ok(sameManifest(before, manifest(f.target)));
  });
  for (const [name, change] of [
    ['input', s => { s.input.token++; }], ['pid-successor', s => { s.process.pid++; }],
    ['start-time', s => { s.process.startTicks = '987654321'; }], ['session', s => { s.process.session++; }],
    ['settings-nested-field', s => { s.settings = settingsSnapshot(Buffer.from(fixtureSettings().replace('42', '43'))); }]
  ]) test('baseline refuses changed ' + name, () => {
    const f = fixture('baseline-' + name); const base = f.adapter.observe(), next = f.adapter.observe(); change(next);
    assert.throws(() => gate(next, base, base.process.path), /Pending/);
  });
  function fixtureSettings() { return '{"OverlayDiagnosticsEnabled":true,"WelcomeShown":true,"Unrelated":{"nested":42}}'; }
  for (let boundary = 2; boundary <= 5; boundary++) test('input intervention before stop at observation ' + boundary, () => {
    const f = fixture('input-' + boundary); let count = 0;
    const original = f.adapter.observe;
    f.adapter.observe = () => { const s = original(); if (++count >= boundary) s.input.token++; return s; };
    const result = runInjectedTransaction(f);
    assert.equal(result.state, 'Pending'); assert.equal(result.standardComplete, true);
    assert.deepEqual(f.calls, []);
    assert.deepEqual(fs.readFileSync(f.settingsFile), f.raw);
  });
  for (const operation of ['stage', 'backup', 'park-old', 'install-new']) for (const timing of ['before', 'after']) test('single failure at ' + operation + ' ' + timing, () => {
    const f = fixture('fault-' + operation + '-' + timing);
    f.checkpoint = (name, when) => { if (name === operation && when === timing) throw Error('injected filesystem failure'); };
    const result = runInjectedTransaction(f);
    assert.equal(result.state, 'Failed'); assert.equal(result.standardComplete, true);
    assert.equal(f.calls.filter(c => c.operation === 'start').length, result.stopped ? 1 : 0);
    assert.deepEqual(fs.readFileSync(f.settingsFile), f.raw);
  });
  for (const timing of ['before', 'after']) test('recovery completes despite input and checkpoint failure ' + timing, () => {
    const f = fixture('recovery-' + timing);
    f.checkpoint = (name, when) => {
      if (name === 'park-old' && when === 'after') { f.sample.input.token++; throw Error('injected interruption'); }
      if (name === 'restore-old' && when === timing) throw Error('injected recovery notification failure');
    };
    const result = runInjectedTransaction(f);
    assert.equal(result.install, 'old'); assert.equal(result.standardComplete, true);
    assert.equal(f.calls.filter(c => c.operation === 'start').length, 1);
  });
  test('input after the first rename still installs and restarts exactly once', () => {
    const f = fixture('critical-input');
    f.checkpoint = (name, when) => { if (name === 'park-old' && when === 'after') f.sample.input.token++; };
    const result = runInjectedTransaction(f);
    assert.equal(result.state, 'InjectedDeployed'); assert.equal(result.install, 'new'); assert.ok(fs.existsSync(f.target));
    assert.ok(sameManifest(manifest(f.target), manifest(f.ready)));
    assert.deepEqual(f.calls.map(c => c.operation), ['stop', 'start']);
  });
  test('one actual restore rename failure retries despite new input', () => {
    const f = fixture('restore-rename-failure'); let restoreAttempts = 0;
    f.checkpoint = (name, when) => { if (name === 'park-old' && when === 'after') { f.sample.input.token++; throw Error('injected interruption'); } };
    f.adapter.moveDirectory = (source, destination, perform) => {
      if (source.includes('-parked-') && ++restoreAttempts === 1) throw Error('Injected rename failure');
      perform();
    };
    const result = runInjectedTransaction(f);
    assert.equal(restoreAttempts, 2); assert.equal(result.install, 'old'); assert.equal(result.standardComplete, true);
    assert.deepEqual(f.calls.map(c => c.operation), ['stop', 'start']);
  });
  for (const operation of ['stopExact', 'startExact']) test('uncertain ' + operation + ' is not retried', () => {
    const f = fixture('process-failure-' + operation); let attempts = 0;
    f.adapter[operation] = () => { attempts++; throw Error('Injected process failure'); };
    const result = runInjectedTransaction(f);
    assert.equal(result.state, 'Failed'); assert.equal(result.standardComplete, true); assert.equal(attempts, 1);
    assert.equal(result.install, operation === 'stopExact' ? 'old' : 'new');
  });
  for (const operation of ['stop-exact', 'park-old', 'install-new', 'start-exact']) test('new input after stop at ' + operation + ' cannot block the one restart', () => {
    const f = fixture('post-stop-input-' + operation);
    f.checkpoint = (name, when) => { if (name === operation && when === (operation === 'start-exact' ? 'before' : 'after')) { f.sample.input.token++; f.sample.input.idleSeconds = 0; } };
    const result = runInjectedTransaction(f);
    assert.equal(result.state, 'InjectedDeployed'); assert.equal(result.standardComplete, true);
    assert.deepEqual(f.calls.map(c => c.operation), ['stop', 'start']);
    assert.deepEqual(fs.readFileSync(f.settingsFile), f.raw);
  });
  for (const status of ['confirmed-stopped', 'confirmed-running', 'not-attempted', 'unknown', 'unavailable']) test('uncertain stop queries Effects once and records ' + status, () => {
    const f = fixture('uncertain-stop-' + status); let stops = 0, queries = 0;
    f.adapter.stopExact = () => { stops++; throw Error('Live adapter response uncertain. No retry.'); };
    f.adapter.effects = () => {
      queries++; if (status === 'unavailable') throw Error('fixture unavailable');
      return { stopStatus: status, stopAttempted: status !== 'not-attempted', stoppedIdentity: status === 'confirmed-stopped' ? f.sample.process : null };
    };
    const result = runInjectedTransaction(f);
    assert.equal(stops, 1); assert.equal(queries, 1);
    assert.equal(result.stopStatus, status === 'unavailable' ? 'unknown' : status);
    assert.equal(result.stopped, status === 'confirmed-stopped' ? true : ['confirmed-running', 'not-attempted'].includes(status) ? false : null);
    assert.equal(result.stopAttempted, status !== 'not-attempted');
    assert.equal(f.calls.filter(c => c.operation === 'start').length, status === 'confirmed-stopped' ? 1 : 0);
    assert.equal(result.standardComplete, true);
  });
  test('corrupted new installation restores the complete old reserve and restarts once', () => {
    const f = fixture('corrupted-new');
    f.checkpoint = (name, when) => { if (name === 'install-new' && when === 'after') fs.writeFileSync(path.join(f.target, 'KairosCapture.exe'), 'corrupt'); };
    const result = runInjectedTransaction(f);
    assert.equal(result.install, 'old'); assert.equal(result.standardComplete, true);
    assert.ok(sameManifest(manifest(f.target), manifest(result.backup)));
    assert.deepEqual(f.calls.map(c => c.operation), ['stop', 'start']);
  });
  test('corrupt parked old and installed new recover from the full backup before one restart', () => {
    const f = fixture('backup-reserve');
    f.checkpoint = (name, when) => {
      if (name === 'install-new' && when === 'after') {
        fs.writeFileSync(path.join(f.target, 'KairosCapture.exe'), 'corrupt-new');
        const parked = fs.readdirSync(f.root).find(file => file.includes('-parked-'));
        fs.writeFileSync(path.join(f.root, parked, 'KairosCapture.exe'), 'corrupt-old');
        f.sample.input.token++;
      }
    };
    const result = runInjectedTransaction(f);
    assert.equal(result.install, 'old'); assert.equal(result.standardComplete, true);
    assert.ok(sameManifest(manifest(f.target), manifest(result.backup)));
    assert.deepEqual(f.calls.map(c => c.operation), ['stop', 'start']);
  });
  test('no complete reserve means no unverified launch and truthful consistency failure', () => {
    const f = fixture('no-complete-reserve');
    f.checkpoint = (name, when) => {
      if (name === 'install-new' && when === 'after') {
        for (const directory of fs.readdirSync(f.root)) if (directory === 'KairosCapture-win-x64' || directory.includes('-parked-') || directory.includes('-before-check-return-'))
          fs.writeFileSync(path.join(f.root, directory, 'KairosCapture.exe'), 'corrupt');
      }
    };
    const result = runInjectedTransaction(f);
    assert.equal(result.state, 'Failed'); assert.equal(result.standardComplete, false); assert.equal(result.install, 'incomplete');
    assert.deepEqual(f.calls.map(c => c.operation), ['stop']);
  });
  for (const operation of ['stage', 'backup']) test('changed ' + operation + ' files refuse before stop', () => {
    const f = fixture('corrupt-' + operation);
    f.checkpoint = (name, when) => {
      if (name === operation && when === 'after') {
        const directory = fs.readdirSync(f.root).find(n => n.includes(operation === 'stage' ? '-stage-' : '-before-check-return-'));
        fs.writeFileSync(path.join(f.root, directory, 'KairosCapture.exe'), 'corrupted');
      }
    };
    const result = runInjectedTransaction(f);
    assert.equal(result.state, 'Failed'); assert.equal(result.install, 'old'); assert.deepEqual(f.calls, []);
  });
  test('junction paths refuse before directory operations', () => {
    const f = fixture('junction');
    const junction = path.join(f.root, 'junction'); fs.symlinkSync(f.target, junction, 'junction');
    assert.throws(() => requireSafePath(f.root, path.join(junction, 'child')), /Reparse/);
  });
  test('release containing settings refuses before stop', () => {
    const f = fixture('settings-in-release'); fs.writeFileSync(path.join(f.ready, 'settings.json'), '{}');
    assert.throws(() => runInjectedTransaction(f), /Unsafe release/); assert.deepEqual(f.calls, []);
  });
  test('overlapping release refuses before directory operations', () => {
    const f = fixture('overlap'); f.ready = f.target;
    assert.throws(() => runInjectedTransaction(f), /overlaps/); assert.deepEqual(f.calls, []);
  });
  test('rejects a live or missing adapter', () => {
    const f = fixture('no-live'); f.adapter = { kind: 'live' };
    assert.throws(() => runInjectedTransaction(f), /unavailable/);
  });
  test('rejects unsafe move roots before any move', () => {
    const root = path.join(output, 'path-root'); fs.mkdirSync(root);
    for (const candidate of [root, root + '-sibling', path.join(root, '..', 'escape'), '\\\\server\\share', path.join(root, 'file:stream')])
      assert.throws(() => requireSafePath(root, candidate));
  });
  return { status: 'pass', assertions: results.length, realAdapterConstructed: false, nativeQueries: 0, userSettingsRead: false, productProcessesStoppedOrStarted: 0, results };
}
module.exports = { runTests };
