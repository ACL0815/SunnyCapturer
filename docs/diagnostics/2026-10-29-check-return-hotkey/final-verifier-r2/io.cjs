'use strict';
const fs = require('node:fs');
const path = require('node:path');
const cp = require('node:child_process');
const crypto = require('node:crypto');
const root = path.resolve(__dirname, '../../../..');
const out = path.join(root, 'artifacts/final-verifier-r2-20261029');
fs.mkdirSync(out, { recursive: true });
const sha = b => crypto.createHash('sha256').update(b).digest('hex');
const json = p => JSON.parse(fs.readFileSync(p, 'utf8'));
const write = (p, v) => fs.writeFileSync(path.join(out, p), JSON.stringify(v, null, 2) + '\n');
const deploy = path.join(__dirname, '../deployment');
const binding = require(path.join(deploy, 'Release.Binding.cjs'));
const engine = require(path.join(deploy, 'Deployment.Engine.cjs'));
function walk(dir) { return fs.readdirSync(dir, { withFileTypes: true }).flatMap(e => e.isDirectory() ? walk(path.join(dir, e.name)) : [path.join(dir, e.name)]); }
function snapshot(label) {
  const prod = json(path.join(__dirname, '../fix-r2-product/identity.json'));
  const fix = json(path.join(__dirname, '../fix-r3/identity.json'));
  const old = path.join(root, 'artifacts/final-verifier-20261029');
  const receipt = json(path.join(__dirname, '../final-verifier/final-receipt.json'));
  const git = args => { const r = cp.spawnSync('git', args, { cwd: root, windowsHide: true, encoding: 'utf8' }); if (r.status) throw Error(r.stderr); return r.stdout.trim(); };
  const checks = prod.files.map(f => ({ ...f, actual: sha(fs.readFileSync(path.join(root, f.file))) }));
  const operational = walk(deploy).map(file => ({ path: path.relative(root, file).replaceAll('\\', '/'), bytes: fs.statSync(file).size, sha256: sha(fs.readFileSync(file)) })).sort((a,b) => a.path.localeCompare(b.path,'en'));
  const settingsPath = path.join(process.env.LOCALAPPDATA, 'KairosCapture/settings.json');
  const bytes = fs.readFileSync(settingsPath), settings = JSON.parse(bytes);
  const inputs = binding.buildInputs(root);
  const priorInputs = json(path.join(old, 'complete-current-build-inputs.json'));
  const result = { utc: new Date().toISOString(), root, branch: git(['branch','--show-current']), head: git(['rev-parse','HEAD']), headTree: git(['rev-parse','HEAD^{tree}']), dirty: git(['status','--porcelain']).length > 0,
    product: checks, all16Match: checks.every(f => f.sha256 === f.actual), fix3: fix.files.map(f => ({...f, actual: sha(fs.readFileSync(path.join(__dirname,'..',f.file)))})),
    patches: ['fix-r2-product.patch','fix-r3/FIXDIFF.patch','fix-r2-deployment/FIXDIFF.patch'].map(p => ({ path: p, sha256: sha(fs.readFileSync(path.join(__dirname,'..',p))) })),
    priorMatrixMatch: sha(fs.readFileSync(receipt.matrixPath)) === receipt.matrixSha256, priorAuditMatch: sha(fs.readFileSync(receipt.auditPath)) === receipt.auditSha256,
    priorReceiptSha256: sha(fs.readFileSync(path.join(__dirname,'../final-verifier/final-receipt.json'))),
    priorInputFileMatch: sha(fs.readFileSync(path.join(old,'complete-current-build-inputs.json'))) === receipt.completeInputInventorySha256,
    priorOperationalFileMatch: sha(fs.readFileSync(path.join(old,'operational-current-inputs.json'))) === receipt.operationalSnapshotSha256,
    exactPriorBuildInputsMatch: JSON.stringify(inputs) === JSON.stringify(priorInputs),
    ready: engine.manifest(path.join(root,'artifacts/check-return-ready')),
    settings: { path: settingsPath, bytes: bytes.length, sha256: sha(bytes), OverlayDiagnosticsEnabled: settings.OverlayDiagnosticsEnabled, WelcomeShown: settings.WelcomeShown, returnPropertyPresent: Object.hasOwn(settings,'CheckReturnHotkey') },
    trackedPatchSha256: sha(cp.spawnSync('git',['diff','--binary','HEAD'],{cwd:root,windowsHide:true}).stdout),
    operational, inputs };
  write(label+'-identity.json', result);
  fs.writeFileSync(path.join(out,label+'-status.txt'),cp.spawnSync('git',['status','--porcelain=v1','--untracked-files=normal'],{cwd:root,windowsHide:true}).stdout);
  process.stdout.write(JSON.stringify({...result, product: result.product.length, operational:result.operational.length,inputs:result.inputs.length},null,2)+'\n');
}
function run(name, exe, args) {
  const temp = path.join(out,'temp'); fs.mkdirSync(temp,{recursive:true});
  const env = {...process.env, TMP:temp,TEMP:temp,DOTNET_CLI_HOME:path.join(out,'cli'),DOTNET_CLI_TELEMETRY_OPTOUT:'1',DOTNET_NOLOGO:'1',DOTNET_ROOT:'C:\\Users\\Axel_desktop\\.t3\\projects\\clockify\\.dotnet',KAIROS_DIAGNOSTIC_LOG_DIRECTORY:path.join(out,'diagnostics')};
  const startedUtc = new Date().toISOString();
  const r = cp.spawnSync(exe,args,{cwd:root,windowsHide:true,encoding:'utf8',timeout:300000,env,maxBuffer:16*1024*1024});
  fs.writeFileSync(path.join(out,name+'.stdout.txt'),r.stdout||''); fs.writeFileSync(path.join(out,name+'.stderr.txt'),r.stderr||'');
  const receipt={name,exe,args,cwd:root,shell:'cmd.exe',login:false,windowsHide:true,startedUtc,endedUtc:new Date().toISOString(),exitCode:r.status,signal:r.signal,error:r.error?.message??null,pid:r.pid};
  write(name+'.command.json',receipt); process.stdout.write(JSON.stringify(receipt,null,2)+'\n'+(r.stdout||'')+(r.stderr||''));
  process.exitCode=r.status??1;
}
const [mode,...args]=process.argv.slice(2);
if(mode==='read') { const [file,start='1',count='250']=args; const lines=fs.readFileSync(path.resolve(root,file),'utf8').split(/\r?\n/); process.stdout.write(lines.slice(+start-1,+start-1 + +count).map((l,i)=>(+start+i)+': '+l).join('\n')+'\n'); }
else if(mode==='snapshot') snapshot(args[0]);
else if(mode==='run') run(args[0],args[1],args.slice(2));
else throw Error('Unknown mode');
