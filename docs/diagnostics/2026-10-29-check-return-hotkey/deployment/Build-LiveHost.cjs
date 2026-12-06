'use strict';
const fs = require('node:fs');
const path = require('node:path');
const { spawnSync } = require('node:child_process');
const engine = require('./Deployment.Engine.cjs');
const root = path.resolve(__dirname, '../../../..');
if (!engine.equalPath(root, 'C:\\Users\\Axel_desktop\\.t3\\projects\\kapture')) throw Error('Unexpected MAIN repository root');
const dotnetRoot = 'C:\\Users\\Axel_desktop\\.t3\\projects\\clockify\\.dotnet';
const dotnet = path.join(dotnetRoot, 'dotnet.exe');
const env = { ...process.env, DOTNET_ROOT: dotnetRoot, DOTNET_CLI_TELEMETRY_OPTOUT: '1', DOTNET_NOLOGO: '1' };
function build() {
  const sources = ['Deployment.Native.cs', 'Deployment.Live.cs', 'Launch.Detached.cs'];
  const hashes = sources.map(file => ({ file, sha256: engine.sha(fs.readFileSync(path.join(__dirname, file))) }));
  const builderHash = engine.sha(fs.readFileSync(__filename));
  const key = engine.sha(JSON.stringify({ sources: hashes, builderHash }));
  const directory = path.join(root, 'artifacts/check-return-deployment-prep/live-host', key);
  engine.requireSafePath(path.join(root, 'artifacts'), directory);
  const dll = path.join(directory, 'Deployment.Live.dll');
  if (fs.existsSync(path.join(directory, 'build.json'))) {
    const receipt = JSON.parse(fs.readFileSync(path.join(directory, 'build.json')));
    if (JSON.stringify(receipt.sources) !== JSON.stringify(hashes) || receipt.dllSha256 !== engine.sha(fs.readFileSync(dll))) throw Error('Cached live host differs from build receipt');
    return { dotnet, dll, env, directory, hashes };
  }
  fs.mkdirSync(directory, { recursive: true });
  const sdk = path.join(dotnetRoot, 'sdk/10.0.401/Roslyn/bincore/csc.dll');
  const runtime = path.join(dotnetRoot, 'shared/Microsoft.NETCore.App');
  const version = fs.readdirSync(runtime).filter(v => v.startsWith('10.')).sort((a, b) => a.localeCompare(b, undefined, { numeric: true })).at(-1);
  if (!version || !fs.existsSync(sdk)) throw Error('Installed .NET 10 SDK/runtime unavailable');
  const framework = path.join(runtime, version);
  const references = fs.readdirSync(framework).filter(file => {
    if (!file.endsWith('.dll')) return false;
    const bytes = fs.readFileSync(path.join(framework, file));
    const pe = bytes.readUInt32LE(0x3c), optional = pe + 24;
    const directories = optional + (bytes.readUInt16LE(optional) === 0x20b ? 112 : 96);
    return bytes.readUInt32LE(directories + 14 * 8) !== 0;
  });
  const rsp = path.join(directory, 'compile.rsp');
  fs.writeFileSync(rsp, ['/nologo', '/warnaserror+', '/nostdlib+', '/langversion:preview', '/nullable:enable', '/target:exe', '/out:' + JSON.stringify(dll),
    ...references.map(file => '/reference:' + JSON.stringify(path.join(framework, file))),
    ...sources.map(file => JSON.stringify(path.join(__dirname, file)))].join('\n'));
  const result = spawnSync(dotnet, [sdk, '@' + rsp], { cwd: root, windowsHide: true, encoding: 'utf8', timeout: 45000, env });
  fs.writeFileSync(path.join(directory, 'compile.stdout.txt'), result.stdout || '');
  fs.writeFileSync(path.join(directory, 'compile.stderr.txt'), result.stderr || '');
  if (result.status !== 0 || result.error) throw Error('Live host compilation failed. See ' + directory);
  fs.writeFileSync(path.join(directory, 'Deployment.Live.runtimeconfig.json'), JSON.stringify({ runtimeOptions: { tfm: 'net10.0', framework: { name: 'Microsoft.NETCore.App', version } } }));
  fs.writeFileSync(path.join(directory, 'build.json'), JSON.stringify({ sources: hashes, builderHash, dllSha256: engine.sha(fs.readFileSync(dll)), compilerExit: result.status,
    compiler: { executable: dotnet, args: [sdk, '@' + rsp], exitCode: result.status, error: result.error?.message || null,
      stdout: path.join(directory, 'compile.stdout.txt'), stderr: path.join(directory, 'compile.stderr.txt'), warningsAsErrors: true } }, null, 2));
  return { dotnet, dll, env, directory, hashes };
}
module.exports = { build, root };
if (require.main === module) {
  try { const result = build(); process.stdout.write(JSON.stringify({ dll: result.dll, hashes: result.hashes }) + '\n'); }
  catch (error) { process.stderr.write(error.stack + '\n'); process.exitCode = 1; }
}
