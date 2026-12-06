Ich habe den Gesamtdiff R1 geprüft. Der Patch-Hash stimmt mit `7CB2530B…4847B` überein. Ich habe alle 16 Dateien gelesen, außerdem die Caller und Callees in `App`, `MainWindow`, `TrayMenu`, `ToolbarDiagnostics`, `ToolbarScreenProbe` und `App.OverlayDiagnostics` sowie design-decision.md, design-judgment.md, REPORT.md, comments.md, decisions.tsv, INTEGRATION.md und missing-r3.md. Ich habe nichts geändert und nichts delegiert.

Ich habe keinen Critical-Befund. Es gibt zwei Warnings und drei Nits.

## Findings

### 1. [warning] Die Sitzungszusammenfassung ist 15,7-mal größer, deshalb bleiben im Log nur noch wenige Sitzungen erhalten
**Location**: `RegionOverlay.ToolbarDiagnostics.cs:337-351` (`PublishToolbarResult`), `:440` (`WriteProbeResult` → `evidence`), `RegionOverlay.ProbeEvidence.cs:28-31`, `ToolbarProbeSelfChecks.cs:205`
**Finding**: Jede `ProbeEvidence` enthält zwei vollständige `OverlaySnapshot`. Dasselbe Evidence-Objekt wird in mehrere Slots geschrieben und dort jeweils vollständig erneut serialisiert. Betroffen sind `lastProbe`, `firstDrawn`, `firstNonDrawn`, `firstMissing`, `firstMarked*` und das Mark-`result`.
**Evidence**: Im selben Lifecycle-Test meldet die Baseline `Toolbar summary characters=10397`, der Patch `163403` bzw. `163415`. Die Rotation in `App.OverlayDiagnostics.cs:104` hält nur ein Segment von 1 MiB plus `.previous`. Damit sinkt die Retention von etwa 200 auf etwa 12 solcher Sitzungen. Der historische Snapshot umfasste 24 Sitzungen, die Missing-Fälle lagen bei Capture 19 und 24. Mit dem neuen Format wären diese Belege nach wenigen weiteren Captures bereits wegrotiert. Der Test hat diese Verschlechterung nicht verhindert, sondern seine Schranke angepasst: von `< 16384` auf `< OverlaySessionLogLimit / 2`, also 512 KiB.
**Suggestion**: Jede Evidence pro Generation nur einmal serialisieren, etwa als `evidence: [{generation,…}]`, und aus den Slots nur per `generation` referenzieren. Alternativ die vollen Kontexte nur bei non-drawn- und first-Slots behalten. Die Testschranke sollte sich am Retention-Ziel orientieren, also an N Sitzungen pro Segment.
**Betroffene Abnahme**: „finite probegebundene Diagnose“ und die Retention am echten F12- bzw. Missing-Fall.

### 2. [warning] Ein gescheiterter Neustart ist im Child komplett unsichtbar, im Parent praktisch unsichtbar
**Location**: `App.xaml.cs:29-33`, `AppRestart.cs:36-47`, `MainWindow.xaml.cs:391-398`
**Finding**: Bei `TimedOut` und `InvalidArguments` endet das Child mit `Shutdown(2)` und schreibt keinen Logeintrag. Geloggt wird nur bei `Failed` im Exception-Pfad. Zu diesem Zeitpunkt ist der Parent bereits beendet. Das Ergebnis ist: keine Instanz und keine Spur. Scheitert Speichern oder Start im Parent, meldet `ReportError` den Fehler nur per `SetStatus` im versteckten MainWindow. Der Nutzer klickt im Tray und sieht nichts.
**Evidence**: `WaitForParent` gibt `TimedOut` ohne Log zurück. Der Gate-Pfad in `OnStartup` hat keinen eigenen Logaufruf. Das Design nimmt ausdrücklich in Kauf, dass ein Neustart scheitern kann. Dann muss der Fehlschlag aber diagnostizierbar sein, sonst kann der Verifier ein negatives „genau eine neue PID“ nicht erklären.
**Suggestion**: Vor `Shutdown(2)` Gate, PID und Wartezeit per `AppendLog` protokollieren. Im Parent-Fehlerpfad zusätzlich eine Tray-Balloon-Meldung zeigen.
**Betroffene Abnahme**: realer Tray-Neustart „genau eine neue PID“.

### 3. [nit, vorbestehend] Ein abgebrochenes SessionEnding verhindert dauerhaft das Shutdown
**Location**: `App.xaml.cs:189-193`, `:213-217`, `MainWindow.FinishExit`
**Finding**: `OnSessionEnding` setzt `IsExiting` ohne `Shutdown`. Bricht der Nutzer das Abmelden ab, zum Beispiel weil eine andere App blockiert, wird `ExitApplication()` danach zum No-op. `ShutdownMode` ist `OnExplicitShutdown`. Bei einem Neustart läuft das Child dann bereits und endet nach 15 s mit `TimedOut`. Der Parent bleibt mit geschlossenem MainWindow und freigegebenem Hotkey als Zombie im Tray.
**Evidence**: Für Exit war das schon vorher so. Die Zusage im Design „Shutdown trotz Bereinigungsfehlern“ hängt aber an diesem Guard.
**Suggestion**: Für Shutdown ein eigenes Flag verwenden oder `Shutdown()` unabhängig von `IsExiting` aufrufen. Das kann auch außerhalb dieses Scopes passieren.

### 4. [nit] Der Self-Test schreibt künstliche Restart-Fehler ins echte application.log
**Location**: `RestartSelfChecks.cs` (`GateCases`, `RestartActions`)
**Finding**: `final/diagnostic-logs/application.log` enthält aus einem einzigen Self-Test 5× `Restart parent gate`, 2× `Neustart fehlgeschlagen` und 2× `Shutdown cleanup` mit Stacktraces. Ohne `KAIROS_DIAGNOSTIC_LOG_DIRECTORY` landen diese Einträge in `%LOCALAPPDATA%\KairosCapture\logs\application.log`. Das ist genau die Datei, die bei diesem Fall zur Diagnose dient.
**Evidence**: Andere Suites (OCR und OpenAI) schreiben dort schon heute hinein, es gibt also einen Präzedenzfall. Die neuen Einträge sehen aber wie echte Neustartfehler aus. `safety-before.json` und `safety-after.json` prüfen dieses Log nicht.
**Suggestion**: Den Logger im Self-Test-Modus injizieren oder unterdrücken.

### 5. [nit] Redundante Prüfungen und uneinheitlicher Lebenszyklus der Evidence
**Location**: `ToolbarDiagnostics.cs:283`, `:304` vs. `:328`; `ProbeEvidence.cs:41-47` vs. `Diagnostics.cs:236-239`; Reflection in `ToolbarProbeSelfChecks.cs:46-49` und `ToolbarProbeRegressionChecks.cs:54-55`
**Finding**:
- Der Check `request.Revision != _activeProbeEvidence.Revision` ist in Produktion redundant. Der `ToolbarValidityKey` enthält bereits `State.Revision` und wird in `ToolbarRequestCurrent` geprüft. Er erzwingt aber Reflection auf `_visualRevision` per String in zwei Test-Fixtures.
- `ChildClipObservation` dupliziert teilweise den Child-Clip-Eintrag mit Depth −1, der bereits im mitgeschriebenen Snapshot steht.
- `_activeProbeEvidence` wird nach erfolgreichem Publish nicht genullt, im Invalidate-Pfad aber schon.

Ich habe keinen Fehlerpfad gefunden. Alle `!`-Dereferenzierungen sind durch Phase und Generation abgesichert.
**Suggestion**: Den Check entfernen oder einen `internal`-Accessor statt Reflection verwenden. Den Lebenszyklus vereinheitlichen.

## Offene Artefakt-Gates (keine Freigabe)
- **Produkt-Apphost, positiver Pfad:** Den Child-Startup nach Parent-Ende mit der Reihenfolge Gate vor Settings, Tray und Hotkey hat niemand ausgeführt. Die vier positiven Fälle liefen nur im synthetischen Fixture-Apphost mit gestubbter `App`. Am Produkt-EXE liefen nur `invalid` und `timeout`, beide mit Exit 2.
- **Realer Tray-Neustart:** offen. Zu prüfen sind genau eine neue PID, gleicher `ProcessPath`, Hotkey registriert ohne `RegistrationFailed`, Settings-Hash inklusive Diagnosepräferenz erhalten, Doppelklick, und kein zweites Tray-Icon.
- **Strg+Umschalt+F12 am echten RegionOverlay-HWND:** offen. Die Assertions zu `Rendering.Style`, `ExStyle` und `HwndRenderMode` prüfen nur offscreen `NoPresentationSource`. Am echten HWND muss der Verifier `Known`-Werte, `Layered` und das reale `Glass.SourceType=CroppedBitmap` in der Summary bestätigen. Dazu kommt die Zeilengröße der echten Session (siehe Befund 1).
- **Rechtsausrichtung auf Mixed-DPI-Hardware:** offen, nur offscreen und mit nativer Fixture gebaut, aber nicht gestartet.
- **Deployment auf den Standardpfad mit Backup:** offen.
- Die Missing-Ursache bleibt offen. Im Patch gibt es keinen spekulativen Renderingfix, das habe ich bestätigt. „Diagnose aus“ erzeugt keine neue Arbeit: Alle neuen Pfade hängen an `_liveTrace` bzw. `_toolbarSession`.

**Betroffene Abnahmen:**
- Befund 1 betrifft die Diagnose-Retention.
- Befund 2 betrifft die Diagnostizierbarkeit des Neustarts.
- Die Nits 3 bis 5 blockieren die Abnahme nicht.
