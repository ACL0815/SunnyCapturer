'use strict';
const fs = require('node:fs');
const path = require('node:path');
const cp = require('node:child_process');
const crypto = require('node:crypto');
const assert = require('node:assert/strict');
const root = path.resolve(__dirname,'../../../..');
const out = path.join(root,'artifacts/final-verifier-r2-20261029');
const deploy = path.join(__dirname,'../deployment');
const binding = require(path.join(deploy,'Release.Binding.cjs'));
const engine = require(path.join(deploy,'Deployment.Engine.cjs'));
const sha = value => crypto.createHash('sha256').update(value).digest('hex');
function put(file, value) { fs.mkdirSync(path.dirname(file),{recursive:true}); fs.writeFileSync(file,value); }
function write(name, data) { put(path.join(out,name),JSON.stringify(data,null,2)+'\n'); }
const base=path.join(out,'inventory-copy');
const project=path.join(base,'src/KairosCapture');
assert.equal(fs.existsSync(base),false,'A new isolated copy is required');
const current=binding.buildInputs(root);
const copyManifest=[];
for(const item of current.filter(i=>i.path.startsWith('src/KairosCapture/'))) {
  const source=path.join(root,item.path),destination=path.join(base,item.path);
  fs.mkdirSync(path.dirname(destination),{recursive:true});fs.copyFileSync(source,destination);
  assert.equal(sha(fs.readFileSync(destination)),item.sha256);
  copyManifest.push(item);
}
const additions=['Capture/bin/IndependentBin.cs','Capture/obj/IndependentObj.cs','bin/ExcludedRoot.cs','obj/ExcludedRoot.cs'];
for(const name of additions) put(path.join(project,name),'internal sealed class '+path.basename(name,'.cs')+' {}');
const dotnet='C:\\Users\\Axel_desktop\\.t3\\projects\\clockify\\.dotnet\\dotnet.exe';
const args=['msbuild',path.join(project,'KairosCapture.csproj'),'-getItem:Compile,Page,Resource,ApplicationDefinition','-getProperty:DefaultItemExcludes','-p:UseSharedCompilation=false'];
const startedUtc=new Date().toISOString();
const r=cp.spawnSync(dotnet,args,{cwd:base,windowsHide:true,encoding:'utf8',timeout:45000,env:{...process.env,DOTNET_ROOT:path.dirname(dotnet),DOTNET_CLI_HOME:path.join(out,'cli'),DOTNET_CLI_TELEMETRY_OPTOUT:'1',DOTNET_NOLOGO:'1',TEMP:path.join(out,'temp'),TMP:path.join(out,'temp')}});
put(path.join(out,'inventory-msbuild.stdout.txt'),r.stdout||'');put(path.join(out,'inventory-msbuild.stderr.txt'),r.stderr||'');
write('inventory-msbuild.command.json',{exe:dotnet,args,cwd:base,startedUtc,endedUtc:new Date().toISOString(),exitCode:r.status,error:r.error?.message??null,pid:r.pid});
assert.equal(r.status,0);assert.equal(r.error,undefined);
const evaluated=JSON.parse(r.stdout),compiled=evaluated.Items.Compile.map(i=>i.Identity.replaceAll('\\','/'));
const bound=binding.buildInputs(base);
const missing=compiled.filter(p=>!bound.some(b=>b.path==='src/KairosCapture/'+p));
assert.deepEqual(missing,[]);
for(const name of additions.slice(0,2)) assert.ok(compiled.includes(name)&&bound.some(b=>b.path==='src/KairosCapture/'+name));
for(const name of additions.slice(2)) assert.ok(!compiled.includes(name)&&!bound.some(b=>b.path==='src/KairosCapture/'+name));
const independent=[];
function visit(directory,rel='') { for(const name of fs.readdirSync(directory).sort()) { const file=path.join(directory,name),stat=fs.lstatSync(file),next=rel?rel+'/'+name:name;
  if(!rel&&stat.isDirectory()&&['bin','obj'].includes(name.toLowerCase()))continue;
  assert.equal(stat.isSymbolicLink(),false); if(stat.isDirectory())visit(file,next);else independent.push({path:'src/KairosCapture/'+next,bytes:stat.size,sha256:sha(fs.readFileSync(file))});
} }
visit(path.join(root,'src/KairosCapture'));
const seen=new Set(independent.map(e=>path.resolve(root,e.path).toLowerCase()));
function add(file) { const key=path.resolve(file).toLowerCase(); if(seen.has(key))return;seen.add(key); const stat=fs.lstatSync(file);assert.ok(stat.isFile()&&!stat.isSymbolicLink());independent.push({path:path.relative(root,file).replaceAll('\\','/'),bytes:stat.size,sha256:sha(fs.readFileSync(file))}); }
for(let dir=path.join(root,'src');;dir=path.dirname(dir)) { for(const name of fs.readdirSync(dir)) {
  if(['global.json','nuget.config','.editorconfig','.globalconfig','msbuild.rsp'].includes(name.toLowerCase()) || /^directory\..*\.(props|targets|rsp|json)$/i.test(name)||/\.(props|targets)$/i.test(name))add(path.join(dir,name));
} if(fs.existsSync(path.join(dir,'.config/dotnet-tools.json')))add(path.join(dir,'.config/dotnet-tools.json'));if(path.dirname(dir)===dir)break; }
for(const dir of [path.join(process.env.APPDATA,'NuGet'),path.join(process.env.APPDATA,'NuGet/config'),path.join(process.env['ProgramFiles(x86)'],'NuGet/Config'),path.join(process.env.ProgramData,'NuGet'),path.join(process.env.USERPROFILE,'.nuget/NuGet')]) {
  if(fs.existsSync(dir)) for(const name of fs.readdirSync(dir))if(/\.(config|props|targets)$/i.test(name))add(path.join(dir,name));
}
independent.sort((a,b)=>a.path.localeCompare(b.path,'en'));assert.deepEqual(independent,current);
write('independent-current-build-inputs.json',independent);
const synthetic=path.join(out,'global-inventory-fixture');
put(path.join(synthetic,'src/KairosCapture/Test.cs'),'synthetic');put(path.join(synthetic,'ready/KairosCapture.exe'),'synthetic');
const saved={};for(const key of ['APPDATA','USERPROFILE','ProgramData','ProgramFiles(x86)']) {saved[key]=process.env[key];process.env[key]=path.join(synthetic,'environment',key.replace(/[^a-z0-9]/gi,'_'));}
const configFiles=[path.join(process.env.APPDATA,'NuGet/NuGet.Config'),path.join(process.env.APPDATA,'NuGet/config/additional.config'),path.join(process.env['ProgramFiles(x86)'],'NuGet/Config/machine.config'),path.join(process.env.ProgramData,'NuGet/machine.props'),path.join(process.env.USERPROFILE,'.nuget/NuGet/user.targets')];
const globalMutations=[];
try {
  for(const file of configFiles)put(file,'baseline config');
  const ready=path.join(synthetic,'ready'),matrix=path.join(synthetic,'matrix.md'),file=path.join(synthetic,'final.json');put(matrix,'Synthetic only');
  const value={...binding.candidate(synthetic,ready),schema:'check-return-final-release/v2',preparationOnly:false,verifierReceipt:{kind:'independent-final-verifier',status:'PASS',verifier:'synthetic independent global inventory check only',verifiedUtc:new Date().toISOString(),matrixPath:matrix,matrixSha256:sha(fs.readFileSync(matrix))}};
  put(file,JSON.stringify(value));binding.validateBinding(file,synthetic,ready);
  for(const config of configFiles) {put(config,'changed config');assert.throws(()=>binding.validateBinding(file,synthetic,ready),/complete build-input inventory/);put(config,'baseline config');globalMutations.push({file:path.relative(synthetic,config),changedRejected:true});}
  const candidate=path.join(synthetic,'candidate.json');put(candidate,JSON.stringify({...binding.candidate(synthetic,ready),verifierReceipt:value.verifierReceipt,status:'PASS'}));
  assert.throws(()=>binding.validateBinding(candidate,synthetic,ready),/preparation candidates cannot deploy/);
} finally {for(const [key,value]of Object.entries(saved)){if(value===undefined)delete process.env[key];else process.env[key]=value;}}
const result={status:'PASS',evaluatedExactProjectCopy:true,mainSourceUntouched:true,copyManifest,compiled,compiledButUnbound:missing,rootBinObjExcluded:true,nestedBinObjIncluded:true,currentInputCount:current.length,independentCurrentInventoryMatches:true,globalMutations,candidateWithPassRejected:true,defaultItemExcludes:evaluated.Properties.DefaultItemExcludes};
write('inventory-proof.json',result);console.log(JSON.stringify({...result,copyManifest:copyManifest.length,compiled:compiled.length},null,2));
