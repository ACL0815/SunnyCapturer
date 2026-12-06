import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.dirname(fileURLToPath(import.meta.url));
const read = p => JSON.parse(fs.readFileSync(p, 'utf8').replace(/^\uFEFF/, ''));
const stats = values => {
    const sorted = [...values].sort((a, b) => a - b);
    const middle = Math.floor(sorted.length / 2);
    return sorted.length ? { n: sorted.length, median: sorted.length % 2 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2,
        min: sorted[0], max: sorted.at(-1) } : { n: 0 };
};
const maximum = row => Math.max(...row.callbacks.filter(c => c.Stages.length).map(c => c.ms));
const commands = read(path.join(root, 'final/series-commands.json'));
const retained = commands.commands.filter(c => c.name.startsWith('fixture-') && c.name !== 'fixture-build').map(c => {
    const directory = path.dirname(c.stdout);
    const result = path.join(directory, 'result.json');
    return { command: c, result: fs.existsSync(result) ? read(result) : null };
});
const accepted = retained.filter(x => x.command.exitCode === 0 && x.result?.exitCode === 0 && x.result.foregroundUnchangedAtExit);
const summary = {
    plannedProcesses: commands.plannedProcesses,
    completedProcesses: retained.length,
    acceptedProcesses: accepted.length,
    failures: retained.filter(x => !accepted.includes(x)).map(x => ({ command: x.command.name, exit: x.command.exitCode, error: x.result?.error ?? 'No result file' })),
    retainedFailedRunMeasurements: retained.filter(x => !accepted.includes(x)).map(x => ({
        run: x.command.name,
        scenes: Object.fromEntries(['completeCallbacks', 'largeCompleteCallbacks'].map(scene => [scene,
            (x.result?.[scene]?.rows ?? []).map(row => ({ round: row.round, variant: row.variant,
                maximumOperationMs: maximum(row), wallMs: row.wallMs, callbacks: row.callbacks, costs: row.costs, error: row.error }))])),
        scenarios: x.result?.scenarios,
        foregroundUnchanged: x.result?.foregroundUnchangedAtExit
    })),
    scenes: {},
    native: accepted.map(x => ({ run: x.command.name, scenarios: Object.fromEntries(Object.entries(x.result.scenarios).map(([key, value]) =>
        [key, { verdict: value.Verdict, reason: value.Reason, controls: value.ControlsMatched, code: value.Code }])) })),
    safety: accepted.map(x => ({ run: x.command.name, foregroundUnchanged: x.result.foregroundUnchangedAtExit,
        productBefore: x.result.productProcessesBefore, productAfter: x.result.productProcessesAfter,
        overlayHwnd: x.result.productOverlayHwndCreated, mouseCaptured: x.result.mouseCaptured })),
    limitations: [
        'These are safe-host component measurements, not actual product input latency.',
        'Positive RegionOverlay HWND mapping, real success-driver publication and real file-sink latency remain unverified.',
        'The large synthetic scene uses a small safe viewport and no large native desktop capture.',
        'No numeric latency gate was authorized. The diagnosis suggestion of 16.67 ms is not an acceptance threshold.',
        'Cold costs and warm tails are retained. No external CPU-load cause is assigned to outliers.',
        'The historical toolbar-missing cause remains OPEN.'
    ],
    findingA: 'OPEN. The proven repeated effect-boundary transform has a narrow correction. The absence of noticeable delay remains unproved.',
    independentReview: false
};
for (const scene of ['completeCallbacks', 'largeCompleteCallbacks']) {
    const all = accepted.flatMap(x => x.result[scene].rows.map(row => ({ ...row, run: x.command.name })));
    const variants = {};
    for (const variant of ['round1', 'product']) {
        const warm = all.filter(x => x.variant === variant && x.round > 0);
        const first = all.filter(x => x.variant === variant && x.round === 0);
        const cold = first.filter(x => x === all.find(row => row.run === x.run));
        const stages = {};
        for (const stage of [...new Set(warm.flatMap(x => x.callbacks.flatMap(c => c.Stages)))]) {
            stages[stage] = stats(warm.flatMap(x => x.callbacks.filter(c => c.Stages.includes(stage)).map(c => c.ms)));
        }
        variants[variant] = {
            warmMaximumOperationMs: stats(warm.map(maximum)),
            firstUseMaximumOperationMs: stats(first.map(maximum)),
            coldFirstVariantMaximumOperationMs: stats(cold.map(maximum)),
            warmWholeBuildNativeRecheckWallMs: stats(warm.map(x => x.wallMs)),
            stages,
            initialPrepareComponentMs: stats(warm.map(x => x.costs[0].Milliseconds)),
            recheckPrepareComponentMs: stats(warm.map(x => x.costs[5].Milliseconds)),
            validationCallsPerPair: [...new Set(all.filter(x => x.variant === variant).map(x => x.validationMs.length))],
            warmObservations: warm.map(x => ({ run: x.run, round: x.round, maximumOperationMs: maximum(x), wallMs: x.wallMs })),
            firstObservations: first.map(x => ({ run: x.run, maximumOperationMs: maximum(x), wallMs: x.wallMs }))
        };
    }
    summary.scenes[scene] = variants;
}
summary.sampledRgbDifferences = [...new Set(accepted.flatMap(x => [...x.result.normalReferenceSamples,
    ...x.result.largeSceneComponent.samples, ...x.result.appearanceRecheck.appearanceSamples].map(s => s.differentRgb)))];
summary.exactReferenceParity = accepted.length > 0 && accepted.every(x =>
    x.result.completeCallbacks.rows.length === 12 && x.result.largeCompleteCallbacks.rows.length === 12);
summary.contentOnlyAppearanceChanges = accepted.map(x => x.result.appearanceRecheck.changed);
summary.cancelledBeforeAndAfterPrepare = accepted.map(x => x.result.referenceCancellation.map(c => ({
    beforePrepare: c.beforePrepare, cancelled: c.cancelled, renderedPixels: c.costs.reduce((n, cost) => n + cost.RenderedPixels, 0)
})));
fs.writeFileSync(path.join(root, 'summary.json'), JSON.stringify(summary, null, 2) + '\n');
console.log(JSON.stringify({ accepted: summary.acceptedProcesses, failures: summary.failures, parity: summary.exactReferenceParity,
    rgbDifferences: summary.sampledRgbDifferences, findingA: summary.findingA,
    scenes: Object.fromEntries(Object.entries(summary.scenes).map(([key, value]) => [key, Object.fromEntries(Object.entries(value).map(([variant, data]) =>
        [variant, { warm: data.warmMaximumOperationMs, cold: data.coldFirstVariantMaximumOperationMs }]))])) }, null, 2));
if (accepted.length !== commands.plannedProcesses || !summary.exactReferenceParity || summary.sampledRgbDifferences.some(x => x !== 0)) process.exitCode = 1;
