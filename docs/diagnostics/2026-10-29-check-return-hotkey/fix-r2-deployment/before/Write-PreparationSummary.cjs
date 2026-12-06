const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');

const root = 'C:\\Users\\Axel_desktop\\.t3\\projects\\kapture';
const output = path.join(root, 'artifacts', 'check-return-deployment-prep');
const files = fs.readdirSync(__dirname).sort().map(name => {
  const bytes = fs.readFileSync(path.join(__dirname, name));
  return { path: path.join(__dirname, name), bytes: bytes.length, sha256: crypto.createHash('sha256').update(bytes).digest('hex') };
});
const verification = path.join(output, 'verification');
const syntaxRuns = fs.readdirSync(verification).filter(name => name.startsWith('hosted-')).sort();
const syntax = syntaxRuns.map(name => path.join(verification, name, 'syntax-only.json')).filter(file => fs.existsSync(file));
const latestSyntax = syntax.at(-1);
const summary = {
  utc: new Date().toISOString(),
  status: 'Prepared files. Runtime guard verification remains blocked. No deployment was run.',
  readyReleasePath: path.join(root, 'artifacts', 'check-return-ready'),
  readyReleaseExistsAtObservation: fs.existsSync(path.join(root, 'artifacts', 'check-return-ready')),
  fixedStandardPath: path.join(root, 'artifacts', 'KairosCapture-win-x64'),
  latestSyntaxReceipt: latestSyntax,
  latestSyntaxResult: latestSyntax ? JSON.parse(fs.readFileSync(latestSyntax, 'utf8')).exitCode : null,
  nativeMethodsInvoked: false,
  productionAdapterInvoked: false,
  actualDeployment: 'Not run',
  livePreflight: 'Not run',
  runtimeNegativeGuards: 'Blocked at runspace.Open. No assertion report was produced.',
  effectiveRuntimeDefault: 'Not loaded. Offline release evidence remains pending.',
  cleanupEvidence: path.join(verification, 'cleanup-owned-results.json'),
  command: 'pwsh -NoProfile -File "C:\\Users\\Axel_desktop\\.t3\\projects\\kapture\\docs\\diagnostics\\2026-10-29-check-return-hotkey\\deployment\\Deploy-CheckReturn.ps1"',
  files,
};
fs.writeFileSync(path.join(output, 'preparation-summary.json'), JSON.stringify(summary, null, 2));
process.stdout.write(JSON.stringify(summary, null, 2) + '\n');
