# Review des Toolbar-Diagnose-Endstands: kein P0/P1, zwei P2 in den Runner-Skripten

**Ergebnis:** Im Produktcode unter `src/**` habe ich keinen Fehler gefunden, der eine falsche Missing-Aussage, einen Absturz oder eine Regression der Copy-/Check-Buttons verursacht. Beide P2-Befunde liegen in den Verifikations-Runnern: In zwei Fällen meldet ein Runner Erfolg, obwohl ein Schritt fehlgeschlagen ist.

**Provider, Modell, Optionen:** Anthropic, Claude Opus 5.5 (`claude-opus-5-5`), ausgeführt über den Claude-Code-Harness in T3. Es wurden keine Modelloptionen explizit gesetzt (Standardaufwand, kein Fast-Mode-Override). Gearbeitet habe ich nur lesend, ohne Delegation, Build, GUI oder Dateiänderung.

## Umfang
- **Stand:** HEAD `b44a54a279f2…`. `git diff HEAD --stat` über `src`, `tests` und die 7 Runner ergibt **24 Dateien, +2817/−20**. Alle Änderungen sind gestaged (Status A/M), es gibt keine ungetrackten Dateien in `src` oder `tests`.
- **Vollständig gelesen** habe ich alle 24 Dateien: 17 Produkt- und Testdateien und die 7 Runner.
- **Zusätzlich gelesen** habe ich die betroffenen Aufrufverträge im aktuellen Quellbaum: `RegionOverlay.cs` (Konstruktor, `RefreshRegion`, `PositionToolbar`, `ExecuteOutput`, `Cancel`, `PrepareClose`, `OnClosed`, `FrameChrome.OnRender`), `RegionOverlay.Diagnostics.cs` komplett, `CaptureService.cs` (Overlay-Lifecycle) und `global.json`.
- Die Patchkopie habe ich nicht benutzt, frühere Review-Schlüsse auch nicht.

## Bestätigt: Diagnose aus
`InitializeDiagnostics` endet ohne `OverlayDiagnosticsEnabled` sofort, dadurch bleibt `_liveTrace` null. `InitializeToolbarDiagnostics` endet dann ebenfalls (`RegionOverlay.ToolbarDiagnostics.cs:59`), und `_toolbarSession` bleibt null.

Jeder neue Einstiegspunkt prüft eines dieser beiden Felder und kehrt sonst zurück: `ObserveCloseIntent`, `CloseToolbarDiagnostics`, `QueueToolbarSummary`, `ObserveCompositionFrame`, das Command-Binding für `MarkToolbarProbe` und `DetachToolbarWait`. Damit gilt bei ausgeschalteter Diagnose:
- kein Rendering-Abo,
- kein Timer und keine Scene-Referenz,
- kein Zugriff auf `ToolbarScreenProbe.Queue` (die statische Klasse wird nie initialisiert),
- kein Session-Log.

`DrainOverlaySessions` wartet dann nur auf `Task.CompletedTask`. Das Log behält den bisherigen Mutex-Namen `Global\KairosOverlayLog-<key>`.

## Bestätigt: Copy/Check und Lifecycle
- **Copy/Check:** Die Buttons sind bis auf `ObserveCloseIntent` vor `Close()` unverändert. `Cancel()` bleibt als Überladung erhalten, die Aufrufer in `CaptureService` funktionieren weiter.
- **Generationen und Deadline:** Eine späte Capture-Rückmeldung nach Deadline, Schließen oder Superseded wird über `_probeGeneration` und `session.Closed` verworfen.
- **Queue:** Es läuft höchstens eine native Aufnahme gleichzeitig, und nur die jeweils letzte wartende Anfrage überlebt.
- **Threading:** Der Zugriff auf WPF-Objekte bleibt auf dem UI-Thread. Die Fortsetzungen laufen über den `DispatcherSynchronizationContext`, der Worker liest nur Win32-Daten.
- **Pixelklassifikation:** Die Abbildung von Scene auf Bildschirm ist dank `Viewbox` bei jeder DPI-Stufe die Identität. Die Ausblende-Referenz entspricht exakt `FrameChrome` (Alpha 150, RGB 9/14/19). Die Kontrollpunkte entsprechen der Griff-Füllfarbe `#D3B576`. Missing setzt mindestens 90 % Absent-Pixel und zwei passende Kontrollpunkte voraus.
- **Privacy:** Pixeldaten bleiben nur im Speicher. Weder Summary noch ToolbarProbe-Zeile enthalten Pixel, Pfade oder Fenstertitel.

## Befunde

### P2-1: `compile-fixture.ps1` meldet Erfolg, obwohl der Fixture-Build fehlschlägt
- **Ort:** `docs/diagnostics/2026-10-22-toolbar-final-fix-r3/compile-fixture.ps1:19` zusammen mit `docs/diagnostics/2026-10-22-toolbar-implementation/run-screen-fixture.ps1:46`.
- **Fehlerpfad:** Der Schleifenrumpf von `run-screen-fixture.ps1` wird per Dot-Source ausgeführt, ohne umgebende Schleife. Liefert `pixel-build` einen Exitcode ungleich 0, beendet das enthaltene `break` das Skript stillschweigend.
- **Auswirkung:** Die Zeilen 20–29 laufen nicht, `fixture-compile.json` fehlt. Der Prozess-Exitcode ist trotzdem **0**. Das habe ich mit einem In-Memory-Aufruf `pwsh -Command '…; . $sb(break); exit 5'` nachgeprüft: Exitcode 0.
- **Korrektur:** Den Dot-Source-Aufruf in `foreach ($taskCommand in @($taskCommands[0])) { . $sb }` einbetten. Alternativ nach dem Aufruf explizit `if ($taskRecords.Count -ne 1 -or $taskRecords[0].exitCode -ne 0) { exit 1 }` prüfen.

### P2-2: `test-runner-arguments.ps1` kann bei Fehler grün melden
- **Ort:** `docs/diagnostics/2026-10-22-toolbar-final-fix-r3/test-runner-arguments.ps1:33` zusammen mit `run-verification.ps1:70` und `run-screen-fixture.ps1:46`.
- **Fehlerpfad:** Ein `break` aus dem per Dot-Source eingebundenen Rumpf wirkt dynamisch und verlässt die äußere Schleife `foreach ($kind …)`. Konkretes Beispiel: `argv-echo.ps1` endet mit 7, weil die Umgebungsvariable nicht vererbt wurde. Dann fehlt der Eintrag in `$results`, die übrigen Fälle werden übersprungen, und das Skript endet mit **exit 0**. Nachgeprüft: In-Memory-Schleife ergibt `results=0`.
- **Auswirkung:** Genau der Fehlerfall, den dieser Test erkennen soll, ergibt ein grünes Ergebnis.
- **Korrektur:** Wie bei P2-1 eine Ein-Iterations-Schleife um den Dot-Source-Aufruf legen. Zusätzlich vor dem Ende `if ($results.Count -ne 3) { exit 1 }` prüfen.

### P3 (kein Blocker)
1. **CAPTUREBLT (Unsicherheit ausgewiesen)** – `ToolbarScreenProbe.cs:243`: `BitBlt` nutzt `0x40CC0020` (SRCCOPY plus CAPTUREBLT). Mir ist bekannt, dass CAPTUREBLT auf manchen Systemen den Mauszeiger flackern lässt. Das beträfe nur den Diagnosemodus, mit bis zu 3 BitBlts pro Probe. Das Overlay selbst ist kein Layered Window, für die eigene Aufnahme wäre plain SRCCOPY daher ausreichend; ob SRCCOPY unter DWM Layered Windows ebenfalls erfasst, ist für mich nicht gesichert. **Empfehlung:** Mit plain SRCCOPY verifizieren.
2. **Grobe Verdeckungsprüfung** – `ToolbarScreenProbe.cs:216-230`, besonders `:228`: Jedes sichtbare, nicht gecloakte Fenster oberhalb des Overlays, das den Bereich schneidet, zählt als Verdeckung. Das gilt auch für transparente, durchklickbare Overlays (Grafiktreiber- oder Game-Bar-Overlays). Auf solchen Rechnern wäre jedes Ergebnis Unknown(Occluded), ohne dass die Summary einen Hinweis auf die Ursache enthält. **Empfehlung:** Die erweiterten Stilbits des ersten Verdeckers (WS_EX_LAYERED/TRANSPARENT) als Zahl mitloggen, ohne Titel.
3. **Mehrdeutiger Grund ReferenceInvalid** – `RegionOverlay.ToolbarDiagnostics.cs:292` und `:298`: Der Grund steht für drei verschiedene Ursachen: Hover/Fokus ändert sich nach dem Start (laut `HoverAndFocusDoNotRetry` gewollt ohne Retry), nicht unterstützte Abbildung bzw. ungültiges Layout, und echte Referenzabweichung. Der Code ist immer das HResult der `InvalidOperationException`. Unterscheidungen wie `Reason.Dpi` und `Geometry` gibt es zwar, sie werden hier aber nicht genutzt. **Empfehlung:** Eigene Reason-Werte setzen.
4. **Limit von 6 Auto-Probes** – `RegionOverlay.ToolbarDiagnostics.cs:117`: Jeder Wechsel von Werkzeug, Farbe oder Strichstärke verbraucht eine automatische Probe. Den Zustand kurz vor Copy/Check prüft der Code danach nur noch per manueller Markierung. Die Summary meldet das lediglich als `autoSuppressed`. Für die Diagnose bitte bewusst entscheiden.
5. **Synchrone Arbeit über die akzeptierten ~40 ms hinaus** – `RegionOverlay.Diagnostics.cs:171-172` und `RegionOverlay.ToolbarDiagnostics.cs:84-90`: Im Diagnosemodus wird bei jedem Trace-Ereignis im Ready-Zustand der Validity-Key per System.Text.Json serialisiert, beim ersten Mal kalt. Beim Schließen kommen `TraceToolbarResult` mit vollem `FormatSnapshot` und die Summary-Serialisierung hinzu. Das gilt nur bei aktiver Diagnose, im echten Overlay-Fenster ist es nicht gemessen. Zur Einordnung gegen die Scope-Regel.
6. **Fehlende Timeouts in den Runnern** – `verification-environment.ps1:26-28`: `WaitForExit()` und `ReadToEnd` laufen ohne Obergrenze. Ein Enkelprozess, der die Pipe offen hält, blockiert den Runner. Zudem startet `run-verification.ps1:41` und `:57` den `--self-test` ohne Timeout.
7. **Maschinenspezifischer SDK-Pfad** – `compile-fixture.ps1:6`: Der Pfad zeigt hart auf `C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe` in einem anderen Projekt. Zusätzlich setzt `run-verification.ps1:25` voraus, dass `rg` im PATH liegt.
8. **Testlücke beim ausgeschalteten Pfad** – `ToolbarProbeSelfChecks.cs:163-166`: Nach dem dritten unterscheidbaren Frame wird nicht geprüft, dass `requests.Count == 0` gilt und keine Referenz erzeugt wurde. Aus dem Code ergibt sich das, abgesichert ist es nicht. **Empfehlung:** Eine `Require`-Zeile ergänzen.
9. **Hinweis** – `KairosCapture.csproj`: `InternalsVisibleTo ToolbarProbeFixture` wird im Release-Build mit ausgeliefert. Sicherheitlich spielt das praktisch keine Rolle.

## Offene Prüflücken
- **Echtes Overlay-Fenster:** Ein positiver End-to-End-Lauf auf einem echten `RegionOverlay`-HWND fehlt. Ungeprüft bleibt damit die gesamte Kette: Mapping-Gate, `ToolbarRequestCurrent`, Verdeckungsprüfung mit dem echten Topmost-Overlay und das Ergebnis Drawn. Die Fixture weist das selbst als unverifiziert aus.
- **Software- gegen Hardware-Rendering:** Unterschiede zwischen dem Blur und Glass im Software-Rendering (RenderTargetBitmap) und auf dem Bildschirm habe ich im Code nur bewertet. Sie führen eher zu Ambiguous als zu falschem Missing; gemessen ist das nicht.
- **App-Ende bei offenem Overlay:** Ob die Summary eines Overlays, das beim App-Ende noch offen ist, vor `DrainOverlaySessions` (`App.xaml.cs:216`) noch eingereiht wird, habe ich nicht verifiziert.
- **Laufzeitausführung:** Self-Test, Fixture und Runner habe ich nicht ausgeführt, wie beauftragt. Ausgeführt wurde nur der In-Memory-Nachweis zur `break`-Semantik.
