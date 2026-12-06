# Prüfmatrix für N1 und P2

Die Ergebnisse stammen vom Implementierungsworker. Sie ersetzen keinen unabhängigen Review oder Verifier. Exakte Prozessargumente, Umgebungen, Exitcodes und Hashes stehen in `final-manifest.json` und den verlinkten Laufmanifesten.

| Kriterium | Befehl | Exitcode | Ergebnis und Beleg |
| --- | --- | --- | --- |
| Aktuelle integrierte Quelle vor Änderung | Kopieren und SHA-256-Vergleich aller 62 Dateien | 0 | PASS. `copy-manifest.json`, alle 43 Produktdateien entsprechen der aktuellen Origin-Integration. |
| Root und Stash unverändert | Hashvergleich, `git status`, `rev-parse`, `stash list` im Manifesthelper | 0 | PASS. Vollständige Vorher-/Nachheridentitäten in `final-manifest.json`. |
| N1 auf altem Lifecycle | Öffentlicher `run-verification.ps1`, Output `n1-red` | 1 | Erwartetes RED. Preparing-Fortsetzung, Deadline-Fortsetzung und Limitbeobachtung scheitern. `n1-red/self-test/self-test.json`. Build hatte eine später behobene Test-Nullable-Warnung. |
| Erster korrigierter Versuch | Öffentlicher Runner mit Leerzeichen | 1 | Erhalten. N1-Kernfälle bestehen, neue Fokus-Simulation war unwirksam. `attempt-01`. Ausschließlich Tests danach korrigiert. |
| Finaler isolierter Release-Build | Öffentlicher `run-verification.ps1`, Output `green product spaces` | 0 | PASS. Null Warnungen und Fehler. `green product spaces/build.stdout.log`, `baseline-run.json`. |
| capture | Derselbe öffentliche Self-Test-Prozess | 0 | PASS. `green product spaces/self-test/self-test.json`. |
| editor | Derselbe öffentliche Self-Test-Prozess | 0 | PASS. |
| overlay | Derselbe öffentliche Self-Test-Prozess | 0 | PASS. Integrierte Copy-/Check-Rückkehrabsicht und bisherige Upstream-Tests bleiben enthalten. |
| toolbar-probe | Derselbe öffentliche Self-Test-Prozess | 0 | PASS. Vier bisherige Lifecycle-Regressionen und aktuelle Aktionslayoutprüfung bleiben erhalten. |
| Preparing, ein stabiler Werkzeugwechsel | `PreparingLatestChange` innerhalb toolbar-probe | 0 | PASS. Alte Anfrage Unknown, keine weitere externe Trace-Anforderung, neue gültig klassifizierte Aufnahme und terminale Drawn-Summary. Injizierte Referenz und Aufnahme, kein natives Produkt-HWND. |
| Preparing, mehrere Werkzeugwechsel | Zweiter Fall von `PreparingLatestChange` | 0 | PASS. Nur letzter Zustand aufgenommen, keine weitere automatische Schleife. |
| Close und späte Vorbereitung | `PreparingClose` | 0 | PASS. Kein Capture, kein verbleibender Timer oder Frame-Beobachter, terminales Closed. |
| Manuelle Priorität und Sequenz | `PreparingManualPriority` | 0 | PASS. Ein markierter Capture, eigene Mark-Sequenz, erster konkreter markierter Missing-Befund. |
| Sechs automatische Anfragen | `PendingRequestLimit` | 0 | PASS. Veraltete sechste Anfrage erlaubt keine siebte. Unterdrückung genau einmal. Manuelle Anfrage bleibt möglich. |
| Deadline und später alter Capture | `PendingDeadline` | 0 | PASS. Geänderter letzter Zustand wird nachgeholt. Alte Missing-Fertigstellung verdrängt neue Drawn-Summary nicht. |
| Hover und Fokus | `HoverAndFocusDoNotRetry` | 0 | PASS. Offscreen-Cache-Simulation wird am gelesenen WPF-Status geprüft. Keine automatische Wiederholung allein durch Hover oder Fokus. |
| openai | Derselbe öffentliche Self-Test-Prozess | 0 | PASS. Isolierte Offline-Suite. |
| shell | Derselbe öffentliche Self-Test-Prozess | 0 | PASS. |
| settings | Derselbe öffentliche Self-Test-Prozess | 0 | PASS. Isolierte Suite. |
| hotkey | Derselbe öffentliche Self-Test-Prozess | 0 | PASS. Keine native Eingabe oder globale Hotkey-Betätigung. |
| ocr-result | Derselbe öffentliche Self-Test-Prozess | 0 | PASS. |
| tray | Derselbe öffentliche Self-Test-Prozess | 0 | PASS. Keine echte Tray-Interaktion. |
| P2 öffentlicher alter Runner mit Leerzeichen | `run-verification.ps1`, Output `red public runner spaces` | 1 | Erwartetes RED. Echtes MSBuild `MSB1008`. `p2-red-public.json` und zugehöriges Buildlog. |
| P2 alle drei alten Argumentgrenzen | `test-runner-arguments.ps1 -Phase red` | 1 | Erwartetes RED. Echo-Prozesse enden jeweils 0, Argumentarrays sind zerlegt. `p2-red argument paths/results.json`. |
| P2 alle drei korrigierten Argumentgrenzen | `test-runner-arguments.ps1 -Phase green` | 0 | PASS. Echte Runnerkörper, Literalargumente unverändert, geerbte Umgebung und je 256 KiB stdout/stderr vollständig. `p2-green argument paths/results.json`. |
| P2 echter öffentlicher Produktlauf mit Leerzeichen | Vollständiger öffentlicher Runner aus HANDOFF | 0 | PASS. Build und alle zehn Suiten liefen ohne Ersatz eines Produktkommandos. |
| Aktuelle Fixture gegen finale Produkt-DLL mit Leerzeichen | `compile-fixture.ps1` durch tatsächlichen `pixel-build`-Prozesskörper | 0 | PASS. Null Warnungen und Fehler. `fixture-compile.json`. Produkt-DLL im Fixture-Verzeichnis bytegleich. |
| Expliziter regulärer bin-/obj-Ausschluss | SHA-256 der unveränderten `KairosCapture.csproj` | 0 | PASS. Bestandteil der vollständigen Quellidentität. |
| Repository-relativer Korrekturdiff | `git apply --check --directory=docs/diagnostics/2026-10-22-toolbar-final-fix-r3/before .../fix.diff` | 0 | PASS. Gegen kopierte aktuelle integrierte Basis, nicht gegen HEAD allein. |
| Eigene Prozesse beendet | Prozessscan und direkte Prüfung der aufgezeichneten finalen PIDs | 0 | PASS. `final-safety.json` und `final-manifest.json`. |
| Native Fixture, Screenserie, Produkt-HWND und Vordergrundrückkehr | Nicht ausgeführt | n/a | NICHT GEPRÜFT. Keine neue native Präsentationsbehauptung. |
| Finding A und historische Ursache | Kein Patch und keine neue Performancemessung | n/a | OPEN und PATCHSTOP. Nächste A-Stufe Opus im Hauptchat. |
| Unabhängiger Opus-Familienreview | Nicht ausgeführt, bekanntes Wochenlimit | n/a | BLOCKED bis tatsächlich neu geprüft. Reset 24.10.2026 03:00 Europe/Berlin. |
| Frischer unabhängiger Verifier | Nicht in diesem Workerauftrag | n/a | AUSSTEHEND beim Lead am identischen integrierten Stand. |
| Budget und Veröffentlichungen | Dritte finale Review-Fixrunde | n/a | 3 von MAX 3 verbraucht. Kein Reset, kein Commit, Push, PR, Issue, externer Chat oder Deploy. |
