# Letzte Korrekturrunde für N1 und P2

## Ergebnis

N1 und P2 sind im zugewiesenen Worktree korrigiert und durch diesen Implementierungsworker geprüft. Der echte öffentliche Runner besteht mit einem Ausgabepfad mit Leerzeichen. Der isolierte Release-Build und die aktuelle Fixture-Kompilierung haben jeweils null Warnungen und null Fehler. Alle zehn Self-Test-Suiten bestehen. Das ist kein unabhängiger Verifier und keine Freigabe.

Finding A bleibt OPEN und PATCHSTOP. Diese Arbeit enthält keinen Performancefix. Die dritte und letzte Review-Fixrunde ist mit dieser Übergabe verbraucht. Architektur-, Familienreview- und Verifier-Gates bleiben bestehen. Es gibt keinen Commit, Push, PR, Issue, externen Chat oder Deploy.

## Quellen und Identität

Das einzige beschriebene Checkout ist `C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-22ac031f`, Branch `t3/fix-toolbar-pending-requests-runner-arguments`. Der Worker startete bei HEAD `b44a54a279f267f6e4c2305e6cae462c992f0665`. HEAD allein enthielt die Diagnosefunktion nicht.

Die tatsächliche Quelle ist der eingefrorene, schmutzige integrierte Root `C:/Users/Axel_desktop/.t3/projects/kapture` auf `dev`. HEAD und `origin/dev` sind `b44a54a279f267f6e4c2305e6cae462c992f0665`. Die ursprüngliche Merge-base bleibt `4a888a07fd5bd7ab8cbe9e8f0529ae6e39ea7750`. Der bestehende Stash `2c16f5ca77ef12b9885f217b525eb44a0face0a9` wurde ausschließlich gelesen.

[copy-manifest.json](copy-manifest.json) wurde vor jeder Produkt- oder Runneränderung geschrieben. Es enthält für 62 kopierte Dateien den ursprünglichen Quellhash, Kopierhash, Baselinehash und die Größe. Darunter sind alle 43 aktuellen Produktquellen und Ressourcen, alle fünf aktuellen Fixture-Dateien, die konfigurierbaren Runner und die benötigten Berichte. `bin` und `obj` wurden nicht kopiert. `global.json` stimmt bytegleich überein. Der vollständige Produktquellensatz stimmt mit `integration-manifest.json.buildSourceFiles` überein. Alte Worker- oder Basemanifest-Afterhashes wurden nicht als aktuelle Identität verwendet.

Die unveränderte Kopie unter [before](before) ist die Patchbasis. [final-manifest.json](final-manifest.json) enthält die exakten Vorher- und Nachherhashes aller 62 Dateien, alle 43 Produktidentitäten, die kanonischen Quellensatzhashes, Befehle, Exitcodes, Binäridentitäten und Sicherheitsprüfungen. Genau sechs kopierte Dateien unterscheiden sich. [fix.diff](fix.diff) ist relativ zum Repository und enthält außerdem die beiden neuen Argumentregressionshelfer. Sein `git apply --check` wird gegen die kopierte Baseline ausgeführt. Der zusätzliche Git-Diff gegen HEAD enthält die übernommene integrierte Funktion und ist deshalb nicht der Korrekturdiff dieser Runde.

Die finale Produkt-DLL hat SHA-256 `355C5985C5841210946B8DBBA3611CCBD724623C8BEA4FAC69D80B213480337F`. Die finale Fixture-DLL hat SHA-256 `2E2921C98CFDB905772276D64AB6B6B1560609A8419679D83157DD51470D2413`. Die Produkt-DLL im Fixture-Verzeichnis ist bytegleich zum finalen Produktbuild. SDK ist ausdrücklich `C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe`, Version `10.0.401`.

## N1

Die ausstehende Datenform ist genau ein nullable automatischer Gültigkeitsschlüssel `_pendingAutoProbeKey`. Der vorhandene Dispatcher bleibt alleiniger Besitzer. Während Preparing, Capturing und Rechecking ersetzt ein geänderter automatischer Schlüssel den Slot. Die Rückkehr zum ursprünglichen Schlüssel leert ihn. Bei Abschluss oder Invalidierung nach Idle wird der Slot zuerst geleert und der aktuelle Zustand frisch gelesen. Danach entscheidet die vorhandene automatische Planung einschließlich Deduplizierung und Sechs-Anfragen-Limit. Ohne vorgemerkte Änderung gibt es keine Wiederholung.

LostReady, manuelle Markierung, Close und Dispatcher-Shutdown verwerfen den Slot. Manuelle Sequenz und Priorität bleiben beim Mark. Generation, Frame-Anmeldung, Deadlines, Quellenverfügbarkeit, alte Unknown-Befunde und späte Ergebnisse bleiben in den bestehenden Pfaden. Klassifikation und Referenzerzeugung sind unverändert.

Sechs zusätzliche Regressionen behalten die bisherigen vier Lifecycle-Regressionen und die aktuelle Aktionslayoutprüfung bei. `PreparingLatestChange` prüft einen Werkzeugwechsel und mehrere Wechsel bis zum letzten Werkzeug. Im vorhandenen Referenzfactory-Seam führt ein kontrollierter Background-Schritt nach Dispatch und vor der Referenzrückgabe echte `HandleSessionKey`-Aufrufe aus. Der Test prüft dabei Preparing. Danach gibt es keine neue externe Trace-Anforderung. Nur die vorhandenen drei kontrollierten Composition-Zeitstempel treiben die vorgemerkte Anfrage weiter. Die alte Anfrage bleibt Unknown, eine einzige neue Aufnahme wird klassifiziert und die terminale Summary enthält Drawn. Das ist ein Offscreen-Lifecycle-Test mit injizierter Referenz und Aufnahme, kein positiver Produkt-HWND- oder nativer Pixelnachweis.

Weitere Fälle prüfen Close während Vorbereitung, manuelle Priorität samt erster konkreter markierter Missing-Meldung, die sechste veraltete automatische Anfrage ohne siebte Anfrage, manuelle Aufnahme nach dem Limit sowie Deadline mit mehreren Änderungen und später alter Missing-Fertigstellung. Hover und Fokus werden ohne Eingabe oder Fokusaufruf über den WPF-Cache simuliert. Die Tests prüfen den tatsächlich gelesenen WPF-Status und verhindern eine automatische Wiederholung allein durch diese Änderung.

Der alte Lifecycle ist in [n1-red/self-test/self-test.json](n1-red/self-test/self-test.json) mit Exit 1 erhalten. Der stabile Preparing-Wechsel, die Deadline-Fortsetzung und die Limitbeobachtung scheitern dort. Die neun übrigen Suiten bestehen. Dieser erste Teststand hatte eine Nullable-Warnung und einen später ersetzten Erscheinungstest. Der finale Build hat keine Warnungen.

Der erste korrigierte Produktlauf bestand die Kernfälle, scheiterte aber an der neuen Fokus-Simulation. Das Setzen der Read-only-DependencyProperty änderte den von WPF gelesenen Cache nicht. [attempt-01](attempt-01) erhält Ergebnis, Buildlog und Befehlsmanifest. Die anschließende Änderung betraf ausschließlich die Testsimulation. Der Produktpatch wurde zwischen diesem Versuch und dem finalen GREEN nicht verändert. Dies ist keine weitere Review-Fixrunde und kein Budgetreset.

## P2

Die drei Runner verwenden jetzt den kleinen gemeinsamen Helfer `Invoke-ToolbarProcess` in `verification-environment.ps1`. Er übergibt jedes Argument mit `ProcessStartInfo.ArgumentList`, übernimmt die Umgebung, startet ohne sichtbares Fenster und liest stdout und stderr gleichzeitig vor dem Warten. Nach Prozessende werden beide vollständigen Streams in die bisherigen Logs geschrieben. Die bestehenden ausführbaren Dateien, Arbeitsverzeichnisse, Argumentmetadaten, Zeitlimits und Exitcodes bleiben erhalten. PID, Startzeit und beendeter Zustand sind aufgezeichnet. Ein abgelaufenes Zeitlimit beendet den eigenen Prozessbaum und wartet auf dessen Ende.

Der unveränderte öffentliche Runner scheitert mit einem echten Produktausgabepfad mit Leerzeichen am MSBuild-Aufruf. [p2-red-public.json](p2-red-public.json) und [red public runner spaces/build.stdout.log](<red public runner spaces/build.stdout.log>) enthalten Exit 1 und `MSB1008`.

[test-runner-arguments.ps1](test-runner-arguments.ps1) liest die tatsächlichen Prozesskörper der beiden Runner sowie `Invoke-Recorded` aus dem Serienrunner als AST. Er führt diese Körper mit einem eigenen nichtinteraktiven argv-Echo-Prozess aus. Der Test schreibt keine nachgebildete Quotingfunktion und startet keinen nativen Fixture-Host. Alle drei alten Grenzen zerlegen dieselben Literalargumente. Die Regression endet RED mit Exit 1, obwohl die Echo-Kinder selbst Exit 0 liefern. Alle drei korrigierten Grenzen bestehen mit exakt gleichem Argumentinhalt und je 262144 vollständig gelesenen stdout- und stderr-Bytes. Leerargument, eingebettete Anführungszeichen, Backslashes, Unicode, Zeilenumbruch und Shellzeichen sind enthalten. [p2-red argument paths/results.json](<p2-red argument paths/results.json>) und [p2-green argument paths/results.json](<p2-green argument paths/results.json>) halten erwartete und tatsächliche Argumente, Prozessmetadaten und Quellhashes fest.

Die echte Produktkompilierung und die zehn Suiten liefen vollständig über `run-verification.ps1`. Der Fixture-Helper führt ausschließlich den unveränderten `pixel-build`-Auftrag durch den tatsächlichen Prozesskörper aus `run-screen-fixture.ps1` aus. Der native `pixel-run` und die Bildschirmserie wurden nicht ausgeführt. Die Fixture wurde gegen die gerade final gebaute DLL unter Pfaden mit Leerzeichen kompiliert. Der explizite `DefaultItemExcludes`-Ausschluss für reguläres `bin` und `obj` bleibt bytegleich erhalten.

## Reproduzierbare Befehle und Belege

Alle folgenden Befehle laufen vom Worker-Checkout. Die JSON-Manifeste enthalten die aufgelösten absoluten Argumentarrays, Umgebungen, PIDs und Exitcodes.

```powershell
pwsh -NoProfile -File docs/diagnostics/2026-10-22-toolbar-implementation/run-verification.ps1 -DotnetPath C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe -ExpectedHead b44a54a279f267f6e4c2305e6cae462c992f0665 -OutputDirectory "C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-22ac031f/docs/diagnostics/2026-10-22-toolbar-final-fix-r3/green product spaces"
pwsh -NoProfile -File docs/diagnostics/2026-10-22-toolbar-final-fix-r3/test-runner-arguments.ps1 -Phase green
pwsh -NoProfile -File docs/diagnostics/2026-10-22-toolbar-final-fix-r3/compile-fixture.ps1
pwsh -NoProfile -File docs/diagnostics/2026-10-22-toolbar-final-fix-r3/write-final-manifest.ps1
```

Der finale öffentliche Runner hat Exit 0. [green product spaces/baseline-run.json](<green product spaces/baseline-run.json>) und [green product spaces/self-test/self-test.json](<green product spaces/self-test/self-test.json>) enthalten den vollständigen Produktlauf. [fixture-compile.json](fixture-compile.json) hält Fixture-Kompilierung und DLL-Gleichheit fest. Die Übersicht steht in [MATRIX.md](MATRIX.md).

## Sicherheit und Blocker

Die Schreibpfade liegen ausschließlich unter `src`, `tests` und `docs/diagnostics` dieses Worktrees. Root-Branch, Root-Status, Root-Inhalte und Stash sind unverändert geprüft. [final-safety.json](final-safety.json) enthält die Prozessprüfung. Alle eigenen Prozesse sind beendet. Nur isolierte oder unterdrückte Sinks sowie Ausgaben und Caches unter den erlaubten Diagnosepfaden wurden verwendet. Es gab kein tatsächliches RegionOverlay-HWND, keine native Fixture oder Screenserie, keine Aktivierung, Fokussteuerung, Eingabe, Mauscapture oder Vordergrundwiederherstellung und keinen Zugriff auf Benutzerclipboard, Einstellungen, Saves, Installziele oder Live-/Original-/Snapshotlogs. Die bisherigen reinen Mapping- und Klassifikationschecks liefen innerhalb der isolierten Suiten.

A bleibt offen. Die aktuelle [Astra-Übergabe](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-a0aeca31/docs/diagnostics/2026-10-22-toolbar-diagnosis-astra/HANDOFF.md) und deren [FINDINGS.md](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-a0aeca31/docs/diagnostics/2026-10-22-toolbar-diagnosis-astra/FINDINGS.md) belegen, dass kleine RTB-Ziele die synchrone Arbeit am Quellbaum nicht begrenzen. Dieser Worker hat RTB, Gültigkeitsdefinition, Beobachterstruktur, Schwellen, Effekte und Sinks nicht umgebaut. Historische Fixture-Maxima werden nicht als Produktlatenz ausgegeben. Die historische Ursache bleibt wegen des fehlenden aufgezeichneten Fensters um 16:49 offen. Die nächste A-Stufe ist Opus im Hauptchat, kein Kindauftrag.

Der unabhängige Opus-Familienreview lief nicht. Die bekannte Providersperre gilt bis 24.10.2026 um 03:00 Europe/Berlin. Die eigenen Tests sind kein Familienpanel. Ein frischer unabhängiger Verifier am anschließend integrierten identischen Stand bleibt erforderlich. Native Präsentation, echte Produkt-HWND-Abbildung, Vordergrundrückkehr und reale Sink-Latenz sind hier nicht neu bewiesen.

## Nächster Schritt

Der Lead kann ausschließlich diesen N1/P2-Diff gegen die eingefrorene integrierte Basis übernehmen und danach die unabhängigen Review- und Verifier-Gates organisieren. Die dritte Review-Fixrunde ist verbraucht. A benötigt die Entscheidung von Opus im Hauptchat innerhalb des bestehenden PATCHSTOP. Es gibt keine Aussage zu Merge-, Commit- oder Releasebereitschaft.

Model the Domain führte zum einzelnen Latest-only-Schlüssel im bestehenden Besitzer. Test Behavior, Not Implementation führte zu Capture- und terminalen Summary-Assertionen sowie echten Prozessargumenten. Prove It Works führte zum öffentlichen Produktlauf und zur Fixture-Kompilierung gegen dessen finale DLL.

Dispatchledger. Alle Schritte liefen in-thread als beauftragter Implementierungsworker auf `codex/gpt-6.1-sol`, `reasoningEffort=xhigh`. Der Auftrag verbot Delegation und Panels. Es wurden keine Kindaufträge gestartet. Zeitbasis ist Europe/Berlin, am 22.10.2026 CEST. Maschinenmanifeste verwenden UTC und ergänzen die lokale Abschlusszeit.
