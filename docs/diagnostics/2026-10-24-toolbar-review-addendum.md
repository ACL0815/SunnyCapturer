# Opus-Review ist abgeschlossen, die Freigabe bleibt gesperrt

Dieser Nachtrag vom 24.10.2026 aktualisiert den Reviewstatus der [Übergabe vom 22.10.2026](2026-10-22-toolbar-final-handoff.md). Der damalige Providerblocker ist durch das abgeschlossene Review überholt. Das Review liefert einen neuen offenen Korrektheitsbefund. Gesamtstatus bleibt **BLOCKED**. Performancefall A bleibt **OPEN/PATCHSTOP**. Drei von drei Fixrunden sind verbraucht. Es gibt keinen neuen Produktpatch und keinen Commit.

## Review und Quellidentität

T3 hat den zuvor wegen Providerlimit gescheiterten Review automatisch fortgesetzt. Der [gespeicherte Taskstatus](2026-10-24-toolbar-opus-review/task-status.json) bestätigt `completed`, `hasPendingChildRuns=false`, Provider `claudeAgent`, Modell `claude-opus-5-5`, `effort=high` und `fastMode=false`. Die vollständige [Reviewantwort](2026-10-24-toolbar-opus-review/review.md) bleibt als Originalbeleg erhalten. Der Runner hat keinen neuen Review- oder Fixauftrag gestartet.

Der Review umfasst auch die bereits integrierte dritte Korrekturrunde mit N1 und P2. Die alte Briefangabe zwei von drei Runden war überholt. Der Zähler bleibt bei drei.

Der Runner hat alle 58 Dateien des eingefrorenen Verifier-Pakets erneut gehasht. Keine Datei weicht ab. Branch `dev`, HEAD `b44a54a279f267f6e4c2305e6cae462c992f0665`, lokale Referenz `origin/dev`, Index und Sicherheitsstash entsprechen weiterhin dem unabhängig geprüften Stand. Die ursprüngliche Merge-Basis bleibt `4a888a07fd5bd7ab8cbe9e8f0529ae6e39ea7750`. Der Quellpatch hat weiterhin SHA-256 `45DB9956534640D6070D04D31283EA0398D941F67D23BE918C6BAAF90C1D008E`.

## O1 ist als offener Warning-Befund akzeptiert

O1 betrifft die Zusatzdiagnose. Es ist kein Beleg für die historische Toolbar-Abwesenheit.

Der vollständige Gültigkeitsschlüssel enthält Hover und Fokus. Der automatische Schlüssel lässt beide Eigenschaften aus. Dadurch kann eine reine Hover- oder Fokusänderung eine laufende Probe verwerfen, ohne einen Ersatzversuch auszulösen.

Die statische Ursachenkette ist am unveränderten Code bestätigt:

1. `RegionOverlay.ToolbarDiagnostics.cs:84-90` serialisiert Hover und Fokus im vollständigen Schlüssel.
2. `RegionOverlay.ToolbarDiagnostics.cs:102-106` merkt während Preparing, Capturing und Rechecking nur eine Änderung des automatischen Schlüssels ohne diese Eigenschaften vor.
3. `RegionOverlay.ToolbarDiagnostics.cs:211-213` verlangt bei jeder Current-Prüfung Gleichheit des vollständigen Schlüssels.
4. Nach der Worker-Aufnahme liegt bereits ein lokales `Result result` vor. `RegionOverlay.ToolbarDiagnostics.cs:273` kann dieses Ergebnis vor der Veröffentlichung verwerfen.
5. `RegionOverlay.ToolbarDiagnostics.cs:287-307` veröffentlicht dann Unknown/ReferenceInvalid und geht nach Idle.
6. `RegionOverlay.ToolbarDiagnostics.cs:122-128` startet ohne ausstehenden Schlüssel keinen Ersatz. Auch ein späterer Snapshot scheitert an der Entdoppelung in Zeile 115, solange der automatische Schlüssel unverändert bleibt.

Ein bereits vom Worker geliefertes Missing kann so vor `PublishToolbarResult` verloren gehen. Dieser Ablauf ist eine Codepfadfeststellung. Der Runner hat am 24.10. keinen nativen Missing-Fall reproduziert und keinen neuen Testlauf ausgeführt.

Die vorhandene Regression `HoverAndFocusDoNotRetry` in `ToolbarProbeRegressionChecks.cs:283-304` verlangt ausdrücklich null automatische Ersatzversuche nach der simulierten Hover- oder Fokusänderung. Sie prüft danach einen neuen Versuch durch einen Werkzeugwechsel. Der grüne Testlauf vom 22.10. belegt deshalb nicht, dass nach einer reinen Darstellungsänderung wieder ein automatischer Pixelbefund entsteht.

O1 bleibt offen. Die vom Reviewer vorgeschlagenen Änderungen sind keine freigegebenen Fixes. Für einen neuen Auftrag braucht es eine Sollregression für Hover- und Fokusänderungen während Vorbereitung, Aufnahme und Recheck. Sie muss auch den später stabilen Zustand, das Anfragelimit und die Darstellungsprüfung abdecken. Ein anderer Gültigkeitsschlüssel allein ist kein nachgewiesener vollständiger Fix.

## Die übrigen Reviewpunkte sperren keine zusätzliche Fixrunde

- **O2, nit, akzeptiert und zurückgestellt.** Der Pending-Slot speichert einen JSON-Schlüssel, dessen Inhalt beim Drain nicht ausgewertet wird. Die erneute Schlüsselberechnung während aktiver Phasen ist sichtbar. Eine Auswirkung auf Produktlatenz wurde nicht gemessen. Der Punkt gehört in einen neuen Zuschnitt für A.
- **O3, nit, akzeptiert und zurückgestellt.** Beim Nachholen verwendet die automatische Anfrage die aktuelle Trace-Sequenz nach dem Ergebnis der alten Probe. Diese Sequenz muss nicht dem ursprünglich auslösenden Ereignis entsprechen. Manuelle Marken bleiben davon unberührt. Der Punkt erweitert die dokumentierte Grenze der automatischen Korrelation.
- **O4, nit, teilweise akzeptiert und zurückgestellt.** `_pendingToolbarRequest` wird unmittelbar nach dem Setzen an den Worker übergeben und ist ein Kandidat für lokalen Zustand. Die Aussage, `LastSessionWrite` werde nirgends gelesen, ist wörtlich nicht richtig. `App.OverlayDiagnostics.cs:31` liest die Eigenschaft für den Queue-Overflow-Rückgabewert. Eine zusätzliche externe Auswertung ist im geprüften Umfang nicht vorhanden. Daraus entsteht kein neuer Korrektheitsblocker.
- **O5, nit, kein aktuell erreichbarer Fehler belegt.** Im aktuellen Konstruktor liegen Tools und Actions unter `stack`, und `stack` ist das Child von `_toolbarSurface`, siehe `RegionOverlay.cs:194-219`. Eine spätere Schaltfläche außerhalb dieser Oberfläche könnte die Annahme verletzen. Der Hinweis ist eine mögliche strukturelle Vereinfachung für künftige Arbeit.

Der Reviewer sieht keine Wiederkehr von B, C und D. N1 und P2 sind im gelesenen Stand adressiert. Die unabhängigen Build-, Regressionstest- und Argumentbelege vom 22.10. bleiben erhalten.

Die Reichweitenaussage F ist auf den tatsächlichen Produkt-Overlay-Erfolgspfad zu begrenzen. Der unabhängige Verifier hat den nativen Capture und die Klassifikation im sicheren separaten Fixture tatsächlich geprüft. Positive Produkt-HWND-Abbildung, vollständiger erfolgreicher Produktdriver, reale Sinks und Eingabelatenz bleiben ungeprüft. Das reine Code-Review fügt keinen Laufzeitnachweis hinzu.

## Aktualisierter Status zur Verifier-Matrix

Diese Tabelle ergänzt die unveränderte [unabhängige Verifier-Matrix vom 22.10.](2026-10-22-toolbar-verifier-matrix.md). Deren lokale Prüfergebnisse sind weiterhin Belege für den damaligen Lauf. Die damalige offene Reviewverfügbarkeit ist jetzt durch einen abgeschlossenen Review mit offenem Warning ersetzt.

| Kriterium | Befehl | Exitcode | Ergebnis + Belegpfad |
|---|---|---|---|
| Identischer eingefrorener Quellstand | SHA-256-Abgleich aller `identity.json.files` mit `Get-FileHash`, Git-Identitätsabfrage | 0 | PASS. 58 Übereinstimmungen. `2026-10-24-toolbar-opus-review/identity.json`. |
| Unabhängiger Opus-Familienreview liegt vor | T3 `task_status` des gespeicherten Limit-Resume-Task | Nicht anwendbar | COMPLETED. Terminal ohne ausstehende Kinder. `2026-10-24-toolbar-opus-review/task-status.json`. |
| Keine offenen Warning-Befunde im Endreview | Review und statische Codepfadprüfung | Nicht anwendbar | NICHT ERFÜLLT. O1 ist offen. `2026-10-24-toolbar-opus-review/review.md` und dieser Nachtrag. |
| Diagnose ohne merkliche Verzögerung | Keine neue Messung | Nicht ausgeführt | OPEN/PATCHSTOP. A bleibt offen. |
| Frischer Build, zehn Suiten und sicherer nativer Fixturelauf | Befehle der unabhängigen Verifier-Matrix vom 22.10. | Damals jeweils 0 | Damals PASS. Keine Wiederholung am 24.10. Der neue Warning betrifft eine dort nicht abgesicherte Sollanforderung. |
| Commit- und Releasefreigabe | Keine Git-Mutation | Nicht ausgeführt | BLOCKED. A und O1 sind offen. Drei Fixrunden sind verbraucht. |

## Voraussetzungen für weitere Arbeit

Nach dem Rollenvertrag gehen offene Befunde nach drei Review-Fixrunden mit Optionen an Opus im Hauptchat. Es folgt keine vierte Runde durch den Runner. Agentenwechsel, Provider-Reset und dieser nachgeholte Review setzen das Budget nicht zurück.

Der Lead kann einen neuen, ausdrücklich abgegrenzten Auftrag für den Ausfall automatischer Proben sowie eine getrennte Entscheidung zu A erteilen. Eine spätere Quelländerung braucht eine passende Regression, Fixdiff-Review und einen frischen unabhängigen Verifier am neuen Stand. Bis dahin bleiben Commit und Release geschlossen.

Die historische Ursache bleibt offen, weil das bestätigte Ereignis um 16:49 im Snapshot fehlt. Für den nächsten sichtbaren Fehler bleiben die Sicherungsanweisungen im Diagnosebericht maßgeblich. Auch eine manuelle Probe kann Unknown melden. Ein eindeutiger automatischer Pixelbefund ist im jetzigen Stand wegen O1 nicht zugesichert.

Prove It Works führte zum Abgleich der realen Quellidentitäten und zur klaren Trennung zwischen statischem Befund und Laufzeitnachweis.

Dispatch-Ledger. Der nachgeholte Review lief auf `claudeAgent/claude-opus-5-5`, high, `fastMode=false`. T3 setzte den bestehenden Auftrag nach dem Limit fort. Runner-Triage, Identitätsprüfung und Dokumentation laufen in-thread. Es gibt keinen neu delegierten Auftrag und keinen Produktpatch.
