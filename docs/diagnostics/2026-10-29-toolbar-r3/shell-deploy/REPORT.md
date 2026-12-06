# Shell-Deployment des geprüften R3-Releases

Das reale Shell-Deployment ist technisch bestanden. Der Standardordner enthält exakt die zwölf geprüften Releasedateien. Die einzige Produktinstanz ist P1 mit PID 26460. Zwei reale Bediengruppen bleiben ausdrücklich **pending user acceptance**. Dieser Worker erteilt keine Endfreigabe und erstellt keinen Commit.

Provider codex, Modell gpt-6.1-sol, Effort xhigh. Operativer Worker ohne Weiterdelegation. Arbeitsverzeichnis `C:\Users\Axel_desktop\.t3\projects\kapture`, Branch dev, HEAD d68d01b4f4de5e5a2f76e8cbd0171350c58927d5. Der vorhandene Produktpatch bleibt unverändert mit SHA256 5B31193449D11816315B1C8A144036B9A020ACA66EC553B91A82712FB66C058B. Die elf Suites und der Build stammen aus der gelesenen unabhängigen Endprüfung. Dieser Auftrag hat keine Produkttests oder Builds wiederholt.

## Reale Prozess- und Artefaktidentitäten

P0 war PID 33224 am Standardpfad. Seine CIM-Creationtime war `2026-10-28T21:10:52.7014740Z`. Der native Prozesshandle lieferte die genauere Creationtime `2026-10-28T21:10:52.7014749Z`. PID, beide Zeitdarstellungen und ExePath wurden frisch abgeglichen.

Die vollständigen nativen Enumerationen vor Backup und vor Stop umfassen jeweils 852 Fenster. Alle 17 P0-Fenster waren unsichtbar und nicht cloaked. Das Einstellungsfenster trägt `Kairos Capture · Einstellungen`. Ein RegionOverlay mit `auf dem Bildschirm bearbeiten`, ein Ausgabe- oder Speicherdialog und unbekannte sichtbare Produktfenster waren nicht vorhanden. EnumWindows, alle Produktthreads und die Kindfenster wurden vollständig erfasst. Die Threadlisten waren innerhalb jedes Guards stabil. Es gab keine Metadaten- oder Enumerationsfehler. Die nachträgliche Auswertung sämtlicher Owner- und Parentketten findet keine weiteren externen zugeordneten Fenster.

Der zweite unmittelbare Guard endet um `12:14:31.2859064Z`. Nach erneutem Identitätsabgleich erfolgt der Stop über den gehaltenen P0-Prozesshandle um `12:14:31.6785112Z`. P0 endet um `12:14:31.8154160Z`. Der erzwungene Prozess-Exit ist -1, der Shellschritt ist erfolgreich mit Exit 0. Danach existiert keine Produktinstanz. Belege sind [guard-before-stop-1.json](guard-before-stop-1.json), [guard-before-stop-2.json](guard-before-stop-2.json), [window-guard-audit.json](window-guard-audit.json) und [deployment-attempt2.json](deployment-attempt2.json).

P1 ist PID **26460**, native Creationtime `2026-10-29T12:14:37.6170047Z`, also 13:14:37.6170047 CET. Parent ist der Deployment-Shellprozess PID 21792. ExePath ist exakt `C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64\KairosCapture.exe`. Der einzige Start verwendet `Start-Process`, den Standardordner als WorkingDirectory, keine Argumente und keine besonderen Runtime- oder Diagnosevariablen. Startversuche insgesamt sind eins. Der aktuelle Startweg ist damit der dokumentierte Shellstart. Der frühere konkrete Explorerstartweg bleibt unbestimmt.

Die zwölf Namen, Größen und SHA256-Werte stimmen vollständig mit `r2-final/staging-manifest.json` überein. Es gibt keine Unterordner und kein `.verification`. DLL-SHA256 ist **1A575E248EF77D060B22BE2B7E6B296A1BA2118734862A2AC15919141B18EABA**. Die aus PE-Metadaten gelesene Disk-MVID ist **23ec07d3-d7e0-4662-bf5c-864f9b78c6ae**. P1 lädt hostfxr, coreclr und hostpolicy aus der normalen Systeminstallation .NET 10.0.12 sowie wpfgfx aus WindowsDesktop 10.0.12. Es gab keine Runtime-Reparatur. Die später erneut gelesene einzelne P1-Identität, der Prozesszustand, die native Fensterliste, Modulpfade und Dateihashes stehen in [post-deployment.json](post-deployment.json).

## Vollständige Backups und Settings

Der gesamte alte Standardordner wurde vor dem Stop in einen neuen Geschwisterordner kopiert. Vollständige Dateiliste, Größen und SHA256-Vergleich sind in [standard-before-files.json](standard-before-files.json) und [backup-files.json](backup-files.json) erhalten. Alle absoluten Artefaktziele und ihre Vorfahren wurden auf Bereich und Reparse-Punkte geprüft. Die vollständigen Bäume enthalten keine Reparse-Punkte.

Das verwendete Backup ist `artifacts\KairosCapture-win-x64-before-r3-20261029-131428-5827415`. Die getrennten Settings liegen in `artifacts\KairosCapture-settings-before-r3-20261029-131428-5827415\settings.json`. Der vor dem ersten sicheren Abbruch bereits angelegte vollständige Ordner `artifacts\KairosCapture-win-x64-before-r3-20261029-131342-2028816` und sein getrennter Settingsordner bleiben ebenfalls erhalten. Beide Ordnerpaare wurden nach Deployment vollständig nachgeprüft. Alle Vergleiche sind grün.

Der Settings-SHA256 bleibt **66D71E58C392D08A6F109F4E2CC740DB14E7840DA2B3F3B1A06547070AAA4671** bei 784 Bytes. `OverlayDiagnosticsEnabled=true` und Hotkey `Strg+Alt+A` sind erhalten. Sensible Settingsinhalte wurden nicht ausgegeben. HKCU Run KairosCapture und der Startmenüshortcut sind unverändert und zeigen auf den Standardpfad.

Der erste Deploymentaufruf endete mit Exit 1 vor jeder Runtime-Mutation, weil der Vergleich native 100-Nanosekunden-Ticks mit CIM-Mikrosekunden gleichsetzte. [attempt1-diagnosis.json](attempt1-diagnosis.json) belegt die Differenz von neun Ticks bei identischer PID und identischem Pfad. Der korrigierte Guard bindet beide beobachteten Zeitdarstellungen separat. [deployment.json](deployment.json) bewahrt den ersten Versuch mit null Starts. Die erfolgreiche Fortsetzung steht in `deployment-attempt2.json`. Kein zweiter Produktstart wurde ausgeführt.

`Deploy.ps1` enthält die tatsächlich ausgeführten Schritte und eine Sperre gegen Wiederholung. Ein Kopier- oder Startfehler erhält die vollständigen Backups. Solange keine Produktinstanz lebt, stellt der Fehlerpfad die alten Dateien einzeln aus dem Backup wieder her und protokolliert den Vergleich. Er startet dabei keine weitere Instanz. Dieser Rückfall musste beim erfolgreichen Deployment nicht ausgeführt werden. Es gibt keine rekursiven Delete- oder Move-Kommandos.

## Anleitung, Helfer und ausgeführte Prüfungen

[ANLEITUNG.md](../user-acceptance/ANLEITUNG.md) hat genau sechs nummerierte Schritte und verwendet P1 PID 26460 als konkrete Baseline. [Test-TrayRestart.ps1](../user-acceptance/Test-TrayRestart.ps1) prüft die neue einzelne Standardinstanz nach dem echten Klick. [Show-OverlaySession.ps1](../user-acceptance/Show-OverlaySession.ps1) liest die tatsächlichen letzten Dateibytes einmal, parst nur deren letzte Zeile und zeigt JSON-Bytes getrennt von gespeicherten Zeilenbytes einschließlich des tatsächlich vorhandenen CRLF.

Der Summaryhelfer bindet `marks` und `firstMarked*` über `evidenceId`, Sequence und Revision an die referenzierten schema1-ProbeContexts. BeforeReference und BeforeRecheck müssen die Capturezeiten umschließen. Auswahl und `Toolbar.Calculated` stammen aus derselben passenden Ready-Probephase im Overlay-Szenenkoordinatenraum. Die Rechtsausrichtung berücksichtigt den horizontalen Clamp. Flip, vertikaler Clamp und Glas-Crop werden aus derselben Geometrie berechnet. `nativeAtEnd`, `dpiAtEnd` und `lastReady` ersetzen keine probezeitlichen Bounds. Renderwerte und ihre Status-/Fehlercodes bleiben unverändert in der Ausgabe. Sichtbare Abnahme bleibt auch bei bestandenen Datenprüfungen offen. Fremde Dateien sind als Fixtures gekennzeichnet. Eine aktuelle Build-/Prozessbindung und ein höchstens zehn Minuten altes Sitzungsende sind erforderlich.

Die ausführbaren Befehle lauten jeweils `& 'C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-toolbar-r3\shell-deploy\<Skript>'` mit den folgenden Skripten und Argumenten.

| Skript und Argumente | Exit | Tatsächlicher Befund |
|---|---:|---|
| `Deploy.ps1` | 1 | Sicherer erster Abbruch vor Stop und Start, beide Backups erhalten. |
| `Deploy.ps1 -Attempt 2` | 0 | Reales Deployment, P0-Ende und genau ein P1-Start. |
| `Audit-WindowGuards.ps1` | 0 | Vollständige gespeicherte native Guards einschließlich transitiver Owner-/Parentketten bestanden. |
| `PostDeployment.ps1` | 0 | Echte einzelne P1-Instanz, exakte Standarddateien, beide vollständigen Backups und Settings erhalten. |
| `Run-HelperChecks.ps1` | 0 | Fünf isolierte PowerShell-Aufrufe mit erwarteten Exits. |
| `Test-AcceptanceHelpers.ps1` im Prüfrunner | 0 | 101 Assertions mit guten und schlechten synthetischen Datenfixtures. |
| `Test-TrayRestart.ps1` vor echtem Nutzerklick | 2 erwartet | P1 ist noch Baseline. Kein vorgetäuschter erfolgreicher Tray-Neustart. |
| `Show-OverlaySession.ps1` am echten Log | 2 erwartet | Vorhandene alte Sitzung gehört Build 74acdb64-0cee-48c5-9037-311c89dda4aa, PID 72288, Capture 24. Keine R3-Abnahme. |
| Summaryhelfer bei fehlendem Log und fremder Fixturedatei | je 2 erwartet | Keine Live-Abnahme aus fehlenden oder synthetischen Daten. |
| `ProtectedIdentity.ps1 -Phase before` und `-Phase after` | je 0 | Alle elf Schutzvergleichsfelder unverändert. |

Die 101 Assertions prüfen einzelne und doppelte Prozesse, PID-/Pfad-/Creationtimefehler, echte CIM-Präzision, alte Builds und Prozesse, veraltete R3-Zeilen, markierte Results, Evidence-/Kontextfehler, falsche Phasen, Closed-Kontexte, Rechtsausrichtung, Clamps, Flip, Crop, unveränderte NativeFailure-Codes, mehrbyteiges UTF8, tatsächliches CRLF, fehlende oder defekte Zeilen und die Größenbegrenzung. Der erste Fixtureaufruf scheiterte ausschließlich an einer Variablenüberschattung im eigenen Testtreiber. Sein Befund bleibt in `helper-fixture-tests-attempt1.json`. Nach Korrektur ist die vollständige Suite grün. [helper-command-results.json](helper-command-results.json) enthält ausführbare Argumente, PIDs, Zeiten und Exits. [helper-fixture-tests.json](helper-fixture-tests.json) enthält jedes Assertionsergebnis. Fixtures sind keine realen Overlaybelege.

Die echte alte letzte Zeile hat 8282 JSON-Bytes und 8284 gespeicherte Bytes einschließlich CRLF. Diese historischen Werte gehören ausdrücklich **nicht** zum R3-Overlay. Ihr gespeicherter Zeilenhash ist 42D0156E0E648071A3136962368570E4596561DAE48F2697889DF576C081D0CE. Beleg ist `actual-old-overlay-line.stdout.log`.

## Unveränderte Bereiche und offene Abnahme

[protected-unchanged.json](protected-unchanged.json) belegt unveränderte 54 Quellen, Release, Index, stash@{0}, .gitignore, Settings, HKCU Run, Shortcut und den gesamten früheren final-verifier-Ordner. Der Snapshotordner wurde weder gelesen noch verändert. Produktquellen, Tool-Infrastruktur und Systemkonfiguration wurden nicht verändert. Es gab keine GUI-Eingaben, SendInput-, SendMessage- oder Callback-Fakes, keinen Commit, Push oder PR. Syntaxprüfung der Helfer und Zählung der sechs Anleitungsschritte bestehen. `git diff --check -- src tests docs/diagnostics/2026-10-29-toolbar-r3/user-acceptance` endet mit Exit 0.

Genau zwei Abnahmegruppen bleiben pending user acceptance.

1. Echter Tray-Klick auf Neu starten, Wechsel P1 zu einer neuen einzelnen P2-Instanz am Standardpfad, sichtbares einzelnes Tray-Icon und erhaltene Einstellungen.
2. Echtes Overlay mit Aufnahmehotkey, rechtsbündiger Toolbar, Mixed-DPI, Rand-Clamps, Flip, Glas-Crop, Ctrl+Shift+F12 am echten HWND, gruppiertem SnapshotRequested samt Identitätskette, realen Renderwerten und realer R3-Summarygröße. Textfeld- und Modifierkontrollen bleiben ergänzende unbeobachtete Kontrollen innerhalb dieser Bediengruppe. Ein riskanter Livefehler wurde nicht erzeugt.

Der spätere frische unabhängige Verifier bewertet diese Auslieferung unter `acceptance-scope-v2.md` und schreibt seine neue Matrix separat. Die normale Anleitung und beide Helfer sind lesbare, später commitbare Quellen. Erzeugte Logs, JSON-Belege und Settingsbackups gehören nicht in den Commit.

Model the Domain bestimmte die Datenformen für Prozessidentität, gespeicherte Zeile und Probeverknüpfung. Build the Lever führte zu ausführbaren Deployment- und Prüfskripten. Prove It Works bestimmte die echten Prozess-, Fenster-, Modul- und Dateiabfragen und die getrennte Kennzeichnung synthetischer Fixtures. Dispatch-Ledger. Sämtliche Arbeit in-thread auf codex/gpt-6.1-sol mit xhigh gemäß ausdrücklichem Workerauftrag, keine Delegation.
