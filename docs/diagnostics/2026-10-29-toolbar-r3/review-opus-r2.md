Ich habe im Fixdiff R2 keinen kritischen Befund gefunden. Es gibt **zwei Warnings und drei Nits**. Die Retentionsmessung und die evidenceId-Zuordnung halten. Eine Freigabe ist das nicht: Die realen Artefaktprüfungen fehlen weiterhin.

**Was ich geprüft habe:** HEAD ist `d68d01b`, der Index ist leer. Die SHA256-Werte beider Patches stimmen (`04762D4B…`, `7F502E1B…`). Alle 18 integrierten Produktdateien stimmen bytegenau mit `patch-manifest.json` überein (18 ok, 0 abweichend). Den Fixdiff habe ich vollständig gelesen, dazu `ToolbarProbeMaximumChecks.cs`, die integrierte `RegionOverlay.ToolbarDiagnostics.cs` sowie die Caller und Callees in `RegionOverlay.Diagnostics.cs`, `RegionOverlay.cs`, `App.OverlayDiagnostics.cs`, `MainWindow`, `TrayMenu` und `AppRestart`. Die angegebenen Entscheidungs- und Reviewdateien habe ich ebenfalls gelesen. Ich habe nichts geändert, keine Tests gestartet und nichts delegiert.

## Findings

### 1. [warning] Eine gemessene Änderung während des laufenden Repeats wird als `Unavailable` statt `Changed` protokolliert
**Location:** `RegionOverlay.ToolbarDiagnostics.cs:350-356` (OCE-Catch) und `:379`, `:461`

**Ausführungspfad:**
1. Der Repeat läuft in der Phase Preparing, Capturing oder Rechecking. Der Nutzer bewegt die Maus über die Toolbar.
2. Hover und Fokus stehen nur im `ToolbarValidityKey` (`:105`). Sie lösen kein `TraceLiveOnly`-Ereignis aus; `IsMouseOver` kommt sonst nirgends vor. Der Zweig `MissingRepeatActive` in `ScheduleToolbarProbe` greift deshalb nicht.
3. Erst `ToolbarRequestCurrent` in `:305/317/320` bemerkt den abweichenden Key und wirft eine OCE.
4. Daraufhin folgt `InvalidateToolbarProbe(Reason.ReferenceInvalid)`. In `:379` ist `Relation` noch `Same` (gesetzt in `:307`) oder `Unavailable`. Ergebnis: `RepeatAbort.Unavailable`, und `:461` überschreibt `Relation` mit `Unavailable`.

Derselbe Hover in `RepeatDelay` (`:412`) oder `WaitingFrames` (`:198`) ergibt dagegen korrekt `Changed`. Die Tests `hover` und `focus` in `MissingRepeatCases` prüfen nur `RepeatDelay`.

**Warum das zählt:** R1 und `retention-decision.md` verlangen ausdrücklich, dass ein gemessenes `Changed` von einem nicht ausführbaren Vergleich getrennt bleibt. Das Szenario ist realistisch: Der Nutzer bewegt die Maus kurz nach der Auswahl zur Toolbar. `Unavailable` deutet dann fälschlich auf ein Infrastrukturproblem statt auf eine Nutzerinteraktion.

**Suggestion:** Im OCE-Catch bei `MissingRepeatActive` und nicht abgelaufener Deadline den Zustand neu bewerten:
- `ChromeState != Ready` → `LostReady`
- `_missingRepeatKey != ToolbarValidityKey(ReadDiagnosticSnapshot())` → `InvalidateChangedToolbarProbe()`
- sonst wie bisher

Dazu eine Regression, die den Hover-Flag im `s.Capture`-Callback setzt.

### 2. [warning] Der integrierte Prüfrunner ist an seinem jetzigen Ort weiterhin nicht ausführbar (Sol R1-2 nur teilweise behoben)
**Location:** `fix1/verify.ps1:10-11`, ebenso `identity.ps1:4`, `package.cjs:6`, `summarize.cjs:6`

**Befund:** `RepositoryRoot` ist jetzt Pflicht, das ist korrekt. Der Runner verlangt aber, dass er selbst unter `<Root>/docs/diagnostics/2026-10-29-toolbar-r3-fix1-retry/verify.ps1` liegt. Dieses Verzeichnis gibt es im Hauptrepo nicht; die Datei liegt unter `…/2026-10-29-toolbar-r3/fix1/`. Mit `-RepositoryRoot <kapture>` bricht er deshalb in Zeile 11 ab. Mit dem Worktree als Root stimmt der Skriptpfad ebenfalls nicht. Der Abbruch ist sauber, aber der übergebene Beleg lässt sich nicht wiederholen. Genau das sollte die angenommene R1-Warning beheben.

**Suggestion:** Die Evidence-Ablage aus `$PSScriptRoot` ableiten statt einen festen Ordnernamen zu verlangen. Danach einmal aus dem integrierten Pfad aufrufen.

### 3. [nit] Der Self-Test schreibt jetzt zusätzliche künstliche Gate-Fehler ins echte `application.log`
**Location:** `RestartSelfChecks.cs:51-56`

Die sieben `PrepareStartup`-Aufrufe mit ungültigen Argumenten übergeben kein `log:`. Damit landen je Lauf sieben Zeilen `Restart startup gate=InvalidArguments …` über `App.LogRestartGate` im realen Log, sofern `KAIROS_DIAGNOSTIC_LOG_DIRECTORY` nicht gesetzt ist. Genau diese Zeilen soll der Verifier beim echten Tray-Neustart auswerten. Die neue Injektionsstelle existiert bereits und wird nur in zwei von neun Aufrufen genutzt. Das verstärkt Opus R1-4 (dort „Noted“) leicht.

**Suggestion:** In diesen Aufrufen `log: _ => { }` übergeben.

### 4. [nit] Der Bericht behauptet einen „sichtbaren Tray-Balloon“, das ist nicht belegt
**Location:** `docs/diagnostics/2026-10-29-toolbar-missing-r3.md:74`

Die Suite `restart` beobachtet nur das Ereignis `RestartFailed` nach einem Tray-Menüklick. Die Balloon-Verkabelung in `App.xaml.cs` (Diff-Zeilen 22-26) führt kein Test aus. `fix1/REPORT.md` nennt die Sichtbarkeit selbst eine offene reale UI-Abnahme. „sichtbaren“ sollte deshalb gestrichen oder als ausstehend markiert werden.

### 5. [nit] Toter Busy-Zweig und dreifach duplizierte Reason/Abort-Zuordnung
**Location:** `:409`, `:396-398`; Zuordnungen in `:333-338`, `:374-380`, `:464-470`

- **Unerreichbarer Zweig:** `StartMissingRepeat` wird nur aus `ExpireToolbarProbe` in der Phase `RepeatDelay` aufgerufen. Während `RepeatDelay` kehrt `ScheduleToolbarProbe` früh zurück, und F12 verdrängt den Repeat. Der Busy-Zweig in `:409` ist deshalb nicht erreichbar. Der Testfall „busy“ erreicht ihn nur per Reflection.
- **Busy beim Planen:** In `ScheduleMissingRepeat` ist Busy nur bei einer Zustandsfolge A→B→A innerhalb eines Captures erreichbar. `AutoRequests++` steht dort vor der Busy-Prüfung und verbraucht damit Budget.
- **Duplizierte Zuordnung:** Die Abbildung zwischen `Reason` und `RepeatAbort` steht dreimal im Code. Je eine statische Hin- und Rückzuordnung würde reichen.

Das ist nur diagnoseseitig und begrenzt, deshalb kein Blocker.

## Retentionsmessung, Zuordnung und Policy: tragfähig

- **Rechnung:** Der Writer (`App.OverlayDiagnostics.cs:101-102`) ersetzt `.previous` immer durch das komplette alte Segment. Für jede Zeile ≤ M = 156.221 B enthält `.previous` danach mindestens ⌈(4.194.304 − M)/M⌉ = 26 Zeilen, zusammen mit der neuen also ≥ 27. Das gilt auch bei gemischten Zeilengrößen. 24 Sitzungen bleiben garantiert, solange M < L/23 ≈ 182.361 B. Gegenüber dem gemessenen Maximum sind das etwa 26 KB (~17 %) Luft.
- **Behauptungen im Bericht:** 445.000 B entsprechen 10,6 % eines Segments und drei Sitzungen Reserve; das stimmt. Eine 25-%-Reserve wird nirgends behauptet.
- **Wachstumsgrößen außerhalb der Fixture:**
  - Ancestor-Clips sind durch die feste Baumtiefe begrenzt (`_toolbar` → `_scene` → Viewbox → Fenstertemplate → `this`, `Diagnostics.cs:223-235`), und es bleiben nur gefilterte Einträge übrig.
  - Die Zahlen 3/2 in der Fixture sind gesetzt, nicht aus dem realen Baum abgeleitet. Jeder weitere qualifizierende Clip in beiden Layouts kostet pro Summary etwa 22 × ~250 B ≈ 5,5 KB. Vier bis fünf zusätzliche würden die Luft aufbrauchen.
  - Monitore stehen nur einmal in `nativeAtEnd`.

  Die Messung der echten HWND-Summary bleibt deshalb ein notwendiges Restgate.
- **Semantische Zuordnung:** `evidenceId = Generation`. Alle Erzeugungspfade vergeben eindeutige Generationen: Invalidate erhöht, BeginWait erhöht, und der LostReady-Mark nutzt `++`. `DistinctBy` fasst deshalb nur identische veröffentlichte Records zusammen. Kontextkörper ohne Ticks/Utc werden nur bei bytegleichem JSON geteilt; unterschiedliche `Render.Number` bleiben getrennt.
- **Policy:** 2 × 4 MiB, die ausführliche 8-MiB-Kapazität unverändert. Das liegt innerhalb der Freigabe in `retention-decision.md` (≤ 8 MiB, vorzugsweise 4).
- **Repeat ansonsten wie verlangt** (geprüfte Pfade):
  - genau ein Platz pro Sitzung, eigene Sequenz (`-original`) und eigene Generation
  - vollständiger Key, Revision und `SameReference`
  - Original, First-Slots, Last und Marks unangetastet
  - Close, Shutdown, Superseded, LostReady, Deadline und AutoLimit sind terminal und geben Timer und Referenz frei
  - bei ausgeschalteter Diagnose keine neue Arbeit
  - nur lesende Rendering-Felder, kein Renderfix

## Stand der R1-Befunde

| R1 | Status |
|---|---|
| Sol 1: feste Fixture-Steuerdateien | **behoben** (GUID-Unterordner, `Program.cs:30`). Die zwei Läufe sind laut Worker belegt, ich habe sie nicht wiederholt. |
| Sol 2: Runner mit falschem Repo-Pfad | **teilweise, offen.** Siehe Finding 2. |
| Opus 1: mehrfach serialisierte Vollkontexte | **im Code behoben**, Retention für die Fixture belegt. Größe der echten HWND-Summary offen. |
| Opus 2: unsichtbare Neustartfehler | **behoben.** Das Child protokolliert InvalidArguments, Failed und TimedOut. Der Parent löst Event und Balloon aus. Die Sichtbarkeit des Balloons ist ein UI-Gate. |
| Opus 3 SessionEnding / 5 Revision-Reflection | unverändert „Noted“ beziehungsweise „Dismissed“. Kein neuer Fixbezug. |
| Opus 4: Self-Test-Logs | unverändert „Noted“, durch den Fix leicht verstärkt (Finding 3). |

## Offene Restgates (getrennt von den Codebefunden)
- echter Tray-Klick „Neu starten“: genau eine neue PID, derselbe `ProcessPath`, Settings-Hash, Hotkey, kein zweites Tray-Icon; echter Fehler-Balloon
- Strg+Umschalt+F12 im echten RegionOverlay-HWND: Mark, Ergebnis und Kontext gehören zusammen; Known-Werte für Rendering/Layered/`UsesPerPixelOpacity`; **gemessene Bytegröße der echten Summary** im Vergleich zu 182.361 B
- rechtsbündige Toolbar, Clamps, vertikales Umklappen und Glas-Crop auf der echten Mixed-DPI-Anordnung
- Deployment am Standardpfad mit Backup; frischer unabhängiger Verifier
- Die Ursache der Missing-Fälle bleibt **OFFEN**.

Für die Fixrunde empfehle ich, Findings 1 und 2 vor der Endverifikation zu beheben, beide sind klein. Die Nits 3 bis 5 kann der Lead einzeln entscheiden.
