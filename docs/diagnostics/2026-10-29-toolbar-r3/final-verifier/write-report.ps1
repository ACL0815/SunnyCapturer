$ErrorActionPreference='Stop'
$taskRoot='C:\Users\Axel_desktop\.t3\projects\kapture'
$taskRun=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'latest-run-path.txt') -Raw
$taskRun=$taskRun.Trim()
$taskBefore=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'before-identity.json') -Raw | ConvertFrom-Json
$taskAfter=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'after-identity.json') -Raw | ConvertFrom-Json
$taskCommands=Get-Content -LiteralPath (Join-Path $taskRun 'commands.json') -Raw | ConvertFrom-Json
$taskVerified=Get-Content -LiteralPath (Join-Path $taskRun 'verified.json') -Raw | ConvertFrom-Json
$taskChecks=Get-Content -LiteralPath (Join-Path $taskRun 'self-test/self-test.json') -Raw | ConvertFrom-Json
$taskIndependent=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'independent-output-checks.json') -Raw | ConvertFrom-Json
$taskBacktick=[char]96
function Code([string]$Value) { "$taskBacktick$Value$taskBacktick" }
function Link([string]$Label,[string]$Path) { '['+$Label+']('+($Path.Replace('\','/'))+')' }
function Command($Record) {
    $taskParts=@($Record.executable)+@($Record.arguments)
    '& '+(($taskParts | ForEach-Object { "'"+$_.Replace("'","''")+"'" }) -join ' ')
}
$taskRows=[Collections.Generic.List[string]]::new()
function Row([string]$Criterion,[string]$Command,[string]$Exit,[string]$Result) {
    $taskRows.Add('| '+$Criterion+' | '+(Code ($Command.Replace('|','\|')))+' | '+$Exit+' | '+$Result+' |')
}
$taskIdentityCommand="& '$PSScriptRoot\identity.ps1' -Phase before"
Row 'Branch dev, HEAD und 18 Produktdateien gegen Manifest' $taskIdentityCommand '0' ('pass. 18 Hashes und Größen stimmen. '+(Link 'Identität' (Join-Path $PSScriptRoot 'before-identity.json')))
Row 'Alle 54 Quellen am integrierten GREEN-Stand' 'SHA256-Vergleich before-identity.json.allSource gegen GREEN/source-before.json' '0' ('pass. 54 von 54 stimmen. '+(Link 'Quellbindung' (Join-Path $PSScriptRoot 'complete-source-binding.json')))
Row 'Vollständiger Gesamtdiff frisch erzeugt' "& '$PSScriptRoot\regenerate-patch.ps1'" '0, neue Dateien als git diff --no-index erwartungsgemäß 1' ('pass. Bytegleich, SHA256 5B31193449D11816315B1C8A144036B9A020ACA66EC553B91A82712FB66C058B. '+(Link 'Befehle und Hash' (Join-Path $PSScriptRoot 'regenerated-patch.json')))
Row 'Patch rückwärts anwendbar, keine Whitespacefehler' 'git apply --reverse --check docs/diagnostics/2026-10-29-toolbar-r3/r2-final/full-product.patch; git diff --check -- src tests' '0, 0' ('pass. '+(Link 'Reverse-check' (Join-Path $PSScriptRoot 'reverse-check.stderr.txt'))+' und '+(Link 'Diff-check' (Join-Path $PSScriptRoot 'diff-check.stderr.txt'))+'.')
Row 'Release exakt zwölf Dateien, keine Unterordner, alle Hashes und MVID' $taskIdentityCommand '0' ('pass. DLL SHA256 1A575E248EF77D060B22BE2B7E6B296A1BA2118734862A2AC15919141B18EABA, MVID 23ec07d3-d7e0-4662-bf5c-864f9b78c6ae. '+(Link 'Dateiliste' (Join-Path $PSScriptRoot 'before-identity.json')))
foreach ($taskName in 'sdk-version','build','publish') {
    $taskRecord=$taskCommands | Where-Object name -eq $taskName
    $taskResult=switch ($taskName) { 'sdk-version' { 'Version 10.0.401.' } 'build' { 'Release win-x64, null Warnungen und null Fehler.' } 'publish' { 'Frischer isolierter Publish. Kein Deployment.' } }
    Row $taskName (Command $taskRecord) $taskRecord.exitCode ('pass. '+$taskResult+' '+(Link 'stdout' $taskRecord.stdout)+' und '+(Link 'stderr' $taskRecord.stderr)+'.')
}
$taskTestCommand=$taskCommands | Where-Object name -eq 'release-self-test'
foreach ($taskSuite in $taskChecks.checks) {
    Row ('Offline-Suite '+$taskSuite.name) (Command $taskTestCommand) $taskTestCommand.exitCode ('pass. Suite '+$taskSuite.status+'. '+(Link 'elf Suite-Ergebnisse' (Join-Path $taskRun 'self-test/self-test.json')))
}
Row 'schema1 Evidence, firstDrawn, Slots, Zeitreihen und Kontextreferenzen' "& '$PSScriptRoot\inspect-results.ps1' -RunDirectory '$taskRun'" '0' ('pass am synthetischen Release-Output. Elf Slots und Evidence, 22 unterschiedliche Kontexte, Referenzen und monotone Reihenfolgen separat geparst. '+(Link 'Unabhängiger Parser' (Join-Path $PSScriptRoot 'independent-output-checks.json')))
Row 'Ein passiver Repeat, Originale erhalten, Changed und Unavailable getrennt, Off ohne Arbeit' (Command $taskTestCommand) '0' ('pass offline. MissingRepeatCases, MissingRepeatInteractionDuringCapture, MissingRepeatUnavailable und EvidenceRetention im gelesenen Diff. '+(Link 'toolbar-probe' (Join-Path $taskRun 'self-test/self-test.json')))
Row 'Rechtsausrichtung, Clamps, vertikaler Flip und Glas-Crop' (Command $taskTestCommand) '0' ('pass offline für neun Auswahlfälle bei Breiten 800, 1440 und 2400. Keine Live-Mixed-DPI-Behauptung. '+(Link 'overlay' (Join-Path $taskRun 'self-test/self-test.json')))
Row 'UTF8-Retention und reale Writer-Ausgaben im synthetischen Maximalfall' "& '$PSScriptRoot\inspect-results.ps1' -RunDirectory '$taskRun'" '0' ('pass. 156014 Summarybytes, maximal 156221 geschriebene Zeilenbytes, 109 Appends, vier Rotationen, mindestens 27 Sitzungen nach erster Rotation. '+(Link 'Messung und Segmenthashes' (Join-Path $PSScriptRoot 'independent-output-checks.json')))
foreach ($taskName in 'process-fixture-publish','process-cases-1','process-cases-2','native-fixture-build') {
    $taskRecord=$taskCommands | Where-Object name -eq $taskName
    $taskDetail=if ($taskName -like 'process-cases-*') { 'Vier Fälle bestanden. Derselbe Parentordner mit unterschiedlichen GUID-Unterordnern. Fixture, kein echter Tray-Klick.' } elseif ($taskName -eq 'native-fixture-build') { 'Build gegen die Release-DLL mit null Warnungen und Fehlern. Native UI-Fixture nicht ausgeführt.' } else { 'Isolierter Prozessfixture-Publish.' }
    Row $taskName (Command $taskRecord) $taskRecord.exitCode ('pass. '+$taskDetail+' '+(Link 'stdout' $taskRecord.stdout)+' und '+(Link 'stderr' $taskRecord.stderr)+'.')
}
foreach ($taskName in 'apphost-invalid-private','apphost-invalid-extra','apphost-parent-timeout') {
    $taskRecord=$taskCommands | Where-Object name -eq $taskName
    Row $taskName (Command $taskRecord) $taskRecord.exitCode ('pass. Erwarteter Exit 2. Frischer exklusiver Logordner, genau Zeile 1, Zeit im Prozessintervall und PID '+$taskRecord.pid+'. '+(Link 'Logzeilen und PID-Bindung' (Join-Path $taskRun 'gate-line-pid-bindings.json')))
}
Row 'RestartFailed bei Save- und Startfehler, produktive Balloon-Verkabelung' (Command $taskTestCommand) '0' ('pass für Event und Wiring. Balloon nicht gesehen. '+(Link 'restart-Suite' (Join-Path $taskRun 'self-test/self-test.json'))+'; App.xaml.cs:136 bindet ShowBalloonTip.')
Row 'Windows-Bedienzugang' 'cua.getState(); sky.list_windows()' 'kein Prozess-Exit, beide Tools melden Pipefehler' ('could not run. Native Pipe fehlt, os error 2. '+(Link 'Toolbelege' (Join-Path $PSScriptRoot 'ui-access.json')))
foreach ($taskLive in @(
    @('Overlay, Ausgabe- und Speicherdialog sicher geschlossen','Aktuelle zulässige UI-Beobachtung aller Displays und echtes Tray-Menü'),
    @('Backup und Deployment an Standardpfad','Nur nach positivem Overlay-Off und nutzbarer echter UI-Abnahme'),
    @('P1 genau einmal, echter Tray-Klick P1 zu P2','Echten Menüeintrag Neu starten klicken; Parent-Ende, genau eine neue PID und gleicher EXE-Pfad'),
    @('Settings und ein Tray-Icon nach echtem Neustart','Nach P1 zu P2 Settings und sichtbares echtes Tray-Icon prüfen'),
    @('Echter Aufnahmehotkey','Strg+Alt+A am beobachteten zulässigen Vordergrundfenster'),
    @('Reale Rechtsausrichtung, Clamps, Flip, Glas-Crop und Mixed-DPI','Echte Auswahl im RegionOverlay ziehen und aktuelle Pixel/Geometrie belegen'),
    @('Reale Strg+Umschalt+F12-Markierung und Identitätskette','Genau einen SnapshotRequested über part=0 zählen; Mark, Result, Evidence und Kontexte zuordnen'),
    @('Textfeld und falsche Modifier am echten HWND','Ergänzende reale Eingabekontrollen'),
    @('Reale Render-, Style-, ExStyle-, Layered- und UsesPerPixelOpacity-Werte','Reale ProbeContexts am tatsächlichen RegionOverlay-HWND lesen'),
    @('Tatsächlich geschriebene Summarygröße des echten HWND','UTF8-Dateibytes der echten Sitzung gegen circa 182361 Bytes und zwei 4-MiB-Segmente vergleichen'),
    @('Balloon tatsächlich sichtbar','Keinen riskanten Livefehler künstlich erzeugen')
)) {
    Row $taskLive[0] $taskLive[1] 'nicht ausgeführt' ('could not run. Kein zulässiger nativer Bedienzugang. '+(Link 'Präzise Grenze' (Join-Path $PSScriptRoot 'ui-access.json')))
}
Row 'Unverändert-Vergleich, erster Prüfhilfenlauf' "& '$PSScriptRoot\identity.ps1' -Phase after" '1' ('fail der Prüfhilfe. ConvertFrom-Json wandelte UTC-Strings zu DateTime um. Kein Produktfehler. Rohidentitäten stimmen. '+(Link 'Erster Vergleich' (Join-Path $PSScriptRoot 'unchanged-attempt1.json'))+' und '+(Link 'Erste Nachidentität' (Join-Path $PSScriptRoot 'after-identity-attempt1.json'))+'.')
Row 'Abschließende Identität und unveränderte fremde Belege' "& '$PSScriptRoot\identity.ps1' -Phase after" '0' ('pass nach DateKind String in eigener Prüfhilfe. Alle 17 Vergleichsfelder unverändert einschließlich 54 Quellen, Release, P0, Settings, Snapshot, Index, stash@{0}, .gitignore und fremder R3-Evidenz. '+(Link 'Vergleich' (Join-Path $PSScriptRoot 'unchanged.json')))
$taskMatrix=@(
    '# Unabhängige Verifikationsmatrix',
    '',
    'Gesamtergebnis ist **could not run**. Alle ausgeführten Produktprüfungen bestehen. Die verbindlichen realen UI- und Deploymentgates bleiben offen. Keine Gesamtfreigabe.',
    '',
    'Provider codex, Modell gpt-6.1-sol, Effort xhigh, serviceTier default. Keine Weiterdelegation.',
    '',
    '| Kriterium | Befehl | Exitcode | Ergebnis+Belegpfad |',
    '|---|---|---|---|'
)+$taskRows
[IO.File]::WriteAllLines((Join-Path $PSScriptRoot 'verification-matrix.md'),$taskMatrix,[Text.UTF8Encoding]::new($false))
$taskNumstat=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'product-numstat.tsv')
$taskProductRows=@($taskNumstat | ForEach-Object {
    $taskParts=$_ -split "`t"; $taskFile=$taskBefore.product | Where-Object path -eq $taskParts[2]
    '| '+$taskParts[2]+' | +'+$taskParts[0]+' / -'+$taskParts[1]+' | '+$taskFile.bytes+' | '+$taskFile.sha256+' |'
})
$taskReleaseRows=@($taskBefore.release | ForEach-Object { '| '+$_.path+' | '+$_.bytes+' | '+$_.sha256+' |' })
$taskCommandLines=[Collections.Generic.List[string]]::new()
foreach ($taskRecord in $taskCommands) {
    $taskCommandLines.Add('### '+$taskRecord.name)
    $taskCommandLines.Add('')
    $taskCommandLines.Add('PID '+$taskRecord.pid+', Exit '+$taskRecord.exitCode+', Timeout '+$taskRecord.timedOut+'.')
    $taskCommandLines.Add('')
    $taskCommandLines.Add('```powershell')
    $taskCommandLines.Add((Command $taskRecord))
    $taskCommandLines.Add('```')
    $taskCommandLines.Add('')
}
$taskReport=@(
    '# Unabhängige Endprüfung des integrierten R3-Stands',
    '',
    'Gesamtergebnis ist **could not run**. Die Offline-Prüfungen sind grün. Die verbindlichen realen Gates sind wegen des fehlenden nativen Windows-Bedienzugangs ungeprüft. Keine Gesamtfreigabe und kein Deployment.',
    '',
    'Die Ursache der Missing-Befunde in PID 72288, Captures 19 und 24, bleibt offen. Die geprüften Änderungen erweitern die Diagnose und ändern die Toolbarposition. Sie belegen keine Renderingkorrektur.',
    '',
    'Provider codex, Modell gpt-6.1-sol, Effort xhigh, serviceTier default. Die aktuelle T3-Modellkonfiguration wurde lesend abgefragt. Dieser Auftrag lief vollständig in-thread ohne Weiterdelegation. Keine Produktfixes, Commits, Pushes oder PRs.',
    '',
    '## Identität des geprüften Stands',
    '',
    ('Arbeitsverzeichnis ist '+(Code $taskRoot)+'. Branch ist dev, Base und HEAD sind d68d01b4f4de5e5a2f76e8cbd0171350c58927d5. Der integrierte Produktstand ist uncommittet. Zwölf versionierte Dateien sind geändert und sechs Produktdateien neu. Der Index ist unverändert.'),
    '',
    'Der frisch aus Git erzeugte vollständige Produktpatch ist bytegleich zum kanonischen Patch. SHA256 ist 5B31193449D11816315B1C8A144036B9A020ACA66EC553B91A82712FB66C058B. Alle 18 Dateihashes und Größen stimmen mit patch-manifest.json überein. Alle 54 Quellen stimmen mit dem belegten integrierten GREEN-Stand überein. Der Patch wurde zusätzlich rückwärts auf Anwendbarkeit geprüft.',
    '',
    ('Der geprüfte Release liegt unter '+(Code $taskVerified.release)+'. Er enthält exakt zwölf Dateien und keine Unterordner. Insbesondere gibt es dort kein .verification. Alle zwölf Hashes und Größen stimmen mit staging-manifest.json überein. Die DLL hat SHA256 1A575E248EF77D060B22BE2B7E6B296A1BA2118734862A2AC15919141B18EABA und direkt aus PE-Metadaten gelesene MVID 23ec07d3-d7e0-4662-bf5c-864f9b78c6ae.'),
    '',
    'Vor- und Nachidentität sowie alle Vergleichsergebnisse stehen in before-identity.json, after-identity.json und unchanged.json. Der vollständige Snapshotordner, Settingshash, alle 54 Quellen, alle Release- und Standarddateien, Indexhash, stash@{0}, .gitignore, Autostart, Shortcut und fremde R3-Evidenz bleiben unverändert.',
    '',
    '## Ausgeführte Prüfungen',
    '',
    'Der vollständige relevante Gesamtdiff wurde in fünf lückenlosen Blöcken gelesen. Die 18 Dateien und alle entfernten Zeilen sind einbezogen. Gelesen wurden außerdem der Kurzbericht, review-decision-r1.md, review-decision-r2.md, review-decision-r3.md, review-sol-r3.md, review-opus-r3.md, retention-decision.md, real-verification-scope.md, ui-deploy-preparation.md und r2-final/REPORT.md.',
    '',
    'Der SDK-Aufruf verwendet C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe, Version 10.0.401. Build und Publish sind frisch und isoliert. Der Release-Build meldet null Warnungen und null Fehler. Der unveränderte vorgegebene Release-Apphost wurde danach mit --self-test gestartet. Alle elf Suites bestehen. Der getrennte frische Build ist ein Buildnachweis. Er wird nicht als byteidentische Reproduktion des mit anderen Intermediate-Pfaden erzeugten Releases ausgegeben.',
    '',
    ('Der historische portable Runner wurde vollständig gelesen, aber nicht unverändert ausgeführt. Er würde bestehendes Staging und fremde Evidence unter fix1 überschreiben. Der eigene verify.ps1 verwendet ausschließlich diesen Evidenzordner und einen neuen Artefaktordner. Seine Prozessaufrufe, PIDs, exakten Argumente, Zeitintervalle und Exits stehen in runs/f2a2effe03a24796adfdad85dec2d19e/commands.json. CLI-Home, NuGet-Pakete und Caches, TEMP, TMP, Build- und Publishausgabe liegen unter '+(Code $taskVerified.build)+'. KAIROS_DIAGNOSTIC_LOG_DIRECTORY liegt je Prüfung im eigenen Evidenzordner.'),
    '',
    'Die Prozessfixture läuft zweimal unter einem Parentordner mit Leerzeichen. Beide Läufe erhalten eigene GUID-Unterordner. Je vier Fälle bestehen. Sie prüfen Warten auf Parent-Ende, bereits beendeten Parent, geänderte Creationtime und Timeout. Die Fixture verwendet die aktuelle AppRestart.cs. Sie ersetzt den echten Tray-Klick nicht.',
    '',
    'Drei echte negative Release-Apphost-Aufrufe enden mit erwartetem Exit 2. InvalidArguments wurde für eine ungültige PID und für zusätzliche Argumente geprüft. TimedOut wurde gegen den lebenden Prüfprozess mit exakten Creationticks geprüft. Jeder Aufruf hat einen eigenen vorher nicht vorhandenen Logordner und genau eine vollständige Zeile 1. Deren Zeit liegt im jeweiligen erfassten Prozessintervall. Der Timeout meldet 15017 ms bei 15000 ms Limit. Die Kind-PIDs sind 72648, 64760 und 27028. Das Produktlog enthält selbst keine Kind-PID. Die Zuordnung erfolgt deshalb ausdrücklich über den exklusiven Ordner und den aufgezeichneten Prozesslebenszeitraum. Keine Contains-Prüfung und keine fremde Selftestzeile wird akzeptiert.',
    '',
    'Der zusätzliche unabhängige Parser prüft am tatsächlichen synthetischen Release-Output elf Result-Slots, elf Evidence und 22 Kontextkörper. Er kontrolliert eindeutige Evidence-IDs, Sequenz, Revision, Kontextreferenzen sowie monotone Frame-, Referenz-, Capture- und Recheckzeiten. Build-MVID und PID der Summary passen zum frischen Release-Selftest PID 43808. Das belegt die Datenverträge im Offline-Artefakt, keine Livepräsentation.',
    '',
    'Die neun Offline-Positionsfälle decken drei Auswahlgeometrien bei Breiten 800, 1440 und 2400 ab. Die Tests prüfen Rechtsausrichtung, Clamps, vertikalen Flip und dieselbe Glas-Crop-Position. Die Repeattests prüfen beide Folgeverdikte, nominelle Verzögerung, nur einen Repeat im Sechserbudget, Originalerhalt, Changed bei Hover und Fokus während Capture, geänderte Referenzen, Unavailable, Off, Deadline, Close, Shutdown und verspätete Worker. Der defensive LostReady-Zweig im OCE-Catch bleibt ohne eigene neue Regression, wie im R3-Review vermerkt.',
    '',
    '## Gemessene Retention und Grenzen',
    '',
    'Die frische synthetische Maximalsummary hat 156014 UTF8-Bytes ohne Zeilenende. Nach Änderung der Capture-ID und tatsächlichem Writer-Append beträgt die größte Zeile einschließlich CRLF 156221 Bytes. Die Größe bleibt unter der Vergleichsgrenze von circa 182361 Bytes. Zwei Summarysegmente mit jeweils 4194304 Bytes ergeben höchstens 8388608 Bytes.',
    '',
    'Die externe Prüfung kontrolliert alle 109 protokollierten Appends und vier Rotationen. Die letzten 24 IDs bleiben nach jedem Append vorhanden. Nach der ersten Rotation beträgt der kleinste Bestand 27 Sitzungen. Der über den ganzen Lauf angegebene Mindestwert 24 umfasst den ersten Aufbau bei Capture 24. Nach 24 maximal großen Zeilen bleiben 445000 Bytes pro Segment frei. Die zuletzt tatsächlich geschriebenen Segmente haben 4061725 und 781105 Bytes. Beide enthalten vollständige parsebare Zeilen, deren IDs den letzten Rotationsbeobachtungen entsprechen. Die Segmenthashes stehen in independent-output-checks.json.',
    '',
    'Diese Werte stammen aus der synthetisch vollständig gefüllten Maximalfixture. Sie enthält vier synthetische Monitore und 22 projizierte Kontextkörper. Ihre Known-Werte für Rendering, Style, Layered und UsesPerPixelOpacity sind Testdaten. Die reale HWND-Summarygröße und reale Renderwerte konnten nicht gemessen werden. Beliebig größere Visualbäume oder Monitorinventare sind durch diese Messung nicht garantiert.',
    '',
    '## Konkreter UI-Blocker und unverändertes Produkt',
    '',
    'Die aktuelle CUA-Inventur und der dokumentierte alternative sky.list_windows-Aufruf melden denselben Fehler. Der genaue Text lautet Computer Use native pipe is unavailable: failed to connect native pipe: Das System kann die angegebene Datei nicht finden. (os error 2). CUA meldet zusätzlich The browser access host is unavailable. Toolbelege und geprüfte API-Aufrufe stehen in ui-access.json. Ein Infrastruktur-Retry war bereits vor diesem Auftrag dokumentiert. Es gab keine Schleife, keinen Toolumbau und keine UI-Eingabe.',
    '',
    'Ein leerer Appkatalog oder MainWindowHandle 0 beweist Overlay-Off nicht. Es wurden weder unbekannte Fensterobjekte konstruiert noch Shell-UIAutomation, SendInput, SendMessage oder Tray-Callbacks als Ersatz eingesetzt. Die Native-Fixture wurde nur gebaut. Kein Fixtureaufruf wird als echte UI-Abnahme gezählt.',
    '',
    'P0 bleibt genau PID 33224 mit Start 2026-10-28T21:10:52.701474Z, Parent explorer.exe PID 13928 und unverändertem Standardpfad artifacts\KairosCapture-win-x64\KairosCapture.exe. Autostart HKCU Run KairosCapture und die Startmenü-Verknüpfung zeigen weiter dorthin. Der konkrete frühere Shellstartweg bleibt offen. Settingshash bleibt 66D71E58C392D08A6F109F4E2CC740DB14E7840DA2B3F3B1A06547070AAA4671, OverlayDiagnosticsEnabled=true und Hotkey Strg+Alt+A. Sensible Settingsinhalte wurden nicht ausgegeben.',
    '',
    'Overlay-Off ist nicht positiv belegt. Daher wurde der Produktprozess nicht beendet und der Standardordner nicht ausgetauscht. Es gibt kein vorgetäuschtes Backup, Deployment, P1 oder P2. Die unveränderte Standarddateiliste vor und nach dem Lauf ist erhalten.',
    '',
    'Offen bleiben der echte Tray-Klick und sein PID-/Pfad-/Parent-Ende-Nachweis, das einzelne Tray-Icon, der echte Hotkey, die sichtbare rechtsbündige Toolbar samt Mixed-DPI-Randfällen und Glas-Crop, Strg+Umschalt+F12 am echten RegionOverlay-HWND mit genau einem gruppierten SnapshotRequested und passenden Result-/Evidence-/Kontextidentitäten sowie die echten Renderwerte und UTF8-Summarybytes. Textfeld und falsche Modifier bleiben als ergänzende Livekontrollen ebenfalls ungeprüft.',
    '',
    'Der RestartFailed-Event und die produktive ShowBalloonTip-Verkabelung sind geprüft. Ein sichtbarer Fehler-Balloon wurde nicht beobachtet. Es wurde kein riskanter Livefehler erzeugt. OutputPending ist nach real-verification-scope.md kein zusätzliches Pflichtgate. Synchroner Dispatcher und besitzender Dateidialog begrenzen eine gleichzeitig am Overlay verarbeitete Taste. Die Offscreen-Keyadaptertests werden nicht als realer HWND-Tastendruck ausgegeben.',
    '',
    'Die kleinste zunächst notwendige menschliche Aktion ist, den nativen Windows-Computer-Use-Zugang für diese Sitzung wiederherzustellen. Ein manueller Tray-Rechtsklick allein behebt die fehlende Pipe nicht. Wenn die Pipe wieder erreichbar ist und weiterhin kein Taskleistenfenster angeboten wird, ist einmalig ein manueller Rechtsklick auf das echte Kairos-Tray-Icon der nächste kleine Schritt. Anschließend kann nur anhand eines tatsächlich zurückgegebenen Menüfensters weitergeprüft werden. Keine laufende Auswahl blind schließen und den Prozess nicht vorsorglich beenden.',
    '',
    '## Prüfhilfenkorrektur',
    '',
    'Der erste Nachvergleich von identity.ps1 endete mit Exit 1 ausschließlich bei runtime. ConvertFrom-Json wandelte den UTC-String zu System.DateTime um. Der Vergleich einer rückserialisierten Zeit mit dem unveränderten String meldete dadurch eine Abweichung. before-identity.json und after-identity-attempt1.json enthalten dieselbe tatsächliche Prozessidentität. Die eigene Prüfhilfe verwendet jetzt DateKind String. Der frische Nachvergleich endet mit Exit 0 und allen 17 Feldern true. Der erste Fehlvergleich bleibt in unchanged-attempt1.json erhalten. Keine Produktänderung war dafür nötig.',
    '',
    '## Vollständige Produktdateiliste und Diffstat',
    '',
    'Der vollständige Patch umfasst 18 Dateien mit 1383 hinzugefügten und 57 entfernten Zeilen. Die menschenlesbare Original-Diffstat steht zusätzlich in product-diffstat.txt.',
    '',
    '| Datei | Zeilen | Bytes | SHA256 |',
    '|---|---:|---:|---|'
)+$taskProductRows+@(
    '',
    '## Vollständige Releasedateiliste',
    '',
    '| Datei | Bytes | SHA256 |',
    '|---|---:|---|'
)+$taskReleaseRows+@(
    '',
    '## Tatsächliche Produkt- und SDK-Befehle',
    '',
    'Alle Befehle liefen mit dem integrierten Repository als WorkingDirectory. Die vollständige Umgebung steht in environment.json. Absolute Argumente, Prozesszeiten und stdout/stderr-Pfade stehen zusätzlich in commands.json.',
    ''
)+$taskCommandLines+@(
    '## Prüfdateien',
    '',
    'verification-matrix.md enthält jedes Gate mit Befehl, Exit und Belegpfad. generated-files.json enthält die vollständige Liste mit Größen und SHA256 aller eigenen Evidenz- und Artefaktdateien zum Abschluss. source-read-manifest.json hält die gelesenen Primärbelege und ihre Hashes fest.',
    '',
    'Prove It Works bestimmte die Verwendung des unveränderten Release-Apphosts und die Trennung von Offlinebelegen und echter UI. Dispatch-Ledger. Endverifikation in-thread auf codex/gpt-6.1-sol mit xhigh und serviceTier default gemäß ausdrücklichem Auftrag. Keine Delegation.',
    ''
)
[IO.File]::WriteAllLines((Join-Path $PSScriptRoot 'REPORT.md'),$taskReport,[Text.UTF8Encoding]::new($false))
Write-Output 'REPORT.md and verification-matrix.md written.'
