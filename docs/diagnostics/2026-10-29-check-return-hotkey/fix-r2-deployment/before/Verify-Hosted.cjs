const fs = require('node:fs');
const path = require('node:path');
const { spawn } = require('node:child_process');

const root = 'C:\\Users\\Axel_desktop\\.t3\\projects\\kapture';
const output = path.join(root, 'artifacts', 'check-return-deployment-prep', 'verification', 'hosted-' + Date.now());
const shellRoot = 'C:\\Program Files\\PowerShell\\7';
const dotnetRoot = 'C:\\Program Files\\dotnet';
fs.mkdirSync(output, { recursive: true });

async function run(name, args, limit = 45000) {
  const startedUtc = new Date().toISOString();
  const child = spawn(path.join(dotnetRoot, 'dotnet.exe'), args, {
    cwd: root, windowsHide: true, stdio: ['ignore', 'pipe', 'pipe'],
  });
  return new Promise(resolve => {
    let stdout = '';
    let stderr = '';
    let finished = false;
    let terminationRequested = false;
    let terminationRequestAccepted = null;
    child.stdout.setEncoding('utf8').on('data', data => { stdout += data; });
    child.stderr.setEncoding('utf8').on('data', data => { stderr += data; });
    const finish = (exitCode, error) => {
      if (finished) return;
      finished = true;
      clearTimeout(timer);
      const receipt = { startedUtc, endedUtc: new Date().toISOString(), args, pid: child.pid, exitCode, error, windowsHide: true, terminationRequested, terminationRequestAccepted, terminationConfirmed: exitCode !== null && !error };
      fs.writeFileSync(path.join(output, name + '.json'), JSON.stringify(receipt, null, 2));
      fs.writeFileSync(path.join(output, name + '.stdout.txt'), stdout);
      fs.writeFileSync(path.join(output, name + '.stderr.txt'), stderr);
      process.stdout.write(JSON.stringify({ name, ...receipt }) + '\n' + stdout + stderr);
      resolve(exitCode === 0 && !error);
    };
    const timer = setTimeout(() => {
      terminationRequested = true;
      terminationRequestAccepted = child.kill();
      child.stdout.destroy(); child.stderr.destroy(); child.unref();
      finish(null, 'Timed out after ' + limit + ' milliseconds. Termination was requested for this exact owned verification child. Exit is not confirmed.');
    }, limit);
    child.on('error', error => finish(null, error.message));
    child.on('close', code => finish(code, null));
  });
}

(async () => {
  const frameworkRoot = path.join(dotnetRoot, 'shared', 'Microsoft.NETCore.App', '10.0.12');
  const references = fs.readdirSync(frameworkRoot).filter(file => {
    if (!file.endsWith('.dll')) return false;
    const bytes = fs.readFileSync(path.join(frameworkRoot, file));
    const pe = bytes.readUInt32LE(0x3c);
    const optional = pe + 24;
    const directories = optional + (bytes.readUInt16LE(optional) === 0x20b ? 112 : 96);
    return bytes.readUInt32LE(directories + 14 * 8) !== 0;
  }).map(file => path.join(frameworkRoot, file));
  references.push(path.join(shellRoot, 'System.Management.Automation.dll'));
  const host = path.join(output, 'OffscreenHost.dll');
  const rsp = path.join(output, 'offscreen-host.rsp');
  const native = path.join(output, 'Deployment.Native.dll');
  const compiler = path.join(dotnetRoot, 'sdk', '3.1.426', 'Roslyn', 'bincore', 'csc.dll');
  const options = ['/nologo', '/nostdlib+', '/target:exe', '/out:' + JSON.stringify(host), ...references.map(file => '/reference:' + JSON.stringify(file)), JSON.stringify(path.join(__dirname, 'OffscreenHost.cs'))];
  fs.writeFileSync(rsp, options.join('\n'));
  if (!await run('host-compile', [compiler, '@' + rsp])) { process.exitCode = 1; return; }
  const nativeRsp = path.join(output, 'offscreen-native.rsp');
  fs.writeFileSync(nativeRsp, ['/nologo', '/nostdlib+', '/target:library', '/out:' + JSON.stringify(native), ...references.map(file => '/reference:' + JSON.stringify(file)), JSON.stringify(path.join(__dirname, 'Deployment.Native.cs'))].join('\n'));
  if (!await run('native-compile', [compiler, '@' + nativeRsp])) { process.exitCode = 1; return; }
  const config = path.join(output, 'OffscreenHost.runtimeconfig.json');
  fs.writeFileSync(config, JSON.stringify({ runtimeOptions: { tfm: 'net10.0', framework: { name: 'Microsoft.NETCore.App', version: '10.0.12' }, additionalProbingPaths: [shellRoot] } }, null, 2));
  const hostedAssembly = path.join(output, 'System.Management.Automation.dll');
  if (!fs.existsSync(hostedAssembly)) fs.copyFileSync(path.join(shellRoot, 'System.Management.Automation.dll'), hostedAssembly);
  const mode = process.argv.includes('--syntax-only') ? '--syntax-only' : '--run-injected-tests';
  if (!await run(mode === '--syntax-only' ? 'syntax-only' : 'hosted-guards', ['exec', '--runtimeconfig', config, host, __dirname, mode])) process.exitCode = 1;
})().catch(error => { process.stderr.write(error.stack + '\n'); process.exitCode = 1; });
