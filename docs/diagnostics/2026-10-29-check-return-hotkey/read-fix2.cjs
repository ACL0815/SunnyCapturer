const fs=require('node:fs'),cp=require('node:child_process');
const root='C:/Users/Axel_desktop/.t3/projects/kapture';
for(const [file,start,end] of [['src/KairosCapture/Capture/CheckReturnSelfChecks.cs',1,165],['src/KairosCapture/Capture/OverlaySelfChecks.cs',1940,2040],['tests/CheckReturnFixture/Program.cs',1,180]]){
const lines=fs.readFileSync(root+'/'+file,'utf8').split(/\r?\n/);console.log(file);console.log(lines.slice(start-1,end).map((v,i)=>`${i+start}: ${v}`).join('\n'));}
const old=cp.execFileSync('git',['show','HEAD:src/KairosCapture/Capture/OverlaySelfChecks.cs'],{cwd:root,encoding:'utf8'}).split(/\r?\n/);console.log('HEAD native pin');console.log(old.slice(1960,2050).map((v,i)=>`${i+1961}: ${v}`).join('\n'));
