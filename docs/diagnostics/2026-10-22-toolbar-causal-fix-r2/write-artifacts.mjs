import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const directory = path.dirname(fileURLToPath(import.meta.url));
const checkout = path.resolve(directory, '../../..');
process.chdir(checkout);
const prefix = path.relative(checkout, directory).replaceAll('\\', '/');
const read = p => JSON.parse(fs.readFileSync(p, 'utf8').replace(/^\uFEFF/, ''));
const sha = p => crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex').toUpperCase();
const copied = read(path.join(directory, 'copy-identity.json'));
const added = [
    'tests/ToolbarProbeFixture/Round1Reference.cs',
    'tests/ToolbarProbeFixture/CompleteCallbackMeasurement.cs',
    ...['run-series.ps1', 'analyze-results.mjs', 'verify-safety.ps1', 'write-artifacts.mjs', 'HANDOFF.md', 'MATRIX.md'].map(p => prefix + '/' + p)
];
const changed = [...copied.files.filter(f => sha(f.path) !== f.copiedSha256).map(f => f.path), ...added];
let diff = '';
const records = [];
for (const p of [...copied.files.map(f => f.path), ...added]) {
    const old = copied.files.find(f => f.path === p);
    records.push({ path: p, beforeSha256: old?.copiedSha256 ?? null, afterSha256: sha(p), changed: changed.includes(p) });
}
for (const p of changed) {
    const old = copied.files.find(f => f.path === p);
    const source = old ? path.join(directory, 'before', p) : '/dev/null';
    const result = spawnSync('git', ['-c', 'core.autocrlf=false', 'diff', '--no-index', '--', source, p], { encoding: 'utf8' });
    if (![0, 1].includes(result.status)) throw new Error(result.stderr);
    const lines = result.stdout.split('\n');
    if (lines.length > 1) lines[0] = `diff --git a/${p} b/${p}`;
    for (let i = 1; i < lines.length; i++) {
        if (lines[i].startsWith('--- ')) lines[i] = old ? `--- a/${p}` : '--- /dev/null';
        if (lines[i].startsWith('+++ ')) lines[i] = `+++ b/${p}`;
    }
    diff += lines.join('\n');
}
fs.writeFileSync(path.join(directory, 'fix.diff'), diff);
const build = read(path.join(directory, 'final/baseline-run.json'));
const series = read(path.join(directory, 'final/series-commands.json'));
const safety = read(path.join(directory, 'final-safety.json'));
const summary = read(path.join(directory, 'summary.json'));
const sourceFiles = [...series.sources.map(f => ({ ...f, finalSha256: sha(f.path), unchangedSinceMeasurement: sha(f.path) === f.sha256 }))];
const manifest = {
    recordedUtc: new Date().toISOString(), checkout, head: build.actualHead,
    base: '4a888a07fd5bd7ab8cbe9e8f0529ae6e39ea7750',
    round: 'review-fix 2 of maximum 3, Sol-xhigh diagnosis stage 1',
    integratedRound1ManifestSha256: copied.manifestSha256,
    files: records, allMeasuredSourceFiles: sourceFiles,
    fixDiffSha256: sha(path.join(directory, 'fix.diff')),
    buildCommands: build.commands, buildBinaries: build.binaries,
    seriesCommands: series.commands, fixtureBinaries: series.binaries,
    productAssemblySha256: sha(path.join(directory, 'final/bin/KairosCapture.dll')),
    fixtureAssemblySha256: sha(path.join(directory, 'final/fixture/bin/ToolbarProbeFixture.dll')),
    selfTests: read(path.join(directory, 'final/self-test/self-test.json')),
    statuses: {
        releaseBuild: 'pass', existingTenSuites: 'pass', nativeCompleteProcesses: summary.acceptedProcesses,
        nativePlannedProcesses: series.plannedProcesses, boundedSeries: 'fail at run-03 foreground guard; no native retries',
        exactReferenceParity: 'pass in both completed processes, initial and recheck, normal and large',
        fullRenderSampledRgbParity: 'pass with zero RGB differences in both completed processes',
        remainingRuns: 'could not run after mandatory safety stop',
        findingA: summary.findingA,
        historicalCause: 'OPEN', cleanupAndSourceIdentity: safety.cleanupAndSourceIdentityPassed,
        foregroundSafety: 'fail retained in run-03', independentReview: 'not performed; parent owns review and verifier'
    },
    commitCreated: false, pushed: false, pullRequestCreated: false, delegatedTasks: 0
};
fs.writeFileSync(path.join(directory, 'final-manifest.json'), JSON.stringify(manifest, null, 2) + '\n');
console.log(JSON.stringify({ changed, diffSha256: manifest.fixDiffSha256,
    measuredSourcesUnchanged: sourceFiles.every(f => f.unchangedSinceMeasurement), cleanup: safety.cleanupAndSourceIdentityPassed }, null, 2));
