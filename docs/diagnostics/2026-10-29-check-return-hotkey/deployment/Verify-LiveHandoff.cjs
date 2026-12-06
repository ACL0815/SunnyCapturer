'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { spawnSync } = require('node:child_process');
const engine = require('./Deployment.Engine.cjs');
const { build, root } = require('./Build-LiveHost.cjs');
const prep = path.join(root, 'artifacts/check-return-deployment-prep');
const commands = [];
for (const file of fs.readdirSync(__dirname).filter(file => file.endsWith('.cjs'))) {
  const value = spawnSync(process.execPath, ['--check', path.join(__dirname, file)], { windowsHide: true, encoding: 'utf8', timeout: 10000 });
  commands.push({ file, exitCode: value.status, error: value.error?.message || value.stderr || null });
  assert.equal(value.status, 0, file + ' syntax');
}
const helper = build();
const manifest = JSON.parse(fs.readFileSync(path.join(prep, 'live-command-manifest.json')));
for (const entry of manifest.files) {
  const bytes = fs.readFileSync(path.join(root, entry.path));
  assert.equal(engine.sha(bytes), entry.sha256); assert.equal(bytes.length, entry.bytes);
}
assert.equal(engine.sha(fs.readFileSync(helper.dll)), manifest.helper.sha256);
const tests = JSON.parse(fs.readFileSync(path.join(prep, 'latest-live-tests.json')));
assert.equal(tests.status, 'pass'); assert.equal(tests.productProcessEffects, 0); assert.equal(tests.nativeUserQueries, 0);
assert.ok(tests.owned.receipts.every(value => value.childAliveAfterCommand && value.childCleanup === 'confirmed-exited'));
const result = { status: 'pass', commands, codeFilesVerified: manifest.files.length, helper: manifest.helper,
  ready: engine.manifest(path.join(root, 'artifacts/check-return-ready')), liveDeploymentExecuted: false, independentFinalProductVerification: 'pending', nativeAcceptance: 'pending (idle window), pending user acceptance',
  adapterTestEvidence: tests.evidence };
fs.writeFileSync(path.join(prep, 'final-live-handoff-check.json'), JSON.stringify(result, null, 2));
process.stdout.write(JSON.stringify(result, null, 2) + '\n');
