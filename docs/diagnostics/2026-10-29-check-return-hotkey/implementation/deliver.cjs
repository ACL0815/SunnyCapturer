const fs = require('node:fs');
const path = require('node:path');
const cp = require('node:child_process');
const crypto = require('node:crypto');
const root = 'C:\\Users\\Axel_desktop\\.t3\\worktrees\\kapture\\t3-34d52133';
const evidence = path.join(root, 'docs/diagnostics/2026-10-29-check-return-hotkey/implementation');
const mainDocs = 'C:\\Users\\Axel_desktop\\.t3\\projects\\kapture\\docs\\diagnostics\\2026-10-29-check-return-hotkey';
const sourceFiles = [
  'src/KairosCapture/App.xaml.cs', 'src/KairosCapture/AppDiagnostics.cs', 'src/KairosCapture/AppSettings.cs',
  'src/KairosCapture/Capture/CaptureService.cs', 'src/KairosCapture/Capture/CheckReturnSelfChecks.cs',
  'src/KairosCapture/Capture/CheckReturnSession.cs', 'src/KairosCapture/Capture/NativeCheckReturnDesktop.cs',
  'src/KairosCapture/Capture/ReturnChord.cs', 'src/KairosCapture/Capture/OverlaySelfChecks.cs',
  'src/KairosCapture/KairosCapture.csproj', 'src/KairosCapture/MainWindow.xaml', 'src/KairosCapture/MainWindow.xaml.cs',
  'tests/CheckReturnFixture/CheckReturnFixture.csproj', 'tests/CheckReturnFixture/Program.cs', 'tests/CheckReturnFixture/README.md'
];
const hash = file => crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
function git(args, env = process.env) {
  const result = cp.spawnSync('git', ['-C', root, ...args], { cwd: root, env, windowsHide: true, encoding: 'utf8', maxBuffer: 40 * 1024 * 1024 });
  if (result.status !== 0) throw new Error('git ' + args.join(' ') + '\n' + result.stderr + result.stdout);
  return result.stdout;
}
function write(name, value) { fs.writeFileSync(path.join(evidence, name), JSON.stringify(value, null, 2)); }
function inventory(directory) {
  return fs.readdirSync(directory, { withFileTypes: true }).flatMap(entry => {
    const file = path.join(directory, entry.name);
    return entry.isDirectory() ? inventory(file) : [{ path: path.relative(root, file).replaceAll('\\', '/'), bytes: fs.statSync(file).size, sha256: hash(file) }];
  });
}
if (process.argv[2] === 'prepare') {
  for (const relative of sourceFiles.filter(file => !file.endsWith('.md'))) {
    const file = path.join(root, relative);
    const normalized = fs.readFileSync(file, 'utf8').replace(/\r\n/g, '\n').replace(/[ \t]+$/gm, '').replace(/\n/g, '\r\n');
    fs.writeFileSync(file, normalized);
  }
  fs.mkdirSync(path.join(evidence, 'reference'), { recursive: true });
  for (const name of ['USER-SAFETY.md', 'design-decision.md', 'safe-test-audit.md', 'grounding.md'])
    fs.copyFileSync(path.join(mainDocs, name), path.join(evidence, 'reference', name));
  fs.copyFileSync(path.join(mainDocs, 'baseline/runs/instrumented-20261029T143102129/main-foreground.focus.jsonl'), path.join(evidence, 'reference/main-foreground.focus.jsonl'));
  fs.writeFileSync(path.join(evidence, 'diff-check.log'), git(['diff', '--check', '--', ...sourceFiles.map(file => path.join(root, file))]));
  write('source-files.json', sourceFiles.map(file => ({ path: file, sha256: hash(path.join(root, file)) })));
} else if (process.argv[2] === 'patch') {
  const index = path.join(evidence, 'source-only.index');
  if (fs.existsSync(index)) throw new Error('Temporary source index already exists');
  const env = { ...process.env, GIT_INDEX_FILE: index };
  const realIndex = git(['rev-parse', '--git-path', 'index']).trim();
  const before = fs.existsSync(realIndex) ? hash(realIndex) : null;
  try {
    git(['read-tree', 'HEAD'], env);
    git(['add', '--', ...sourceFiles.map(file => path.join(root, file))], env);
    const patch = git(['diff', '--cached', '--binary', '--full-index', '--', ...sourceFiles.map(file => path.join(root, file))], env);
    fs.writeFileSync(path.join(evidence, 'check-return-source.patch'), patch);
    fs.writeFileSync(path.join(evidence, 'source-stat.txt'), git(['diff', '--cached', '--stat'], env));
  } finally { if (fs.existsSync(index)) fs.unlinkSync(index); }
  const after = fs.existsSync(realIndex) ? hash(realIndex) : null;
  if (before !== after) throw new Error('Real worktree index changed');
  git(['apply', '--reverse', '--check', path.join(evidence, 'check-return-source.patch')]);
  write('patch.json', { path: path.join(evidence, 'check-return-source.patch'), sha256: hash(path.join(evidence, 'check-return-source.patch')),
    base: git(['rev-parse', 'HEAD']).trim(), files: sourceFiles, realIndexUnchanged: true, reverseApplyCheckExitCode: 0,
    excluded: ['docs/diagnostics/**', 'artifacts/**'] });
} else if (process.argv[2] === 'manifest') {
  const ready = inventory(path.join(root, 'artifacts/check-return-ready'));
  const readyDirectorySha256 = crypto.createHash('sha256').update(ready.map(file => file.path + '\t' + file.sha256 + '\n').join('')).digest('hex');
  const checks = JSON.parse(fs.readFileSync(path.join(evidence, 'ready-safe/self-test.json'), 'utf8'));
  const commands = fs.readdirSync(evidence).filter(name => name.endsWith('.command.json')).map(name => ({ file: name, ...JSON.parse(fs.readFileSync(path.join(evidence, name), 'utf8')) }));
  write('release.json', { directory: path.join(root, 'artifacts/check-return-ready'), directorySha256: readyDirectorySha256, files: ready });
  write('verification.json', { safePassed: checks.passed, safeGroups: checks.checks.map(check => ({ name: check.name, status: check.status, errors: check.errors })),
    native: checks.nativeChecks, nativeModeExecuted: false, nativeIdleGateQueried: false, protectedInstanceTouched: false, deploymentPerformed: false,
    commands, sourceFiles: sourceFiles.map(file => ({ path: file, sha256: hash(path.join(root, file)) })) });
  const changed = git(['ls-files', '--modified', '--others', '--exclude-standard']).trim().split('\n').filter(Boolean);
  write('changed-files.json', { contentFiles: changed, generatedRelease: ready,
    note: 'Ignored build caches and intermediate outputs are under artifacts/check-return-work, src/**/bin, src/**/obj and tests/**/bin or obj. Evidence inventory excludes itself.' });
  write('evidence-files.json', inventory(evidence).filter(file => !file.path.endsWith('/evidence-files.json')));
  console.log(JSON.stringify({ ready: path.join(root, 'artifacts/check-return-ready'), readyDirectorySha256,
    exe: ready.find(file => file.path.endsWith('/KairosCapture.exe')), patch: JSON.parse(fs.readFileSync(path.join(evidence, 'patch.json'), 'utf8')), safePassed: checks.passed }, null, 2));
} else throw new Error('Unknown delivery mode');
