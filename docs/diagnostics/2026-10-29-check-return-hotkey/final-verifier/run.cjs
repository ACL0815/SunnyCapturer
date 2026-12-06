const fs = require('fs');
const path = require('path');
const cp = require('child_process');
const crypto = require('crypto');
const root = process.cwd();
const out = path.join(root, 'artifacts/final-verifier-20261029');
const deploy = path.join(root, 'docs/diagnostics/2026-10-29-check-return-hotkey/deployment');
const dotnetRoot = 'C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet';
const dotnet = path.join(dotnetRoot, 'dotnet.exe');
for (const dir of ['tmp','cli','logs']) fs.mkdirSync(path.join(out,dir),{recursive:true});
const env = {...process.env,DOTNET_ROOT:dotnetRoot,TMP:path.join(out,'tmp'),TEMP:path.join(out,'tmp'),DOTNET_CLI_HOME:path.join(out,'cli'),DOTNET_CLI_TELEMETRY_OPTOUT:'1',DOTNET_NOLOGO:'1',KAIROS_DIAGNOSTIC_LOG_DIRECTORY:path.join(out,'logs'),DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE:'true'};
const sha = p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const commandsFile = path.join(out,'commands.json');
const commands = fs.existsSync(commandsFile)?JSON.parse(fs.readFileSync(commandsFile)):[];
function run(name,exe,args,timeout=240000){
  const start=new Date().toISOString();
  console.log('START '+name);
  const r=cp.spawnSync(exe,args,{cwd:root,env,windowsHide:true,encoding:'utf8',timeout,maxBuffer:16*1024*1024});
  for(const key of ['stdout','stderr'])fs.writeFileSync(path.join(out,name+'.'+key+'.txt'),r[key]||'');
  const receipt={name,exe,args,cwd:root,start,end:new Date().toISOString(),exitCode:r.status,error:r.error?.message||null,stdout:path.join(out,name+'.stdout.txt'),stderr:path.join(out,name+'.stderr.txt'),childPid:r.pid,windowsHide:true};
  commands.push(receipt);fs.writeFileSync(commandsFile,JSON.stringify(commands,null,2));
  fs.writeFileSync(path.join(out,name+'.command.json'),JSON.stringify(receipt,null,2));
  console.log(JSON.stringify(receipt));
  return r;
}
function save(name,value){fs.writeFileSync(path.join(out,name),JSON.stringify(value,null,2));}
function inventory(){return require(path.join(deploy,'Release.Binding.cjs')).buildInputs(root);}
function settings(label){const p=path.join(process.env.LOCALAPPDATA,'KairosCapture/settings.json');const v=JSON.parse(fs.readFileSync(p));save('settings-'+label+'.json',{path:p,sha256:sha(p),bytes:fs.statSync(p).size,OverlayDiagnosticsEnabled:v.OverlayDiagnosticsEnabled,WelcomeShown:v.WelcomeShown,returnPropertyPresent:Object.hasOwn(v,'CheckReturnHotkey')});}
const mode=process.argv[2];
if(mode==='build'){
  settings('before');save('build-inputs-before.json',inventory());
  run('sdk',dotnet,['--version']);
  for(const [name,project] of [['product','src/KairosCapture/KairosCapture.csproj'],['returnfixture','tests/CheckReturnFixture/CheckReturnFixture.csproj'],['restartfixture','tests/RestartProcessFixture/RestartProcessFixture.csproj']]){
    const r=run('build-'+name,dotnet,['build',project,'-c','Release','-warnaserror','--disable-build-servers','-p:UseSharedCompilation=false','--artifacts-path',path.join(out,'build')]);
    if(r.status!==0)process.exit(1);
  }
  const ready=path.join(root,'artifacts/check-return-ready');
  if(fs.existsSync(ready))fs.renameSync(ready,path.join(out,'retained-previous-ready'));
  fs.mkdirSync(ready,{recursive:true});
  const r=run('publish',dotnet,['publish','src/KairosCapture/KairosCapture.csproj','-c','Release','-r','win-x64','--self-contained','false','-p:PublishSingleFile=true','-p:DebugType=embedded','-warnaserror','--disable-build-servers','-p:UseSharedCompilation=false','--artifacts-path',path.join(out,'publish-build'),'-o',ready]);
  save('published-files.json',require(path.join(deploy,'Deployment.Engine.cjs')).manifest(ready));
  save('build-inputs-after.json',inventory());
  process.exitCode=r.status===0?0:1;
}
if(mode==='suite')process.exitCode=run('product-safe',path.join(root,'artifacts/check-return-ready/KairosCapture.exe'),['--self-test-safe',path.join(out,'product-safe')]).status===0?0:1;
if(mode==='fixtures'){
  run('returnfixture-safe',dotnet,[path.join(out,'build/bin/CheckReturnFixture/release/CheckReturnFixture.dll'),'--safe',path.join(out,'returnfixture-safe')]);
  run('restartfixture',path.join(out,'build/bin/RestartProcessFixture/release/KairosCapture.exe'),[path.join(out,'restartfixture')]);
}
if(mode==='ops'){
  run('operational-tests',process.execPath,[path.join(deploy,'Test-LiveAdapter.cjs')]);
  run('prepare',process.execPath,[path.join(deploy,'Prepare-CheckReturn.cjs')]);
  run('preflight',process.execPath,[path.join(deploy,'Deploy-CheckReturn.cjs'),'--preflight']);
  settings('after');
}
if(mode==='native')run('native-once',dotnet,[path.join(out,'build/bin/CheckReturnFixture/release/CheckReturnFixture.dll'),'--native',path.join(out,'native-once')]);
if(mode==='settings-after')settings('after');
if(mode==='operational-tests')run('operational-tests',process.execPath,[path.join(deploy,'Test-LiveAdapter.cjs')]);
if(mode==='offline-settings'){
  const r=run('settings-probe-build',dotnet,['build',path.join(out,'settings-probe/SettingsProbe.csproj'),'-c','Release','-warnaserror','--disable-build-servers','-p:UseSharedCompilation=false','--artifacts-path',path.join(out,'settings-build')]);
  if(r.status===0)run('actual-loader-user-settings-copy',dotnet,[path.join(out,'settings-build/bin/SettingsProbe/release/SettingsProbe.dll'),path.join(out,'build/bin/KairosCapture/release/KairosCapture.dll'),path.join(process.env.LOCALAPPDATA,'KairosCapture/settings.json'),path.join(out,'private-copy')]);
}
if(mode==='prepare-preflight'){
  run('prepare',process.execPath,[path.join(deploy,'Prepare-CheckReturn.cjs')]);
  run('preflight',process.execPath,[path.join(deploy,'Deploy-CheckReturn.cjs'),'--preflight']);
  settings('after');
}
if(mode==='post-suite'){
  run('preflight-post-suite',process.execPath,[path.join(deploy,'Deploy-CheckReturn.cjs'),'--preflight']);
  settings('after');
}
module.exports={run,save,out,env,dotnet,deploy,inventory,settings};
