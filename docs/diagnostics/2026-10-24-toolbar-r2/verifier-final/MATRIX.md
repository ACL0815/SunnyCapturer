# Unabhängiger Endnachweis der Toolbar-Diagnose, Runde 2

Gesamturteil **BLOCKED** für den autorisierten lokalen Commit. Der einmalige frische native Fixturelauf endet vor Aufnahme und Klassifikation mit Exitcode 1. Alle anderen erforderlichen Prüfungen bestehen. Die bekannten P2/P3 bleiben auf ausdrückliche Anweisung ungefixt. Gate A ist nach bestandenem OFF-Nachweis eine akzeptierte Einschränkung. Der vollständige Opus-Review ist abgeschlossen. Beide Punkte sind keine offenen Blocker dieses Endlaufs.

Verifier ist `codex/gpt-6.1-sol`, xhigh, ohne Delegation oder Implementierungsänderung. Geprüft wurde der geteilte schmutzige Stand auf `dev`, HEAD `b44a54a279f267f6e4c2305e6cae462c992f0665`. Die abgebrochene Evidenz unter `2026-10-24-toolbar-r2/verifier` ist kein Endurteil. Die vorherige Matrix ist unter `verifier-final/matrix-before-r2.md` erhalten.

Alle Befehlskennungen sind in [COMMANDS.md](2026-10-24-toolbar-r2/verifier-final/COMMANDS.md) als genaue PowerShell-Aufrufe ausgeschrieben. Arbeitsverzeichnis ist `C:/Users/Axel_desktop/.t3/projects/kapture`. Die dort verlinkten JSON-Manifeste enthalten die tatsächlich gestarteten ausführbaren Dateien, Argumentarrays, Umgebung, Prozessidentitäten und Exits. [summary.json](2026-10-24-toolbar-r2/verifier-final/summary.json) enthält das aggregierte Urteil.

Kriterium | Befehl | Exitcode | Ergebnis + Belegpfad
--- | --- | --- | ---
24-Dateien-Scope, gesamter aktueller HEAD-Diff und volle Dateien | S1 und vollständige Quelllektüre | 0 | PASS. 17 Produkt-/Testdateien, sieben aktive PS1, tatsächlich +2817/-20. [scope-check.json](2026-10-24-toolbar-r2/verifier-final/scope-check.json), [Quellbewertung](2026-10-24-toolbar-r2/verifier-final/source-audit.md).
Einziger Unterschied zum Opus-Quellstand | S1, exakter Ganzdateivergleich nach Einzeilenersetzung | 0 | PASS. Nur App.xaml.cs unterscheidet sich. Aktueller SHA256 E6A4886332961A2FE1DFC64BDDDB75730F1FDC39EB0ABE437BB68B44A41E9622. Kein Signaturwechsel. Die anderen 23 Identitäten stimmen. [scope-check.json](2026-10-24-toolbar-r2/verifier-final/scope-check.json).
Aktuelle Patchidentität | S1, git diff HEAD --binary über die 24 expliziten Pfade | 0 | PASS. SHA256 4B45927344310D9A5D03883AFBA844A7D547A8190421D7A6DA75007E0465D82A. [Tatsächlicher Patch](2026-10-24-toolbar-r2/verifier-final/scope-canonical.diff).
Frischer tatsächlicher Release-Build im Pfad mit Leerzeichen | B1 | 0 | PASS. SDK 10.0.401, null Warnungen und Fehler. Drei reale Kindbefehle vorhanden, kein alter Build verwendet. [baseline-run.json](<2026-10-24-toolbar-r2/verifier-final/build spaces/baseline-run.json>), [Buildausgabe](<2026-10-24-toolbar-r2/verifier-final/build spaces/build.stdout.log>).
Self-Test capture | B1, frischer KairosCapture.exe --self-test | 0 | PASS. [Zehn-Suiten-Beleg](<2026-10-24-toolbar-r2/verifier-final/build spaces/self-test/self-test.json>).
Self-Test editor | B1 | 0 | PASS. Derselbe [Zehn-Suiten-Beleg](<2026-10-24-toolbar-r2/verifier-final/build spaces/self-test/self-test.json>).
Self-Test overlay | B1 | 0 | PASS. Reale Controls, Copy/Check, Fehler und Resume im isolierten Diagnosestart. [Suitebeleg](<2026-10-24-toolbar-r2/verifier-final/build spaces/self-test/self-test.json>).
Self-Test toolbar-probe | B1 | 0 | PASS. Klassifikation mit injizierten Daten, Missing-/Mark-Retention, Vorbereitung, Pending, Deadline, Close und spätes Ergebnis. [Suitebeleg](<2026-10-24-toolbar-r2/verifier-final/build spaces/self-test/self-test.json>).
Self-Test openai | B1 | 0 | PASS, Offlineprüfung. [Suitebeleg](<2026-10-24-toolbar-r2/verifier-final/build spaces/self-test/self-test.json>).
Self-Test shell | B1 | 0 | PASS. [Suitebeleg](<2026-10-24-toolbar-r2/verifier-final/build spaces/self-test/self-test.json>).
Self-Test settings | B1 | 0 | PASS, isolierte Testdateien. [Suitebeleg](<2026-10-24-toolbar-r2/verifier-final/build spaces/self-test/self-test.json>).
Self-Test hotkey | B1 | 0 | PASS, keine globale Eingabe. [Suitebeleg](<2026-10-24-toolbar-r2/verifier-final/build spaces/self-test/self-test.json>).
Self-Test ocr-result | B1 | 0 | PASS. [Suitebeleg](<2026-10-24-toolbar-r2/verifier-final/build spaces/self-test/self-test.json>).
Self-Test tray | B1 | 0 | PASS, keine Benutzer-Trayinteraktion. [Suitebeleg](<2026-10-24-toolbar-r2/verifier-final/build spaces/self-test/self-test.json>).
OFF NeverReady | O1, eigener separater Prozess | 0 | PASS, 122 Assertions. Keine Diagnoseeffekte oder diagnostischen Posts. [off-never-ready.json](2026-10-24-toolbar-r2/verifier-final/off-never-ready.json).
OFF Ready, Werkzeuge, Layout, F12 und drei verschiedene Frames | O1 | 0 | PASS, 503 Assertions. Referenz-, Capture-, Native-, Trace- und Session-Hooks bleiben bei null. Kein Timer, Request oder Rendering-Abo. [off-close.json](2026-10-24-toolbar-r2/verifier-final/off-close.json).
OFF Close während Geste | O1 | 0 | PASS, 528 Assertions. Bestehender Anomalielog separat erkannt. Keine neuen Diagnoseeffekte. [off-close-dragging.json](2026-10-24-toolbar-r2/verifier-final/off-close-dragging.json).
OFF tatsächlicher Dispatcher-Shutdown bei offenem unshown Overlay | O1 | 0 | PASS, 504 Assertions. Queueidentität, Abos und ausstehende Diagnosearbeit bleiben unverändert. [off-shutdown.json](2026-10-24-toolbar-r2/verifier-final/off-shutdown.json).
ON-Kontrolle der beobachteten Effekte | O1 | 0 | PASS, 40 Assertions. Zwei Referenzaufrufe, ein Capture, eine Summary und 23 diagnostische Posts erkannt. [on-control.json](2026-10-24-toolbar-r2/verifier-final/on-control.json).
ON Dispatcher-Shutdown mit aktivem Timer | O1 | 0 | PASS, 44 Assertions. Timer und Rendering-Wait lösen sich. 25 diagnostische Posts und genau eine Summary. [on-shutdown.json](2026-10-24-toolbar-r2/verifier-final/on-shutdown.json).
OnExit, tatsächliche nie benutzte CompletedTask-Queue bei fremd gehaltenem Queue-Lock | E0 und E1 | 0 | PASS. OnExit kehrt zurück, während der Holder den Lock hält. Kein Watchdogablauf. [completed-never-used.json](2026-10-24-toolbar-r2/verifier-final/green/completed-never-used.json).
OnExit, explizit abgeschlossene Queue bei fremd gehaltenem Lock | E1 | 0 | PASS. Lock wird umgangen, Taskidentität bleibt erhalten. [completed-used.json](2026-10-24-toolbar-r2/verifier-final/green/completed-used.json).
OnExit, akzeptierter Write wird während des Drains abgeschlossen | E1 | 0 | PASS. Tatsächliche Queue und synthetischer Sink. Abschluss vor Rückkehr, pending=0. [pending-completes.json](2026-10-24-toolbar-r2/verifier-final/green/pending-completes.json).
OnExit, weiterhin blockierter akzeptierter Write | E1 | 0 | PASS. Begrenzter Drain kehrt vor Sinkfreigabe zurück. Danach Write abgeschlossen. Keine Latenzmessung. [pending-bounded.json](2026-10-24-toolbar-r2/verifier-final/green/pending-bounded.json).
Tatsächliche physische Sessionzeile, Duplicate-Close, Schema, LastReady und Identität | T1 | 0 | PASS. Genau eine physische Zeile und ein Sinkaufruf. [result.json](2026-10-24-toolbar-r2/verifier-final/targeted-result/result.json), [Sessiondatei](2026-10-24-toolbar-r2/verifier-final/targeted-result/session-on/overlay-sessions.log).
OFF ohne Sessiondatei und Präferenzbindung pro Overlay | T1 | 0 | PASS. Keine OFF-Datei oder SummaryTask. Änderung des Settings-Objekts ändert die bestehende Sitzung nicht. [Gezielter Beleg](2026-10-24-toolbar-r2/verifier-final/targeted-result/result.json).
Copy und Check bei OFF und ON mit Fehler und Wiederholung | T1, reale Button-Events und injizierte Ausgabesinks | 0 | PASS. Fehler lässt Crop offen, erfolgreicher Retry kopiert die bekannten 320x200-Pixel und schließt. Nur Check publiziert Rückkehrabsicht. Keine echte Zwischenablage oder Vordergrundaktion. [Gezielter Beleg](2026-10-24-toolbar-r2/verifier-final/targeted-result/result.json).
Begrenzte Sessionqueue, Reihenfolge, Overflow, Suppression und Recovery | T1 | 0 | PASS. 64 akzeptierte Writes in Reihenfolge, 65. Failed/8 ohne Sink, Drain begrenzt, Folgewrite nach Exception erfolgreich. [Gezielter Beleg](2026-10-24-toolbar-r2/verifier-final/targeted-result/result.json).
Unabhängige Session- und Verbose-Rotation | T1 | 0 | PASS. Vier parsebare Segmente, Session bis 1 MiB und Verbose bis 8 MiB. Verbose-Rotation erhält Sessionseed. Mehrzeilige und zu große Rows ändern bestehende Evidenz nicht. [Rotation](2026-10-24-toolbar-r2/verifier-final/targeted-result/rotation), [Zählwerte](2026-10-24-toolbar-r2/verifier-final/targeted-result/result.json).
Privacy mit privatem Titel, Annotation und Exception-Sentinel | T1 und B1 | 0 | PASS im ausgeübten Schema. Sentinel fehlt in Summary und Trace. Verbotene Properties fehlen. Alle 382 gezielten Assertions bestehen. [Gezielter Beleg](2026-10-24-toolbar-r2/verifier-final/targeted-result/result.json).
Drei Argumentgrenzen mit Literalzeichen und Leerzeichen | R1 | 0 | PASS. Exakt drei Ergebnisse, alle Argumente byteinhaltlich gleich, pro Kind 262144 stdout- und stderr-Bytes. [Runner-Summary](2026-10-24-toolbar-r2/verifier-final/runner-probes/summary.json), [Detailergebnisse](<2026-10-24-toolbar-r2/verifier-final/p2-green argument paths/results.json>).
Bekannter P2-1 mit kontrolliert ungültigem Buildziel | R1, Evidencekopie des aktuellen Runners | Wrapper 0, Kind 1 | Erwarteter Defekt bestätigt und bewusst offen. Ein Kindrecord mit Exit 1, fixture-compile.json fehlt. Erfolg wird nicht aus Wrapperexit abgeleitet. [Runner-Summary](2026-10-24-toolbar-r2/verifier-final/runner-probes/summary.json), [Kindmanifest](<2026-10-24-toolbar-r2/verifier-final/negative compile spaces/fixture/commands.json>).
Bekannter P2-2 mit kontrolliert falscher vererbter Umgebung | R1, Evidencekopie des aktuellen Runners | Wrapper 0, Kind 7 | Erwarteter Defekt bestätigt und bewusst offen. Keine Ergebnisdatei, tatsächliche Ergebnisanzahl null, spätere Fälle fehlen. [Runner-Summary](2026-10-24-toolbar-r2/verifier-final/runner-probes/summary.json), [Kindexit in Runnerausgabe](2026-10-24-toolbar-r2/verifier-final/runner-probes/argv-negative.stdout.log).
Fixturekompilierung gegen eigene frische DLL | N1 | 0 | PASS. Geladene Produkt-DLL bytegleich. Keine Performance-Schleifen ausgeführt. [Native-Kommandos](<2026-10-24-toolbar-r2/verifier-final/native build spaces/commands.json>), [Quelladaption](2026-10-24-toolbar-r2/verifier-final/functional-fixture/adaptation.json).
Einmaliger sicherer nativer Funktionslauf | N1 | 1 | BLOCKED vor Capture/Klassifikation. Reference layout is not valid. X=48, Breite=1000.0000000000018 ergibt gerundetes Right=1049 bei Desktop-Right=1048, Host-DPI=144. Kein zweiter Lauf. [Tatsächliches Ergebnis](2026-10-24-toolbar-r2/verifier-final/native-result/result.json).
Frische sichere Native-Befunde Drawn, Missing mit zwei Kontrollen, Ambiguous und Occluded/Unknown | N1 | Nicht erreicht | UNTESTED in diesem Endlauf. Ältere erfolgreiche Fixtureläufe ersetzen diesen fehlgeschlagenen frischen Nachweis nicht. Kein Nachweis eines Produktfehlers. [Abbruch](2026-10-24-toolbar-r2/verifier-final/native-result/result.json).
Vollständiger unabhängiger Opus-Review | Direkte Lektüre des abgeschlossenen Reviews und T3-Metadaten | Abgeschlossen | PASS als erforderlicher Review vor dem Einzeilenpatch. Keine P0/P1, zwei P2 und neun P3 bewusst offen. T3 bestätigt claudeAgent/claude-opus-5-5, high, fastMode=false. [Review](2026-10-24-toolbar-r2/opus-review.md), [Orchestrierung](2026-10-24-toolbar-r2/opus-orchestration.json). Der Guard ist unabhängig mit S1/E1 geprüft.
Frischer Quell- und Binärbezug | A1, Hashvergleich aller geladenen Produktkopien | 0 | PASS. Eigene DLL D3CDABD63C430AB5D5A9FEEFF4200BBA6C4C0429331E71696144229F3BA9958E, MVID 170ad169-fb48-4f2d-a750-f55a1b37c6ce. [summary.json](2026-10-24-toolbar-r2/verifier-final/summary.json).
196 geschützte Dateien, Installation, Benutzerkonfiguration und Benutzerlogs | I1 und I2 | 0 | PASS. Hashes, UTC-Schreibinstanzen und Pfadinventar gleich. Live-Logs nur gehasht, Inhalt nicht gelesen. [Erhaltung](2026-10-24-toolbar-r2/verifier-final/preservation.json), [Eingang](2026-10-24-toolbar-r2/verifier-final/entry.json), [Abschluss](2026-10-24-toolbar-r2/verifier-final/exit.json).
PID 64188, Startzeit und Installationspfad | I1/I2 und N1-Prozessguard | 0 | PASS. Unverändert seit 2026-10-21T15:31:22.6098923Z. Native Fixture meldet unveränderten Vordergrund am Ende. Kein Verifier-Artefaktprozess verbleibt. [Erhaltung](2026-10-24-toolbar-r2/verifier-final/preservation.json), [Native-Prozessbeleg](2026-10-24-toolbar-r2/verifier-final/native-result/result.json).
Branch, HEAD, Index und Stash | I1 und I2 | 0 | PASS. Index vor/nach 1BF8A9CF04C95414086E8BB38B95F164E5DEB5626549C3EF0549752349ADB76D. Stash 2c16f5ca77ef12b9885f217b525eb44a0face0a9 bleibt. Frühere autorisierte Unstage-Aktion ist kein Produktfehler. [Erhaltung](2026-10-24-toolbar-r2/verifier-final/preservation.json), [Einordnung der früheren Aktion](2026-10-24-toolbar-r2/index-change-note.md).
Gesamte src-Identität am Anfang und Ende | I1 und I2 | 0 | PASS. AB84B33A8EC701AD026388AAB8B7CA441BA011DA881421DD6B5C52A99EB749C0 auf beiden Seiten. Komponentenhashes und Algorithmus in [summary.json](2026-10-24-toolbar-r2/verifier-final/summary.json).
Gate A unter der autorisierten OFF-Bedingung | O1, E1, Quelllektüre | 0 | PASS WITH ACCEPTED LIMITATION. Exakter Text 'Diagnosemodus kann nach Ready einmalig etwa 40 ms UI-Arbeit verursachen'. Keine Gesamtgrenze für Eingabelatenz. Keine neue Performancemessung und kein Performancepatch.
Positives echtes RegionOverlay-HWND-Mapping und erfolgreiche Publikation | Nicht ausgeführt | Nicht ausgeführt | UNTESTED, akzeptierte bestehende Grenze. Kein Produkt-Overlay-HWND gezeigt oder aktiviert.
Native Hardware-Mixed-DPI-Übergänge und HDR | Nicht ausgeführt | Nicht ausgeführt | UNTESTED, akzeptierte bestehende Grenze. Synthetische Geometrieprüfungen ersetzen keine Hardwareausführung.
Historische Fehlerursache und visuelle Sessionlabels | Keine neue historische Untersuchung | Nicht ausgeführt | UNTESTED. Ursache bleibt offen. Aktuelle Quell- und Komponententests liefern keine historischen Pixelbelege.
Reale Eingabelatenz und tatsächliche Vordergrundrückkehr | Nicht ausgeführt | Nicht ausgeführt | UNTESTED, akzeptierte bestehende Grenze. Copy/Check prüfen nur die Rückkehrabsicht mit injizierten Sinks.
Summary-Reihenfolge bei echtem Application.Shutdown mit offenem Produktfenster | Nicht ausgeführt | Nicht ausgeführt | UNTESTED. Dispatcher-Shutdown und App.OnExit sind separat geprüft, kein echter sichtbarer Gesamtprozess.

Die Einzelidentitäten der 24 Pfade und die Prüfung sämtlicher betroffener Verträge stehen in [scope-check.json](2026-10-24-toolbar-r2/verifier-final/scope-check.json) und [source-audit.md](2026-10-24-toolbar-r2/verifier-final/source-audit.md). Die folgende Tabelle wird direkt aus dem aktuellen Numstat erzeugt. Neue Harnesses und generierte Rundenskripte bleiben lokale, ungetrackte Evidenz.

Datei | Hinzugefügt | Entfernt
--- | ---: | ---:
| `docs/diagnostics/2026-10-22-toolbar-causal-fix-r2/run-series.ps1` | 82 | 0 |
| `docs/diagnostics/2026-10-22-toolbar-final-fix-r3/argv-echo.ps1` | 6 | 0 |
| `docs/diagnostics/2026-10-22-toolbar-final-fix-r3/compile-fixture.ps1` | 29 | 0 |
| `docs/diagnostics/2026-10-22-toolbar-final-fix-r3/test-runner-arguments.ps1` | 49 | 0 |
| `docs/diagnostics/2026-10-22-toolbar-implementation/run-screen-fixture.ps1` | 51 | 0 |
| `docs/diagnostics/2026-10-22-toolbar-implementation/run-verification.ps1` | 80 | 0 |
| `docs/diagnostics/2026-10-22-toolbar-implementation/verification-environment.ps1` | 80 | 0 |
| `src/KairosCapture/App.OverlayDiagnostics.cs` | 58 | 4 |
| `src/KairosCapture/App.xaml.cs` | 1 | 0 |
| `src/KairosCapture/AppDiagnostics.cs` | 1 | 0 |
| `src/KairosCapture/Capture/OverlaySelfChecks.cs` | 1 | 0 |
| `src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs` | 30 | 2 |
| `src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs` | 426 | 0 |
| `src/KairosCapture/Capture/RegionOverlay.cs` | 25 | 14 |
| `src/KairosCapture/Capture/ToolbarProbeReference.cs` | 177 | 0 |
| `src/KairosCapture/Capture/ToolbarProbeRegressionChecks.cs` | 329 | 0 |
| `src/KairosCapture/Capture/ToolbarProbeSelfChecks.cs` | 281 | 0 |
| `src/KairosCapture/Capture/ToolbarScreenProbe.cs` | 271 | 0 |
| `src/KairosCapture/KairosCapture.csproj` | 2 | 0 |
| `tests/ToolbarProbeFixture/CompleteCallbackMeasurement.cs` | 161 | 0 |
| `tests/ToolbarProbeFixture/FullReferenceBaseline.cs` | 86 | 0 |
| `tests/ToolbarProbeFixture/Program.cs` | 394 | 0 |
| `tests/ToolbarProbeFixture/Round1Reference.cs` | 176 | 0 |
| `tests/ToolbarProbeFixture/ToolbarProbeFixture.csproj` | 21 | 0 |
