Ein neues Finding zur Parent-Triage.

**N1 · warning · Änderungen während `Preparing` können die automatische Probe ersatzlos beenden.**

**Fundstellen.** [RegionOverlay.ToolbarDiagnostics.cs:101](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs:101), [Abbruchpfad ab Zeile 270](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs:270), [RegionOverlay.Diagnostics.cs:177](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:177).

**Befund.** Die neue asynchrone Vorbereitungsphase lässt Eingaben zwischen ihren Dispatcher-Schritten zu. Änderungen des weiterhin bestehenden Ready-Zustands werden währenddessen vollständig übersprungen. Der anschließende Stale-Abbruch beendet die alte Anfrage, übernimmt aber keine ausstehende Anfrage für den neuen Zustand. Ohne weiteres Diagnoseereignis bleibt die Sitzung deshalb bis zum Schließen ohne gültigen automatischen Pixelbefund.

**Konkret erreichbarer Ablauf.**

1. Nach drei Frames setzt `DispatchToolbarProbe` die Phase auf `Preparing` und entfernt den Rendering-Beobachter.
2. Vor einem der eingereihten Background-Schritte drückt der Nutzer beispielsweise `R`. [RegionOverlay.cs:433](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:433) ändert das Werkzeug und zeichnet `ToolChanged` auf. Chrome bleibt `Ready`.
3. `ScheduleToolbarProbe` kehrt an Zeile 101 zurück, ohne den geänderten Schlüssel vorzumerken.
4. Der nächste Schritt prüft `ToolbarRequestCurrent`, erkennt den Werkzeugwechsel und bricht ab. Der Catch ruft `InvalidateToolbarProbe(ReferenceInvalid)` auf.
5. Diese Methode stoppt Timer und Beobachter und setzt `Idle`. `PublishToolbarResult` zeichnet über `TraceToolbarResult` lediglich das Unknown-Ergebnis auf. Dieser Pfad ruft keine erneute Planung auf. Bleibt der Nutzer anschließend untätig und schließt die Sitzung, erfolgt keine Aufnahme des neuen stabilen Zustands.

**Evidenz und Abgrenzung.** Der Ablauf folgt aus den genannten Aufrufen. Die Werkzeugroute ändert keine Auswahl und invalidiert den FrameChrome nicht. Ein späteres neues Diagnoseereignis ist daher keine zugesicherte Fortsetzung. Die vorhandene Regression [QueuedFrameRestart](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/ToolbarProbeRegressionChecks.cs:161) prüft eine Änderung während `WaitingFrames`, bevor `Preparing` beginnt. Der neue Fall liegt nach dieser Grenze. Er ist vom behobenen ursprünglichen Finding C zu unterscheiden.

**Kleinster Vorschlag.** Einen während der laufenden Probe übersprungenen geänderten automatischen Schlüssel vormerken und bei Rückkehr nach `Idle` einmal innerhalb des vorhandenen Anfragelimits neu einplanen. Eine Regression sollte den Werkzeugwechsel zwischen Dispatch und einem Vorbereitungsschritt abdecken. Die verworfene Anfrage muss weiterhin Unknown bleiben.

Der kurze Status der Vorbefunde:

- **A bleibt OPEN.** Die synchronen RTB-Aufrufe und Snapshot-/JSON-Prüfungen bestehen weiterhin auf dem Dispatcher. Die durch Fixture-Arbeit beeinflussten Maxima belegen keine reine Produktlatenz. Dieses Review liefert keinen neuen Laufzeitnachweis.
- **B und D.** In den aktuellen Korrekturen ist der ursprüngliche Eigenabbruch beziehungsweise Verlust des konkreten Missing-Befunds nicht erneut erkennbar.
- **C.** Die beiden beschriebenen Wartephasenfehler sind im Quellpfad adressiert. N1 betrifft die anschließende Vorbereitungsphase.
- **E.** Der bekannte gemeinsame `warning` zu ungequoteten `Start-Process -ArgumentList`-Arrays bleibt offen an [run-verification.ps1:57](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-22-toolbar-implementation/run-verification.ps1:57), [run-screen-fixture.ps1:36](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-22-toolbar-implementation/run-screen-fixture.ps1:36) und [run-series.ps1:42](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-22-toolbar-causal-fix-r2/run-series.ps1:42). Das ist ein gemeinsamer Fehler.
- **F.** Die Abdeckungsbehauptungen wurden eingegrenzt. Positive Produkt-HWND-Abbildung, echter Erfolgs-/Publikationspfad und reale Sink-Latenz bleiben ungeprüft.

Beide gespeicherten Korrekturdiffs, der aktuelle integrierte Quellstand einschließlich neuer Dateien und die semantischen Origin-Zusammenführungen wurden lesend geprüft. Keine Dateien geändert, keine Builds oder Tests ausgeführt, keine UI-, Prozess- oder Loginteraktion und keine Delegation. Dieses Code-Review ersetzt den frischen unabhängigen Artefaktverifier nicht.
