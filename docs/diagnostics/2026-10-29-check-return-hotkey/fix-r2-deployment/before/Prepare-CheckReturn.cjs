'use strict';
const fs = require('node:fs');
const path = require('node:path');
const { spawnSync } = require('node:child_process');
const engine = require('./Deployment.Engine.cjs');
const { runTests } = require('./Test-Deployment.cjs');
const root = path.resolve(__dirname, '../../../..');
if (!engine.equalPath(root, 'C:\\Users\\Axel_desktop\\.t3\\projects\\kapture')) throw Error('Unexpected repository root');
const prep = path.join(root, 'artifacts/check-return-deployment-prep');
const ready = path.join(root, 'artifacts/check-return-ready');
const verification = path.join(prep, 'verification/node-' + new Date().toISOString().replace(/[:.]/g, '-') + '-' + process.pid);
const dotnetRoot = 'C:\\Users\\Axel_desktop\\.t3\\projects\\clockify\\.dotnet';
const dotnet = path.join(dotnetRoot, 'dotnet.exe');
const commands = [];
const startedUtc = new Date().toISOString();
function write(name, data) { fs.writeFileSync(path.join(verification, name), JSON.stringify(data, null, 2) + '\n'); }
function run(name, executable, args) {
  const result = spawnSync(executable, args, { cwd: root, windowsHide: true, encoding: 'utf8', timeout: 45000,
    env: { ...process.env, DOTNET_ROOT: dotnetRoot, DOTNET_CLI_TELEMETRY_OPTOUT: '1', DOTNET_NOLOGO: '1' } });
  const receipt = { name, executable, args, exitCode: result.status, signal: result.signal, error: result.error?.message ?? null, windowsHide: true };
  commands.push(receipt);
  fs.writeFileSync(path.join(verification, name + '.stdout.txt'), result.stdout || '');
  fs.writeFileSync(path.join(verification, name + '.stderr.txt'), result.stderr || '');
  write('commands.json', commands);
  if (result.status !== 0 || result.error) throw Error(name + ' failed. See ' + verification);
  return result.stdout;
}
function compile(name, sources, desktop = false) {
  const sdk = path.join(dotnetRoot, 'sdk/10.0.401/Roslyn/bincore/csc.dll');
  const runtime = path.join(dotnetRoot, 'shared/Microsoft.NETCore.App');
  const version = fs.readdirSync(runtime).filter(v => v.startsWith('10.')).sort((a, b) => a.localeCompare(b, undefined, { numeric: true })).at(-1);
  if (!version || !fs.existsSync(sdk)) throw Error('Required installed .NET 10 SDK/runtime unavailable');
  const framework = path.join(runtime, version);
  function managed(directory) { return fs.readdirSync(directory).filter(file => {
    if (!file.endsWith('.dll')) return false;
    const bytes = fs.readFileSync(path.join(directory, file));
    const pe = bytes.readUInt32LE(0x3c), optional = pe + 24;
    const directories = optional + (bytes.readUInt16LE(optional) === 0x20b ? 112 : 96);
    return bytes.readUInt32LE(directories + 14 * 8) !== 0;
  }).map(file => path.join(directory, file)); }
  const references = new Map(managed(framework).map(file => [path.basename(file), file]));
  if (desktop) for (const file of managed(path.join(dotnetRoot, 'shared/Microsoft.WindowsDesktop.App', version))) references.set(path.basename(file), file);
  const output = path.join(verification, name + '.dll');
  const rsp = path.join(verification, name + '.rsp');
  fs.writeFileSync(rsp, ['/nologo', '/nostdlib+', '/langversion:preview', '/nullable:enable', '/target:exe', '/out:' + JSON.stringify(output),
    ...[...references.values()].map(file => '/reference:' + JSON.stringify(file)), ...sources.map(file => JSON.stringify(file))].join('\n'));
  run(name + '-compile', dotnet, [sdk, '@' + rsp]);
  fs.writeFileSync(path.join(verification, name + '.runtimeconfig.json'), JSON.stringify({ runtimeOptions: { tfm: 'net10.0', framework: { name: desktop ? 'Microsoft.WindowsDesktop.App' : 'Microsoft.NETCore.App', version } } }));
  return output;
}
function main() {
  if (process.argv.length > 2) throw Error('This preparation command accepts no options. Live deployment and idle bypass are unavailable.');
  engine.requireSafePath(root, prep); engine.requireSafePath(root, ready);
  fs.mkdirSync(verification, { recursive: true });
  process.on('exit', exitCode => write('entry-command.json', { executable: process.execPath, args: process.argv.slice(1),
    shell: 'C:\\Windows\\System32\\cmd.exe', login: false, startedUtc, endedUtc: new Date().toISOString(), exitCode }));
  const archive = path.join(prep, 'legacy-pre-node');
  fs.mkdirSync(archive, { recursive: true });
  for (const name of ['README.md', 'REPORT.md', 'Deploy-CheckReturn.ps1']) {
    const destination = path.join(archive, name);
    if (!fs.existsSync(destination)) fs.copyFileSync(path.join(__dirname, name), destination);
  }
  for (const name of ['Prepare-CheckReturn.cjs', 'Deployment.Engine.cjs', 'Test-Deployment.cjs']) run('syntax-' + name, process.execPath, ['--check', path.join(__dirname, name)]);
  const tests = runTests(path.join(verification, 'injected'));
  write('injected-tests.json', tests);
  const helper = compile('Observe', [path.join(__dirname, 'Deployment.Native.cs'), path.join(__dirname, 'Observe.cs')]);
  const helperResult = JSON.parse(run('observe-helper-runtime', dotnet, [helper, '--self-test']));
  if (helperResult.nativeCalls !== 0 || helperResult.processEffects !== 0) throw Error('Unexpected helper effects');
  const sourceFiles = ['src/KairosCapture/AppSettings.cs', 'src/KairosCapture/Capture/ReturnChord.cs', 'src/KairosCapture/Capture/HotkeyGesture.cs'];
  const sourceCopies = sourceFiles.map(file => {
    const destination = path.join(verification, path.basename(file));
    fs.copyFileSync(path.join(root, file), destination);
    return destination;
  });
  const offline = compile('Settings.Offline', [path.join(__dirname, 'Settings.Offline.cs'), ...sourceCopies], true);
  const settings = JSON.parse(run('offline-settings-runtime', dotnet, [offline, path.join(verification, 'offline-fake-settings')]));
  const sourceHashes = sourceFiles.map((file, i) => ({ path: file, bytes: fs.statSync(sourceCopies[i]).size, sha256: engine.sha(fs.readFileSync(sourceCopies[i])) }));
  for (const source of sourceHashes) if (engine.sha(fs.readFileSync(path.join(root, source.path))) !== source.sha256) throw Error('MAIN source changed while snapshot was tested');
  write('offline-settings.json', { ...settings, sourceHashes });
  const release = engine.manifest(ready);
  if (release.length !== 2 || !release.some(f => f.path === 'KairosCapture.exe') || !release.some(f => f.path === 'KairosCapture.pdb')) throw Error('Expected complete single-file EXE plus PDB release');
  write('release-manifest.json', { schema: 'check-return-release/v1', readyPath: ready, files: release, productSources: sourceHashes,
    verification: 'preparation candidate only; independent verifier must bind the final fixround release' });
  const code = ['Prepare-CheckReturn.cjs', 'Deployment.Engine.cjs', 'Test-Deployment.cjs', 'Observe.cs', 'Settings.Offline.cs', 'Deployment.Native.cs', 'README.md', 'REPORT.md', 'Deploy-CheckReturn.ps1'];
  write('code-manifest.json', code.map(file => ({ path: file, sha256: engine.sha(fs.readFileSync(path.join(__dirname, file))) })));
  const result = { state: 'Prepared', preparationChecks: 'pass', injectedTests: tests.assertions, offlineSettingsCases: settings.cases,
    releaseReady: ready, releaseFormat: 'self-contained single-file EXE plus PDB', evidence: verification,
    liveDeploymentPerformed: false, livePreflightPerformed: false, userSettingsReadOrWritten: false,
    reason: 'Preparation passed. Deploy-CheckReturn.cjs --deploy --manifest PATH is the live deployment command. The independent verifier binds the final ready release. This preparation command never deploys.',
    nativeAcceptance: 'pending (idle window), pending user acceptance' };
  write('result.json', result);
  fs.writeFileSync(path.join(prep, 'latest-node-result.json'), JSON.stringify(result, null, 2) + '\n');
  process.stdout.write(JSON.stringify(result, null, 2) + '\n');
  process.exitCode = 0;
}
try { main(); } catch (error) { process.stderr.write(error.stack + '\n'); process.exitCode = 1; }
