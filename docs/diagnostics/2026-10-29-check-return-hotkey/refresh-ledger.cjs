const fs=require('node:fs'),path=require('node:path');
const root='C:/Users/Axel_desktop/.t3/projects/kapture',diag=path.join(root,'docs/diagnostics/2026-10-29-check-return-hotkey');
const rows=[
['Runner, integration and small in-thread fixes','codex','gpt-6.1-sol','xhigh','default','active'],
['How explainer','codex','gpt-6.1-terra','high','default','completed'],
['Historical native baseline before safety revision','codex','gpt-6.1-sol','xhigh','default','interrupted after revised user constraint'],
['Architect candidate A','codex','gpt-6.1-sol','xhigh','default','completed'],
['Architect candidate B','codex','gpt-6-astra','high','default','completed'],
['Safe test audit','codex','gpt-6.1-terra','xhigh','default','completed'],
['Arena cross-judge','codex','gpt-6.1-sol','max','default','completed'],
['Initial product implementation','codex','gpt-6.1-sol','xhigh','default','completed'],
['Initial PowerShell deployment preparation','codex','gpt-6.1-sol','xhigh','default','completed; runtime checks blocked'],
['Comment review','codex','gpt-6.1-terra','xhigh','default','completed; one comment removed'],
['R1 Sol review','codex','gpt-6.1-sol','xhigh','default','completed; findings fixed'],
['R1 Astra review','codex','gpt-6-astra','high','default','completed; findings fixed'],
['R1 Opus counter-review','claudeAgent','claude-opus-5-5','high','fastMode=false','completed; findings fixed'],
['Node deployment preparation repair','codex','gpt-6.1-sol','xhigh','default','completed'],
['Live deployment adapter completion','codex','gpt-6.1-sol','xhigh','default','completed'],
['Product fixround1','codex','gpt-6.1-sol','xhigh','default','completed; safe artifact verified'],
['R2 Sol review','codex','gpt-6.1-sol','xhigh','default','completed; findings fixed'],
['R2 Astra review','codex','gpt-6-astra','high','default','completed; findings fixed'],
['R2 Opus counter-review','claudeAgent','claude-opus-5-5','high','fastMode=false','completed; accepted findings fixed, nits triaged'],
['Fresh parser diagnosis, ladder stage1','codex','gpt-6.1-sol','xhigh','default','completed; cause proven'],
['Product fixround2 in-thread','codex','gpt-6.1-sol','xhigh','default','completed; main safe artifact passed'],
['Deployment fixround2','codex','gpt-6.1-sol','xhigh','default','completed'],
['R3 Sol review and inventory cause diagnosis','codex','gpt-6.1-sol','xhigh','default','completed; warning reproduced and fixed'],
['R3 Astra review','codex','gpt-6-astra','high','default','completed; no findings'],
['R3 Opus counter-review','claudeAgent','claude-opus-5-5','high','fastMode=false','completed; no blockers, nits triaged'],
['First independent final verifier','codex','gpt-6.1-sol','xhigh','default','FAIL overall; product passed; operational blockers fixed'],
['Final operational fixround3 in-thread','codex','gpt-6.1-sol','xhigh','default','completed; main product unchanged; safe operational checks passed'],
['Closing Sol review','codex','gpt-6.1-sol','xhigh','default','running'],
['Closing Astra review','codex','gpt-6-astra','high','default','completed; no findings'],
['Closing Opus review','claudeAgent','claude-opus-5-5','high','fastMode=false','running'],
['Fresh closing verifier','codex','gpt-6.1-sol','xhigh','default','running'],
['Local commit and final gated deployment attempt','codex','gpt-6.1-sol','xhigh','default','not yet authorized by completed gates']
];
fs.writeFileSync(path.join(diag,'dispatch.tsv'),'step\tprovider\tmodel\teffort\tspeed\tstate\n'+rows.map(row=>row.join('\t')).join('\n')+'\n');
const file=path.join(diag,'case-ledger.json'),value=JSON.parse(fs.readFileSync(file));
value.fixround2.status='Safe artifact checks passed; fresh Sol, Astra and Opus product review closed parser and Pin behavior';
value.reviewFixroundsUsed=3;value.reviewFixroundsRemaining=0;
value.finalOperationalFix='fix-r3/identity.json; source-backed inventory and packaging corrections passed targeted checks; closing reviews and verifier pending';
fs.writeFileSync(file,JSON.stringify(value,null,2));
fs.writeFileSync(path.join(diag,'pilot-summary.json'),JSON.stringify({delegatedOpusReviewTasks:4,mainChatOpusOperationalWork:0,delegationModelsFromLiveCatalog:true,modelDefaultsNotUsed:true,fixroundsUsed:3,maxFixrounds:3,usageMetrics:{inputTokens:'unavailable',cacheCreation:'unavailable',cacheRead:'unavailable',outputTokens:'unavailable',billedCost:'unavailable'},inadvertentAstraRootFileAbsent:!fs.existsSync(path.join(root,'({file'))},null,2));
console.log('Updated dispatch and case ledgers. Code and verified artifact were not changed.');
