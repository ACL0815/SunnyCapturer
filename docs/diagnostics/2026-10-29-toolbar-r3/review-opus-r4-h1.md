## Findings

### 1. [warning] `missingRepeat.result` fällt jetzt auch unter die optionale Ausnahme, obwohl der Repeat vom Mark abhängt
**Location**: `user-acceptance/Show-OverlaySession.ps1:58`, `:75–77` und das Label in `:140`
**Finding**: `$required` erfasst nur Slots namens `marks[*]` und `firstMarked*` sowie Slots, deren `evidenceId` mit der Evidence des Marks übereinstimmt. Ein Missing-Repeat des markierten Missing-Ergebnisses hat aber eine eigene Sequence und eine eigene Generation. Er besteht deshalb diese Prüfung nicht und wird optional, auch wenn ihn kein unabhängiges Ereignis ausgelöst hat.
**Evidence**: So läuft der Pfad im Producer `src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs` ab:
- `ScheduleMissingRepeat` legt den Repeat an mit `Sequence = -original.Sequence` und `Generation = _probeGeneration + 1` (Zeilen 398–399).
- `StartMissingRepeat` ruft dann `BeginToolbarWait(repeat.Sequence, …)` auf (Zeile 419), was eine neue Evidence ohne Phasen erzeugt.
- Endet die Aufnahme in WaitingFrames, führt `CloseToolbarDiagnostics` über `InvalidateToolbarProbe(Closed)` zu `AbortMissingRepeat(Close, evidence)` (Zeilen 374–384).
- Da noch keine `evidence.Result` existiert, entsteht dort `Unknown(…)` mit Reason Closed und den Ticks 0/0 (Zeilen 468–473). Beide Phasen sind null.

Vor dem Fix führte diese Zeile zu NOT ACCEPTED. Jetzt geht sie als `Unavailable` durch, mit dem Grund „Unmarked probe …“, obwohl sie ein Folgeprobe des Marks ist. Laut Intent soll die Ausnahme nur für eine *spätere unabhängige unmarkierte* Probe gelten. Mark-Evidence und ihre Aliasse sollen strikt bleiben. Der Fall ist realistisch: Das Original ist nur durch die strikten Mark-Slots abgesichert. Der Repeat startet etwa 1 s nach dem Capture, und Schritt 4 sieht nur zwei Sekunden Wartezeit vor. Keine der 12 Grenzprüfungen in `h1-fix/Test-H1Boundaries.ps1` deckt `missingRepeat.result` ab.
**Suggestion**: Den Fall ausdrücklich entscheiden. Entweder gilt `$slot -eq 'missingRepeat.result'` als verpflichtend, oder der Repeat bekommt ein eigenes Label wie „Missing repeat aborted before capture“ und eine Grenzprüfung.

### 2. [nit] Der Grundtext von `unavailableProbes` widerspricht sich und stimmt bei Teilphasen nicht
**Location**: `user-acceptance/Show-OverlaySession.ps1:140`; Schritt 5 der `ANLEITUNG.md`
**Finding**: Der Eintrag wird nur geschrieben, wenn mindestens eine Phase fehlt. Der Text `'Unmarked probe ended before capture and both historical phases completed'` lässt sich aber so lesen, als wären beide Phasen abgeschlossen. Dazu kommt: `InvalidateToolbarProbe` veröffentlicht immer ein frisches `Unknown(_probeSequence, …)` mit den Ticks 0/0 (Zeile 389). Das gilt auch, wenn der Abbruch während Capturing oder Rechecking kommt. Die Bedingung `ticks 0/0 + Unknown` beweist also nur, dass keine Capturezeiten veröffentlicht wurden. Dass die Probe vor dem Capture endete, folgt daraus nicht. Ähnlich unscharf ist ein zweiter Fall: Eine abgebrochene Probe mit *beiden* vorhandenen Phasen überspringt die Bracket-Prüfung in `:78` und steht ohne Kennzeichnung in `probes`, nicht in `unavailableProbes`. Der Satz in Schritt 5 („steht gesondert unter `unavailableProbes`“) stimmt also nur, wenn Phasen fehlen. Die Strenge der Prüfung ist davon nicht betroffen, denn vorhandene Kontexte laufen weiter vollständig durch `:89–134`.
**Suggestion**: z. B. `reason='Unmarked Unknown result without published capture times; listed phases were not recorded'`.

Sonst keine belegbaren Befunde. Auf dem Pfad über `:73–74`, `:75`, `:85–86` und `:89–134` habe ich geprüft, dass nichts davon durch die Ausnahme akzeptiert wird:
- **Fehlender Mark, mehrere Marks oder Mark ohne Ergebnis**: wird über `:56` und `:61` abgewiesen, unabhängig vom Fix.
- **Unvollständiger Mark-Abschluss mit Unknown/Closed**: Alle Slots, die auf dieselbe Generation zeigen, bleiben über `$markedEvidenceIds` verpflichtend.
- **Captured-Ergebnisse und Pixelverdikte**: Ticks ungleich 0 oder ein Verdict außer Unknown verhindern die Ausnahme.
- **Fehlende Tick-Felder**: `$null -eq 0` ergibt false, der Slot bleibt also strikt.
- **Identität und Generation**: Die Prüfung in `:74` läuft vor der Ausnahme. Doppelte Generationen weist `:66` ab.
- **Vorhandene Teilphasen**: ContextId, Ready-Revision, Bounds und Crop laufen unverändert strikt.

**Status H1**: Laut Code ist H1 für den belegten Fall behoben, also lastProbe Unknown/Closed ohne Phasen nach einem abgeschlossenen Mark. Ich habe nichts ausgeführt und gebe aus gespeicherten Ergebnissen kein Artefakt frei. Ob der reale Stand stimmt, entscheidet der frische Verifier. Die zwei realen Bediengruppen bleiben pending user acceptance.

**Ausgeführt von**: Provider Anthropic (Claude Code harness), Modell `claude-opus-5-5`, Effort nicht explizit gesetzt. Hinweis: `models.md` sieht für Interrogate-Reviewer `codex/gpt-6.1-sol xhigh` und `codex/gpt-6-astra high` vor. Dieser Review zählt also nicht als eine dieser beiden konfigurierten Panelrollen.
