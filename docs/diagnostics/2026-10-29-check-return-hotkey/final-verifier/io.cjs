const fs = require('fs');
const path = require('path');
const cp = require('child_process');
const crypto = require('crypto');
const root = process.cwd();
const diag = path.join(root, 'artifacts/final-verifier-20261029');
fs.mkdirSync(diag, { recursive: true });
const hash = p => crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const [mode, file, start, count] = process.argv.slice(2);
if (mode === 'preserve-commands') {
  for(const r of JSON.parse(fs.readFileSync(path.join(diag,'commands.json'))))fs.writeFileSync(path.join(diag,r.name+'.command.json'),JSON.stringify(r,null,2));
  console.log('Individual command receipts preserved');
}
if (mode === 'read') {
  const lines = fs.readFileSync(file, 'utf8').split(/\r?\n/);
  console.log(`${file} total ${lines.length} lines`);
  console.log(lines.slice(Number(start || 1) - 1, Number(start || 1) - 1 + Number(count || lines.length)).map((x,i) => `${Number(start || 1)+i}: ${x}`).join('\n'));
}
if (mode === 'snapshot') {
  const git = args => cp.execFileSync('git', args, {encoding:'utf8',windowsHide:true});
  const identity = JSON.parse(fs.readFileSync('docs/diagnostics/2026-10-29-check-return-hotkey/fix-r2-product/identity.json'));
  const operations = JSON.parse(fs.readFileSync('docs/diagnostics/2026-10-29-check-return-hotkey/fix-r2-deployment/changed-files.json'));
  const patch = git(['diff', '--binary', 'HEAD']);
  fs.writeFileSync(path.join(diag, `${file}-tracked.patch`), patch);
  const result = {utc:new Date().toISOString(),cwd:root,branch:git(['branch','--show-current']).trim(),head:git(['rev-parse','HEAD']).trim(),headTree:git(['rev-parse','HEAD^{tree}']).trim(),status:git(['status','--porcelain=v1','--untracked-files=all']),diffstat:git(['diff','--stat','HEAD']),trackedPatchSha256:hash(path.join(diag,`${file}-tracked.patch`)),productPatchSha256:hash('docs/diagnostics/2026-10-29-check-return-hotkey/fix-r2-product.patch'),operationPatchSha256:hash('docs/diagnostics/2026-10-29-check-return-hotkey/fix-r2-deployment/FIXDIFF.patch'),product:identity.files.map(x=>({...x,actual:hash(x.file),matches:hash(x.file)===x.sha256})),operations:operations.map(x=>({...x,actual:hash(x.path),matches:hash(x.path)===x.afterSha256}))};
  fs.writeFileSync(path.join(diag,`${file}-identity.json`),JSON.stringify(result,null,2));
  console.log(JSON.stringify({...result,status:`${result.status.split('\n').length} lines saved`,product:result.product.map(x=>({file:x.file,matches:x.matches})),operations:result.operations.map(x=>({path:x.path,matches:x.matches}))},null,2));
}
