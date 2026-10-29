# Fehlende Toolbar, Untersuchung vom 29. Oktober 2026

Die Ursache bleibt offen. Der erhaltene Snapshot belegt zwei Missing-Pixelbefunde bei intern sichtbarer Toolbar. Er trennt einen Fehler der Darstellung nicht kausal von einer Besonderheit des Referenz- oder Bildschirmaufnahmewegs. Die vom Nutzer verworfene Positions- und Taskleistenhypothese wird nicht weiterverfolgt.

## Die erhaltenen Proben

Quelle ist ausschließlich `%LOCALAPPDATA%\KairosCapture\logs-snapshot-20261029-missing\overlay-sessions.log`. Die 24 parsebaren Sitzungszeilen gehören zu PID 72288, Run `e6f8b5dd-4233-403a-909f-1f17496bf55e` und Build-MVID `74acdb64-0cee-48c5-9037-311c89dda4aa`. SHA-256 ist `900CD1D7C02007C44C8C5BD5970608CE10535FA3B8198CCC289177CBB5CDB7D8`. Die ausführlichen Ereignislogs dieses Zeitraums sind nicht erhalten. Die Uhrzeiten in der Tabelle sind CEST am 25. Oktober.

| Merkmal | Capture 18, Drawn | Capture 19, Missing | Capture 19, später Drawn | Capture 24, Missing |
|---|---|---|---|---|
| Sequenz und Revision | 100 / 47 | 497 / 239 | 835 / 384 | 336 / 165 |
| Aufnahmezeit | 00:31:40.449842 | 00:31:54.8618231 | 00:32:17.3092271 | 00:35:30.7233935 |
| Diskriminierende Pixel | 3052 | 1378 | 1186 | 3051 |
| Present / absent | 3040 / 6 | 0 / 1378 | 1174 / 0 | 0 / 3051 |
| Passende Goldkontrollen | vor Drawn-Rückgabe nicht ausgewertet | 2 | vor Drawn-Rückgabe nicht ausgewertet | 2 |
| Bildschirmrechteck x, y, Breite, Höhe | -1839, 2030, 1020, 54 | 1513, 1050, 1020, 54 | 916, 1238, 1020, 54 | -1131, 1524, 1020, 54 |
| Aufnahmeaufwand in ms | 22,6707 | 45,3114 | 20,1918 | 24,3098 |
| Zeit seit Sitzungsbeginn in ms | 3025,6929 | 10165,5982 | 32611,2875 | 3103,3320 |
| Visible vorher und nachher | 1 | 1 | 1 | 1 |
| Cloaked vorher und nachher | 0 | 0 | 0 | 0 |
| Topmost vorher und nachher | 1 | 1 | 1 | 1 |
| Foreground / eigener Prozess vorher und nachher | 1 / 1 | 1 / 1 | 1 / 1 | 1 / 1 |
| Occluded vorher und nachher | 0 | 0 | 0 | 0 |
| Fenster-DPI vorher und nachher | 96 | 96 | 96 | 96 |

Alle Statusfelder dieser nativen Abfragen sind `Known`, alle Fehlercodes sind 0. Das Clientrechteck ist jeweils `(-3840,0,7680,3760)`. Die Missing-Befunde enthalten an allen diskriminierenden Samplepixeln den erwarteten abgedunkelten Hintergrund und zwei passende goldene Rahmenkontrollen. Die Datei enthält keine Vollaufnahme der Toolbar. Der spätere Drawn-Befund in Capture 19 gehört zu anderer Revision und Geometrie. Er belegt keine spontane Wiederherstellung bei unverändertem Zustand.

## Sitzungszustände und Grenzen des Vergleichs

| Merkmal | Capture 18 | Capture 19 | Capture 24 |
|---|---|---|---|
| Ready-Eintritte | 1 | 3 | 1 |
| Chrome-OnRender nach Ready | 1 | 3 | 1 |
| Composition-Callbacks / unterschiedliche Zeitstempel | 3 / 3 | 18 / 18 | 3 / 3 |
| Probes gestartet / abgeschlossen / stale | 1 / 1 / 0 | 5 / 4 / 2 | 1 / 1 / 0 |
| Verdict-Zähler Drawn / Missing / Unknown | 1 / 0 / 0 | 3 / 1 / 2 | 0 / 1 / 1 |
| Letzte Ready-Screenbounds | -1839,2030,1020,54 | 916,1238,1020,54 | -1131,1524,1020,54 |
| Letzte Ready-Sichtbarkeit | Visible, IsVisible, Opacity 1 | Visible, IsVisible, Opacity 1 | Visible, IsVisible, Opacity 1 |
| Abschluss | Cancelled / CancelButton | Cancelled / CancelButton | Copied / OutputCompleted |
| Dauer in ms | 5743,6696 | 52664,4796 | 4602,5996 |

Vor dem Schließen gilt jeweils `Ready`, keine aktive Geste, Gestenende `MouseUp`, Editing aktiv und OCR inaktiv. Die letzte Ready-Beobachtung überschreibt frühere Ready-Zustände. In Capture 19 gehört sie deshalb nicht zum Missing-Befund. Die Kompositionszähler sind Sitzungsaggregate. Sie sind keine Präsentationsbestätigung für die Toolbar. Beide Stale-Ereignisse von Capture 19 erlauben keinen Schluss auf die Gültigkeit seines gesondert erhaltenen Missing-Befunds.

Nach dem Schließen melden alle drei Sitzungen `Visible=0` und `NoPresentationSource`. Auch der Drawn-Vergleich hat diese Werte. Sie erklären keinen vorherigen Fehler. Capture 24 behält Missing separat, obwohl die letzte Probe anschließend `Unknown/Closed` meldet. Der Endgrund `Copied` identifiziert den verwendeten Copy-Auslöser nicht.

Monitoranordnung und Awareness sind gleich. Der Primärmonitor hat Bounds `(0,0,3840,1600)` und DPI 96. Der untere Monitor hat `(0,1600,3840,2160)` und DPI 240. Der linke Monitor hat `(-3840,541,3840,2160)` und DPI 144. Capture 19s Missing liegt auf dem Primärmonitor. Capture 24s Missing und Capture 18s Drawn liegen auf dem linken Monitor. Prozess und Thread melden Awareness 2 und PerMonitorV2. Sämtliche manuellen Marks sind leer.

## Die Lücke zwischen Visible und Darstellung

`RefreshRegion` setzt die Toolbar sichtbar, positioniert sie und invalidiert das getrennte `FrameChrome`. Dessen `OnRender` zeichnet Rahmen und goldene Griffe. Die Toolbar ist ein anderes Kind derselben Scene. Ihr WPF-Sichtbarkeitsstatus und der Chrome-Zähler beweisen deshalb keine dargestellten Toolbar-Pixel.

Die Toolbar enthält einen gecachten, weichgezeichneten `_glassImage`-Hintergrund und darüber die Oberfläche mit Controls. Der Hintergrund ist eine eingefrorene `CroppedBitmap` aus dem ursprünglichen Desktopbild. Ein gerundeter Child-Clip umfasst Hintergrund und Controls. Die Scene besitzt einen weiteren Clip. Das Produkt-Overlay aktiviert weder `AllowsTransparency` noch einen besonderen RenderMode. Die transparente Native-Fixture verwendet andere HWND-Bedingungen.

Die Diagnose wartet drei unterschiedliche `CompositionTarget.Rendering`-Zeitstempel ab. Referenzpatches entstehen danach über Dispatcher-Priorität Background mit `VisualBrush` und `RenderTargetBitmap`. Ein Worker liest Bildschirmpixel und Rahmenkontrollen. Gültigkeit und Referenz werden erneut geprüft. Keiner dieser Schritte bestätigt die tatsächliche Präsentation durch DWM. Der `DwmFlush` des Capturepfads liegt vor dem Erzeugen des Overlays.

Die Sitzungssummary enthält bisher keinen WPF-Zustand zum jeweiligen Missing, keine Ready-bis-Probe-Zeit und keine einzelnen Kompositionszeitpunkte der Probe. Glasquelle, Crop, Cache, Clip, Render-Tier, Hwnd-RenderMode und Extended Window Style fehlen ebenfalls. Diese Lücken rechtfertigen gezielte Diagnose, aber keinen Renderingfix. Der detaillierte [Bestandsbericht](2026-10-29-toolbar-r3/grounding.md) nennt die Quellstellen.

## Startquelle und weitere Abnahme

Vor Auslieferung läuft PID 33224 seit dem 28. Oktober um 22:10:52 CET am Standardpfad `artifacts\KairosCapture-win-x64\KairosCapture.exe`. Der Elternprozess ist Explorer. Sowohl `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\KairosCapture` als auch die Startmenü-Verknüpfung `KairosCapture.lnk` zeigen auf diesen Pfad. Welcher Shellweg diese konkrete PID gestartet hat, ist nicht nachgewiesen. Es wurde keine passende geplante Aufgabe gefunden.

Die Standard-DLL hat die alte MVID `0e662fac-0880-4e6f-a064-1d9cb56e2fe8`. Der getrennte R2-Diagnosebuild hat dagegen die Snapshot-MVID `74acdb64-0cee-48c5-9037-311c89dda4aa`. Der Autostart migriert absichtlich nur beim Start aus dem stabilen Standardverzeichnis. Der separate Diagnoseordner hat ihn deshalb nicht umgestellt. Die Diagnosepräferenz ist vor Beginn aktiviert.

## Umgesetzte Änderungen und bisherige Prüfung

Die additive Schema-1-Erweiterung bewahrt `firstDrawn` und bindet die bisherigen Ergebnisfelder über `evidenceId` an einmalig gespeicherte `ProbeEvidence`. Gemeinsame Kontextkörper stehen in `probeContexts`; Beobachtungszeit und UTC bleiben an jeder Referenz erhalten. Darin stehen die beobachteten Ready-, Revisions- und Gestenendezeiten, die drei vorhandenen Kompositionszeitpunkte mit Callbackzeiten und getrennte Kontexte vor Referenz und Recheck. Die gezielten Kontextfelder enthalten Layout, Transformationen und Clips sowie Child-Clip, Glasquelle, Crop, Cache, Blur, Surface-Schatten, Render-Tier, RenderMode, Per-Pixel-Opacity, Hardware-Texturlimit und getrennte Style-/ExStyle-Statuscodes. `probeContextProjection` benennt ausdrücklich die nicht gesammelten Vollsnapshot-Felder. Die Daten bestätigen weiterhin keine DWM-Präsentation.

Nach dem ersten gültigen Missing kann genau eine passive Wiederholungsprobe nominell 1000 ms später starten. Sie zählt zum bestehenden Sechserbudget. Sie verlangt denselben vollständigen Gültigkeitsschlüssel, dieselbe Revision und dieselbe Referenz. Eigene Sequenz und Generation halten den Folgebeleg vom Original und von F12-Marks getrennt. Änderungen, Close, Busy, Timeout und Shutdown beenden den Versuch ohne weiteren Retry. Ein nicht ausführbarer Referenzvergleich wird als Unavailable erhalten. Es gibt keine Invalidation und keinen Cache-, Effect- oder RenderModewechsel. Missing gefolgt von Drawn bei gleicher Referenz stützt eine zeitabhängige Abweichung. Die zweite GDI-Probe trennt den GDI-Aufnahmeweg weiterhin nicht von der tatsächlichen Präsentation.

Der Tray-Eintrag **Neu starten** speichert Settings und startet genau einmal denselben Apphost aus `Environment.ProcessPath`. Das Child erhält Parent-PID und exakte UTC-Erzeugungszeit. Es öffnet einen stabilen Parenthandle und wartet vor Settings, Tray und Hotkey auf das Parent-Ende. Ein Timeout oder nicht geklärter Zugriffsfehler verweigert den Produktstart. Der Exitguard sperrt weitere Neustarts und neue Captures während des angenommenen Neustarts. Ein appweiter Singleton wird nicht hinzugefügt.

Die Toolbar verwendet nun die Auswahlrechtskante minus ihre gemessene Breite als X-Ausgangswert. Bestehende Clamps und vertikales Klappen bleiben erhalten. Der Glas-Crop nutzt dieselbe endgültige Position. Diese Layoutänderung behebt keine belegte Ursache der Missing-Fälle.

Die neuen Positions- und Retentiontests schlagen gegen den alten Produktstand gezielt fehl. Fixrunde 1 besteht Releasebuild und Publish mit null Warnungen und Fehlern sowie alle elf Suites einschließlich `restart`. Die Prozessfixture prüft Parent-Warten, früheres Parent-Ende, geänderte Creationtime und Timeout zweimal im selben übergeordneten Ausgabeordner. Gatefehler besitzen zugeordnete Logs. Save- und Startfehler lösen das geprüfte Ereignis RestartFailed aus. Die produktive Verkabelung ruft den Tray-Balloon auf; seine tatsächliche Sichtbarkeit ist bisher nicht belegt.

Das erste Gegenreview fand zu große, mehrfach serialisierte Diagnosekontexte und nicht ausreichend wiederholbare Prüfhilfen. Die [Fixbelege](2026-10-29-toolbar-r3/fix1/REPORT.md) dokumentieren deren Korrektur. Der Writer speichert zwei Summary-Segmente mit jeweils 4 MiB, insgesamt höchstens 8 MiB. Die Maximalfixture enthält 22 unterschiedliche, vollständig gefüllte projizierte Kontexte und vier synthetische Monitore. 109 unterschiedliche Captures über vier Rotationen erhalten nach jedem Append die letzten 24 vollständig. Nach einer Rotation bleiben im Test mindestens 27 Sitzungen. Das ist keine Zusage für beliebig erweiterte Visualbäume oder Monitorinventare. Die tatsächliche HWND-Summary wird gesondert geprüft.

Das zweite Gegenreview bestätigte die Retention und fand eine falsche Abbruchzuordnung bei Hover oder Fokus während der Folgeaufnahme. Die zweite Fixrunde erhält diese beobachtete Änderung als Changed. Ihre neue Regression scheitert gegen die bisherige Logik im regulären Produkt-Selbsttest. Der [R2-Bericht](2026-10-29-toolbar-r3/r2-final/REPORT.md) und sein Patchmanifest binden den aktuellen integrierten Stand. Der Prüfrunner validiert jetzt das Repository unabhängig vom Evidence-Unterordner.

Das frische Sol-Review meldet keine Findings. Das verlangte Opus-5.5-Gegenreview mit Effort high und fastMode=false meldet keine Warnings oder Criticals. Zwei Nits sind in der [R3-Entscheidung](2026-10-29-toolbar-r3/review-decision-r3.md) mit ihren Grenzen dokumentiert. Der unabhängige Sol-xhigh-Verifier hat anschließend alle 18 Produktdateien gelesen, alle 54 Quellhashes und zwölf Release-Dateien geprüft und Build, elf Offline-Suites, zwei Prozessfixture-Läufe und drei getrennt protokollierte negative Apphost-Gates frisch bestanden. Der neue Kontextgraph und die Retention wurden unabhängig geparst.

Seine erste [Verifikationsmatrix](2026-10-29-toolbar-r3/final-verifier/verification-matrix.md) hatte das Gesamtergebnis **could not run**. CUA und der dokumentierte sky-Zugang scheitern mit fehlender nativer Windows-Pipe, os error 2. Der Nutzer hat anschließend ausdrücklich Shell-Deployment beauftragt und genau zwei Bediengruppen als **pending user acceptance** zugelassen. Der echte Tray-Neustart bildet die erste Gruppe. Das echte Overlay einschließlich Hotkey, Mixed-DPI-Toolbar, F12, realen Renderwerten und Summarygröße bildet die zweite Gruppe. [acceptance-scope-v2.md](2026-10-29-toolbar-r3/acceptance-scope-v2.md) hält diese spätere Freigabe fest. Der lokale Commit ist nach bestandenem technischen Verifier mit diesen beiden offenen Bediengruppen erlaubt.

Das [Shell-Deployment](2026-10-29-toolbar-r3/shell-deploy/REPORT.md) ist abgeschlossen. Zwei unmittelbare vollständige native Fensterprüfungen erfassten vor dem Stop jeweils 852 Fenster, darunter 17 unsichtbare P0-Fenster und keinen Overlay-, Ausgabe- oder Speicherdialog. P0 PID 33224 endete. P1 PID **26460** läuft seit dem 29.10.2026 um **13:14:37.6170047 CET** als einzige Produktinstanz vom exakten Standardpfad artifacts/KairosCapture-win-x64/KairosCapture.exe. Sie wurde einmal per Shell ohne Argumente oder Runtime-Sonderpfad gestartet und lädt die normale Systemruntime .NET und WindowsDesktop 10.0.12. Alle zwölf Dateien sind hashgleich zum geprüften Release.

Der vollständige alte Standardordner liegt unter artifacts/KairosCapture-win-x64-before-r3-20261029-131428-5827415. Die Settings sind separat unter artifacts/KairosCapture-settings-before-r3-20261029-131428-5827415 gesichert. Beide vollständigen Hashvergleiche bestehen. Der Settingshash bleibt 66D71E58C392D08A6F109F4E2CC740DB14E7840DA2B3F3B1A06547070AAA4671, OverlayDiagnosticsEnabled=true und Hotkey Strg+Alt+A. HKCU Run und Startmenüshortcut zeigen unverändert auf den Standardpfad. Der aktuelle Startweg ist der dokumentierte Shellstart. Ein früheres, vor jeder Runtime-Mutation abgebrochenes Backup-Paar bleibt ebenfalls erhalten.

Der geprüfte saubere Release liegt unter artifacts/KairosCapture-toolbar-r3-release-20261029-final. Seine DLL hat SHA256 1A575E248EF77D060B22BE2B7E6B296A1BA2118734862A2AC15919141B18EABA und MVID 23ec07d3-d7e0-4662-bf5c-864f9b78c6ae. Der vollständige Produktpatch hat SHA256 5B31193449D11816315B1C8A144036B9A020ACA66EC553B91A82712FB66C058B und umfasst 18 Dateien mit 1383 hinzugefügten und 57 entfernten Zeilen. Diese Identität ersetzt wegen der offenen realen Gates noch keinen Commit.

Die [Nutzeranleitung](2026-10-29-toolbar-r3/user-acceptance/ANLEITUNG.md) hat sechs Schritte und zwei PowerShell-Einzeiler. Der Neustarthelfer prüft gegen die konkrete P1-Identität. Der Overlayhelfer liest dieselbe letzte Zeile einmal als Bytes und zeigt Markierung, passende historische Auswahl-/Toolbar-Bounds, Renderwerte und tatsächliche UTF8-Bytegröße. Beide Helfer unterscheiden synthetische Fixtures und alte Zeilen von aktuellen R3-Belegen. Ihre unabhängige Schlussprüfung steht noch aus.

Bei einem erneuten Missing soll der Nutzer die Auswahl unverändert lassen, einmal Strg+Umschalt+F12 drücken und etwa zwei Sekunden warten. Danach kann er normal kopieren oder abbrechen und die Uhrzeit sowie den Ausgang nennen. overlay-sessions.log und overlay-sessions.log.previous unter %LOCALAPPDATA%/KairosCapture/logs sollen zeitnah in einen neuen Snapshot kopiert werden. Die neue Standardversion schreibt die R3-Unterscheidungsmerkmale.

Abschließender Abnahmestatus vom 29. Oktober 2026. Die frische unabhängige Sol-xhigh-Prüfung ergibt **PASS für den technischen Nutzerumfang v2**. Die [abschließende Prüfmatrix](2026-10-29-toolbar-r3/final-h1-verifier/verification-matrix.md) und der [Verifierbericht](2026-10-29-toolbar-r3/final-h1-verifier/REPORT.md) dokumentieren H1 mit RED Exit 1 und GREEN Exit 0, 121/121 Helferassertionen und 79 zusätzliche Prüfungen über fünf frische Offscreen-Producerfälle und 29 gezielte Datenmutationen. Der tatsächliche ausgelieferte Producer erhält den vollständigen manuellen Missing-Mark auch beim separat in WaitingFrames abgebrochenen automatischen Repeat. Mark-, Alias- und vorhandene Kontextprüfungen bleiben strikt. Alle 54 Produktquellen, zwölf Standard- und Releasedateien, beide Backup-Paare, Settings und die einzelne P1-Identität sind unverändert. Genau zwei Gruppen bleiben **pending user acceptance**. Dies sind der echte Tray-Klick mit Neustart und das echte Overlay einschließlich Hotkey, rechtsbündiger Mixed-DPI-Toolbar, Clamps, Flip, Crop, F12-Zuordnung, realen Renderwerten und tatsächlicher Summarygröße. Der dokumentierte Text-Nit bleibt bestehen. Unknown mit Ticks 0/0 belegt keine nie gestartete Capturephase, und unavailableProbes enthält nur Ergebnisse mit fehlenden Phasen. Offscreenwerte sind kein realer F12- oder Renderingnachweis. Der technische lokale Commit ist nach Nutzerumfang v2 jetzt vor der realen Nutzerabnahme erlaubt. Die anschließende 22-Datei-Hashbindung bezeichnet den zu committenden Stand. Der Verifier erstellt keinen Commit.
