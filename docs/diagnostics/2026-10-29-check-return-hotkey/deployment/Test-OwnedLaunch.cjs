'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { spawnSync } = require('node:child_process');
const engine = require('./Deployment.Engine.cjs');
async function until(predicate, message) {
  const deadline = Date.now() + 5000;
  while (!predicate()) {
    if (Date.now() >= deadline) throw Error(message);
    await new Promise(resolve => setTimeout(resolve, 20));
  }
}
function alive(pid) { try { process.kill(pid, 0); return true; } catch { return false; } }
async function runTests(directory, helper, runHost, commands) {
  const receipts = [];
  const env = { ...helper.env, DOTNET_MULTILEVEL_LOOKUP: '0', DOTNET_ROOT_X64: 'helper-private',
    KAIROS_DIAGNOSTIC_LOG_DIRECTORY: 'synthetic-helper-log', KAIROS_ORDINARY_FIXTURE_TOKEN: 'ordinary ü preserved' };
  for (const transport of ['files', 'pipes', 'deadline']) {
    const output = path.join(directory, 'owned-' + transport + ' space');
    engine.requireSafePath(path.join(__dirname, '../../../../artifacts/check-return-deployment-prep'), output);
    fs.mkdirSync(output);
    const args = transport === 'deadline' ? [helper.dll, '--owned-fixture', output] :
      [helper.dll, '--owned-launch', helper.dotnet, helper.dll, output];
    let response, observed;
    try {
      if (transport === 'pipes') {
        response = spawnSync(helper.dotnet, args, { windowsHide: true, encoding: 'utf8', env, timeout: 8000 });
        assert.equal(response.error, undefined); assert.equal(response.status, 0);
      } else {
        response = await runHost(helper.dotnet, args, { directory: output, env, timeout: transport === 'deadline' ? 200 : 8000 });
        assert.equal(response.error, undefined);
        if (transport === 'deadline') { assert.equal(response.timedOut, true); assert.equal(response.transactionMayContinue, true); }
        else assert.equal(response.status, 0);
      }
      await until(() => fs.existsSync(path.join(output, 'ready.json')), 'Owned fixture readiness deadline');
      observed = JSON.parse(fs.readFileSync(path.join(output, 'ready.json')));
      assert.equal(alive(observed.pid), true, 'Top-level command returned while the owned child is still alive');
      if (transport !== 'deadline') {
        const launched = JSON.parse(response.stdout);
        assert.equal(launched.identity.pid, observed.pid); assert.equal(launched.identity.startTicks, observed.ticks);
        assert.deepEqual(observed.helperVariables, []); assert.equal(observed.ordinary, 'ordinary ü preserved');
        for (const type of [observed.stdinType, observed.stdoutType, observed.stderrType]) assert.ok([0, 2].includes(type), 'No inherited host file or pipe. Observed ' + JSON.stringify(observed));
      } else assert.equal(observed.pid, response.pid);
      receipts.push({ transport, hostExitedBeforeChild: transport !== 'deadline', deadlineReleasedCallerWithoutKill: transport === 'deadline', childAliveAfterCommand: true,
        observed, exitCode: response.status, childCleanup: 'pending' });
    } finally {
      fs.writeFileSync(path.join(output, 'stop'), 'owned fixture only');
      commands.push({ name: 'owned-launch-' + transport, executable: helper.dotnet, args, exitCode: response?.status ?? null,
        timeout: transport === 'deadline' ? 200 : 8000, timedOut: response?.timedOut || false, error: response?.error?.message || response?.error || null });
      fs.writeFileSync(path.join(output, 'launcher.stdout.txt'), response?.stdout || '');
      fs.writeFileSync(path.join(output, 'launcher.stderr.txt'), response?.stderr || '');
      await until(() => fs.existsSync(path.join(output, 'exited.json')), 'Owned fixture cleanup deadline');
      if (observed) await until(() => !alive(observed.pid), 'Owned fixture process exit deadline');
      if (receipts.at(-1)?.transport === transport) receipts.at(-1).childCleanup = 'confirmed-exited';
    }
  }
  const result = { status: 'pass', assertions: 3, onlyOwnedNonGuiChildren: true, productLaunches: 0, receipts };
  fs.writeFileSync(path.join(directory, 'owned-launch-tests.json'), JSON.stringify(result, null, 2));
  return result;
}
module.exports = { runTests };
