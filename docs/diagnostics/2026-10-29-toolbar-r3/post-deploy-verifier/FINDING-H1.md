# H1. Der Summaryhelfer weist gültige Teildaten zurück

Status ist **warning, belegt und offen**. Dieser technische Helferfehler verhindert PASS unter acceptance-scope-v2.md. Er gehört nicht zu den zwei zurückgestellten realen Bediengruppen. Es wurde kein Produkt- oder Helferfix durchgeführt.

Betroffen ist `user-acceptance/Show-OverlaySession.ps1`, insbesondere Zeile 78 im Durchlauf über alle retained Slots. Jeder nichtleere Result-Slot muss dort beide historischen Kontexte besitzen. Fehlende Kontexte erhöhen die globale problems-Liste und setzen evidenceChecksPassed auf false.

Der R3-Producer erlaubt einen anderen Zustand. Ein manueller Mark kann vollständig mit passender Ready-Revision und Referenz-/Recheckkontexten abgeschlossen sein. Eine spätere Auswahländerung startet eine unabhängige automatische Probe. Schließt die Aufnahme noch während WaitingFrames, veröffentlicht CloseToolbarDiagnostics über InvalidateToolbarProbe ein Unknown/Closed für Last. Diese Probe hat legitim noch keinen Referenz- oder Recheckkontext. Der zuvor abgeschlossene Mark und firstMarkedNonDrawn bleiben erhalten.

Der Repro verwendet die tatsächlich ausgelieferte KairosCapture.dll mit SHA256 `1A575E248EF77D060B22BE2B7E6B296A1BA2118734862A2AC15919141B18EABA` und MVID `23ec07d3-d7e0-4662-bf5c-864f9b78c6ae`. Die isolierte Testhülle lädt ausschließlich Produktressourcen in eine einfache WPF Application. Sie verwendet die vorhandene offscreen Session-Testnaht, zeigt kein Fenster und sendet keine GUI-Eingabe. Fixture-PID ist 21408. Das ist weder ein echter F12-Nachweis noch eine beobachtete Renderingkorrektur.

Die Hülle erzeugt zwei unverändert serialisierte Producerzeilen. Der Kontrollfall schließt nach dem abgeschlossenen Mark. Der zweite Fall ruft danach Ready mit einer neuen Auswahl auf und schließt vor den nächsten Composition-Frames.

| Merkmal | Kontrollfall | Gültige Teildaten |
|---|---|---|
| Manueller Mark | seq 6, evidence 6, abgeschlossen | seq 6, evidence 6, abgeschlossen |
| Markkontexte | BeforeReference und BeforeRecheck, Ready, Revision 2 | BeforeReference und BeforeRecheck, Ready, Revision 2 |
| lastProbe | seq 6, Ambiguous/MixedPixels | seq 9, evidence 8, Unknown/Closed |
| Kontexte der letzten Probe | vorhanden | beide null, Capture nicht gestartet |
| Helfer-Ergebnis | evidenceChecksPassed=true | evidenceChecksPassed=false, NOT ACCEPTED |
| Helfer-Ausgabe zum gültigen Mark | historische Geometrie vorhanden | sechs gültige Phasenausgaben über die drei Mark-Slots vorhanden |

Die beiden einzigen Probleme der zweiten Zeile lauten `lastProbe.BeforeReference has no historical context.` und `lastProbe.BeforeRecheck has no historical context.` Die Markidentität und ihre Geometrie sind gültig. Ein zusätzlicher Datenkontrollfall lässt ausschließlich lastProbe weg und besteht. Es werden dabei weder Endbounds ergänzt noch historische Geometrien erfunden.

Der Wiederholungsbefehl liest die bereits gesicherten rohen Producerzeilen. Er startet kein Produkt und keine Testhülle.

```powershell
& 'C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-toolbar-r3\post-deploy-verifier\Reproduce-PartialSummary.ps1'
```

Der tatsächliche Exit ist **1**. Der Kontrollfall besteht, der gültige Teilfall scheitert. Die vollständigen Result-, Evidence-, Kontext-, Byte- und Hashwerte stehen in [partial-producer-repro.json](./partial-producer-repro.json). Die unabhängige Gesamtsuite enthält 120 grüne und genau diese eine rote Assertion in [helper-independent-results-v2.json](./helper-independent-results-v2.json).

Die rohen Zeilen und Tracezeilen liegen unter `artifacts/post-deploy-verifier-20261029-124224-410644cb4486432e8a076c9ddefe0c94/producer-attempt3/producer-output`. Die gültige Teilzeile hat 12712 JSON-Bytes und 12714 gespeicherte Bytes einschließlich CRLF. Ihr gespeicherter SHA256 ist `C40893E494C272173ED8912E8D576D8E43942907112D68CA348180D1A7FCE492`. Diese Werte beschreiben ausschließlich die offscreen Fixture.

Der Producervertrag steht in `RegionOverlay.ToolbarDiagnostics.cs` bei BeginToolbarWait, InvalidateToolbarProbe, PublishToolbarResult und CloseToolbarDiagnostics. `RegionOverlay.ProbeEvidence.cs` definiert beide historischen Phasen ausdrücklich als nullable. Die Serialisierung schreibt fehlende Phasen als null. Eine abgebrochene zusätzliche Probe ist daher keine beschädigte Mark-Evidence.

Der Runner kann optionale retained Slots ohne ausgeführte Capturephasen als unavailable ausgeben und die verpflichtende manuelle Mark-Evidence weiter strikt prüfen. Ein fehlender oder inkonsistenter Mark, eine fremde Zeile oder ein fehlerhafter Kontext darf dadurch keinen PASS erhalten. Die konkrete Korrektur und erneute Prüfung bleiben beim Runner.
