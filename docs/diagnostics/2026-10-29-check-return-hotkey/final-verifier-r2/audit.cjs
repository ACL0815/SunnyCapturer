'use strict';
const fs=require('node:fs'),path=require('node:path'),cp=require('node:child_process'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'../../../..'),out=path.join(root,'artifacts/final-verifier-r2-20261029'),old=path.join(root,'artifacts/final-verifier-20261029'),docs=path.join(__dirname,'..');
const read=p=>JSON.parse(fs.readFileSync(p,'utf8')),sha=b=>crypto.createHash('sha256').update(b).digest('hex'),hash=p=>sha(fs.readFileSync(p));
const write=(name,data)=>fs.writeFileSync(path.join(out,name),JSON.stringify(data,null,2)+'\n');
const first=read(path.join(out,'initial-identity.json')),last=read(path.join(out,'final-identity.json')),prior=read(path.join(old,'audit.json')),identity=read(path.join(docs,'fix-r2-product/identity.json'));
assert.equal(last.head,identity.base);assert.equal(last.branch,'dev');assert.ok(first.all16Match&&last.all16Match);
for(const flag of ['priorMatrixMatch','priorAuditMatch','priorInputFileMatch','priorOperationalFileMatch','exactPriorBuildInputsMatch'])assert.ok(first[flag]&&last[flag],flag);
assert.deepEqual(first.inputs,last.inputs);assert.deepEqual(first.operational,last.operational);assert.deepEqual(first.ready,last.ready);assert.deepEqual(first.settings,last.settings);assert.equal(first.trackedPatchSha256,last.trackedPatchSha256);
assert.equal(last.settings.sha256,prior.settings.sha256);assert.equal(last.settings.OverlayDiagnosticsEnabled,true);assert.equal(last.settings.WelcomeShown,true);assert.equal(last.settings.returnPropertyPresent,false);
for(const f of last.fix3)assert.equal(f.actual,f.sha256);
const previous=read(path.join(old,'operational-current-inputs.json'));
const changed=last.operational.filter(f=>previous.find(p=>p.path===f.path)?.sha256!==f.sha256);
assert.deepEqual(changed.map(f=>path.basename(f.path)).sort(),last.fix3.map(f=>path.basename(f.file)).sort());
assert.equal(previous.length,last.operational.length);
write('operational-current-inputs.json',last.operational);write('complete-current-build-inputs.json',last.inputs);
const git=args=>{const r=cp.spawnSync('git',args,{cwd:root,windowsHide:true});assert.equal(r.status,0);return r.stdout;};
assert.equal(git(['diff','HEAD','--','tests/RestartProcessFixture']).length,0);
const entries=new Map();for(const line of git(['ls-tree','-r','-z','HEAD']).toString().split('\0').filter(Boolean)){const [meta,file]=line.split('\t'),[mode,,oid]=meta.split(' ');entries.set(file,{mode,oid});}
for(const f of identity.files)entries.set(f.file,{mode:'100644',oid:git(['hash-object','--path='+f.file,f.file]).toString().trim()});
const tree={};for(const [file,entry]of entries){const parts=file.split('/');let node=tree;for(const part of parts.slice(0,-1))node=node[part]??={};node[parts.at(-1)]=entry;}
function treeHash(node){const data=Buffer.concat(Object.keys(node).sort((a,b)=>Buffer.compare(Buffer.from(a+(node[a].oid?'':'/')),Buffer.from(b+(node[b].oid?'':'/')))).map(name=>{const value=node[name];return Buffer.concat([Buffer.from((value.oid?value.mode:'40000')+' '+name+'\0'),Buffer.from(value.oid||treeHash(value),'hex')]);}));return crypto.createHash('sha1').update(Buffer.from('tree '+data.length+'\0')).update(data).digest('hex');}
const productTree=treeHash(tree);assert.equal(productTree,identity.tree);
const anchors=[path.join(docs,'final-verifier/MATRIX.md'),path.join(docs,'final-verifier/final-receipt.json'),path.join(old,'audit.json'),path.join(old,'publish-identity.json'),path.join(old,'complete-current-build-inputs.json'),path.join(old,'operational-current-inputs.json')];
const commands=['sdk','build-product','build-returnfixture','build-restartfixture','publish','returnfixture-safe','restartfixture','actual-loader-user-settings-copy','native-once'];
const reused=[];
for(const name of commands){const file=path.join(old,name+'.command.json'),command=read(file);assert.equal(command.exitCode,0,name);const files=[file,path.join(old,name+'.stdout.txt'),path.join(old,name+'.stderr.txt')];anchors.push(...files);reused.push({name,command,source:'prior independent verifier, exact unchanged source/input/release identity verified freshly'});}
for(const name of ['build-product','build-returnfixture','build-restartfixture']){const log=fs.readFileSync(path.join(old,name+'.stdout.txt'),'utf8');assert.match(log,/0 Warnung\(en\)/);assert.match(log,/0 Fehler/);}
const pub=read(path.join(old,'publish-identity.json'));
assert.deepEqual(pub.files,last.ready);assert.equal(hash('C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe'),pub.sdkHostSha256);
assert.equal(hash(path.join(old,'publish-build/bin/KairosCapture/release_win-x64/KairosCapture.dll')),pub.publishedAssemblySha256);assert.equal(pub.embeddedPortablePdb,true);
const loader=read(path.join(old,'actual-loader-user-settings-copy.stdout.txt'));
assert.ok(loader.passed&&loader.missingProperty&&loader.originalAndCopyUnchanged&&!loader.userSettingsSaveInvoked);assert.equal(loader.settingsSha256,last.settings.sha256);assert.equal(loader.effectiveReturn,'LeftAlt+Tab');assert.equal(loader.overlayDiagnosticsEnabled,true);
assert.equal(hash(path.join(old,'build/bin/KairosCapture/release/KairosCapture.dll')),loader.actualBuiltAssemblySha256);
anchors.push(path.join(old,'publish-build/bin/KairosCapture/release_win-x64/KairosCapture.dll'),path.join(old,'build/bin/KairosCapture/release/KairosCapture.dll'));
const fixture=read(path.join(old,'returnfixture-safe/checks.json'));assert.ok(fixture.status==='passed'&&fixture.zeroHwnd&&fixture.nativeRun===false);
const restartPath=fs.readFileSync(path.join(old,'restartfixture.stdout.txt'),'utf8').trim(),restart=read(path.join(restartPath,'checks.json'));assert.ok(restart.passed&&restart.results.length===4&&restart.results.every(r=>r.passed));
const gatePath=path.join(old,'native-once/checks.json'),native=read(gatePath);assert.equal(native.result.nativeRun,false);assert.equal(native.result.idleMilliseconds,1406);assert.equal(native.result.status,'pending (idle window)');
anchors.push(path.join(old,'returnfixture-safe/checks.json'),path.join(restartPath,'checks.json'),gatePath,path.join(old,'runtime-observation.json'));
const priorProof=anchors.map(file=>({path:file,bytes:fs.statSync(file).size,sha256:hash(file)}));write('prior-proof-files.json',priorProof);write('reused-commands.json',reused);
const freshCommands=fs.readdirSync(out).filter(f=>f.endsWith('.command.json')).map(f=>read(path.join(out,f)));
assert.ok(freshCommands.every(c=>c.exitCode===0));write('fresh-commands.json',freshCommands);
const preparation=read(path.join(out,'prepare.stdout.txt')),tests=read(path.join(out,'live-tests.stdout.txt')),suite=read(path.join(out,'product-safe/self-test.json')),inventory=read(path.join(out,'inventory-proof.json'));
assert.equal(preparation.state,'Prepared');assert.equal(preparation.injectedTests,70);assert.equal(preparation.offlineSettingsCases,5);
assert.equal(tests.status,'pass');for(const [key,count]of Object.entries({transactionAssertions:70,releaseBindingAssertions:41,hostMockAssertions:22,transportAssertions:22,ownedLaunchAssertions:3}))assert.equal(tests[key],count);
assert.ok(suite.passed&&suite.mode==='safe-offscreen'&&suite.checks.length===12&&suite.checks.every(c=>c.status==='passed'));assert.equal(inventory.status,'PASS');
for(const receipt of tests.owned.receipts)assert.equal(receipt.childCleanup,'confirmed-exited');
const pids=new Set(freshCommands.map(c=>c.pid).filter(Boolean));for(const p of tests.owned.receipts)pids.add(p.observed.pid);
for(const p of read(path.join(out,'protected-process-commands.json')))pids.add(p.pid);
for(const file of [path.join(preparation.evidence,'commands.json'),path.join(tests.evidence,'commands.json')]){anchors.push(file);for(const c of read(file))assert.ok(c.exitCode===0||c.name==='owned-launch-deadline'&&c.timedOut===true);}
const states=[...pids].map(pid=>{let alive;try{process.kill(pid,0);alive=true;}catch{alive=false;}return {pid,alive};});assert.ok(states.every(p=>!p.alive));
const protectedProcess=read(path.join(out,'protected-process.json'));assert.equal(protectedProcess.pid,59996);assert.equal(protectedProcess.exited,false);
const priorRuntime=read(path.join(old,'runtime-observation.json'));assert.equal(protectedProcess.startTicks,priorRuntime.process.startTicks);assert.equal(protectedProcess.path.toLowerCase(),priorRuntime.process.path.toLowerCase());
write('launched-process-exit-check.json',{utc:new Date().toISOString(),allExited:true,states,ownedFixturesConfirmedExited:true,allSynchronousCommandsReturned:true,protectedProcess});
function patchStat(file){const text=fs.readFileSync(file,'utf8');let added=0,removed=0,files=0;for(const line of text.split(/\r?\n/)){if(line.startsWith('diff --git'))files++;else if(line.startsWith('+')&&!line.startsWith('+++'))added++;else if(line.startsWith('-')&&!line.startsWith('---'))removed++;}return{files,insertions:added,deletions:removed,sha256:hash(file)};}
const stats={product:patchStat(path.join(docs,'fix-r2-product.patch')),fix2Operations:patchStat(path.join(docs,'fix-r2-deployment/FIXDIFF.patch')),fix3Operations:patchStat(path.join(docs,'fix-r3/FIXDIFF.patch'))};
write('complete-file-list.json',{productAndTestFiles:identity.files,productDiffstat:identity.stat,allCurrentOperationalFiles:last.operational,fix3ChangedOperationalFiles:changed,stats,sourceOrOperationalEditsByThisVerifier:[]});
fs.writeFileSync(path.join(out,'diffstat.txt'),identity.stat+'\n'+JSON.stringify(stats,null,2)+'\n');
const result={status:'PASS',scope:'safe product and operational readiness only',verifier:'codex/gpt-6.1-sol xhigh; fresh independent final verifier after fixround 3; no delegates',utc:new Date().toISOString(),branch:last.branch,base:identity.base,head:last.head,cwd:root,dirty:last.dirty,headTree:last.headTree,productTree,productPatchSha256:last.patches[0].sha256,fix3PatchSha256:last.patches[1].sha256,fix2OperationsPatchSha256:last.patches[2].sha256,trackedPatchSha256:last.trackedPatchSha256,
  all16ProductHashesMatch:true,all53BuildInputsMatchPrior:true,all30OperationalHashesUnchangedDuringRun:true,exactlyFiveOperationalFilesChangedSincePriorVerifier:true,priorAnchorsMatched:true,reusedCommands:commands,freshCommands:freshCommands.map(c=>({name:c.name,exitCode:c.exitCode})),ready:last.ready,settings:{...last.settings,effectiveReturn:'LeftAlt+Tab',loaderEvidence:'prior immutable built-loader proof on byte-identical user settings'},protectedProcess,allLaunchedProcessesExited:true,nativeProbesThisRun:0,preflightThisRun:0,deploymentThisRun:false,sourceEdits:0,operationalEdits:0,stats,
  documentationConsideration:'The optional packaging const and reference prose describe EXE plus external PDB and blanket bin/obj exclusions. The actual release is one EXE with embedded PDB; code excludes only project-root generated directories. Final binding must omit optional packaging and pass the unchanged full schema. No product, operation, schema or documentation patch is authorized.',
  pending:['native return and native Pin bounds: pending (idle window), preserved prior gate receipt','pending user acceptance','actual deployment pending','separate closing approval gate belongs to runner, no polling']};
write('audit.json',result);console.log(JSON.stringify(result,null,2));
