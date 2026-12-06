'use strict';
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');

const sha = bytes => crypto.createHash('sha256').update(bytes).digest('hex');
const equalPath = (a, b) => typeof a === 'string' && typeof b === 'string' && path.resolve(a).toLowerCase() === path.resolve(b).toLowerCase();
function requireSafePath(root, candidate) {
  if (!path.isAbsolute(root) || !path.isAbsolute(candidate) || candidate.startsWith('\\\\') || /[:]/.test(candidate.slice(2))) throw Error('Unsafe absolute path');
  if (candidate.split(/[\\/]/).includes('..')) throw Error('Traversal is forbidden');
  const relative = path.relative(root, candidate);
  if (!relative || relative.startsWith('..') || path.isAbsolute(relative)) throw Error('Path is outside the transaction root');
  let cursor = path.parse(candidate).root;
  for (const part of candidate.slice(cursor.length).split(path.sep)) {
    cursor = path.join(cursor, part);
    if (fs.existsSync(cursor) && fs.lstatSync(cursor).isSymbolicLink()) throw Error('Reparse path is forbidden');
  }
  return path.resolve(candidate);
}
function manifest(directory) {
  const entries = [];
  function visit(relative) {
    const absolute = path.join(directory, relative);
    const stat = fs.lstatSync(absolute);
    if (stat.isSymbolicLink()) throw Error('Reparse entry is forbidden');
    if (stat.isDirectory()) {
      if (relative) entries.push({ path: relative.replaceAll('\\', '/') + '/', kind: 'directory' });
      for (const name of fs.readdirSync(absolute).sort()) visit(path.join(relative, name));
    } else if (stat.isFile()) entries.push({ path: relative.replaceAll('\\', '/'), bytes: stat.size, sha256: sha(fs.readFileSync(absolute)) });
    else throw Error('Unsupported filesystem entry');
  }
  visit('');
  return entries;
}
const sameManifest = (a, b) => JSON.stringify(a) === JSON.stringify(b);
function copyComplete(root, source, destination) {
  requireSafePath(root, source); requireSafePath(root, destination);
  if (fs.existsSync(destination)) throw Error('Destination already exists');
  manifest(source);
  fs.cpSync(source, destination, { recursive: true, errorOnExist: true, force: false, dereference: false });
}
function moveDirectory(root, source, destination) {
  requireSafePath(root, source); requireSafePath(root, destination);
  if (fs.existsSync(destination)) throw Error('Move destination already exists');
  fs.renameSync(source, destination);
}
function settingsSnapshot(bytes) {
  const value = JSON.parse(bytes.toString('utf8'));
  return { sha256: sha(bytes), bytes: bytes.length, diagnostics: value.OverlayDiagnosticsEnabled === true,
    welcomeShown: value.WelcomeShown === true,
    hotkeyKind: !Object.hasOwn(value, 'CheckReturnHotkey') ? 'missing' : value.CheckReturnHotkey === null ? 'null' : typeof value.CheckReturnHotkey };
}
function noOverlay(windows, processIdentity) {
  if (!windows || windows.completed !== true || windows.stable !== true || !Array.isArray(windows.items)) return false;
  const own = new Set(windows.items.filter(w => w.pid === processIdentity.pid).map(w => w.hwnd));
  return windows.items.every(w => {
    if (w.exists !== true || !Number.isInteger(w.pid) || !Number.isInteger(w.thread) || w.thread <= 0 ||
        !Number.isSafeInteger(w.hwnd) || w.hwnd <= 0 || !Number.isSafeInteger(w.owner) || w.owner < 0 || !Number.isSafeInteger(w.parent) || w.parent < 0) return false;
    if (w.pid !== processIdentity.pid) return !own.has(w.owner) && !own.has(w.parent);
    return w.metadataKnown === true && w.visible === false && w.fullScreen === false &&
      typeof w.title === 'string' && typeof w.class === 'string' && w.class.length > 0 &&
      !/RegionOverlay|CaptureOverlay|Bearbeit|Edit|Speichern|Save|Output/i.test(w.title + ' ' + w.class);
  });
}
function gate(sample, baseline, standardExe, now = Date.now(), expectedStopped = false) {
  if (!sample || !sample.input || sample.input.known !== true || !Number.isFinite(sample.input.idleSeconds) || sample.input.idleSeconds < 120 ||
      !Number.isInteger(sample.input.token) || sample.input.token < 0 || sample.input.token > 0xffffffff ||
      sample.input.desktop !== 'WinSta0/Default/Default' || !Number.isFinite(sample.observedAt) || now - sample.observedAt < 0 || now - sample.observedAt > 2000) throw Error('Pending input gate');
  const p = expectedStopped ? baseline?.process : sample.process;
  if (expectedStopped) {
    if (!p || sample.process !== null || sample.processCount !== 0 || sample.identityStable !== true) throw Error('Pending expected stopped process');
  } else if (!p || !Number.isInteger(p.pid) || p.pid <= 0 || !path.isAbsolute(p.path || '') || !equalPath(p.path, standardExe) || !/^[1-9][0-9]*$/.test(p.startTicks) ||
      !Number.isInteger(p.session) || p.session < 0 || sample.processCount !== 1 || sample.identityStable !== true) throw Error('Pending exact process identity');
  if (!noOverlay(sample.windows, p) || expectedStopped && sample.windows.items.some(w => w.pid === p.pid)) throw Error('Pending trustworthy no-overlay gate');
  if (!sample.settings || !/^[a-f0-9]{64}$/.test(sample.settings.sha256) || !sample.settings.diagnostics || !sample.settings.welcomeShown) throw Error('Pending unchanged settings gate');
  if (baseline && (sample.input.token !== baseline.input.token || !equalPath(p.path, baseline.process.path) || p.pid !== baseline.process.pid ||
      p.startTicks !== baseline.process.startTicks || p.session !== baseline.process.session || sample.settings.sha256 !== baseline.settings.sha256 || sample.settings.bytes !== baseline.settings.bytes)) throw Error('Pending baseline changed');
  return sample;
}

function runTransaction({ root, target, ready, adapter, frozen, checkpoint = () => {} }) {
  if (!adapter || !['injected-test', 'retained-live'].includes(adapter.kind) ||
      !['observe', 'stopExact', 'startExact'].every(name => typeof adapter[name] === 'function')) throw Error('Live deployment adapter is unavailable');
  requireSafePath(root, target); requireSafePath(root, ready);
  if (equalPath(target, ready) || ready.toLowerCase().startsWith(target.toLowerCase() + path.sep) || target.toLowerCase().startsWith(ready.toLowerCase() + path.sep)) throw Error('Release overlaps target');
  const stamp = new Date().toISOString().replace(/[:.]/g, '-') + '-' + crypto.randomUUID();
  const stage = requireSafePath(root, target + '-stage-' + stamp);
  const backup = requireSafePath(root, target + '-before-check-return-' + stamp);
  const parked = requireSafePath(root, target + '-parked-' + stamp);
  const rejected = requireSafePath(root, target + '-rejected-' + stamp);
  const standardExe = path.join(target, 'KairosCapture.exe');
  const oldFiles = manifest(target), newFiles = manifest(ready);
  frozen?.revalidate();
  if (adapter.kind === 'retained-live' && !frozen) throw Error('Pending frozen final release binding required');
  if (frozen && !sameManifest(newFiles, frozen.binding.files)) throw Error('Pending release does not match immutable binding');
  if (!oldFiles.some(f => f.path === 'KairosCapture.exe')) throw Error('Incomplete old installation');
  if (!newFiles.some(f => f.path === 'KairosCapture.exe') || newFiles.some(f => /(^|\/)(settings\.json|\.settings-|.*account.*\.json)/i.test(f.path))) throw Error('Unsafe release layout');
  const events = [];
  const move = (source, destination) => {
    requireSafePath(root, source); requireSafePath(root, destination);
    if (adapter.moveDirectory) adapter.moveDirectory(source, destination, () => moveDirectory(root, source, destination));
    else moveDirectory(root, source, destination);
  };
  const baseline = structuredClone(gate(adapter.observe(), null, standardExe));
  const check = () => { frozen?.revalidate(); return gate(adapter.observe(), baseline, standardExe); };
  function step(name, operation) {
    checkpoint(name, 'before'); frozen?.revalidate(); operation(); events.push(name);
    checkpoint(name, 'after'); frozen?.revalidate();
  }
  let stopped = false, stopAttempted = false, startAttempted = false, error = null, stoppedIdentity = null, startedIdentity = null;
  let stopStatus = 'not-attempted', effectsQuery = null, restartError = null;
  function note(caught) { if (!error) error = caught.message; else if (!error.includes(caught.message)) error += '; ' + caught.message; }
  function complete(directory, files) {
    try { return sameManifest(manifest(directory), files); } catch { return false; }
  }
  function restoreComplete() {
    if (complete(target, oldFiles) || complete(target, newFiles)) return;
    let recoveryError;
    try { checkpoint('restore-old', 'before'); } catch (caught) { note(caught); }
    for (let attempt = 0; attempt < 2 && !complete(target, oldFiles); attempt++) {
      try {
        if (fs.existsSync(target)) move(target, rejected + '-' + attempt);
        if (complete(parked, oldFiles)) move(parked, target);
        else if (complete(backup, oldFiles)) {
          const recoveryStage = requireSafePath(root, target + '-recovery-' + stamp + '-' + attempt);
          copyComplete(root, backup, recoveryStage);
          if (!complete(recoveryStage, oldFiles)) throw Error('Recovery reserve copy mismatch');
          move(recoveryStage, target);
        }
        else throw Error('No complete old installation reserve');
      } catch (caught) { recoveryError = caught; }
    }
    if (!complete(target, oldFiles)) throw recoveryError || Error('Mandatory consistency recovery failed');
    events.push('restore-old');
    try { checkpoint('restore-old', 'after'); } catch (caught) { note(caught); }
  }
  try {
    check(); step('stage', () => copyComplete(root, ready, stage));
    if (!sameManifest(manifest(stage), newFiles)) throw Error('Stage mismatch');
    check(); step('backup', () => copyComplete(root, target, backup));
    if (!sameManifest(manifest(backup), oldFiles) || !sameManifest(manifest(target), oldFiles)) throw Error('Backup mismatch');
    checkpoint('stop-exact', 'before'); check();
    if (!complete(stage, newFiles) || !complete(backup, oldFiles) || !complete(target, oldFiles)) throw Error('Frozen stage or old reserve changed before stop');
    check();
    stopAttempted = true;
    try {
      stoppedIdentity = adapter.stopExact(structuredClone(baseline.process)) ?? baseline.process;
      stopped = true; stopStatus = 'confirmed-stopped'; events.push('stop-exact');
    } catch (caught) {
      stopStatus = 'unknown'; stopped = null;
      if (adapter.effects) {
        try {
          effectsQuery = adapter.effects();
          if (effectsQuery.stopStatus === 'confirmed-stopped' &&
              JSON.stringify(effectsQuery.stoppedIdentity) === JSON.stringify(baseline.process)) {
            stopped = true; stopStatus = 'confirmed-stopped'; stoppedIdentity = effectsQuery.stoppedIdentity;
          } else if (effectsQuery.stopStatus === 'confirmed-running') { stopped = false; stopStatus = 'confirmed-running'; }
          else if (effectsQuery.stopStatus === 'not-attempted' && effectsQuery.stopAttempted === false) {
            stopped = false; stopStatus = 'not-attempted'; stopAttempted = false;
          }
        } catch (queryError) { effectsQuery = { status: 'unknown', error: queryError.message }; }
      }
      throw caught;
    }
    checkpoint('stop-exact', 'after'); frozen?.revalidate();
    step('park-old', () => move(target, parked));
    step('install-new', () => move(stage, target));
    if (!complete(target, newFiles)) throw Error('Installed release mismatch');
    checkpoint('start-exact', 'before'); frozen?.revalidate();
  } catch (caught) {
    note(caught);
  } finally {
    if (stopped === true) {
      try {
        // Once stop is confirmed, input cannot strand the application. Only frozen complete files may restart.
        restoreComplete();
        const installed = manifest(target);
        if (!sameManifest(installed, oldFiles) && !sameManifest(installed, newFiles)) throw Error('Consistency failure before mandatory restart');
        startAttempted = true;
        try { startedIdentity = adapter.startExact(standardExe, installed) ?? null; events.push('start-exact'); }
        catch (caught) { restartError = caught.message; throw caught; }
        checkpoint('start-exact', 'after'); frozen?.revalidate();
      } catch (caught) { note(caught); }
    }
  }
  let finalFiles = [];
  try { finalFiles = manifest(target); } catch (caught) { note(caught); }
  const standardComplete = sameManifest(finalFiles, oldFiles) || sameManifest(finalFiles, newFiles);
  if (!standardComplete) note(Error('Consistency failure'));
  return { state: error ? error.startsWith('Pending') && !restartError && standardComplete ? 'Pending' : 'Failed' : adapter.kind === 'injected-test' ? 'InjectedDeployed' : 'Deployed',
    error, stopped, stopStatus, stopAttempted, startAttempted, effectsQuery, restartError, events, backup,
    stoppedIdentity, startedIdentity, settings: baseline.settings, oldManifest: oldFiles, newManifest: newFiles, finalManifest: finalFiles,
    releaseBindingHash: frozen?.binding.sha256 ?? null, standardComplete,
    install: sameManifest(finalFiles, oldFiles) ? 'old' : sameManifest(finalFiles, newFiles) ? 'new' : 'incomplete' };
}
function runInjectedTransaction(options) {
  if (options.adapter?.kind !== 'injected-test') throw Error('Live deployment adapter is unavailable');
  return runTransaction(options);
}
module.exports = { sha, equalPath, requireSafePath, manifest, sameManifest, settingsSnapshot, noOverlay, gate, runTransaction, runInjectedTransaction };
