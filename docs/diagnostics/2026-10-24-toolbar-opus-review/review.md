**Review: Korrekturen 1 und 2, Origin-Integration und die bereits integrierte Runde 3**

Ich habe nur gelesen. Ich habe nichts geändert, nicht gebaut, nicht getestet und nichts delegiert.

Vorab eine Korrektur zum Auftrag: Der eingefrorene Root enthält schon die Korrekturrunde 3 (`2026-10-22-toolbar-final-fix-r3-integration.json`). Dazu gehören der Slot `_pendingAutoProbeKey` für N1 und der gemeinsame Prozesshelfer `Invoke-ToolbarProcess` für P2. Das Review-Fix-Budget ist damit 3 von 3, nicht 2 von 3.

## Findings

### 1 · warning · Hover und Fokus verwerfen automatische Befunde, auch ein echtes Missing, ohne neuen Versuch

**Stellen:**
- `src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs:89`: `Hover` und `Focus` stehen im vollständigen Gültigkeitsschlüssel.
- `:211-213`: `ToolbarRequestCurrent` vergleicht mit diesem Schlüssel.
- `:273`: Ein bereits fertiger Befund wird nach der Aufnahme verworfen, wenn der Schlüssel nicht mehr passt.
- `:105` und `:115`: Neu vorgemerkt wird nur, wenn sich der automatische Schlüssel ohne Hover und Fokus ändert.
- `src/KairosCapture/Capture/ToolbarProbeRegressionChecks.cs:283-304` schreibt dieses Verhalten als Soll fest.

**Konkreter Ablauf:**
1. Der Nutzer lässt die Maus an der unteren Auswahlkante los. Die Toolbar liegt 12 px darunter (`RegionOverlay.cs` PositionToolbar).
2. Nach drei Frames startet der Dispatch, danach laufen Preparing, Capturing und Rechecking über mehrere Background-Schritte.
3. Der Zeiger wechselt auf die Toolbar, zum Beispiel weil der Nutzer sie sucht oder anklicken will. Dadurch wird `IsMouseOver` true.
4. Der nächste `isCurrent`-Check oder der Check an Zeile 273 nach der Aufnahme scheitert. Daraus wird `OperationCanceledException`, dann `InvalidateToolbarProbe(ReferenceInvalid)`.
5. Das Ergebnis der Worker-Aufnahme geht verloren, auch wenn es ein echtes Missing war. `FirstMissing` bleibt leer.
6. `DrainPendingToolbarProbe` plant nichts neu, weil der automatische Schlüssel unverändert ist. Jedes spätere `ScheduleToolbarProbe` endet an Zeile 115.
7. Bis zu einer Änderung ohne Hover oder Fokus gibt es keinen automatischen Pixelbefund mehr.

Derselbe Verlust tritt bei Probes auf, die ein Werkzeugklick ausgelöst hat. Der Nutzer verlässt die Toolbar danach sofort zum Zeichnen.

Gerade im gesuchten Fall trifft das zu: Ein unsichtbares WPF-Element bekommt trotzdem `IsMouseOver`.

**Evidenz:**
- Ein Hover- oder Fokuszustand kann kein falsches Missing erzeugen. Missing verlangt, dass mindestens 90 % der diskriminativen Pixel innerhalb von Toleranz 12 dem gedimmten eingefrorenen Hintergrund gleichen, und dass beide Kontrollen passen (`ToolbarScreenProbe.cs:130-139`). Ein Hover-Highlight verschiebt Pixel höchstens Richtung Ambiguous.
- Die Prüfung beim Recheck (`SameReference`, `ToolbarProbeReference.cs:173`) erkennt Darstellungsänderungen an den drei gesampelten 32×32-Stellen bereits (`:152`).
- `IsMouseOver` invalidiert dagegen auch über einer der rund zwölf nicht gesampelten Schaltflächen oder über dem Toolbar-Padding. Dort ändert sich kein gemessenes Pixel.

**Kleinster Vorschlag:** `Hover` und `Focus` aus dem Gültigkeitsschlüssel streichen. Damit entfallen der Parameter `appearance` und die Trennung zwischen zwei Schlüsseln. Die Darstellungsprüfung bleibt allein bei `SameReference`. Alternativ einen nur durch Darstellung invalidierten Lauf einmal neu vormerken, begrenzt durch das bestehende Limit von sechs automatischen Anfragen.

### 2 · nit · Der Ausstehend-Slot speichert einen Schlüssel, der nie gelesen wird, und erzeugt dafür JSON

**Stellen:** `RegionOverlay.ToolbarDiagnostics.cs:102-107` und `:122-129`.

Seit Runde 3 serialisiert jedes Trace-Ereignis während Preparing, Capturing und Rechecking den automatischen Schlüssel mit `ToolbarValidityKey(snapshot, false)`. Vorher endete die Methode in diesen Phasen früh. Das Review opus-r1 hatte genau diese Vermeidung empfohlen.

`DrainPendingToolbarProbe` liest vom gespeicherten Inhalt nur `null` oder nicht `null`. Danach liest es den aktuellen Zustand neu, und `ScheduleToolbarProbe` vergleicht ohnehin mit `_lastAutoProbeKey`. Das schließt auch den Fall „Änderung und wieder zurück“ ab.

**Vorschlag:** Den Slot als `bool` führen, in den aktiven Phasen ohne Schlüsselberechnung setzen und die Entdoppelung `ScheduleToolbarProbe` überlassen. Das Verhalten bleibt gleich. Der Dispatcher-Aufwand fällt genau in dem Fenster weg, in dem Finding A noch offen ist.

### 3 · nit · Automatische Anfragen nach dem Nachholen zeigen auf eine falsche Sequenz

**Stellen:** `RegionOverlay.ToolbarDiagnostics.cs:284-285` und `:306-307`. Dort läuft `PublishToolbarResult`, darin `TraceToolbarResult`, das einen `ToolbarProbed`-Eintrag schreibt (`RegionOverlay.Diagnostics.cs:180`). Erst danach folgt `DrainPendingToolbarProbe` → `ScheduleToolbarProbe` → `BeginToolbarWait(_liveTrace!.Sequence, …)` an Zeile 119.

Das neue Ergebnis trägt damit die Sequenz des `ToolbarProbed`-Eintrags der alten Probe. Es zeigt nicht auf das auslösende Ereignis wie `ToolChanged`. Wer im ausführlichen Log über `sequence` korreliert, landet beim falschen Eintrag. Die Zuordnung zu manuellen Marken ist nicht betroffen.

**Vorschlag:** Die Sequenz des auslösenden Ereignisses beim Vormerken mitspeichern.

### 4 · nit · Toter oder nur geschriebener Zustand

- `RegionOverlay.ToolbarDiagnostics.cs:51`, `:266`, `:270`, `:282`, `:305`: `_pendingToolbarRequest` wird nur unmittelbar nach dem Setzen gelesen. Es ist faktisch eine lokale Variable und gehört nicht als Feld in den Zustandsautomaten.
- `src/KairosCapture/App.OverlayDiagnostics.cs:19`, `:30`, `:41`: `LastSessionWrite` wird geschrieben, aber nirgends in `src` oder `tests` gelesen. Die Zusammenfassung nutzt nur die beiden Zähler.

### 5 · nit · Die Annahme „alle Schaltflächen liegen in der Oberfläche“ ist nicht strukturell gesichert

**Stelle:** `ToolbarProbeReference.cs:146-149`. Die Schaltflächen werden über `Descendants(toolbar)` gesucht, die Transformation läuft aber per `TransformToAncestor(surface)`.

Liegt künftig ein `ButtonBase` in der Toolbar außerhalb von `_toolbarSurface`, etwa im Backdrop-Grid, wirft die Transformation. Jede Probe würde dann zu Unknown/ReferenceInvalid.

**Vorschlag:** `Descendants(surface)` durchlaufen. Damit wird die Invariante durch den Aufbau gesichert, und der Code bleibt gleich groß.

## Status der Vorbefunde

- **A bleibt OPEN.** Pro Probe laufen weiterhin zwei RTB-Referenzaufbauten und etwa 26 Snapshot- und JSON-Checks auf dem Dispatcher. Finding 2 verschärft das während der Probe leicht. Ich habe keine Laufzeit gemessen und behaupte keine Produktlatenz.
- **B, C und D:** Im aktuellen Code sehe ich keine Wiederkehr. N1 ist durch Runde 3 im Quellpfad behoben.
- **E/P2:** Im Root behoben. Die drei Runner rufen jetzt `Invoke-ToolbarProcess` mit `ProcessStartInfo.ArgumentList` auf (`verification-environment.ps1:1-36`).
- **F:** Unverändert eingegrenzt. Alle Lifecycle-Regressionen umgehen über die Seams `createToolbarReference` und `runToolbarProbe` den echten gestuften Aufbau, den Recheck und `CaptureQueue`. Echtes Produkt-HWND, nativer Pixelpfad und Sink-Latenz bleiben unbewiesen.
- **Kopieren und Prüfen aus `origin/dev`:** Im Diff unverändert. Neu sind nur `Cancel(string)` und `ObserveCloseIntent` vor `Close()`. Die Aktionsreihenfolge prüft `ActionLayoutSummary`.
