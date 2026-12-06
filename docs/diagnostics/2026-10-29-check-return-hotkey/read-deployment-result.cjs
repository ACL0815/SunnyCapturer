const fs=require('node:fs'),path=require('node:path');
const root='C:/Users/Axel_desktop/.t3/projects/kapture',diag=path.join(root,'docs/diagnostics/2026-10-29-check-return-hotkey');
const out=JSON.parse(fs.readFileSync(path.join(diag,'deployment-attempt.stdout.txt'),'utf8'));
const receipt=JSON.parse(fs.readFileSync(out.receipt,'utf8'));
console.log(JSON.stringify({receipt:out.receipt,topLevelKeys:Object.keys(receipt),summary:out},null,2));
for(const [key,value]of Object.entries(receipt))if(value&&typeof value==='object'&&!Array.isArray(value))console.log(key+' keys: '+Object.keys(value).join(', '));
