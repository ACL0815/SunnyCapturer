# Toolbar R3 Implementierungsnachweis

Die drei beauftragten Änderungen sind als uncommitteter Patch implementiert. Das publizierte Staging besteht die zehn vorhandenen Suites und die neue Suite `restart`. Die Ursache der beiden historischen Missing-Befunde bleibt offen. Die Implementierung verändert keinen Renderpfad zur vermeintlichen Fehlerbehebung.

Der einzige Schreibbereich ist der isolierte Worktree `C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-627f68b5`. Seine Basis ist `d68d01b4f4de5e5a2f76e8cbd0171350c58927d5`. Es gibt keinen Commit, Push, PR, Stash oder Eingriff in `.gitignore` und Index. Der Parent wurde für Vertragsbelege und den lesenden Baselinevergleich verwendet.

## Daten und Verhalten

`ProbeEvidence` ist ein unveränderlicher Container mit `Sequence`, `Generation`, `Revision`, `Timing`, höchstens drei `Frames`, `BeforeReference`, `BeforeRecheck` und dem internen Resultat. Die Ergebnisfelder behalten ihre bisherige JSON-Form. Das zusätzliche Feld `evidence` enthält den Container ohne doppelt serialisiertes Resultat. `firstDrawn` ergänzt Schema 1.

`Timing` enthält monotone Beobachtungszeiten für Ready-Eintritt, Revision und Gestenende. Ein Wert 0 bedeutet, dass das Ereignis noch nicht beobachtet wurde. `Frames.RenderingTicks` verwendet TimeSpan-Ticks. `Frames.CallbackTicks` und die übrigen monotonen Zeiten verwenden `Stopwatch.Frequency` aus der Summary. Diese Daten belegen keine tatsächliche Präsentation durch WPF oder DWM.

Die beiden Kontextblöcke entstehen unmittelbar vor dem jeweiligen Referenzaufruf. Sie enthalten den damaligen unveränderlichen `OverlaySnapshot`. Dieser hält Selection, Toolbar, Scene, Layout, effektive Transformationen, Clip-Beobachtungen, letzte Chrome-Renderdaten, native Geometrie und DPI fest. Dazu kommen der explizite Child-Clip mit Radien und Transformationen, die tatsächliche Glass-Source einschließlich CroppedBitmap und SourceRect, Bitmapmaße, Freeze-Zustand, Cache und Blur. RenderTier, Prozess-RenderMode, Hwnd-RenderMode, Style, ExStyle und Layered besitzen getrennte Statuswerte. Style und ExStyle besitzen eigene Fehlercodes.

FirstDrawn, FirstNonDrawn, FirstMissing, die beiden vorhandenen markierten Erstbefunde und Last halten ihre eigenen Container. Es bleiben höchstens vier Marks und ein aktiver Versuch. Die vorhandene Grenze von sechs automatischen Anforderungen bleibt bestehen. Es entsteht keine fortlaufende Historie. Ein Testsummary mit mehreren Ergebnissen umfasst 163.403 Zeichen. Der Regressionstest begrenzt diesen synthetischen Fall auf die Hälfte des vorhandenen 1-MiB-Logsegments. Es werden keine Bildpixel im Kontext gespeichert.

Generation, Deadline, Ready, Gültigkeitsschlüssel und Referenzvergleich bleiben wirksam. Zusätzlich lehnt der Veröffentlichungspfad eine falsche Worker-Sequenz oder eine unpassende Revision eines konkreten Ergebnisses ab. Ein später Worker kann keinen früheren Kontext überschreiben. Diagnose aus erzeugt keinen Evidence-Container, keine neue Subscription, keinen Worker und keinen Summary-Schreibauftrag. Es gibt keine neue Invalidierung, Referenzdarstellung, Bildschirmaufnahme oder Flush-Operation.

`MainWindow` setzt `_exiting` vor Save, Launch und jeder möglichen Reentranz. Ein erfolgreicher Restart speichert zuerst Settings und startet genau einen Prozess. Save- und Startfehler setzen den Guard zurück und halten das Fenster aktiv. Nach erfolgreichem Start bleibt der Guard gesetzt. Der zentrale Capture-Eingang prüft ihn. Das Tray zeigt `Neu starten` unmittelbar vor `Beenden` und sperrt Restart bei Capture.

`AppRestart` verwendet exakt `Environment.ProcessPath`, `UseShellExecute=false`, das EXE-Verzeichnis und drei Einträge in `ArgumentList`. Parent-PID und UTC-Creationtime werden ohne Rundung serialisiert. Der Gate liegt am Anfang von `App.OnStartup` vor `base.OnStartup`, Settings, Autostartprüfung, Tray und Hotkey. Er öffnet sofort `SafeHandle` und verwendet anschließend dasselbe Process-Objekt für Creationtime und WaitForExit. Ein nicht mehr vorhandener Parent und eine andere Creationtime erlauben Startup. Der seltene Exit zwischen PID-Abfrage und Handleöffnung wird nur nach bestätigtem `HasExited` als Ende behandelt. AccessDenied, unlesbare Creationtime, Wait-Fehler und Timeout verweigern Startup. Ungültige private Argumente führen unmittelbar zu Exit 2.

Die Behandlung des stabilen Process-Handles wurde zusätzlich mit den offiziellen [.NET-10-Prozessquellen](https://raw.githubusercontent.com/dotnet/runtime/v10.0.0/src/libraries/System.Diagnostics.Process/src/System/Diagnostics/Process.Windows.cs) abgeglichen. Der [Process-Manager](https://raw.githubusercontent.com/dotnet/runtime/v10.0.0/src/libraries/System.Diagnostics.Process/src/System/Diagnostics/ProcessManager.Windows.cs) unterscheidet Zugriffsfehler und Prozessende. Dieser Quellenvergleich ersetzt keinen Prozesslauf.

Die einzige Positionsänderung ist `Math.Clamp((double)Selection.X + Selection.Width - size.Width, 0, Math.Max(0, _bounds.Width - size.Width))`. Y, Flip und Clamps bleiben erhalten. CroppedBitmap verwendet die endgültige Position. Die Monitorlücken-Fixture verwendet eine breitere synthetische Auswahl, damit Toolbar und Chip nach der neuen Ausrichtung weiterhin in ihrer künstlichen Lücke liegen. Die native Fixture enthält ebenfalls eine Assertion für die Rechtsausrichtung.

## RED und GREEN

Der RED-Build enthält die neuen Positions- und Retentiontests gegen die alte Implementierung. [red-baseline-proof.json](red-baseline-proof.json) vergleicht die aufgezeichneten Build-Input-Hashes aller übrigen Quellfiles mit HEAD. Er berücksichtigt die LF- und CRLF-Form des Git-Blobs. Die beiden bei RED geänderten Files sind `OverlaySelfChecks.cs` und `ToolbarProbeRegressionChecks.cs`.

[red/self-test/self-test.json](red/self-test/self-test.json) meldet genau zwei fehlgeschlagene Suites und Exit 1. `overlay` meldet bei Breite 800 `expected X=0, actual=24`. `toolbar-probe` meldet den fehlenden FirstDrawn nach späteren Revisionen und Closed. Die anderen acht Suites bestehen. [red/baseline-run.json](red/baseline-run.json) hält Befehle, tatsächliche Prozess-Exitcodes und Build-Input-Hashes fest. Die spätere Bearbeitung während der bereits gebauten RED-EXE führt dort erwartungsgemäß zu `sourceFilesUnchanged=false`.

Der erste integrierte Lauf unter [green/self-test/self-test.json](green/self-test/self-test.json) besteht bereits Toolbar-Probe und Restart. Er zeigt die anzupassende Monitorlücken-Fixture. Der abschließende Lauf unter [final/self-test/self-test.json](final/self-test/self-test.json) besteht alle elf Suites mit leeren Fehlerlisten und Exit 0.

Die Retentiontests prüfen FirstDrawn, automatisches Missing, markiertes Missing nach Mark-Eviction, spätere Revisionen und Closed. Sie prüfen Sequenz, Generation, Revision, ursprüngliche Selection, getrennte Referenz- und Recheck-Zeiten, Framezeiten, Child-Clip und Glass-Source. Weitere Fälle prüfen falsche Workeridentitäten, beobachtetes Gestenende, späte Worker nach Deadline und Close sowie die vorhandenen Off- und Tastatur-Gates.

Die Positionsregression prüft Breiten 800, 1440 und 2400, kleine und große Auswahlen, Desktopränder, vertikalen Flip, unveränderte Clamps und das exakte CroppedBitmap.SourceRect. Die bestehenden Reachabilitytests prüfen weiterhin Controlrechtecke und echte WPF-Hit-Tests bei Wrapping und Fehleranzeige.

## Prüfmatrix

Alle SDK-Aufrufe verwenden `C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe`, Version 10.0.401. [verify.ps1](verify.ps1) enthält den ausführbaren Gesamtaufruf. [final/commands.json](final/commands.json) enthält jedes vollständige Argumentarray, den EXE-Pfad, Prozess-ID, Startzeit, tatsächlichen Exitcode und Logpfade. Resultdateien wurden zusätzlich zum Runner-Exit geprüft.

| Prüfung und Befehl | Tatsächlicher Exit | Beleg |
|---|---:|---|
| RED, vorhandener `run-verification.ps1` mit Ausgabe `red` | 1 | [red-runner.log](red-runner.log), [red/self-test/self-test.json](red/self-test/self-test.json) |
| `dotnet build src/KairosCapture/KairosCapture.csproj -c Release -r win-x64 --self-contained false` mit isolierten Output- und Intermediate-Pfaden | 0 | [final/build.stdout.log](final/build.stdout.log), 0 Warnungen, 0 Fehler |
| `dotnet publish` mit `--no-build --no-restore` und Ziel `artifacts/KairosCapture-toolbar-r3-staging` | 0 | [final/publish.stdout.log](final/publish.stdout.log) |
| Staging `KairosCapture.exe --self-test <isolierter Ordner>` | 0 | [final/self-test/self-test.json](final/self-test/self-test.json), elf Suites bestanden |
| `dotnet publish tests/RestartProcessFixture/RestartProcessFixture.csproj` in `final/fixture with spaces` | 0 | [final/process-fixture-publish.stdout.log](final/process-fixture-publish.stdout.log) |
| Prozessfixture `KairosCapture.exe <process-cases>` | 0 | [final/process-cases/checks.json](final/process-cases/checks.json), vier Fälle bestanden |
| `dotnet build tests/ToolbarProbeFixture/ToolbarProbeFixture.csproj` gegen die Staging-DLL | 0 | [final/native-fixture-build.stdout.log](final/native-fixture-build.stdout.log), 0 Warnungen, 0 Fehler |
| Staging `KairosCapture.exe --restart-parent invalid 1` | 2, erwartet | [final/commands.json](final/commands.json), sofort verweigert |
| Staging `KairosCapture.exe --restart-parent <lebender Runner-PID> <exakte Creationticks>` | 2, erwartet | [final/commands.json](final/commands.json), Timeout ohne Produktstart |
| `git diff --check`, `git apply --reverse --check product.patch`, `git diff --cached --quiet` | 0 | [patch-manifest.json](patch-manifest.json) |
| Gesamtrunner `pwsh -NoProfile -File verify.ps1` | 0 | [final-runner.exitcode.txt](final-runner.exitcode.txt), [final/verified.json](final/verified.json) |

Die Prozessfixture kompiliert unverändert dieselbe `AppRestart.cs`. Sie publiziert einen eigenen Test-Apphost namens KairosCapture.exe. Ihre vier Fälle beobachten den tatsächlichen Childprozess. Der wartende Parent bleibt am Leben, ein bereits beendeter Parent wird akzeptiert, eine andere Creationtime wartet nicht auf den anderen Prozess und ein Timeout startet auch nach späterem Parent-Ende keine Initialisierung. Der Child startet über den gleichen Apphostpfad mit Leerzeichen und exakt drei getrennten Argumenten. Diese Fixture hat keine Produkt-UI, keine Settings, keinen Tray und keinen Hotkey.

Die Suite `restart` prüft beobachtete Save-, Launch- und Shutdown-Effekte bei Reentranz und wiederholten Aufrufen. Sie injiziert Save- und Startfehler sowie Cancellation- und Closed-Exceptions. Fehler bei Parent-Öffnung, Creationtime und Wait werden ebenfalls injiziert. Der echte Handle-Wartepfad wird zusätzlich gegen einen lebenden Prozess auf Timeout geprüft.

## Staging und Integrität

Das Staging liegt ausschließlich unter `C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-627f68b5\artifacts\KairosCapture-toolbar-r3-staging`. [staging-manifest.json](staging-manifest.json) enthält alle Dateihashes.

- DLL-MVID ist `2986e168-f7be-4b97-9940-6b5ac534397d`.
- DLL-SHA256 ist `FA09D2B930B229FD28D23143A95E4E089C4859E80A56BC55EEE5D3513F7B4495`.
- EXE-SHA256 ist `E8D63C8B56BEBA1FFF2F8E0CFD17B20DF17B52398CD45F2D08A56D995E5CC94B`.

[safety-before.json](safety-before.json) und [safety-after.json](safety-after.json) halten Settings, Snapshot, Autostartwert und PID 33224 fest. Die Settings behalten SHA256 `66D71E58C392D08A6F109F4E2CC740DB14E7840DA2B3F3B1A06547070AAA4671`. Der Snapshot behält SHA256 `900CD1D7C02007C44C8C5BD5970608CE10535FA3B8198CCC289177CBB5CDB7D8`. PID 33224 bleibt am gleichen Standardpfad mit derselben Startzeit aktiv. Der Autostartwert bleibt gleich.

## Übergabegrenzen

Es wurde kein produktiver UI-Start ausgeführt. Die native Toolbar-Fixture wurde gebaut und nicht gestartet. Ein echter RegionOverlay-HWND mit Strg+Umschalt+F12, ein realer Tray-Restart einschließlich Hotkey-Übergabe und die Anzeige auf Mixed-DPI-Hardware bleiben beim unabhängigen Endverifier. Die bestehenden offscreen Tastaturtests ersetzen diese Abnahme nicht. Auch ein erfolgreicher normaler Startup nach dem Parent-Ende wurde am Produkt-Apphost nicht ausgelöst. Die positiven Prozessfälle laufen im isolierten Test-Apphost.

Der Implementierer hat keine unabhängige Endverifikation vorgenommen und nicht delegiert. Die Missingursache bleibt offen. Deploy und Commit liegen außerhalb dieses Auftrags.

`Model the Domain` bestimmte den unveränderlichen Evidence-Container. `Test Behavior, Not Implementation` bestimmte die Assertions auf gespeicherte Kontextidentitäten und beobachtete Prozesseffekte. `Prove It Works` bestimmte die Prüfung der Resultdateien und des publizierten Artefakts.

Dispatch-Ledger. Implementierung und beauftragte Checks in-thread mit Codex gpt-6.1-sol. Keine Weiterdelegation.
