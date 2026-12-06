const fs=require('fs');
const path=require('path');
const cp=require('child_process');
const crypto=require('crypto');
const root=process.cwd(),dir=path.join(root,'artifacts/final-verifier-20261029'),docs=path.join(root,'docs/diagnostics/2026-10-29-check-return-hotkey'),deploy=path.join(docs,'deployment');
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const write=(name,value)=>fs.writeFileSync(path.join(dir,name),JSON.stringify(value,null,2));
const read=name=>JSON.parse(fs.readFileSync(path.join(dir,name)));
const commands=fs.readdirSync(dir).filter(f=>f.endsWith('.command.json')).map(f=>read(f)).sort((a,b)=>a.start.localeCompare(b.start));
write('commands.json',commands);
const first=read('initial-identity.json'),last=read('final-identity.json');
const identity=JSON.parse(fs.readFileSync(path.join(docs,'fix-r2-product/identity.json')));
const files=new Map();
const git=cp.execFileSync('git',['ls-tree','-r','-z','HEAD'],{windowsHide:true}).toString('utf8').split('\0').filter(Boolean);
for(const line of git){const [metadata,file]=line.split('\t');const [mode,,oid]=metadata.split(' ');files.set(file,{mode,oid});}
for(const item of identity.files){const oid=cp.execFileSync('git',['hash-object','--path='+item.file,item.file],{encoding:'utf8',windowsHide:true}).trim();files.set(item.file,{mode:'100644',oid});}
const tree={};
for(const [file,entry]of files){const parts=file.split('/');let node=tree;for(const part of parts.slice(0,-1))node=node[part]??={};node[parts.at(-1)]=entry;}
function treeHash(node){const parts=Object.keys(node).sort((a,b)=>Buffer.compare(Buffer.from(a+(node[a].oid?'':'/')),Buffer.from(b+(node[b].oid?'':'/')))).map(name=>{const v=node[name],mode=v.oid?v.mode:'40000',oid=v.oid||treeHash(v);return Buffer.concat([Buffer.from(mode+' '+name+'\0'),Buffer.from(oid,'hex')]);});const data=Buffer.concat(parts);return crypto.createHash('sha1').update(Buffer.from('tree '+data.length+'\0')).update(data).digest('hex');}
const productTree=treeHash(tree);
const canonical=require(path.join(deploy,'Release.Binding.cjs')).buildInputs(root);
const independentProduct=[];
function visit(directory,relative=''){for(const name of fs.readdirSync(directory).sort()){const file=path.join(directory,name),r=relative?relative+'/'+name:name,s=fs.lstatSync(file);if(!relative&&s.isDirectory()&&['bin','obj'].includes(name.toLowerCase()))continue;if(s.isDirectory())visit(file,r);else independentProduct.push({path:'src/KairosCapture/'+r,bytes:s.size,sha256:hash(file)});}}
visit(path.join(root,'src/KairosCapture'));
const fullInventory=[...canonical.filter(x=>!x.path.startsWith('src/KairosCapture/')),...independentProduct].sort((a,b)=>a.path.localeCompare(b.path,'en'));
write('complete-current-build-inputs.json',fullInventory);
const operations=fs.readdirSync(deploy).filter(f=>fs.statSync(path.join(deploy,f)).isFile()).sort().map(f=>({path:'docs/diagnostics/2026-10-29-check-return-hotkey/deployment/'+f,bytes:fs.statSync(path.join(deploy,f)).size,sha256:hash(path.join(deploy,f))}));
write('operational-current-inputs.json',operations);
write('complete-file-list.json',{productAndTestFiles:identity.files,productStat:identity.stat,operationalChangedFiles:last.operations,operationalCurrentFiles:operations});
fs.writeFileSync(path.join(dir,'product-diffstat.txt'),identity.stat);
const flight=read('preflight-post-suite.stdout.txt');
const engine=require(path.join(deploy,'Deployment.Engine.cjs'));
write('runtime-observation.json',{observedAt:flight.sample.observedAt,readOnly:flight.readOnly,processEffects:flight.processEffects,state:flight.state,reason:flight.reason,process:flight.sample.process,processCount:flight.sample.processCount,identityStable:flight.sample.identityStable,idle:flight.sample.input,settings:flight.sample.settings,noOverlay:engine.noOverlay(flight.sample.windows,flight.sample.process),productWindows:flight.sample.windows.items.filter(w=>w.pid===59996).map(({title,...rest})=>({...rest,title:'<redacted>'}))});
const pids=new Set(commands.map(x=>x.childPid));
const owned=read('operational-tests.stdout.txt').owned.receipts;for(const r of owned)pids.add(r.observed.pid);
const restartDir=path.join(dir,'restartfixture');for(const entry of fs.readdirSync(restartDir)){const f=path.join(restartDir,entry,'checks.json');if(fs.existsSync(f))for(const r of JSON.parse(fs.readFileSync(f)).results)pids.add(r.childPid);}
const processStates=[...pids].filter(Boolean).map(pid=>{let alive;try{process.kill(pid,0);alive=true;}catch{alive=false;}return{pid,alive};});
write('launched-process-exit-check.json',{utc:new Date().toISOString(),states:processStates,allExited:processStates.every(x=>!x.alive),userInstanceRetained:flight.sample.process});
const dll=path.join(dir,'publish-build/bin/KairosCapture/release_win-x64/KairosCapture.dll'),bytes=fs.readFileSync(dll),pe=bytes.readUInt32LE(0x3c),opt=pe+24,dd=opt+(bytes.readUInt16LE(opt)===0x20b?112:96),rva=bytes.readUInt32LE(dd+6*8),size=bytes.readUInt32LE(dd+6*8+4),sections=pe+24+bytes.readUInt16LE(pe+20);let debugOffset;
for(let i=0;i<bytes.readUInt16LE(pe+6);i++){const s=sections+i*40,va=bytes.readUInt32LE(s+12),n=bytes.readUInt32LE(s+8);if(rva>=va&&rva<va+n)debugOffset=bytes.readUInt32LE(s+20)+rva-va;}
const debugTypes=[];if(debugOffset!==undefined)for(let i=0;i<size;i+=28)debugTypes.push(bytes.readUInt32LE(debugOffset+i+12));
write('publish-identity.json',{ready:path.join(root,'artifacts/check-return-ready'),files:read('published-files.json'),sdkVersion:fs.readFileSync(path.join(dir,'sdk.stdout.txt'),'utf8').trim(),sdkHostSha256:hash('C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe'),format:'framework-dependent single-file EXE; embedded debug data; no external DLL/PDB required',runtimeConfig:JSON.parse(fs.readFileSync(path.join(dir,'publish-build/bin/KairosCapture/release_win-x64/KairosCapture.runtimeconfig.json'))),publishedAssemblySha256:hash(dll),peDebugDirectoryTypes:debugTypes,embeddedPortablePdb:debugTypes.includes(17),command:commands.find(c=>c.name==='publish')});
const result={utc:new Date().toISOString(),provider:'codex',model:'gpt-6.1-sol',reasoningEffort:'xhigh',role:'fresh independent final verifier',branch:last.branch,base:first.head,head:last.head,cwd:root,headTree:last.headTree,productTree,expectedProductTree:identity.tree,productTreeMatches:productTree===identity.tree,dirty:true,trackedPatchSha256:last.trackedPatchSha256,productPatchSha256:last.productPatchSha256,operationPatchSha256:last.operationPatchSha256,sourceAndOperationsUnchanged:first.product.every((x,i)=>x.actual===last.product[i].actual)&&first.operations.every((x,i)=>x.actual===last.operations[i].actual),canonicalInventoryCount:canonical.length,completeCurrentInputCount:fullInventory.length,currentInventoryMatches:JSON.stringify(canonical)===JSON.stringify(fullInventory),completeCurrentInputSha256:hash(path.join(dir,'complete-current-build-inputs.json')),operationalInputSha256:hash(path.join(dir,'operational-current-inputs.json')),publishedExe:read('published-files.json')[0],settingsPreserved:read('settings-before.json').sha256===read('settings-after.json').sha256,settings:read('settings-after.json'),allVerifierProcessesExited:processStates.every(x=>!x.alive),finalDeploymentBindingCreated:false,existingFinalDeploymentBinding:fs.existsSync(path.join(root,'artifacts/check-return-deployment-prep/verified-release.json'))};
write('audit.json',result);console.log(JSON.stringify(result,null,2));
