const fs = require('node:fs');
const path = require('node:path');
const cp = require('node:child_process');
const root = 'C:\\Users\\Axel_desktop\\.t3\\worktrees\\kapture\\t3-34d52133';
const sdk = 'C:\\Users\\Axel_desktop\\.t3\\projects\\clockify\\.dotnet';
const evidence = path.join(root, 'docs/diagnostics/2026-10-29-check-return-hotkey/implementation');
const work = path.join(root, 'artifacts/check-return-work');
const project = path.join(root, 'src/KairosCapture/KairosCapture.csproj');
const fixture = path.join(root, 'tests/CheckReturnFixture/CheckReturnFixture.csproj');
const env = { ...process.env, DOTNET_ROOT: sdk, DOTNET_CLI_HOME: path.join(work, 'cli-home'),
  DOTNET_CLI_TELEMETRY_OPTOUT: '1', DOTNET_SKIP_FIRST_TIME_EXPERIENCE: '1', DOTNET_NOLOGO: '1',
  TEMP: path.join(work, 'temp'), TMP: path.join(work, 'temp'), NUGET_PACKAGES: path.join(work, 'packages'), DOTNET_BUNDLE_EXTRACT_BASE_DIR: path.join(work, 'bundle') };
fs.mkdirSync(env.TEMP, { recursive: true });
function run(name, args, extraEnv = {}, exe = path.join(sdk, 'dotnet.exe')) {
  for (const extension of ['.log', '.command.json']) {
    const file = path.join(evidence, name + extension);
    if (fs.existsSync(file)) fs.renameSync(file, path.join(evidence, name + '.previous-' + Date.now() + extension));
  }
  const result = cp.spawnSync(exe, args, { cwd: root, env: { ...env, ...extraEnv }, windowsHide: true, encoding: 'utf8', maxBuffer: 20 * 1024 * 1024 });
  fs.writeFileSync(path.join(evidence, name + '.log'), (result.stdout || '') + (result.stderr || ''));
  fs.writeFileSync(path.join(evidence, name + '.command.json'), JSON.stringify({ exe, args, cwd: root,
    exitCode: result.status, error: result.error?.message || null, temp: env.TEMP, diagnosticLogs: extraEnv.KAIROS_DIAGNOSTIC_LOG_DIRECTORY || null }, null, 2));
  process.stdout.write((result.stdout || '') + (result.stderr || ''));
  process.exitCode = result.status ?? 1;
}
const mode = process.argv[2];
if (mode === 'guard') {
  const file = path.join(root, 'src/KairosCapture/Capture/CaptureService.cs');
  const text = fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n');
  const start = text.indexOf('        Visibility visibility =');
  const end = text.indexOf('    // Requires the shell');
  const body = text.slice(start, end);
  const cleanupStart = body.indexOf('                overlay?.Cancel();');
  const cleanupEnd = body.indexOf('            }\n            finally\n            {\n                Interlocked.Exchange');
  if ([start, end, cleanupStart, cleanupEnd].some(value => value < 0)) throw new Error('Capture guard edit anchors missing');
  const before = body.slice(0, cleanupStart).replace('        finally\n        {\n            try\n            {\n', '        finally\n        {\n');
  const cleanup = body.slice(cleanupStart, cleanupEnd).replace(/^    /gm, '');
  const guarded = (before + cleanup + '        }\n').trimEnd().replace(/^/gm, '    ');
  fs.writeFileSync(file, text.slice(0, start) + '        try\n        {\n' + guarded + '\n        }\n        finally\n        {\n            Interlocked.Exchange(ref _capturing, 0);\n            CaptureStateChanged?.Invoke(null, EventArgs.Empty);\n        }\n    }\n\n' + text.slice(end));
} else if (mode === 'build') run('product-build-final', ['build', project, '-c', 'Release', '--nologo', '-warnaserror']);
else if (mode === 'fixture-build') run('fixture-build-final', ['build', fixture, '-c', 'Release', '--nologo', '-warnaserror']);
else if (mode === 'safe') run('safe-run-2', [path.join(root, 'src/KairosCapture/bin/Release/net10.0-windows/KairosCapture.dll'), '--self-test-safe', path.join(evidence, 'safe-run-2')],
  { KAIROS_DIAGNOSTIC_LOG_DIRECTORY: path.join(evidence, 'safe-run-2/logs') });
else if (mode === 'fixture-safe') run('fixture-safe', [path.join(root, 'tests/CheckReturnFixture/bin/Release/net10.0-windows/CheckReturnFixture.dll'), '--safe', path.join(evidence, 'fixture-safe')]);
else if (mode === 'publish') run('publish', ['publish', project, '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true',
  '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true', '--nologo', '-warnaserror', '-o', path.join(root, 'artifacts/check-return-ready')]);
else if (mode === 'ready-safe') run('ready-safe', ['--self-test-safe', path.join(evidence, 'ready-safe')],
  { KAIROS_DIAGNOSTIC_LOG_DIRECTORY: path.join(evidence, 'ready-safe/logs') }, path.join(root, 'artifacts/check-return-ready/KairosCapture.exe'));
else throw new Error('Unknown safe evidence command');
