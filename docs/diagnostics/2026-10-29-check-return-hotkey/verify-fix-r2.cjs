const fs=require('node:fs'),path=require('node:path'),cp=require('node:child_process');
const root='C:/Users/Axel_desktop/.t3/projects/kapture';
const diag=path.join(root,'docs/diagnostics/2026-10-29-check-return-hotkey/fix-r2-product');
const dotnetRoot='C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet';
const sdk=path.join(dotnetRoot,'dotnet.exe');
const env={...process.env,DOTNET_ROOT:dotnetRoot,DOTNET_CLI_TELEMETRY_OPTOUT:'1',DOTNET_NOLOGO:'1'};
for(const key of ['TMP','TEMP'])env[key]=path.join(root,'artifacts/check-return-fix-r2-temp');
fs.mkdirSync(env.TEMP,{recursive:true});fs.mkdirSync(diag,{recursive:true});
delete env.KAIROS_DIAGNOSTIC_LOG_DIRECTORY;
const commands=[
['build-fixture',sdk,['build','tests/CheckReturnFixture/CheckReturnFixture.csproj','-c','Release','-r','win-x64','--self-contained','false','-warnaserror','--nologo']],
['publish',sdk,['publish','src/KairosCapture/KairosCapture.csproj','-c','Release','-r','win-x64','--self-contained','false','-p:PublishSingleFile=true','-p:DebugType=embedded','-warnaserror','--nologo','-o','artifacts/check-return-ready']],
['fixture-safe',sdk,['tests/CheckReturnFixture/bin/Release/net10.0-windows/win-x64/CheckReturnFixture.dll','--safe',path.join(diag,'fixture-safe')]],
['product-safe',path.join(root,'artifacts/check-return-ready/KairosCapture.exe'),['--self-test',path.join(diag,'product-safe')]]
];
async function main(){const receipts=[];for(const [name,exe,args]of commands){const start=new Date();console.log('Start '+name);const out=fs.openSync(path.join(diag,name+'.stdout.txt'),'w'),err=fs.openSync(path.join(diag,name+'.stderr.txt'),'w');const child=cp.spawn(exe,args,{cwd:root,env,windowsHide:true,stdio:['ignore',out,err]});const timer=setTimeout(()=>child.kill(),300000);const exit=await new Promise((resolve,reject)=>{child.once('error',reject);child.once('exit',resolve)});clearTimeout(timer);fs.closeSync(out);fs.closeSync(err);const receipt={name,exe,args,start:start.toISOString(),end:new Date().toISOString(),exit};receipts.push(receipt);fs.writeFileSync(path.join(diag,'commands.json'),JSON.stringify(receipts,null,2));console.log('End '+name+' exit '+exit);if(exit!==0)throw Error(name+' failed');}console.log('All safe fixround2 checks passed. No native run.');}
main().catch(error=>{console.error(error);process.exitCode=1});
