'use strict';
const fs = require('node:fs');
const path = require('node:path');
const directory = path.resolve(__dirname, '../deployment');
for (const name of ['Verify-Offscreen.cjs', 'Verify-Hosted.cjs']) fs.writeFileSync(path.join(directory, name), `'use strict';
const path = require('node:path');
const { spawnSync } = require('node:child_process');
const args = process.argv.includes('--syntax-only') ? ['--check', path.join(__dirname, 'Test-LiveAdapter.cjs')] : [path.join(__dirname, 'Test-LiveAdapter.cjs')];
const result = spawnSync(process.execPath, args, { windowsHide: true, encoding: 'utf8', timeout: 45000 });
process.stdout.write(result.stdout || ''); process.stderr.write(result.stderr || '');
if (result.error) process.stderr.write(result.error.message + '\\n');
process.exitCode = result.status ?? 1;
`);
fs.writeFileSync(path.join(directory, 'CheckReturn.Deployment.psm1'), `# The Node entry owns all runtime gates and mandatory recovery.
function Get-CheckReturnCommand {
    'node C:\\Users\\Axel_desktop\\.t3\\projects\\kapture\\docs\\diagnostics\\2026-10-29-check-return-hotkey\\deployment\\Deploy-CheckReturn.cjs --deploy --manifest C:\\Users\\Axel_desktop\\.t3\\projects\\kapture\\artifacts\\check-return-deployment-prep\\verified-release.json'
}
Export-ModuleMember -Function Get-CheckReturnCommand
`);
fs.writeFileSync(path.join(directory, 'Test-DeploymentGuards.ps1'), `#Requires -Version 7.4
[CmdletBinding()]
param()

& node (Join-Path $PSScriptRoot 'Test-LiveAdapter.cjs')
exit $LASTEXITCODE
`);
fs.writeFileSync(path.join(directory, 'Write-LiveReport.cjs'), `'use strict';
const path = require('node:path');
console.log(JSON.stringify({ state: 'Retired', reason: 'Historical generator cannot overwrite fix round 2 evidence.',
  report: path.join(__dirname, 'REPORT.md'), readme: path.join(__dirname, 'README.md') }));
`);
fs.writeFileSync(path.join(directory, 'Write-PreparationSummary.cjs'), `'use strict';
const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../../../..');
const directory = path.join(root, 'artifacts/check-return-deployment-prep');
const read = file => fs.existsSync(path.join(directory, file)) ? JSON.parse(fs.readFileSync(path.join(directory, file))) : null;
const summary = { preparation: read('latest-node-result.json'), syntheticVerification: read('latest-live-tests.json'),
  deploymentAuthorized: false, independentFinalVerification: 'pending', actualDeployment: 'not run',
  command: 'node ' + path.join(__dirname, 'Deploy-CheckReturn.cjs') + ' --deploy --manifest ' + path.join(directory, 'verified-release.json') };
fs.writeFileSync(path.join(directory, 'preparation-summary.json'), JSON.stringify(summary, null, 2) + '\\n');
console.log(JSON.stringify(summary, null, 2));
`);
console.log('Retired the duplicate PowerShell transaction and stale report generators. Guard tests forward to the canonical synthetic Node suite.');
