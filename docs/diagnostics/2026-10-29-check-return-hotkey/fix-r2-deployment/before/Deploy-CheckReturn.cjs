'use strict';
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const { spawnSync } = require('node:child_process');
const engine = require('./Deployment.Engine.cjs');
const { build, root } = require('./Build-LiveHost.cjs');
const artifacts = path.join(root, 'artifacts');
const target = path.join(artifacts, 'KairosCapture-win-x64');
const ready = path.join(artifacts, 'check-return-ready');
const exe = path.join(target, 'KairosCapture.exe');
const prep = path.join(artifacts, 'check-return-deployment-prep');
const settings = path.join(process.env.LOCALAPPDATA || '', 'KairosCapture/settings.json');
function validateBinding(file, base = root, release = ready) {
  if (!file) throw Error('Pending explicit --manifest from the independent release verifier is required');
  const binding = JSON.parse(fs.readFileSync(path.resolve(file), 'utf8'));
  if (binding.schema !== 'check-return-release/v1' || !engine.equalPath(binding.readyPath, release) || !Array.isArray(binding.files) || !Array.isArray(binding.productSources)) throw Error('Pending invalid release verifier manifest schema');
  const actual = engine.manifest(release);
  if (!engine.sameManifest(actual, binding.files)) throw Error('Pending ready release differs from verifier manifest');
  for (const required of ['src/KairosCapture/AppSettings.cs', 'src/KairosCapture/Capture/ReturnChord.cs', 'src/KairosCapture/Capture/HotkeyGesture.cs']) {
    if (!binding.productSources.some(f => f.path === required)) throw Error('Pending verifier manifest lacks source-backed settings contract');
  }
  for (const source of binding.productSources) {
    if (typeof source.path !== 'string' || !source.path.startsWith('src/KairosCapture/') || source.path.includes('..')) throw Error('Pending invalid source binding path');
    const absolute = engine.requireSafePath(base, path.resolve(base, source.path));
    const bytes = fs.readFileSync(absolute);
    if (source.sha256 !== engine.sha(bytes) || source.bytes !== bytes.length) throw Error('Pending source changed after release verification');
  }
  if (actual.some(f => /(^|\/)(settings\.json|\.settings-|.*account.*\.json)/i.test(f.path)) || !actual.some(f => f.path === 'KairosCapture.exe')) throw Error('Pending unsafe release layout');
  return { ...binding, file: path.resolve(file), sha256: engine.sha(fs.readFileSync(file)) };
}
function rpc(config, request) {
  const response = spawnSync(config.dotnet, [config.helper, '--rpc', config.pipe, JSON.stringify(request)], {
    windowsHide: true, encoding: 'utf8', timeout: 15000, env: { ...process.env, DOTNET_ROOT: path.dirname(config.dotnet) }
  });
  if (response.status !== 0 || response.error) throw Error('Live adapter response uncertain. No retry. ' + (response.error?.message || response.stderr));
  const decoded = JSON.parse(response.stdout);
  config.onEffects?.(decoded.effects);
  if (!decoded.ok) throw Error(decoded.error);
  return decoded.result;
}
function worker(configFile) {
  const config = JSON.parse(fs.readFileSync(configFile));
  if (!engine.equalPath(config.exe, exe) || !engine.equalPath(config.target, target) || !engine.equalPath(config.ready, ready) || !engine.equalPath(config.root, artifacts)) throw Error('Unexpected live transaction paths');
  engine.requireSafePath(prep, config.receipt);
  const binding = validateBinding(config.manifest);
  let hostEffects = null;
  config.onEffects = effects => { hostEffects = effects; };
  const adapter = { kind: 'retained-live', observe: () => rpc(config, { method: 'observe' }),
    stopExact: identity => { validateBinding(config.manifest); return rpc(config, { method: 'stop', identity }); },
    startExact: standard => {
      validateBinding(config.manifest);
      if (!engine.sameManifest(engine.manifest(target), binding.files)) throw Error('Pending installed manifest changed before launch');
      return rpc(config, { method: 'start', path: standard });
    } };
  let result;
  try { result = engine.runTransaction({ root: artifacts, target, ready, adapter }); }
  catch (error) { result = { state: error.message.startsWith('Pending') ? 'Pending' : 'Failed', error: error.message }; }
  result = { ...result, hostEffects, releaseBinding: { path: binding.file, sha256: binding.sha256 }, receipt: config.receipt, endedUtc: new Date().toISOString() };
  fs.writeFileSync(config.receipt, JSON.stringify(result, null, 2) + '\n');
  process.stdout.write(JSON.stringify(result, null, 2) + '\n');
  process.exitCode = result.state === 'Deployed' ? 0 : result.state === 'Pending' ? 2 : 1;
}
function main(args) {
  if (args[0] === '--worker' && args.length === 2) return worker(args[1]);
  const aliases = { '-PreflightOnly': '--preflight' };
  args = args.map(arg => aliases[arg] || arg);
  const mode = args.shift();
  if (!['--observe', '--preflight', '--deploy'].includes(mode)) throw Error('Use --observe, --preflight [-PreflightOnly], or --deploy --manifest PATH');
  let manifestFile;
  if (args.length) {
    if (args.length !== 2 || args[0] !== '--manifest') throw Error('Unknown command options');
    manifestFile = path.resolve(args[1]);
  }
  if (mode === '--deploy' || manifestFile) validateBinding(manifestFile);
  if (!path.isAbsolute(settings) || !process.env.LOCALAPPDATA) throw Error('Pending LOCALAPPDATA settings path unavailable');
  engine.requireSafePath(artifacts, target); engine.requireSafePath(artifacts, ready);
  const helper = build();
  if (mode !== '--deploy') {
    const observed = spawnSync(helper.dotnet, [helper.dll, mode, exe, settings], { windowsHide: true, encoding: 'utf8', timeout: 15000, env: helper.env });
    if (observed.error) throw observed.error;
    const result = JSON.parse(observed.stdout);
    process.stdout.write(JSON.stringify({ ...result, releaseBound: Boolean(manifestFile) }) + '\n');
    process.stderr.write(observed.stderr || ''); process.exitCode = observed.status ?? 1;
    return;
  }
  const directory = path.join(prep, 'runs/live-' + new Date().toISOString().replace(/[:.]/g, '-') + '-' + crypto.randomUUID());
  engine.requireSafePath(artifacts, directory); fs.mkdirSync(directory, { recursive: true });
  const configFile = path.join(directory, 'host.json');
  const config = { exe, settings, pipe: 'check-return-' + crypto.randomUUID(), node: process.execPath, worker: __filename, config: configFile,
    dotnet: helper.dotnet, helper: helper.dll, root: artifacts, target, ready, manifest: manifestFile, receipt: path.join(directory, 'receipt.json') };
  fs.writeFileSync(configFile, JSON.stringify(config, null, 2));
  const deployed = spawnSync(helper.dotnet, [helper.dll, '--host', configFile], { windowsHide: true, encoding: 'utf8', env: helper.env });
  fs.writeFileSync(path.join(directory, 'host.stdout.txt'), deployed.stdout || '');
  fs.writeFileSync(path.join(directory, 'host.stderr.txt'), deployed.stderr || '');
  fs.writeFileSync(path.join(directory, 'exit.json'), JSON.stringify({ exitCode: deployed.status, error: deployed.error?.message || null }));
  process.stdout.write(deployed.stdout || ''); process.stderr.write(deployed.stderr || '');
  if (deployed.error) throw deployed.error;
  process.exitCode = deployed.status ?? 1;
}
module.exports = { validateBinding, rpc };
if (require.main === module) {
  try { main(process.argv.slice(2)); }
  catch (error) { process.stdout.write(JSON.stringify({ state: error.message.startsWith('Pending') ? 'Pending' : 'Failed', reason: error.message }) + '\n'); process.exitCode = error.message.startsWith('Pending') ? 2 : 1; }
}
