# Integrationsmatrix

Die Matrix beschreibt diesen Integrationsauftrag. Ein bestandener Self-Test ist kein unabhängiges Review und kein nativer Fixture-Nachweis.

| Prüfpunkt | Ergebnis | Beleg und Grenze |
| --- | --- | --- |
| Alter HEAD und Merge-base | PASS | Beide `4a888a07fd5bd7ab8cbe9e8f0529ae6e39ea7750` in `pre-state.json`. |
| Neuer HEAD und lokales origin/dev | PASS | Beide `b44a54a279f267f6e4c2305e6cae462c992f0665`. Branch bleibt `dev`, Tracking bleibt `origin/master`. |
| Gesamtsicherung mit ungetrackten Dateien | PASS | Stash `2c16f5ca77ef12b9885f217b525eb44a0face0a9` bleibt erhalten. Originaler Index-Tree stimmt mit zweitem Stash-Elterncommit überein. |
| Staging-Aufteilung | Geändert und dokumentiert | Apply ohne `--index`. Alle Unterschiede der Indexeinträge stehen im Manifest. Kein `git add` und kein Commit. |
| Konflikte beim Stash-Apply | Keine | Exitcode 0 und leere Unmerged-Liste. Zwei spätere semantische Merge-Rekonstruktionen ebenfalls ohne Konflikte. |
| Parent-eigene TSV-Dateien | PASS | SHA-256 entspricht den Bytes vor dem Stash. Kein inhaltlicher Eintrag geändert. |
| Ursprüngliche Inhalte | PASS | 827 Pfade, davon neun autorisiert verändert. 805 unmittelbare Pre-Hashes und 22 gekennzeichnete Unicode-Ergänzungen. |
| Cause-fix-r2-Dateien | PASS | 23 von 28 bleiben bytegleich. Zwei semantische Zusammenführungen und drei gezielte lokale Anpassungen. |
| Historische Cause-fix-r2-Belege | PASS | Alle 17 im vorherigen Integrationsrecord genannten Evidenzhashes bleiben identisch. |
| Copy und Check | PASS im Offscreen-Test | Echte Klicks, identische Bildausgabe, unterschiedliche Rückkehrabsicht, SaveOnCopy und Fehlerfälle aus den Upstream-Overlay-Self-Checks. |
| Aktionsreihenfolge und Trenner | PASS im Offscreen-Test | Ocr, Trenner, Close, Pin, Save, Copy, Check aus dem tatsächlichen Buttonbaum. |
| Tastenkürzel und wiederaufgenommene Sitzung | PASS im Offscreen-Test | Upstream-Tests prüfen Enter, Strg+C, Doppelklick und nicht übernommene historische Rückkehrabsicht. |
| Reachability und Umbruch | PASS im Offscreen-Test | Upstream-Prüfung bei Breiten 800, 1024 und 1440 samt Fehlermeldung und Randpositionen. |
| Diagnose-Lifecycle und Summary-Schema | PASS | Bestehende vier Regressionen plus neue Prüfung für tatsächliche Geometrie, Schema 1 und terminales Closed. |
| Gemessene Geometrie | PASS | Neue Offscreen-Prüfung misst 1000 mal 54. Kein festes Sollmaß. Historische 1020 mal 54 sind keine Fixture-Vorgabe. |
| Isolierter Release-Build, Versuch 1 | FAIL, erhalten | Exitcode 1, 34 doppelte generierte Definitionen wegen mit erfasstem regulärem `obj`. Keine Self-Tests gestartet. |
| Compile-Dateiliste nach Buildkorrektur | PASS | 35 Quelldateien, null reguläre `bin`- oder `obj`-Dateien. |
| Isolierter Release-Build, Versuch 2 | PASS | Exitcode 0, null Warnungen und Fehler. Neue Ausgaben unter `verification`. |
| capture | PASS | Self-Test, Exitcode des Gesamtprozesses 0. |
| editor | PASS | Self-Test. |
| overlay | PASS | Enthält die neuen Copy-/Check-Tests und Bedienbarkeitsprüfungen. |
| toolbar-probe | PASS | Bestehende Diagnosechecks, vier Cause-fix-r2-Regressionen und neue Layout-/Summary-Prüfung. |
| openai | PASS | Bestehender isolierter Self-Test. |
| shell | PASS | Bestehender Self-Test. |
| settings | PASS | Bestehender isolierter Self-Test. |
| hotkey | PASS | Bestehender Self-Test. |
| ocr-result | PASS | Bestehender Self-Test. |
| tray | PASS | Bestehender Self-Test. |
| Fixture-Release-Kompilierung | PASS | Exitcode 0, null Warnungen und Fehler. `KairosAssembly` verweist auf die gerade gebaute DLL. |
| Fixture-Produkt-DLL-Identität | PASS | SHA-256 entspricht dem isolierten Produktbuild. |
| Neue Fixture-Aktionsassertionen zur Laufzeit | Nicht ausgeführt | Nur kompiliert. Native Fixture-Ausführung war nicht autorisiert. |
| Native Bildparität und echte Vordergrundrückkehr | Nicht ausgeführt | Keine native UI-Serie und kein Produkt-HWND. |
| Vorhandene Benutzerinstanz | PASS | PID 64188, Pfad und Startzeitpunkt bleiben gleich. |
| Eigene Build- und Testprozesse | PASS | Keine eigenen Prozesse verbleiben. |
| Finding A und historische Ursache | OPEN | Kein Performancepatch und kein Zurücksetzen des bisherigen Rundenbudgets. |
| Pfade mit Leerzeichen im konfigurierbaren Runner | OPEN P2 | Unterbrochener Kommentaraudit. In diesem Auftrag nicht behoben oder separat geprüft. |
| Unabhängiges Review und Verifier | Ausstehend beim Lead | Dieser Worker erhebt keinen unabhängigen Freigabeanspruch. |
| Unterbrochener Kommentar-Gate | Nicht bestanden | Kein neuer Kommentarreview in diesem Auftrag. |
