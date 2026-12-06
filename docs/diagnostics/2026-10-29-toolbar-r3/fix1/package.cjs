const fs = require('fs');
const path = require('path');
const cp = require('child_process');
const crypto = require('crypto');
const root = path.resolve(process.argv[2]);
const relativeOutput = 'docs/diagnostics/2026-10-29-toolbar-r3-fix1-retry';
const output = path.join(root, relativeOutput);
const seed = JSON.parse(fs.readFileSync(path.join(output, 'seed-manifest.json')));
const sha = value => crypto.createHash('sha256').update(value).digest('hex').toUpperCase();
const hash = file => sha(fs.readFileSync(file));
const checks = [];
function git(args, accepted = [0], record = false) {
  const result = cp.spawnSync('git', args, {cwd: root, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024});
  if (record) checks.push({executable: 'git', arguments: args, exitCode: result.status, stdout: result.stdout, stderr: result.stderr});
  if (!accepted.includes(result.status)) throw new Error(JSON.stringify({args, exitCode: result.status, stderr: result.stderr}));
  return result.stdout;
}
const lines = value => value.trim().split('\n').filter(Boolean);
const fresh = lines(git(['ls-files', '--others', '--exclude-standard', '--', 'src', 'tests']));
const files = [...new Set([...lines(git(['diff', '--name-only', 'HEAD', '--', 'src', 'tests'])), ...fresh])].sort();
const allowed = new Set([...seed.files.map(f => f.path), 'src/KairosCapture/App.OverlayDiagnostics.cs', 'src/KairosCapture/Capture/ToolbarProbeMaximumChecks.cs']);
if (files.length !== 18 || files.some(f => !allowed.has(f))) throw new Error('Unexpected product file list.');
let full = git(['diff', '--binary', '--no-ext-diff', 'HEAD', '--', 'src', 'tests']);
for (const file of fresh) full += git(['diff', '--no-index', '--binary', '--', '/dev/null', file], [1]);
let fix = '';
const identities = [];
for (const file of files) {
  const final = fs.readFileSync(path.join(root, file));
  const head = cp.spawnSync('git', ['show', 'HEAD:' + file], {cwd: root, maxBuffer: 32 * 1024 * 1024});
  const original = path.join(output, 'original-r3', file);
  const manifest = seed.files.find(f => f.path === file);
  if (manifest && hash(original) !== manifest.parentR3Sha256) throw new Error('Original R3 source changed.');
  if (!manifest && head.status === 0) {
    fs.mkdirSync(path.dirname(original), {recursive: true}); fs.writeFileSync(original, head.stdout);
  }
  const baseline = fs.existsSync(original) ? path.relative(root, original).replaceAll('\\', '/') : null;
  const diff = git(['diff', '--no-index', '--binary', '--', baseline || '/dev/null', file], [0, 1]);
  fix += baseline ? diff.replaceAll('a/' + baseline, 'a/' + file) : diff;
  for (const [folder, data] of [['apply-full', head.status === 0 ? head.stdout : null], ['apply-fix', baseline ? fs.readFileSync(original) : null]]) {
    const target = path.join(output, folder, file);
    if (fs.existsSync(target)) throw new Error('Packaging verification directories must be fresh.');
    if (data) { fs.mkdirSync(path.dirname(target), {recursive: true}); fs.writeFileSync(target, data); }
  }
  identities.push({path: file, bytes: final.length, sha256: sha(final), headSha256: head.status === 0 ? sha(head.stdout) : null,
    originalR3Sha256: baseline ? hash(original) : null, predecessorSha256: manifest?.predecessorSha256 || null});
}
for (const [name, patch] of [['full-product.patch', full], ['fix-only.patch', fix]]) fs.writeFileSync(path.join(output, name), patch);
git(['diff', '--check', '--', 'src', 'tests'], [0], true);
git(['diff', '--cached', '--quiet'], [0], true);
for (const [name, folder] of [['full-product.patch', 'apply-full'], ['fix-only.patch', 'apply-fix']]) {
  const patch = path.join(output, name);
  git(['apply', '--reverse', '--check', patch], [0], true);
  git(['apply', '--check', '--directory=' + relativeOutput + '/' + folder, patch], [0], true);
  git(['apply', '--directory=' + relativeOutput + '/' + folder, patch], [0], true);
  for (const identity of identities) {
    const applied = fs.readFileSync(path.join(output, folder, identity.path));
    const actual = fs.readFileSync(path.join(root, identity.path));
    const normalize = data => data.toString('utf8').replaceAll('\r\n', '\n');
    if (normalize(applied) !== normalize(actual)) throw new Error('Reconstructed source differs. ' + identity.path);
    identity[folder === 'apply-full' ? 'fullAppliedSha256' : 'fixAppliedSha256'] = sha(applied);
  }
}
const patches = ['full-product.patch', 'fix-only.patch'].map(p => ({path: p, bytes: fs.statSync(path.join(output, p)).size, sha256: hash(path.join(output, p))}));
fs.writeFileSync(path.join(output, 'patch-manifest.json'), JSON.stringify({base: git(['rev-parse', 'HEAD']).trim(),
  files: identities, patches, checks, indexUntouched: true, reconstructedTextMatches: true}, null, 2) + '\n');
for (const [name, patch] of [['full-diffstat.txt', 'full-product.patch'], ['fix-diffstat.txt', 'fix-only.patch']])
  fs.writeFileSync(path.join(output, name), git(['apply', '--stat', path.join(output, patch)]));
console.log(JSON.stringify({files: files.length, patches, checks: checks.map(c => c.exitCode)}, null, 2));
