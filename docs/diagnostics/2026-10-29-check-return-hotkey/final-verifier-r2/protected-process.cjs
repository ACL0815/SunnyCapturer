'use strict';
const fs=require('node:fs'),path=require('node:path'),cp=require('node:child_process'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'../../../..'),out=path.join(root,'artifacts/final-verifier-r2-20261029'),sdk='C:\\Users\\Axel_desktop\\.t3\\projects\\clockify\\.dotnet';
const code='using System; using System.Diagnostics; using System.Text.Json; internal static class Probe { static int Main() { using var p=Process.GetProcessById(59996); Console.WriteLine(JsonSerializer.Serialize(new {pid=p.Id,path=p.MainModule!.FileName,startTicks=p.StartTime.ToUniversalTime().Ticks.ToString(),session=p.SessionId,exited=p.HasExited,nativeInputQueries=0,processEffects=0})); return p.HasExited?1:0; } }';
const source=path.join(out,'ProtectedProcess.cs'),dll=path.join(out,'ProtectedProcess.dll'),rsp=path.join(out,'ProtectedProcess.rsp');fs.writeFileSync(source,code);
const runtime=path.join(sdk,'shared/Microsoft.NETCore.App'),version=fs.readdirSync(runtime).filter(s=>s.startsWith('10.')).sort((a,b)=>a.localeCompare(b,undefined,{numeric:true})).at(-1),framework=path.join(runtime,version);
const references=fs.readdirSync(framework).filter(name=>{if(!name.endsWith('.dll'))return false;const b=fs.readFileSync(path.join(framework,name)),o=b.readUInt32LE(0x3c)+24,d=o+(b.readUInt16LE(o)===0x20b?112:96);return b.readUInt32LE(d+14*8)!==0;});
fs.writeFileSync(rsp,['/nologo','/warnaserror+','/nostdlib+','/nullable:enable','/target:exe','/out:'+JSON.stringify(dll),...references.map(name=>'/reference:'+JSON.stringify(path.join(framework,name))),JSON.stringify(source)].join('\n'));
fs.writeFileSync(path.join(out,'ProtectedProcess.runtimeconfig.json'),JSON.stringify({runtimeOptions:{tfm:'net10.0',framework:{name:'Microsoft.NETCore.App',version}}}));
const commands=[];
function run(name,args){const r=cp.spawnSync(path.join(sdk,'dotnet.exe'),args,{cwd:root,windowsHide:true,encoding:'utf8',timeout:30000,env:{...process.env,DOTNET_ROOT:sdk}});commands.push({name,args,exitCode:r.status,pid:r.pid,error:r.error?.message??null});fs.writeFileSync(path.join(out,name+'.stdout.txt'),r.stdout||'');fs.writeFileSync(path.join(out,name+'.stderr.txt'),r.stderr||'');assert.equal(r.status,0);return r.stdout;}
run('protected-process-compile',[path.join(sdk,'sdk/10.0.401/Roslyn/bincore/csc.dll'),'@'+rsp]);
const result=JSON.parse(run('protected-process',[dll]));
assert.equal(path.resolve(result.path).toLowerCase(),path.join(root,'artifacts/KairosCapture-win-x64/KairosCapture.exe').toLowerCase());
fs.writeFileSync(path.join(out,'protected-process-commands.json'),JSON.stringify(commands,null,2));
fs.writeFileSync(path.join(out,'protected-process.json'),JSON.stringify(result,null,2));console.log(JSON.stringify(result,null,2));
