**Der echte Tray-Neustart ist mit dem derzeit belegten Computer-Use-Zugang noch nicht autonom ausführbar.** Es fehlt ein zurückgegebenes Fenster für die Shell-Taskleiste. Der zulässige Weg mit der geringsten zusätzlichen Nutzerbedienung ist ein manueller Rechtsklick auf das echte Kairos-Tray-Icon. Danach muss der Verifier prüfen, ob Computer Use das entstandene Menü als Fenster oder zugehörige transiente UI erfassen und den Eintrag `Neu starten` tatsächlich anklicken kann. Das ist noch kein nachgewiesener Zugriff.

Ich habe ausschließlich lesend gearbeitet. Keine Dateien oder Einstellungen geändert, keine Produktprozesse gestartet oder beendet, keine GUI-Eingaben und keine Screenshots ausgeführt. Die Vorgaben aus `poteto-agent.md`, `poteto-mode`, dem Computer-Use-Skill sowie dessen vollständiger API-, Sicherheits- und Bestätigungsdokumentation wurden gelesen.

Der zuletzt gelesene Zustand vom **29. Oktober 2026, 09:52:54 UTC** ist:

- Branch `dev`, HEAD `d68d01b4f4de5e5a2f76e8cbd0171350c58927d5`.
- Genau ein abgefragter `KairosCapture.exe`-Prozess. PID `33224`, Parent-PID `13928`, Erzeugungszeit `2026-10-28T22:10:52.701474+01:00`.
- EXE-Pfad `C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64\KairosCapture.exe`.
- Gespeicherter Aufnahmehotkey `Strg+Alt+A`. `OverlayDiagnosticsEnabled=true`.
- Settings-SHA256 unverändert `66D71E58C392D08A6F109F4E2CC740DB14E7840DA2B3F3B1A06547070AAA4671`.
- Historischer Missing-Snapshot weiterhin SHA256 `900CD1D7C02007C44C8C5BD5970608CE10535FA3B8198CCC289177CBB5CDB7D8`.

Diese Werte stammen aus frischen CIM-, JSON- und Hashabfragen. Sie bestätigen die Ausgangswerte aus [initial-runtime.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/initial-runtime.json).

Der Zugriff auf das echte Tray-Menü muss folgende Grenzen einhalten:

1. `sky` verlangt für jede Eingabe ein tatsächlich zurückgegebenes `Window`. Ein aus `FindWindow`, einer PID oder geratenen Feldern konstruiertes Objekt ist unzulässig. Laut [ui-preflight.md](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/ui-preflight.md) bieten sowohl `sky` als auch der native `cua_repl`-Zugang bisher keine Taskleiste an.

2. Die [Computer-Use-Guidance](C:/Users/Axel_desktop/.codex/plugins/cache/openai-bundled/computer-use/26.1023.50603/docs/guidance.md:228) schreibt ausdrücklich vor, „Use only the Computer Use JS APIs for Windows app automation.“ Sie untersagt außerdem direkte PowerShell-UI-Automation im selben Turn und jede Verwendung der Windows-Taste. Eine eigene Eingabehülle mit UIAutomation, FlaUI, `SendInput`, `SendMessage` oder Tray-Callback-Nachrichten ist deshalb kein zulässiger Ausweg für diesen Lauf. Ein Turnwechsel zur Umgehung dieser Grenze wäre ebenfalls kein geeigneter Prüfweg.

3. Der Rechtsklick auf das echte Icon ist der richtige Produkteingang. `App.InitializeTray` verbindet den `NotifyIcon` mit `TrayMenu.Menu`. Der reale Menüeintrag ruft `RequestRestartAsync()` auf. Das entspricht dem von Microsoft beschriebenen [NotifyIcon-Kontextmenü](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/controls/how-to-associate-a-shortcut-menu-with-a-windows-forms-notifyicon-component). Die Produktstellen stehen in [App.xaml.cs](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/App.xaml.cs:106) und [TrayMenu.cs](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/TrayMenu.cs:51).

4. Nach einem späteren manuellen Rechtsklick muss der Verifier `list_windows()` erneut lesen. Nur bei einem eindeutigen Menüfenster oder einer eindeutigen zurückgegebenen App-Fensterbindung mit erfasstem Kontextmenü darf er weiterarbeiten. Erst den aktuellen Zustand lesen, dann genau einen `sky.click` auf den beobachteten Eintrag `Neu starten` ausführen. Anschließend sofort neu beobachten. Das alte Menüfenster endet beim Neustart und darf nicht wiederverwendet werden.

5. Falls auch das geöffnete Menü nicht targetierbar ist, bleibt der autonome Tray-Klick blockiert. Ein menschlicher Klick auf `Neu starten` wäre ein echter Produktklick. Er müsste als menschliche Bedienung protokolliert und vom unabhängigen Verifier mit Menübeleg, Zeitpunkt und Prozessbeobachtung begleitet werden. Eine nachträgliche Erfolgsmeldung allein genügt nicht.

Zusätzliche vorhandene Werkzeuge schließen diese Lücke derzeit nicht. Die REA-Methode `observe_native_ui` ist laut Toolbeschreibung an ein aktives Mach-O-Ziel gebunden. Das ist kein belegter Windows-Shellzugang. Der lesende [VNC-Preflight](C:/Brain/System/Automation/Skills/vnc-universal/scripts/vnc-preflight.ps1) fand installierte RealVNC- und Remote-Desktop-Manager-Programme, aber keine `mcvnc`- oder RDM-MCP-Konfiguration und kein angegebenes Ziel. Unter den abgefragten üblichen VNC-Serverprozessnamen lief kein Prozess. Ein bereits nutzbarer Zugang zu genau diesem Desktop ist damit nicht nachgewiesen. T3s Browser-Preview kann die native Taskleiste ebenfalls nicht bedienen.

Vor dem Deployment muss „Overlay aus“ positiv festgestellt werden. Die bisherige leere `sky`-Inventur und `MainWindowHandle=0` wären dafür ungeeignet. Das Hauptfenster darf versteckt sein, während der Prozess und sein Hotkey laufen. Der Aufnahmeweg setzt `IsCapturing` bereits vor der Aufnahme und vor `RegionOverlay.ShowDialog()`. Der Zustand endet erst im `finally` des Capturepfads. Siehe [CaptureService.cs](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/CaptureService.cs:29).

Für die spätere Prüfung empfehle ich deshalb gemeinsam:

- Eine aktuelle Sicht auf alle tatsächlich benutzten Displays. Es darf kein Kairos-Overlay und kein zugehöriger Ausgabe- oder Speicherdialog offen sein.
- Das echte Tray-Menü muss die Aufnahmeaktionen aktiviert zeigen. Im aktuellen Code werden diese bei `IsCapturing=true` deaktiviert. `Neu starten` ist zusätzlich gegen Capture und Exit gesperrt.
- Falls zuvor eine Aufnahme offen war, deren regulären Abschluss und die anschließende neue Tray-Beobachtung festhalten. Keine blinden Escape-Eingaben und kein erzwungenes Beenden einer möglicherweise noch bearbeiteten Aufnahme.
- Ist diese Beobachtung nicht möglich, vor dem Austausch stoppen. Der jetzige Vorlauf beweist noch keinen sicheren Overlay-Off-Zustand.

Eine vollständige native Fensterinventur würde technisch `EnumWindows` und die PID-Zuordnung über `GetWindowThreadProcessId` benötigen. Microsoft dokumentiert diese als [Fensterenumeration](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-enumwindows) und [PID-Abfrage](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getwindowthreadprocessid). Ein entsprechendes fertiges Projektwerkzeug habe ich im untersuchten Prüfbereich nicht gefunden. Daraus darf kein erfundenes `sky.Window` entstehen.

Die reversible Deployment-Reihenfolge sollte so aussehen. Dies ist ausschließlich die Vorbereitung für den späteren Runner und Verifier:

1. **Den endgültigen integrierten Stand festlegen.** Gesamtdiff einschließlich neuer unversionierter Produkt- und Testdateien erfassen. Erst die R1-Fixes und den Diagnosezusatz integrieren, dann frisches Release-Staging und dessen Prüfmatrix erzeugen. [PLAN.md](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/PLAN.md) und [review-decision-r1.md](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/review-decision-r1.md) verlangen denselben integrierten Stand für Abnahme und Auslieferung.

2. **Die Identität des fertigen Stagings festhalten.** Absoluter Pfad, vollständige relative Dateiliste, Größen, SHA256 aller Dateien, DLL-MVID, Quellhashes und zugehörige Prüfergebnisse. Der EXE-Hash allein identifiziert die frameworkabhängige Anwendung nicht ausreichend.

3. **Die laufende Ausgangsinstanz dokumentieren und Overlay-Off prüfen.** PID, exakte UTC-Startzeit, Standardpfad, Settings, Diagnosepräferenz, Hotkey, Autostartwert und Verknüpfungsziel festhalten. Den historischen Snapshot erhalten.

4. **Die alte Instanz regulär über das echte Tray-Menü beenden.** Auf das Ende dieser konkreten Prozessidentität warten. Danach müssen die Produktinstanzen beendet und die Release-Dateien freigegeben sein. Bei einem unklaren Exit keine weiteren Instanzen starten.

5. **Den kompletten Standardordner sichern.** Einen eindeutigen Backupordner außerhalb des Standardordners verwenden, beispielsweise unter `artifacts\backups` mit UTC-Zeit und alter DLL-Hashkennung. Vollständige Dateiliste und Hashes zwischen Quelle und Backup vergleichen. Aktuell enthält der Standardordner zwölf Dateien, keine Unterordner und keine Reparse Points. Diese Inventur unmittelbar vor dem Backup wiederholen. Settings getrennt lokal sichern, ohne deren möglicherweise sensible Inhalte im Bericht auszugeben.

6. **Das geprüfte Staging zunächst in einen neuen Geschwisterordner kopieren.** Gegen das endgültige Stagingmanifest vergleichen. Danach den bisherigen Standardordner als erhaltenen Rückfallordner umbenennen und den vorbereiteten Ordner an den exakten Standardpfad setzen. Kein Zusammenkopieren alter und neuer Release-Dateien. Jeden Übergang prüfen, bevor der nächste beginnt.

7. **Genau einmal den Produkt-Apphost am Standardpfad starten.** Das ergibt die erste aktualisierte Produktinstanz `P1`. Anschließend den echten Tray-Neustart `P1 → P2` prüfen. PID `33224` ist die vorherige Deployment-Instanz `P0`. Diese drei Rollen müssen im Beleg getrennt bleiben.

8. **Bei Fehlschlag den vorherigen Stand wiederherstellen.** Zuerst Fehlerbelege sichern und die bekannte neue Produktinstanz regulär beenden. Keine Live-Dateien überschreiben. Den fehlgeschlagenen Releaseordner erhalten, den alten Ordner am Standardpfad wiederherstellen und vollständig gegen das Backupmanifest prüfen. Settings nur bei nachgewiesener Änderung aus der separaten Sicherung zurückholen. Danach den alten Apphost genau einmal starten und Hotkey, Diagnosepräferenz und Prozessanzahl prüfen.

Die aktuell vorhandene Stagingidentität ist noch der ursprüngliche Implementierungsstand. Sie liegt unter `C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-627f68b5\artifacts\KairosCapture-toolbar-r3-staging`. Die DLL hat frisch gelesen SHA256 `FA09D2B930B229FD28D23143A95E4E089C4859E80A56BC55EEE5D3513F7B4495`. Das [staging-manifest.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/implementation/staging-manifest.json) nennt dafür MVID `2986e168-f7be-4b97-9940-6b5ac534397d`. Alle 16 aktuellen Quelldateihashes stimmen noch mit dem ursprünglichen Implementierungsmanifest überein. Diese Identität darf nach der Fixrunde nicht ungeprüft übernommen werden.

Für die spätere reale Abnahme sind folgende Belege erforderlich:

- Vor dem Tray-Klick `P1` samt Startzeit, EXE-Pfad und Artefaktidentität erfassen. Den tatsächlichen Menüeintrag und genau einen Klick belegen. Danach Parent-Ende, neue PID `P2`, denselben Standardpfad und genau eine weiterlaufende Produktinstanz nachweisen. Eine begrenzte Prozessstart- und Exitbeobachtung ist stärker als nur ein abschließender Prozesszählwert.
- Den gespeicherten Aufnahmehotkey tatsächlich betätigen. Mit `sky` wäre das `Control_L+Alt_L+a` an einem vorher beobachteten zulässigen Vordergrundfenster. Dafür keine zweite Kairos-Instanz starten. Das dadurch entstandene Produkt-Overlay muss anschließend neu aus der Fensterinventur ausgewählt werden.
- Im echten Overlay eine Auswahl ziehen. Eine mittige Auswahl ohne Clamp, Randfälle, vertikalen Flip und Wrapping auf der realen Mixed-DPI-Anordnung prüfen. Die Formel lautet `clamp(Selection.X + Selection.Width - ToolbarWidth, 0, DesktopWidth - ToolbarWidth)`. Maßgeblich sind sichtbare Pixel und passende Geometrie im selben Koordinatensystem. Siehe [RegionOverlay.cs](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:575).
- Im beobachteten Produkt-Overlay `Control_L+Shift_L+F12` senden. Pro Betätigung genau ein neues `SnapshotRequested`-Ereignis anhand `run`, `build`, `process`, `processStartUtc`, `capture` und `seq` zuordnen. Das Ereignis wird auf mehrere Logzeilen verteilt. Deshalb Ereignisse über `part=0` oder gruppierte Sequenzen zählen, nicht über rohe Zeilenanzahl.
- Den zugehörigen Summary-Mark mit Ergebnis und `evidence` abgleichen. Mark-Sequenz, Ergebnis-Sequenz, Generation, Revision und Kontexte müssen zusammenpassen. Im normalen Produktlauf liegen die Logs unter `%LOCALAPPDATA%\KairosCapture\logs`, sofern kein Diagnoseverzeichnis über die Umgebung gesetzt wurde. Siehe [Diagnoseidentität](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:286) und [Summary-Marks](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs:413).
- F12 im echten Texteditor sowie die Negativkontrollen für falsche Modifier und Diagnose aus gesondert prüfen. Anschließend die ursprüngliche Diagnosepräferenz `true` wiederherstellen und erneut lesen.

Für einen zusätzlichen Bildschirmbeleg ist das vorhandene [Screenshot-Skript](C:/Brain/System/Automation/Skills/screenshot/scripts/take_screenshot.ps1) geeignet. Es liest über `Graphics.CopyFromScreen` tatsächliche Bildschirmdaten und sendet keine Eingaben. Microsoft beschreibt diesen [Bildschirmtransfer](https://learn.microsoft.com/en-us/dotnet/api/system.drawing.graphics.copyfromscreen). Das Skript wurde nur gelesen. Es kann später die Sichtprüfung ergänzen, ersetzt aber weder den Tray-Klick noch die PID-Zuordnung.

**Der ursprüngliche Sonderfall F12 während `OutputPending` bleibt zusätzlich offen.** `CompleteAsync` führt die Ausgabe synchron aus. `ExecuteOutput` setzt `_outputPending=true` und arbeitet auf dem UI-Thread weiter. Beim Speichern öffnet es einen besitzenden modalen Dialog. Eine Tasteneingabe im Dateidialog belegt deshalb keinen Aufruf des Overlay-Keyhandlers. Eine während synchroner Arbeit eingereihte Taste kann erst später verarbeitet werden. Das folgt aus [ExecuteOutput](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:627), [ImageOutput.Save](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/ImageOutput.cs:61) und dem offiziellen [WPF-Dialogpfad](https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/Microsoft/Win32/CommonDialog.cs). Ein reproduzierbarer zulässiger Realtest für diesen Zustand ist damit bisher nicht belegt. Nur ein tatsächlich verarbeitetes F12-Ereignis mit gleichzeitig protokolliertem `outputPending=true` würde diese Abnahme erfüllen. Ein synthetisches Routed Event erfüllt sie nicht.

Die wesentlichen lesenden Kommandos waren:

```powershell
git branch --show-current
git rev-parse HEAD
git status --short

Get-CimInstance Win32_Process -Filter "Name='KairosCapture.exe'" |
    Select-Object ProcessId, ParentProcessId, CreationDate, ExecutablePath, CommandLine

Get-FileHash -LiteralPath '<konkrete Datei>' -Algorithm SHA256

& 'C:\Brain\System\Automation\Skills\vnc-universal\scripts\vnc-preflight.ps1'
```

Für den Runner bleiben damit drei konkrete Punkte offen. Er benötigt die endgültige Artefaktidentität nach der Fixrunde, einen belegten Bedienweg für das echte Tray-Menü und einen tatsächlich ausführbaren Nachweis für den `OutputPending`-Sonderfall. Der frische unabhängige Sol-xhigh-Verifier muss Gesamtdiff und reale Artefakte selbst prüfen. Dieser Bericht erteilt keine vorgezogene Abnahme.

`Prove It Works` bestimmte die Trennung von Fixture-Ergebnissen und realen Produktbelegen. `Sequence Work into Verifiable Units` bestimmte die Deploymentfolge mit geprüftem Backup, Austausch, Neustart und Rückfallpfad.

Dispatch-Ledger. Read-only-Recherche in-thread mit Codex `gpt-6.1-sol`, xhigh. Keine Weiterdelegation.
