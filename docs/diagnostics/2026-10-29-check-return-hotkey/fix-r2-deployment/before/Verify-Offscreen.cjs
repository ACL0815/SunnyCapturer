const fs = require('node:fs');
const path = require('node:path');
const { spawn } = require('node:child_process');

const root = 'C:\\Users\\Axel_desktop\\.t3\\projects\\kapture';
const output = path.join(root, 'artifacts', 'check-return-deployment-prep', 'verification');
fs.mkdirSync(output, { recursive: true });
const args = ['-NoLogo', '-NoProfile', '-NonInteractive', '-File', path.join(__dirname, 'Test-DeploymentGuards.ps1')];
const started = new Date().toISOString();
const child = spawn('C:\\Program Files\\PowerShell\\7\\pwsh.exe', args, {
  cwd: root,
  windowsHide: true,
  stdio: ['ignore', 'pipe', 'pipe'],
});
let stdout = '';
let stderr = '';
let finished = false;
let terminationRequested = false;
let terminationRequestAccepted = null;
const baseReceipt = {
  startedUtc: started,
  executable: 'C:\\Program Files\\PowerShell\\7\\pwsh.exe',
  args,
  pid: child.pid,
  windowsHide: true,
  productionAdapterInvoked: false,
  actualDeployment: 'Not run',
};
fs.writeFileSync(path.join(output, 'offscreen-start.json'), JSON.stringify(baseReceipt, null, 2));
child.stdout.setEncoding('utf8').on('data', data => { stdout += data; });
child.stderr.setEncoding('utf8').on('data', data => { stderr += data; });
function finish(exitCode, signal, error) {
  if (finished) return;
  finished = true;
  clearTimeout(timer);
  fs.writeFileSync(path.join(output, 'offscreen.stdout.txt'), stdout);
  fs.writeFileSync(path.join(output, 'offscreen.stderr.txt'), stderr);
  const receipt = { ...baseReceipt, endedUtc: new Date().toISOString(), exitCode, signal, error, terminationRequested, terminationRequestAccepted, terminationConfirmed: exitCode !== null && !error };
  fs.writeFileSync(path.join(output, 'offscreen-command.json'), JSON.stringify(receipt, null, 2));
  process.stdout.write(JSON.stringify(receipt, null, 2) + '\n' + stdout);
  process.stderr.write(stderr);
  process.exitCode = exitCode === 0 && !error ? 0 : 1;
}
const timer = setTimeout(() => {
  terminationRequested = true;
  terminationRequestAccepted = child.kill();
  child.stdout.destroy();
  child.stderr.destroy();
  child.unref();
  finish(null, 'timeout', 'The offscreen test process exceeded 45 seconds. No production adapter was invoked.');
}, 45000);
child.on('error', error => finish(null, null, error.message));
child.on('close', (code, signal) => finish(code, signal, null));
