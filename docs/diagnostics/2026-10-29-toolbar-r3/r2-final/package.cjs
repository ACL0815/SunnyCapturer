const fs = require('fs');
const path = require('path');
const cp = require('child_process');
const crypto = require('crypto');
const root = path.resolve(process.argv[2]);
const previousRoot = path.resolve(process.argv[3]);
const output = __dirname;
const relativeOutput = path.relative(root, output).replaceAll('\\', '/');
const previousManifest = JSON.parse(fs.readFileSync(path.join(output, '../fix1/patch-manifest.json')));
const hash = data => crypto.createHash('sha256').update(data).digest('hex').toUpperCase();
const checks = [];
function git(args, accepted = [0]) {
    const result = cp.spawnSync('git', args, { cwd: root, encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 });
    checks.push({ arguments: args, exitCode: result.status, stderr: result.stderr });
    if (!accepted.includes(result.status)) throw new Error(JSON.stringify(checks.at(-1)));
    return result.stdout;
}
const lines = value => value.trim().split('\n').filter(Boolean);
const fresh = lines(git(['ls-files', '--others', '--exclude-standard', '--', 'src', 'tests']));
const files = [...new Set([...lines(git(['diff', '--name-only', 'HEAD', '--', 'src', 'tests'])), ...fresh])].sort();
if (files.length !== 18 || files.some(file => !previousManifest.files.some(entry => entry.path === file)))
    throw new Error('Unexpected product file list.');
let full = git(['diff', '--binary', '--no-ext-diff', 'HEAD', '--', 'src', 'tests']);
for (const file of fresh) full += git(['diff', '--no-index', '--binary', '--', '/dev/null', file], [1]);
let fix = '';
const identities = [];
for (const file of files) {
    const current = fs.readFileSync(path.join(root, file));
    const previous = fs.readFileSync(path.join(previousRoot, file));
    if (hash(previous) !== previousManifest.files.find(entry => entry.path === file).sha256)
        throw new Error('Previous source identity changed: ' + file);
    const baseline = path.join(output, 'baseline', file);
    if (fs.existsSync(baseline)) throw new Error('Packaging directories must be fresh.');
    fs.mkdirSync(path.dirname(baseline), { recursive: true });
    fs.writeFileSync(baseline, previous);
    const relativeBaseline = path.relative(root, baseline).replaceAll('\\', '/');
    fix += git(['diff', '--no-index', '--binary', '--', relativeBaseline, file], [0, 1])
        .replaceAll('a/' + relativeBaseline, 'a/' + file);
    const head = cp.spawnSync('git', ['show', 'HEAD:' + file], { cwd: root, maxBuffer: 16 * 1024 * 1024 });
    for (const [folder, data] of [['apply-full', head.status === 0 ? head.stdout : null], ['apply-fix', previous]]) {
        if (data) {
            const target = path.join(output, folder, file);
            fs.mkdirSync(path.dirname(target), { recursive: true });
            fs.writeFileSync(target, data);
        }
    }
    identities.push({ path: file, bytes: current.length, sha256: hash(current), previousSha256: hash(previous) });
}
for (const [name, data] of [['full-product.patch', full], ['fix-only.patch', fix]]) {
    fs.writeFileSync(path.join(output, name), data);
    const folder = name === 'full-product.patch' ? 'apply-full' : 'apply-fix';
    git(['apply', '--reverse', '--check', path.join(output, name)]);
    git(['apply', '--check', '--directory=' + relativeOutput + '/' + folder, path.join(output, name)]);
    git(['apply', '--directory=' + relativeOutput + '/' + folder, path.join(output, name)]);
    for (const identity of identities) {
        const applied = fs.readFileSync(path.join(output, folder, identity.path), 'utf8').replaceAll('\r\n', '\n');
        const actual = fs.readFileSync(path.join(root, identity.path), 'utf8').replaceAll('\r\n', '\n');
        if (applied !== actual) throw new Error('Patch reconstruction differs: ' + identity.path);
    }
    fs.writeFileSync(path.join(output, name.replace('.patch', '-stat.txt')), git(['apply', '--stat', path.join(output, name)]));
}
git(['diff', '--check', '--', 'src', 'tests']);
git(['diff', '--cached', '--quiet']);
const patches = ['full-product.patch', 'fix-only.patch'].map(file => ({ path: file, sha256: hash(fs.readFileSync(path.join(output, file))) }));
fs.writeFileSync(path.join(output, 'patch-manifest.json'), JSON.stringify({
    base: git(['rev-parse', 'HEAD']).trim(), previousRoot, files: identities, patches, checks, indexUntouched: true,
    reconstructionMatches: true
}, null, 2) + '\n');
console.log(JSON.stringify({ files: files.length, patches }, null, 2));
