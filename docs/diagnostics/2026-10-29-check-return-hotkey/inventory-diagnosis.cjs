const fs=require('node:fs'),path=require('node:path'),cp=require('node:child_process');
const root='C:/Users/Axel_desktop/.t3/projects/kapture';
const binding=require('./deployment/Release.Binding.cjs');
const output=path.join(root,'artifacts/check-return-inventory-diagnosis',new Date().toISOString().replace(/[:.]/g,'-'));
const product=path.join(output,'src/KairosCapture');
const source=path.join(root,'src/KairosCapture');
fs.mkdirSync(output,{recursive:true});
fs.cpSync(source,product,{recursive:true,filter:file=>!['bin','obj'].includes(path.relative(source,file).split(path.sep)[0])});
const before=binding.buildInputs(output);
const added=path.join(product,'Capture/obj/Extra.cs');fs.mkdirSync(path.dirname(added),{recursive:true});
fs.writeFileSync(added,'namespace KairosCapture; internal static class InventoryDiagnosisExtra {}\n');
const after=binding.buildInputs(output);
const dotnetRoot='C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet';
const args=['msbuild',path.join(product,'KairosCapture.csproj'),'-getItem:Compile','-nologo'];
const command=cp.spawnSync(path.join(dotnetRoot,'dotnet.exe'),args,{cwd:output,windowsHide:true,encoding:'utf8',timeout:45000,
env:{...process.env,DOTNET_ROOT:dotnetRoot,DOTNET_CLI_TELEMETRY_OPTOUT:'1',DOTNET_NOLOGO:'1'}});
fs.writeFileSync(path.join(output,'compile-items.json'),command.stdout||'');fs.writeFileSync(path.join(output,'stderr.txt'),command.stderr||'');
if(command.status!==0)throw Error('MSBuild compile inventory failed: '+command.status);
const items=JSON.parse(command.stdout).Items.Compile;
const compiled=items.some(item=>String(item.Identity).replaceAll('\\','/').endsWith('Capture/obj/Extra.cs'));
const unchanged=JSON.stringify(before)===JSON.stringify(after);
const result={output,command:{exe:path.join(dotnetRoot,'dotnet.exe'),args,exit:command.status},compiledNestedSource:compiled,bindingUnchangedAfterAddedCompilerInput:unchanged,
expectedFixed:process.argv.includes('--fixed'),sourceRoot:source,onlyIsolatedCopyMutated:true};
fs.writeFileSync(path.join(output,'result.json'),JSON.stringify(result,null,2));
console.log(JSON.stringify(result,null,2));
if(!compiled||unchanged===process.argv.includes('--fixed'))throw Error('Inventory diagnosis did not match expected behavior');
