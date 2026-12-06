const fs = require('fs');
const path = require('path');
const assert = require('assert/strict');
const {run,save,out,dotnet,deploy}=require('./run.cjs');
const base=path.join(out,'inventory-probe');
const project=path.join(base,'src/KairosCapture');
fs.mkdirSync(project,{recursive:true});
fs.copyFileSync('src/KairosCapture/KairosCapture.csproj',path.join(project,'KairosCapture.csproj'));
for(const name of ['Baseline.cs','Capture/obj/Extra.cs','Capture/bin/ExtraBin.cs','obj/Excluded.cs','bin/Excluded.cs']){
  const file=path.join(project,name);fs.mkdirSync(path.dirname(file),{recursive:true});fs.writeFileSync(file,'internal class '+path.basename(name,'.cs')+' {}');
}
const r=run('inventory-msbuild-evaluation',dotnet,['msbuild',path.join(project,'KairosCapture.csproj'),'-getItem:Compile','-getProperty:DefaultItemExcludes','-p:UseSharedCompilation=false']);
assert.equal(r.status,0);
const evaluation=JSON.parse(r.stdout);
const compiled=evaluation.Items.Compile.map(x=>x.Identity.replaceAll('\\','/'));
const bound=require(path.join(deploy,'Release.Binding.cjs')).buildInputs(base).map(x=>x.path);
const unbound=compiled.filter(x=>!bound.includes('src/KairosCapture/'+x));
const result={status:unbound.length?'FAIL':'PASS',originalMainProjectUnchanged:true,evaluatedActualProjectCopy:true,compiled,bound,compiledButUnbound:unbound,defaultItemExcludes:evaluation.Properties.DefaultItemExcludes};
save('inventory-invariant.json',result);
console.log(JSON.stringify(result,null,2));
process.exitCode=unbound.length?1:0;
