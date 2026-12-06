const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root='C:/Users/Axel_desktop/.t3/projects/kapture';
const diag='docs/diagnostics/2026-10-29-check-return-hotkey';
const checks=JSON.parse(fs.readFileSync(path.join(root,diag,'fix-r2-product/product-safe/self-test.json'),'utf8'));
if(!checks.passed||checks.checks.length!==12||checks.checks.some(check=>check.Status==='failed'||check.status==='failed'))throw Error('Safe suite did not pass');
const exe=path.join(root,'artifacts/check-return-ready/KairosCapture.exe');
const sha256=crypto.createHash('sha256').update(fs.readFileSync(exe)).digest('hex');
fs.writeFileSync(path.join(root,diag,'fix-r2-product/ready-identity.json'),JSON.stringify({path:exe,sha256,packaging:'framework-dependent single-file',safeGroups:12,native:'pending (idle window)',userAcceptance:'pending user acceptance'},null,2));
const report=`# Haken kopiert und kehrt per konfigurierbarer Kombination zurück

Der Haken verwendet weiterhin den gemeinsamen Kopierweg. Erst nach erfolgreicher Ausgabe und geschlossenem Overlay kommt die Rückkehr zum Zug. Der Kopierbutton, Enter, Strg+C und Doppelklick behalten ihren Ablauf. Pin behält seine getrennte Fokusbehandlung.

## Belegte Ursache und Entscheidung

Die [instrumentierte Ausgangsprobe](2026-10-29-check-return-hotkey/baseline/runs/instrumented-20261029T143102129/main-foreground.focus.jsonl) zeigte einen falschen Zielhandle. Beim Start aus Kairos merkte sich der alte Code das eigene Hauptfenster. Windows hatte nach Overlay-Schluss bereits die externe App aktiviert. Der anschließende SetForegroundWindow-Aufruf lieferte true und machte das inzwischen versteckte Kairos-Fenster erneut zum Vordergrund. Foreground-Lock-Regeln können andere Aufrufe ablehnen; sie erklären diesen belegten Erfolgsaufruf auf das falsche Fenster nicht.

Die alte Haken-Rückkehr per SetForegroundWindow entfällt. Der aufnahmelokale Zustand merkt sich ausschließlich eine externe Ausgangs-App. Bereits erreichte Quelle bedeutet null Eingabeereignisse für jede konfigurierte Kombination. Damit wird die [belegte zusätzliche Alt+Tab-Umschaltung](2026-10-29-check-return-hotkey/baseline/runs/instrumented-20261029T142914560/alt-already-A.json) vermieden. Kairos, unbekannter Vordergrund, Desktop und Shell sind keine Empfänger.

## Einstellung und Eingabe

Standard ist linkes Alt plus Tab, gespeichert als CheckReturnHotkey=LeftAlt+Tab. Leertext deaktiviert die Rückkehr. Nichtleere Kombinationen benötigen ausdrücklich Ctrl, linkes Alt oder Win. Shift und rechtes Alt dürfen ergänzen. Die [frische Diagnose](2026-10-29-check-return-hotkey/parser-diagnosis/DIAGNOSIS.md) begründet die Abweisung von Shift-/AltGr-Textkombinationen. Ungültige JSON-Werte deaktivieren nur diese Funktion; Rohwert, Diagnose und übrige Einstellungen bleiben beim Speichern erhalten.

Ein gemeinsames abbrechbares 500-ms-Budget umfasst Dispatcher-Beruhigung und Vordergrundbeobachtung. Die Kombination wird höchstens einmal gesendet. Modifier und Haupttaste werden in einer ausgeglichenen Folge gedrückt und losgelassen. Teilannahmen oder Ausnahmen lösen ausschließlich Freigaben aus. Vorgehaltene Nutzertasten werden nicht übernommen oder losgelassen. OS-verweigerte Eingaben und Freigaben bleiben als Fehler sichtbar. SubmittedConfirmed verlangt die tatsächlich beobachtete Quelle; angenommene Ereignisse allein sind kein Rückkehrnachweis.

## Prüfstand

Im Hauptcheckout bestehen Produkt-/Fixture-Build, Publish, sichere Fixture und die veröffentlichte EXE mit zwölf Produktgruppen. Alle Befehle und Exitcodes stehen in [fix-r2-product/commands.json](2026-10-29-check-return-hotkey/fix-r2-product/commands.json). Die [Ready-Identität](2026-10-29-check-return-hotkey/fix-r2-product/ready-identity.json) nennt die frameworkabhängige Single-File-EXE mit SHA-256 ${sha256}.

Alle normalen Test-Aliase sind sicher und isolieren ihre Logs. Native Pin-Grenzen sind als eigener gepflegter Test in der nativen Fixture erhalten. Er und die modale Zwei-Fenster-Probe starten ausschließlich nach unmittelbar gemessenen zehn Minuten Inaktivität und brechen bei Nutzereingaben ab. Ihr tatsächlicher Lauf und die echte Haken-Bedienprobe bleiben pending (idle window) beziehungsweise pending user acceptance. Kein positiver nativer Nachweis wird aus Offscreen-Tests abgeleitet.

Fixrunde 1 wurde mit Sol, Astra und Opus gegengeprüft. Fixrunde 2 schließt den erneut diagnostizierten Parserfall und die native Pin-Testlücke. Frisches Fixdiff-Review und unabhängiger Sol-Verifier stehen noch aus. Es ist noch kein Commit erfolgt.

Das Deployment bleibt bis zu Review und Verifier gesperrt. Der geschützte Shell-Befehl wird an genau den final geprüften Release gebunden. Er verlangt kein offenes Overlay, mindestens zwei Minuten Inaktivität und unveränderte Einstellungen. Bei fehlendem Gate bleibt der fertige Release bereit. [Deploymentbericht](2026-10-29-check-return-hotkey/deployment/REPORT.md) und [Befehlsanleitung](2026-10-29-check-return-hotkey/deployment/README.md) enthalten den jeweiligen Nachweisstand. Kein Push und kein PR.

## Nutzerabnahme in vier Schritten

1. Nach Freigabe den einzelnen geschützten Deploymentbefehl aus der Rückgabe ausführen. Eingaben können seine Leerlaufprüfung auf pending setzen. Die automatisierte native Fixture bleibt ohne zehn Minuten Rechnerleerlauf ausstehend.
2. In den Kairos-Einstellungen LeftAlt+Tab prüfen. Eine gewünschte andere Kombination über das Textfeld und Übernehmen speichern.
3. Aus einer anderen App eine Region aufnehmen und den Haken wählen. Die Auswahl muss kopiert sein und die Ausgangs-App wieder vorne liegen. Danach den Kopierbutton ohne Rücksprung separat prüfen.
4. Leertext speichern und die ausgeschaltete Rückkehr prüfen; anschließend die gewünschte Kombination wiederherstellen. Die echte Bedienprobe bleibt bis zu dieser Prüfung pending user acceptance.
`;
fs.writeFileSync(path.join(root,'docs/diagnostics/2026-10-29-check-return-hotkey.md'),report);
console.log(JSON.stringify({safeGroups:checks.checks.length,readySha256:sha256,report:'docs/diagnostics/2026-10-29-check-return-hotkey.md'}));
