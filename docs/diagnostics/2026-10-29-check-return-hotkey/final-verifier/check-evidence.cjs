const fs=require('fs');
const path=require('path');
const crypto=require('crypto');
const assert=require('assert/strict');
const root=process.cwd(),out=path.join(root,'artifacts/final-verifier-20261029'),docs=path.join(root,'docs/diagnostics/2026-10-29-check-return-hotkey'),final=path.join(docs,'final-verifier');
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const read=p=>JSON.parse(fs.readFileSync(p));
const receipt=read(path.join(final,'final-receipt.json')),audit=read(path.join(out,'audit.json'));
assert.equal(receipt.status,'FAIL');assert.equal(receipt.matrixSha256,hash(receipt.matrixPath));assert.equal(receipt.auditSha256,hash(receipt.auditPath));
assert.equal(fs.existsSync(path.join(root,'artifacts/check-return-deployment-prep/verified-release.json')),false);
assert.equal(hash(path.join(root,'artifacts/check-return-ready/KairosCapture.exe')),receipt.readyExe.sha256);
const identity=read(path.join(out,'final-identity.json'));
for(const x of identity.product)assert.equal(hash(x.file),x.sha256);
for(const x of identity.operations)assert.equal(hash(x.path),x.afterSha256);
for(const c of read(path.join(out,'commands.json'))){assert.ok(fs.existsSync(c.stdout));assert.ok(fs.existsSync(c.stderr));}
const publish=read(path.join(out,'publish-identity.json'));assert.equal(publish.embeddedPortablePdb,true);assert.equal(publish.command.exitCode,0);assert.equal(publish.sdkVersion,'10.0.401');
assert.equal(read(path.join(out,'product-safe/self-test.json')).checks.length,12);
assert.ok(read(path.join(out,'product-safe/self-test.json')).checks.every(x=>x.status==='passed'));
assert.equal(read(path.join(out,'launched-process-exit-check.json')).allExited,true);
assert.equal(hash(path.join(process.env.LOCALAPPDATA,'KairosCapture/settings.json')),audit.settings.sha256);
function stat(p){const rows=[];let current;for(const line of fs.readFileSync(p,'utf8').split(/\r?\n/)){if(line.startsWith('diff --git ')){current={path:line.split(' b/')[1],insertions:0,deletions:0};rows.push(current);}else if(current&&line.startsWith('+')&&!line.startsWith('+++'))current.insertions++;else if(current&&line.startsWith('-')&&!line.startsWith('---'))current.deletions++;}return{files:rows.length,insertions:rows.reduce((s,x)=>s+x.insertions,0),deletions:rows.reduce((s,x)=>s+x.deletions,0),rows};}
const diffstats={product:stat(path.join(docs,'fix-r2-product.patch')),operations:stat(path.join(docs,'fix-r2-deployment/FIXDIFF.patch'))};
fs.writeFileSync(path.join(out,'total-diffstats.json'),JSON.stringify(diffstats,null,2));
const ownFiles=fs.readdirSync(final).sort().map(name=>{const file=path.join(final,name);return{path:file,bytes:fs.statSync(file).size,sha256:hash(file)};});
fs.writeFileSync(path.join(out,'verifier-deliverables.json'),JSON.stringify(ownFiles,null,2));
const result={status:'PASS evidence integrity only; overall verifier remains FAIL',utc:new Date().toISOString(),matrixPath:receipt.matrixPath,matrixSha256:receipt.matrixSha256,readySha256:receipt.readyExe.sha256,sourceAndOperationalHashesStillFrozen:true,userSettingsStillUnchanged:true,noFinalPassBinding:true,diffstat:{product:{files:diffstats.product.files,insertions:diffstats.product.insertions,deletions:diffstats.product.deletions},operations:{files:diffstats.operations.files,insertions:diffstats.operations.insertions,deletions:diffstats.operations.deletions}},provider:'codex/gpt-6.1-sol',reasoningEffort:'xhigh',delegates:0};
fs.writeFileSync(path.join(out,'evidence-integrity.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result,null,2));
