import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { fileURLToPath } from 'node:url';
import { execFileSync } from 'node:child_process';

const directory = path.dirname(fileURLToPath(import.meta.url));
const checkout = path.resolve(directory, '../../..');
const implementation = path.join(checkout, 'docs/diagnostics/2026-10-22-toolbar-implementation');
const readJson = file => JSON.parse(fs.readFileSync(file, 'utf8').replace(/^\uFEFF/, ''));
const hash = data => crypto.createHash('sha256').update(data).digest('hex').toUpperCase();
const stats = values => {
    const sorted = values.toSorted((a, b) => a - b);
    const middle = Math.floor(sorted.length / 2);
    return { n: sorted.length, median: sorted.length % 2 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2,
        min: sorted[0], max: sorted.at(-1) };
};
const git = args => execFileSync('git', args, { cwd: checkout, encoding: 'utf8', maxBuffer: 8 * 1024 * 1024 }).trim();
const countFiles = directory => fs.readdirSync(directory, { withFileTypes: true }).reduce((count, item) =>
    count + (item.isDirectory() ? countFiles(path.join(directory, item.name)) : 1), 0);
const copy = readJson(path.join(directory, 'copy-manifest.json'));
const fixture = readJson(path.join(implementation, 'fixture/result.json'));
const checks = readJson(path.join(implementation, 'self-test/self-test.json'));
const commands = readJson(path.join(implementation, 'baseline-run.json'));
const native = Object.fromEntries(Object.entries(fixture.scenarios).map(([name, result]) => [name, {
    verdict: result.Verdict, reason: result.Reason, discriminative: result.Discriminative, present: result.Present,
    absent: result.Absent, controlsMatched: result.ControlsMatched, code: result.Code, captureMs: result.CaptureMs
}]));
const timing = samples => ({ first: samples[0], warmMaximumCallbackMs: stats(samples.slice(1).map(sample => sample.maxCallbackMs)),
    warmPrepareMs: stats(samples.slice(1).map(sample => sample.costs.find(cost => cost.Stage === 'prepare').Milliseconds)),
    warmRenderCallbackMs: stats(samples.slice(1).flatMap(sample => sample.costs.filter(cost => cost.Stage.startsWith('scene-patch-')).map(cost => cost.Milliseconds))),
    rgbDifferences: samples.map(sample => sample.differentRgb) });
const sourcePaths = [...copy.map(file => file.path), 'src/KairosCapture/KairosCapture.csproj',
    'src/KairosCapture/Capture/OverlaySelfChecks.cs', 'src/KairosCapture/Capture/ToolbarProbeRegressionChecks.cs',
    'tests/ToolbarProbeFixture/FullReferenceBaseline.cs'];
const extraDocs = ['docs/diagnostics/2026-10-22-toolbar-implementation/run-verification.ps1',
    'docs/diagnostics/2026-10-22-toolbar-implementation/run-screen-fixture.ps1',
    'docs/diagnostics/2026-10-22-toolbar-implementation/verification-environment.ps1',
    'docs/diagnostics/2026-10-22-toolbar-implementation/HANDOFF.md', 'docs/diagnostics/2026-10-22-toolbar-missing.md'];
const files = [];
let patch = '';
for (const relative of [...sourcePaths, ...extraDocs]) {
    const currentPath = path.join(checkout, relative);
    const beforePath = path.join(directory, 'before', relative);
    if (!fs.existsSync(beforePath)) {
        let before;
        try {
            if (relative.startsWith('docs/diagnostics/')) before = fs.readFileSync(path.join('C:/Users/Axel_desktop/.t3/projects/kapture', relative));
            else before = execFileSync('git', ['show', `HEAD:${relative}`], { cwd: checkout, stdio: ['ignore', 'pipe', 'ignore'] });
        } catch { before = null; }
        if (before) { fs.mkdirSync(path.dirname(beforePath), { recursive: true }); fs.writeFileSync(beforePath, before); }
    }
    const current = fs.readFileSync(currentPath);
    const before = fs.existsSync(beforePath) ? fs.readFileSync(beforePath) : null;
    const changed = before === null || hash(before) !== hash(current);
    files.push({ path: relative, beforeSha256: before && hash(before), afterSha256: hash(current), bytes: current.length, reviewFixChanged: changed });
    if (!changed) continue;
    let diff;
    try { diff = execFileSync('git', ['diff', '--no-index', '--no-ext-diff', '--no-color', '--binary', '--', before ? beforePath : '/dev/null', currentPath],
        { cwd: checkout, encoding: 'utf8', maxBuffer: 8 * 1024 * 1024, stdio: ['ignore', 'pipe', 'ignore'] }); }
    catch (error) { if (error.status !== 1) throw error; diff = error.stdout; }
    diff = diff.replace(/^diff --git .+$/m, `diff --git a/${relative} b/${relative}`)
        .replace(/^--- .+$/m, before ? `--- a/${relative}` : '--- /dev/null').replace(/^\+\+\+ .+$/m, `+++ b/${relative}`);
    patch += diff;
}
fs.writeFileSync(path.join(directory, 'fix.diff'), patch);
const manifest = { checkout, head: git(['rev-parse', 'HEAD']), recordedUtc: new Date().toISOString(), copiedIntegratedFiles: copy.length,
    sourcePaths, files, fixDiffSha256: hash(Buffer.from(patch)), build: { exit: commands.exitCode, commands: commands.commands,
        sdk: commands.sdk, sdkVersion: commands.sdkVersion, sourceFilesUnchanged: commands.sourceFilesUnchanged },
    selfTests: checks, native, fixtureExit: fixture.exitCode, productAssemblySha256: fixture.productAssemblySha256,
    binaryHashes: readJson(path.join(implementation, 'fixture/binary-hashes.json')),
    normal1024Scene: timing(fixture.normalReferenceSamples), large7680x2160Scene: timing(fixture.largeSceneComponent.samples),
    controlSearchProfileMs: stats(fixture.siteSelectionProfileMs), referenceCancellation: fixture.referenceCancellation,
    appearanceRecheck: fixture.appearanceRecheck, productionAdapter: fixture.productionAdapter,
    safety: { foregroundUnchangedAtExit: fixture.foregroundUnchangedAtExit, productProcessesBefore: fixture.productProcessesBefore,
        productProcessesAfter: fixture.productProcessesAfter, productOverlayHwndCreated: fixture.productOverlayHwndCreated,
        mouseCaptured: fixture.mouseCaptured, isolatedDiagnosticLogFiles: countFiles(path.join(implementation, 'diagnostic-logs')) },
    openFindings: ['A remains open. Splitting RTBs preserves semantics but measured control-site discovery still dominates dispatcher callbacks. Two bounded corrections did not meet the intended callback reduction. Stop this case under the supplied repeat-failure rule.',
        'Successful product RegionOverlay HWND mapping, activation, mixed-DPI transitions, HDR and hardware compositor variants remain unverified.',
        'Parent integration, comment audit, both-family fix-diff review, fresh independent Sol-xhigh verification and the final disk matrix remain required before any local commit.'],
    independentReview: false, commitCreated: false, status: git(['status', '--short']) };
fs.writeFileSync(path.join(directory, 'final-manifest.json'), JSON.stringify(manifest, null, 2) + '\n');
console.log(JSON.stringify({ sourceFiles: sourcePaths.length, changedSourceFiles: files.filter(file => file.reviewFixChanged && /^(src|tests)\//.test(file.path)).length,
    buildExit: commands.exitCode, selfTestsPassed: checks.passed, fixtureExit: fixture.exitCode, native,
    normalWarmMs: manifest.normal1024Scene.warmMaximumCallbackMs, largeWarmMs: manifest.large7680x2160Scene.warmMaximumCallbackMs,
    controlSearchMs: manifest.controlSearchProfileMs, fixDiffSha256: manifest.fixDiffSha256, openFindings: manifest.openFindings }, null, 2));
