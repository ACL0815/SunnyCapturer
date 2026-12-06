'use strict';
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const { spawnSync, spawn } = require('node:child_process');
const engine = require('./Deployment.Engine.cjs');
const { build, root } = require('./Build-LiveHost.cjs');
const { validateBinding: validate, freezeBinding } = require('./Release.Binding.cjs');
const artifacts = path.join(root, 'artifacts');
const target = path.join(artifacts, 'KairosCapture-win-x64');
const ready = path.join(artifacts, 'check-return-ready');
const exe = path.join(target, 'KairosCapture.exe');
const prep = path.join(artifacts, 'check-return-deployment-prep');
const settings = path.join(process.env.LOCALAPPDATA || '', 'KairosCapture/settings.json');
const validateBinding = (file, base = root, release = ready, expectedHash) => validate(file, base, release, expectedHash);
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
  const frozen = freezeBinding(config.manifest, root, ready, config.bindingHash);
  const binding = frozen.binding;
  let hostEffects = null;
  config.onEffects = effects => { hostEffects = effects; };
  const adapter = { kind: 'retained-live', observe: () => rpc(config, { method: 'observe' }),
    stopExact: identity => { frozen.revalidate(); return rpc(config, { method: 'stop', identity }); },
    effects: () => rpc(config, { method: 'effects' }),
    startExact: (standard, files) => {
      if (!engine.sameManifest(engine.manifest(target), files)) throw Error('Pending complete frozen installation changed before launch');
      return rpc(config, { method: 'start', path: standard, files });
    } };
  let result;
  try { result = engine.runTransaction({ root: artifacts, target, ready, adapter, frozen }); }
  catch (error) { result = { state: error.message.startsWith('Pending') ? 'Pending' : 'Failed', error: error.message }; }
  result = { ...result, hostEffects, releaseBinding: { path: binding.file, sha256: binding.sha256, verifierReceipt: binding.verifierReceipt,
    buildInputsSha256: engine.sha(JSON.stringify(binding.buildInputs)), filesSha256: engine.sha(JSON.stringify(binding.files)) }, receipt: config.receipt, endedUtc: new Date().toISOString() };
  fs.writeFileSync(config.receipt, JSON.stringify(result, null, 2) + '\n');
  process.stdout.write(JSON.stringify(result, null, 2) + '\n');
  process.exitCode = result.state === 'Deployed' ? 0 : result.state === 'Pending' ? 2 : 1;
}
function runHost(executable, args, { directory, env, timeout = 45000 }) {
  const output = path.join(directory, 'host.stdout.txt'), errors = path.join(directory, 'host.stderr.txt');
  const out = fs.openSync(output, 'w'), err = fs.openSync(errors, 'w');
  let host;
  try { host = spawn(executable, args, { windowsHide: true, detached: true, stdio: ['ignore', out, err], env }); }
  finally { fs.closeSync(out); fs.closeSync(err); }
  return new Promise(resolve => {
    let done = false;
    const finish = value => {
      if (done) return; done = true; clearTimeout(timer);
      resolve({ ...value, pid: host.pid, stdout: fs.readFileSync(output, 'utf8'), stderr: fs.readFileSync(errors, 'utf8') });
    };
    // A deadline releases the caller. It never kills a filesystem consistency transaction.
    const timer = setTimeout(() => { host.unref(); finish({ status: null, timedOut: true, transactionMayContinue: true }); }, timeout);
    host.once('error', error => finish({ status: null, error: error.message }));
    host.once('exit', (status, signal) => finish({ status, signal, timedOut: false }));
  });
}
async function main(args) {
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
  const initial = mode === '--deploy' || manifestFile ? validateBinding(manifestFile) : null;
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
    dotnet: helper.dotnet, helper: helper.dll, root: artifacts, target, ready, manifest: manifestFile,
    bindingHash: initial.sha256, receipt: path.join(directory, 'receipt.json') };
  fs.writeFileSync(configFile, JSON.stringify(config, null, 2));
  fs.writeFileSync(path.join(directory, 'frozen-release.json'), Buffer.from(initial.bytesBase64, 'base64'));
  const deployed = await runHost(helper.dotnet, [helper.dll, '--host', configFile], { directory, env: helper.env });
  fs.writeFileSync(path.join(directory, 'exit.json'), JSON.stringify({ exitCode: deployed.status, error: deployed.error || null,
    timedOut: deployed.timedOut, hostPid: deployed.pid, transactionMayContinue: deployed.transactionMayContinue || false }));
  process.stdout.write(deployed.stdout || ''); process.stderr.write(deployed.stderr || '');
  if (deployed.timedOut) {
    process.stdout.write(JSON.stringify({ state: 'Pending', reason: 'Host deadline reached. Transaction may still be recovering. Do not retry.', hostPid: deployed.pid, receipt: config.receipt }) + '\n');
    process.exitCode = 2; return;
  }
  if (deployed.error) throw Error(deployed.error);
  process.exitCode = deployed.status ?? 1;
}
module.exports = { validateBinding, rpc, runHost };
if (require.main === module) {
  main(process.argv.slice(2)).catch(error => {
    process.stdout.write(JSON.stringify({ state: error.message.startsWith('Pending') ? 'Pending' : 'Failed', reason: error.message }) + '\n'); process.exitCode = error.message.startsWith('Pending') ? 2 : 1;
  });
}
