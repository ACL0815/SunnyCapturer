const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const { spawnSync } = require('node:child_process');

const root = path.resolve(__dirname, '../../../..');
const out = path.join(root, 'artifacts/check-return-parser-diagnosis');
const sdk = 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet';
fs.mkdirSync(out, { recursive: true });
for (const name of ['tmp', 'cli-home', 'nuget']) fs.mkdirSync(path.join(out, name), { recursive: true });
const env = {
  ...process.env,
  DOTNET_ROOT: sdk,
  DOTNET_CLI_HOME: path.join(out, 'cli-home'),
  NUGET_PACKAGES: path.join(out, 'nuget'),
  TMP: path.join(out, 'tmp'),
  TEMP: path.join(out, 'tmp'),
  DOTNET_SKIP_FIRST_TIME_EXPERIENCE: '1',
  DOTNET_CLI_TELEMETRY_OPTOUT: '1',
  DOTNET_GENERATE_ASPNET_CERTIFICATE: 'false',
  DOTNET_NOLOGO: '1'
};
delete env.KAIROS_DIAGNOSTIC_LOG_DIRECTORY;
const sourceFiles = [
  'src/KairosCapture/Capture/ReturnChord.cs',
  'src/KairosCapture/Capture/HotkeyGesture.cs',
  'src/KairosCapture/Capture/CheckReturnSession.cs',
  'src/KairosCapture/Capture/NativeCheckReturnDesktop.cs',
  'src/KairosCapture/Capture/CaptureService.cs',
  'src/KairosCapture/Capture/CheckReturnSelfChecks.cs',
  'src/KairosCapture/AppSettings.cs',
  'src/KairosCapture/MainWindow.xaml.cs',
  'src/KairosCapture/MainWindow.xaml'
];
const digest = file => crypto.createHash('sha256').update(fs.readFileSync(path.join(root, file))).digest('hex');
const before = Object.fromEntries(sourceFiles.map(file => [file, digest(file)]));
const runId = new Date().toISOString().replace(/[^0-9]/g, '');
const commandsPath = path.join(out, 'commands.json');
const commands = fs.existsSync(commandsPath) ? JSON.parse(fs.readFileSync(commandsPath, 'utf8')) : [];
function run(label, executable, args) {
  const result = spawnSync(executable, args, { cwd: root, env, windowsHide: true, encoding: 'utf8', timeout: 120000, maxBuffer: 8 * 1024 * 1024 });
  const stdoutFile = `${runId}-${label}.stdout.txt`, stderrFile = `${runId}-${label}.stderr.txt`;
  fs.writeFileSync(path.join(out, stdoutFile), result.stdout || '');
  fs.writeFileSync(path.join(out, stderrFile), result.stderr || '');
  const receipt = { runId, label, executable, args, exitCode: result.status, signal: result.signal, error: result.error?.message, stdoutFile, stderrFile };
  commands.push(receipt);
  console.log(JSON.stringify(receipt));
  fs.writeFileSync(commandsPath, JSON.stringify(commands, null, 2));
  if (result.status !== 0) throw new Error(`${label} failed. Read its isolated stdout and stderr.`);
  return result.stdout;
}
const sourceText = {};
for (const file of sourceFiles) {
  const text = fs.readFileSync(path.join(root, file), 'utf8');
  sourceText[file] = text.split(/\r?\n/).map((line, index) => `${index + 1}: ${line}`).join('\n');
}
fs.writeFileSync(path.join(out, 'source-evidence.json'), JSON.stringify(sourceText, null, 2));
run('sdk-version', path.join(sdk, 'dotnet.exe'), ['--version']);
run('build', path.join(sdk, 'dotnet.exe'), ['build', path.join(__dirname, 'ParserDiagnosis.csproj'), '-c', 'Release', '-warnaserror', '--nologo', '-p:BaseIntermediateOutputPath=' + path.join(out, 'obj') + path.sep]);
console.log(run('pure-harness', path.join(sdk, 'dotnet.exe'), [path.join(out, 'bin/Release/net10.0-windows/ParserDiagnosis.dll'), out]).trim());
const after = Object.fromEntries(sourceFiles.map(file => [file, digest(file)]));
const unchanged = sourceFiles.every(file => before[file] === after[file]);
fs.writeFileSync(path.join(out, 'identity.json'), JSON.stringify({ runtime: 'gpt-6.1-sol xhigh, in-thread diagnosis worker',
  generatedUtc: new Date().toISOString(), before, after, sourcesUnchanged: unchanged,
  harnessSha256: digest('docs/diagnostics/2026-10-29-check-return-hotkey/parser-diagnosis/Program.cs'),
  nativeSourceLinked: false, windowsCreated: 0, realInputEvents: 0, commands }, null, 2));
if (!unchanged) throw new Error('Source changed during observation. Diagnose against the captured identity before using this result.');
