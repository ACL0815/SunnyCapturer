const fs = require('node:fs');
const path = require('node:path');
const root='C:/Users/Axel_desktop/.t3/projects/kapture';
const log=path.join(root,'docs/diagnostics/2026-10-29-check-return-hotkey/decisions.tsv');
const rows=[
['audit','Accept source-backed audit, keep native cases separate','Hidden native Pin placement mutates Z-order; safe entry needed','safe-test-audit.md','source audit accepted; native pending'],
['scope','All configured chords are return-if-needed','Custom post-return commands exceeded user intent','design-rubric.md','no ReturnThenSend mode'],
['integration','Integrate 15 source/test files and isolated single-file release','Worker handoff completed with safe-suite receipts','integration.json','integrated; independent main verification still owed'],
['hygiene','Remove one narrating fixture comment','Comment review found no other actionable scoped slop','tests/CheckReturnFixture/Program.cs','current source differs from initial patch by comment deletion'],
['identity','Snapshot complete integrated source with temporary Git index','Tracked diff excludes new untracked files','review-r1-identity.json','patch 32a99015a4569767c265bff3466ecab9510ff2017be09e6654a3bdb73142801f; real index empty'],
['review','Run configured Sol/Astra panel plus explicit Opus family review','Independent family gate and model sheet','dispatch.tsv','R1 completed; findings recorded'],
['safety','Defer fixed-artifact native acceptance without waiting for idle','User permits pending idle window, requires no disruption','USER-SAFETY.md','native and user acceptance pending, no pass claimed'],
['policy','Use one bounded observation budget and never send to unknown/shell/desktop','Transient handoff may settle; input recipient must remain external app','review-opus-r1.md','accepted for fixround1'],
['policy','Disable malformed value while preserving raw text and unrelated preferences','Invalid config must not reactivate default or silently erase future values','review-sol-r1.md','accepted for fixround1'],
['operations','Replace blocked PowerShell engine with tested Node and retained-handle host','PowerShell startup and hosted runspace never reached guard assertions','deployment/REPORT.md','mock suites passed; real read-only gate pending idle'],
['operations','Require actual deployment command instead of preparation-only no-op','Authorized handback must be executable and reviewable','deployment/README.md','live adapter implemented; not deployed'],
['fix','Run combined review fixround1 in isolated T3 checkout','Deduplicate shared findings, repair product and actual capture fixture','review-opus-r1.md','fixround1 running; no commit'],
['limits','Keep deployment and actual native behavior outside passing preparation claims','Submission count does not prove foreground destination; mock transaction is not deployment','deployment/REPORT.md','fresh verifier and final release binding required']
];
for(const row of rows)fs.appendFileSync(log,[new Date().toISOString(),...row].map(v=>String(v).replace(/[\r\n\t]/g,' ')).join('\t')+'\n');
console.log('Appended '+rows.length+' decisions with current-time retrospective labels.');
