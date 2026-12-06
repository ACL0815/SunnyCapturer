const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),cp=require('node:child_process');
const root='C:/Users/Axel_desktop/.t3/projects/kapture',diag=path.join(root,'docs/diagnostics/2026-10-29-check-return-hotkey');
const files=['Release.Binding.cjs','Test-ReleaseBinding.cjs','Deployment.Engine.cjs','Test-Deployment.cjs','Prepare-CheckReturn.cjs'];
const hash=file=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
let diff='';
for(const file of files){try{diff+=cp.execFileSync('git',['diff','--no-index','--binary',path.join(diag,'fix-r3/before',file),path.join(diag,'deployment',file)],{cwd:root,encoding:'utf8'});}catch(error){if(error.status!==1)throw error;diff+=error.stdout;}}
fs.writeFileSync(path.join(diag,'fix-r3/FIXDIFF.patch'),diff);
const source=JSON.parse(fs.readFileSync(path.join(diag,'fix-r2-product/identity.json')));
for(const item of source.files)if(hash(path.join(root,item.file))!==item.sha256)throw Error('Product source drift '+item.file);
const identity={utc:new Date().toISOString(),round:3,limit:3,files:files.map(file=>({file:'deployment/'+file,sha256:hash(path.join(diag,'deployment',file))})),productSourceUnchanged:true,productTree:source.tree,readyExeSha256:hash(path.join(root,'artifacts/check-return-ready/KairosCapture.exe')),fixSha256:hash(path.join(diag,'fix-r3/FIXDIFF.patch'))};
fs.writeFileSync(path.join(diag,'fix-r3/identity.json'),JSON.stringify(identity,null,2));
fs.appendFileSync(path.join(diag,'decisions.tsv'),[identity.utc,'fix','Complete third and final operational fixround','Fresh Sol R3 diagnosis and independent invariant repro; actual embedded-PDB publish found by verifier','fix-r3/identity.json','project-root-only output exclusions; format accepted; stop status truthful; no product source change'].join('\t')+'\n');
console.log(JSON.stringify(identity,null,2));
