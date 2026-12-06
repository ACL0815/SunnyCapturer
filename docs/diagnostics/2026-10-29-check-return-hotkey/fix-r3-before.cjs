const fs=require('node:fs'),path=require('node:path');
const root='C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-check-return-hotkey';
const files=['Release.Binding.cjs','Test-ReleaseBinding.cjs','Deployment.Engine.cjs','Test-Deployment.cjs','Prepare-CheckReturn.cjs'];
const dir=path.join(root,'fix-r3/before');fs.mkdirSync(dir,{recursive:true});
for(const file of files)fs.copyFileSync(path.join(root,'deployment',file),path.join(dir,file),fs.constants.COPYFILE_EXCL);
console.log('Frozen '+files.length+' operational before-images. No product source changed.');
