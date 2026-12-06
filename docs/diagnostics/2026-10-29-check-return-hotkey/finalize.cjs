const fs=require('node:fs'),path=require('node:path'),cp=require('node:child_process'),crypto=require('node:crypto');
const root='C:/Users/Axel_desktop/.t3/projects/kapture',diag=path.join(root,'docs/diagnostics/2026-10-29-check-return-hotkey');
const hash=file=>crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
const commit=JSON.parse(fs.readFileSync(path.join(diag,'commit.json'))),verification=JSON.parse(fs.readFileSync(path.join(diag,'final-verifier-r2/final-receipt.json')));
const attempt=JSON.parse(fs.readFileSync(path.join(diag,'deployment-attempt.json'))),result=JSON.parse(fs.readFileSync(attempt.output));
const git=args=>cp.execFileSync('git',args,{cwd:root,encoding:'utf8',windowsHide:true});
if(git(['rev-parse','HEAD']).trim()!==commit.commit||git(['rev-parse','HEAD^{tree}']).trim()!==verification.productTree)throw Error('Final commit drift');
if(git(['status','--porcelain','-uno']).trim())throw Error('Unexpected tracked changes after verified commit');
require('./deployment/Release.Binding.cjs').validateBinding(verification.manifestPath,root,path.join(root,'artifacts/check-return-ready'));
if(hash(verification.matrixPath)!==verification.matrixSha256)throw Error('Verification matrix changed');
const found=[],observations=[];
function inspect(value,file){if(!value||typeof value!=='object')return;if(Number.isInteger(value.pid)&&typeof value.path==='string'&&/KairosCapture\.exe$/i.test(value.path)&&value.startTicks)found.push({pid:value.pid,path:value.path,startTicks:value.startTicks,session:value.session,evidence:file});if(value.process?.pid&&value.input&&value.windows)observations.push({pid:value.process.pid,idleSeconds:value.input.idleSeconds,windowsCompleted:value.windows.completed,windowsStable:value.windows.stable,noOverlay:require('./deployment/Deployment.Engine.cjs').noOverlay(value.windows,value.process),evidence:file});for(const child of Object.values(value))inspect(child,file);}
const run=path.dirname(result.receipt),runRoot=path.join(root,'artifacts/check-return-deployment-prep/runs');
if(!path.resolve(run).toLowerCase().startsWith(path.resolve(runRoot).toLowerCase()+path.sep))throw Error('Unexpected deployment evidence path');
function read(directory){for(const item of fs.readdirSync(directory,{withFileTypes:true})){const file=path.join(directory,item.name);if(item.isDirectory())read(file);else if(item.isFile()&&item.name.endsWith('.json')){try{inspect(JSON.parse(fs.readFileSync(file,'utf8')),file);}catch(error){if(!(error instanceof SyntaxError))throw error;}}}}
read(run);
const runtimeChange=JSON.parse(fs.readFileSync(path.join(root,'artifacts/final-verifier-r2-20261029/runtime-change.json')));
const deployment={attemptTime:attempt.start,state:result.state,reason:result.error,exit:attempt.exit,hostEffects:result.hostEffects,observedIdentities:found,observations,priorRuntimeChangeEvidence:'artifacts/final-verifier-r2-20261029/runtime-change.json',settings:attempt.after,settingsByteIdentical:attempt.settingsByteIdentical,backupCreated:result.hostEffects.stopAttempted?undefined:false,receipt:result.receipt,standardInstallationReplaced:false};
if(result.state!=='Pending'||result.hostEffects.stopAttempted!==false||result.hostEffects.startAttempted!==false||!attempt.settingsByteIdentical)throw Error('Unexpected deployment result; inspect before finalizing');
fs.writeFileSync(path.join(diag,'deployment-final-evidence.json'),JSON.stringify(deployment,null,2));
fs.writeFileSync(path.join(diag,'commit-stat.txt'),commit.stat);
let ledger=fs.readFileSync(path.join(diag,'dispatch.tsv'),'utf8');
ledger=ledger.replace('active\n','completed with authorized pending acceptance\n').replace(/Closing Sol review([^\n]*)running/g,'Closing Sol review$1completed; descriptive warning retained as Consider').replace(/Closing Opus review([^\n]*)running/g,'Closing Opus review$1completed; descriptive warning retained as Consider').replace(/Fresh closing verifier([^\n]*)running/g,'Fresh closing verifier$1PASS safe product and operational readiness').replace('not yet authorized by completed gates','completed; source committed, deployment Pending input gate');
fs.writeFileSync(path.join(diag,'dispatch.tsv'),ledger);
const cases=JSON.parse(fs.readFileSync(path.join(diag,'case-ledger.json')));cases.finalOperationalFix='PASS final-verifier-r2/MATRIX.md; source and artifact unchanged; all three fixrounds completed';cases.commit=commit.commit;cases.deployment='Pending input gate; no stop/start';fs.writeFileSync(path.join(diag,'case-ledger.json'),JSON.stringify(cases,null,2));
const currentPid=found.at(-1)?.pid??26532;
const command='node C:\\Users\\Axel_desktop\\.t3\\projects\\kapture\\docs\\diagnostics\\2026-10-29-check-return-hotkey\\deployment\\Deploy-CheckReturn.cjs --deploy --manifest C:\\Users\\Axel_desktop\\.t3\\projects\\kapture\\artifacts\\check-return-deployment-prep\\verified-release.json';
const report=`# Konfigurierbare Rückkehr nach Haken-Kopie

Implementiert und lokal auf dev committed als ${commit.commit}. Der Commit enthält 16 Produkt- und Testdateien, +1421/−113. Sein Baum fbe664f89ebfd240a7c3807f53d9a03af161c200 entspricht dem unabhängig geprüften Stand. [Commit mit --stat](2026-10-29-check-return-hotkey/commit-stat.txt). Evidenz und dieser Bericht sind nicht committed. Kein Push und kein PR.

## Ursache und Lösung

Die [isolierte Ausgangsprobe](2026-10-29-check-return-hotkey/baseline/runs/instrumented-20261029T143102129/main-foreground.focus.jsonl) belegte ein falsches Ziel. Beim Start aus Kairos speicherte der alte Code das eigene Hauptfenster. Nach Overlay-Schluss war bereits die externe App vorne. SetForegroundWindow lieferte anschließend true und aktivierte das versteckte Kairos-Fenster erneut. Foreground-Lock kann andere Aufrufe verhindern; für diesen Fall ist keine Ablehnung belegt.

Der Haken kopiert weiterhin über denselben Ausgabeweg. Seine alte SetForegroundWindow-Rückkehr entfällt; Pin bleibt separat. Die Quelle wird aufnahmelokal als externe Fensteridentität erfasst. Nach erfolgreicher Kopie, Overlay-Schluss und Dispatcher-Beruhigung kommt die konfigurierte Kombination höchstens einmal zum Einsatz, nur bei stabilem externen Vordergrund und noch nicht erreichter Quelle. Ist die Quelle schon vorne, entfällt jede Tastensequenz. Damit wird das [belegte zusätzliche Alt+Tab](2026-10-29-check-return-hotkey/baseline/runs/instrumented-20261029T142914560/alt-already-A.json) verhindert. Copy, Enter, Strg+C und Doppelklick behalten ihren Ablauf.

Standard ist LeftAlt+Tab. Leertext deaktiviert Return. Nichtleere Kombinationen benötigen Ctrl, linkes Alt oder Win. Shift und rechtes Alt dürfen ergänzen. Ungültige Werte werden deaktiviert, samt Rohwert und Inline-Diagnose erhalten; übrige Einstellungen bleiben bestehen. Das neue Feld nutzt die bestehende Einstellungsoberfläche. Die Eingabesequenz enthält alle Freigaben. Teilannahmen und Ausnahmen lösen nur Key-up-Bereinigung aus; gehaltene Nutzertasten werden nicht übernommen. OS-verweigerte Eingabe oder Freigabe wird als Fehler ausgewiesen.

## Verifikation und Reviews

Der frische unabhängige Sol-xhigh-Verifier bewertet sichere Produkt- und Betriebsbereitschaft als PASS. [Finale Matrix](2026-10-29-check-return-hotkey/final-verifier-r2/MATRIX.md), [PASS-Receipt](2026-10-29-check-return-hotkey/final-verifier-r2/final-receipt.json). Drei Builds mit null Warnungen und Fehlern, tatsächliche EXE mit zwölf bestandenen Produktgruppen, sichere Fixture und vier Restart-Fälle sind belegt. Frische Betriebsprüfungen bestehen mit 70 Transaktions-, 41 Bindungs-, 22 C#-Mock-, 22 Transport-, drei eigenen Nicht-GUI-Start- und fünf Offline-Einstellungsfällen. Kein normaler Test zeigt Fenster oder sendet reale Eingaben.

Die [gebundene Ready-EXE](../../artifacts/check-return-ready/KairosCapture.exe) ist frameworkabhängig, ein einzelnes EXE mit eingebetteten Debugsymbolen. SHA-256 aeda1ea4cd6258856ea82f12f97d0607571f25befdd9ed28c299ca2e25d964a3. Die [Finalbindung](../../artifacts/check-return-deployment-prep/verified-release.json) verbindet diese Datei, alle 53 Build-Eingaben und die Matrix. Matrixhash ${verification.matrixSha256}.

Opus 5.5 prüfte mit effort=high und fastMode=false. Die akzeptierten Befunde zu Capture-Verdrahtung, Zielbeobachtung, Parser, Konfigurationserhalt, sicheren Tests und Deploymentgrenzen sind behandelt. Alle drei zulässigen Fixrunden sind verbraucht. Ein beschreibender Schema-/Doku-Hinweis bleibt bestehen: Die alte optionale packaging-Beschriftung und Inventurprosa sind nicht synchronisiert. Der Verifier erstellte ohne dieses optionale Feld eine wahrheitsgemäße Finalbindung und validierte sie gegen das unveränderte vollständige Schema. [Disposition](2026-10-29-check-return-hotkey/final-review-decision.md), [Schema-Nachweis](../../artifacts/final-verifier-r2-20261029/schema-validation.json).

## Deploymentstand und verbleibende Abnahme

Der einzelne Shell-Deploymentversuch am ${attempt.start} endete mit Exit2 und Pending input gate. stopAttempted=false und startAttempted=false. Kein Standardverzeichnis wurde ersetzt, kein Prozess durch den Auftrag beendet oder gestartet, kein Backup für eine nicht begonnene Ersetzung angelegt. Zuletzt nachgewiesene Nutzerinstanz ist PID ${currentPid} am Standardpfad artifacts/KairosCapture-win-x64/KairosCapture.exe. Der vorher beobachtete PID-Wechsel war nicht durch diesen Auftrag ausgelöst; seine Ursache ist ungeklärt. [Deploymentnachweis](2026-10-29-check-return-hotkey/deployment-final-evidence.json), [unveränderter Einstellungenvergleich](2026-10-29-check-return-hotkey/deployment-attempt.json).

Die Einstellungen sind bytegleich, 784 Bytes, SHA-256 66d71e58c392d08a6f109f4e2cc740db14e7840da2b3f3b1a06547070aaa4671. OverlayDiagnosticsEnabled=true bleibt erhalten. Die neue Eigenschaft fehlt im alten JSON; der tatsächlich geprüfte Loader ergibt dafür LeftAlt+Tab, ohne andere Werte zurückzusetzen.

Native Rückkehr, native Pin-Grenzen und reale Eingabewirkung bleiben pending (idle window). Der einmalige native Start maß nur1406ms Leerlauf und lehnte vor Fenstern oder Eingaben ab. Es wurde nicht auf ein Leerlauffenster gewartet oder dafür gepollt. Die echte Hakenprobe bleibt pending user acceptance. Der spätere Shell-Befehl prüft unmittelbar kein Overlay und mindestens120s Leerlauf, sichert dann den Standardpfad mit Zeitstempel und ersetzt/startet nur den exakt geprüften Stand. Er wartet nicht auf Leerlauf.

\`\`\`cmd
${command}
\`\`\`

## Nutzeranleitung in vier Schritten

1. Den geschützten Shell-Befehl zum gewünschten Installationszeitpunkt ausführen. Tastatur-/Mauseingaben können seine Leerlaufprüfung auf Pending setzen. Die automatisierte native Fixture bleibt ohne mindestens zehn Minuten Rechnerleerlauf ausstehend.
2. Nach erfolgreichem Deployment in den Kairos-Einstellungen LeftAlt+Tab prüfen oder die gewünschte Kombination eingeben und übernehmen.
3. Aus einer anderen App eine Region aufnehmen und den Haken wählen. Die Auswahl muss kopiert und die Ausgangs-App wieder vorne sein. Den Kopierbutton ohne Rücksprung separat prüfen.
4. Leertext speichern und die deaktivierte Rückkehr prüfen. Danach die gewünschte Kombination wiederherstellen. Erst nach der echten Bedienprobe pending user acceptance schließen.

Der [vollständige Provider-/Modellnachweis je Schritt](2026-10-29-check-return-hotkey/dispatch.tsv) bleibt lokal. Recherche nutzte Terra high, Sicherheits- und Kommentarprüfung Terra xhigh, Umsetzung/Integration/Fixes/Verifier Sol xhigh, Zweitentwurf und GPT-Panel Astra high, Cross-Judge Sol max und Familienreviews claudeAgent/claude-opus-5-5 high ohne Fast Mode. Model the Domain führte zum aufnahmelokalen Zustand. Separate Before Serializing Shared State führte zu getrennten Worker-Checkouts. Prove It Works führte zur frischen EXE-Ausführung und zur ausdrücklichen Vertagung unbewiesener nativer Wirkung.
`;
fs.writeFileSync(path.join(root,'docs/diagnostics/2026-10-29-check-return-hotkey.md'),report);
fs.appendFileSync(path.join(diag,'decisions.tsv'),[new Date().toISOString(),'handoff','Defer actual deployment after one immediate input-gate rejection','User works at the machine; no wait or polling; release and verified command are ready','deployment-final-evidence.json','Pending; no stop/start; settings byte-identical'].join('\t')+'\n');
const handoff={commit:commit.commit,tree:commit.tree,trackedClean:true,readyExeSha256:verification.readyExe.sha256,matrixPath:verification.matrixPath,matrixSha256:verification.matrixSha256,manifestPath:verification.manifestPath,report:'docs/diagnostics/2026-10-29-check-return-hotkey.md',deployment,command,pending:['native return and Pin bounds: pending (idle window)','pending user acceptance','actual deployment: Pending input gate'],fixroundsUsed:3,noPush:true,noPr:true};
fs.writeFileSync(path.join(diag,'HANDOFF.json'),JSON.stringify(handoff,null,2));
console.log(JSON.stringify({commit:commit.commit,trackedClean:true,readyExeSha256:handoff.readyExeSha256,identities:found,observations,deployState:result.state,settingsUnchanged:attempt.settingsByteIdentical,report:handoff.report},null,2));
