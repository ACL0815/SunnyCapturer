const fs = require('node:fs');
const path = require('node:path');
const cp = require('node:child_process');
const crypto = require('node:crypto');
const root = 'C:/Users/Axel_desktop/.t3/projects/kapture';
const worker = 'C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-34d52133';
const diag = path.join(root, 'docs/diagnostics/2026-10-29-check-return-hotkey');
if (cp.execFileSync('git', ['rev-parse', 'HEAD'], {cwd:root, encoding:'utf8'}).trim() !== '627f9e6165c589c5c49996d816806c66a35fddee') throw Error('Unexpected integration base');
if (!process.argv.includes('--receipt-only')) {
fs.cpSync(path.join(worker, 'docs/diagnostics/2026-10-29-check-return-hotkey/implementation'), path.join(diag, 'implementation'), {recursive:true, errorOnExist:true, force:false});
fs.copyFileSync(path.join(worker, 'docs/diagnostics/2026-10-29-check-return-hotkey.md'), path.join(root, 'docs/diagnostics/2026-10-29-check-return-hotkey.md'), fs.constants.COPYFILE_EXCL);
fs.cpSync(path.join(worker, 'artifacts/check-return-ready'), path.join(root, 'artifacts/check-return-ready'), {recursive:true, errorOnExist:true, force:false});
}
const hash = file => crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
const receipt = {base:'627f9e6165c589c5c49996d816806c66a35fddee', root, worker, utc:new Date().toISOString(), patch:hash(path.join(diag,'implementation/check-return-source.patch')), exe:hash(path.join(root,'artifacts/check-return-ready/KairosCapture.exe')), packaging:'self-contained single-file', trackedDiff:cp.execFileSync('git',['diff','--stat'],{cwd:root,encoding:'utf8'}), status:cp.execFileSync('git',['status','--short','--','src','tests'],{cwd:root,encoding:'utf8'})};
fs.writeFileSync(path.join(diag,'integration.json'), JSON.stringify(receipt,null,2));
console.log(JSON.stringify(receipt,null,2));
