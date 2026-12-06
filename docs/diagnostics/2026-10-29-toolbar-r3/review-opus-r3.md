# R3-Review: Fixdiff `r2-final/fix-only.patch`

Ich habe nur gelesen. Ich habe nichts geändert, keine Tests oder Produktprozesse gestartet und nichts weiterdelegiert.

**Ergebnis: keine Criticals, keine Warnings, zwei Nits.** Eine Artefaktfreigabe ist das nicht.

**Geprüfte Identität:**
- Der Patch-SHA256 ist `B8878D64…9FAE` und stimmt mit der Vorgabe überein.
- Die drei geänderten Produktdateien stimmen mit `patch-manifest.json` überein (`BF45F4B7…`, `69F85EFF…`, `256F6A6C…`).
- Der aktuelle Hash von `verify.ps1` ist `02D1B529…7AE5`. Er steht so in den `verified.json` von RED `f7b13338`, GREEN `de7fbdbc` und im integrierten Lauf `4ea26d2f`.

## Findings

### 1. [nit] Die Gate-Log-Prüfung im Runner unterscheidet nur, solange der Self-Test still bleibt
**Location:** `fix1/verify.ps1:126-127`

**Finding:** Die Prüfung `$taskLog.Contains('gate=InvalidArguments')` belegt das echte Apphost-Gate nur, weil der Self-Test seit diesem Fix nichts mehr in dieses Log schreibt. Self-Test und Apphost-Fälle teilen sich dasselbe `KAIROS_DIAGNOSTIC_LOG_DIRECTORY` (`verify.ps1:31`). Die Self-Test-Zeilen tragen dieselbe Form (`gate=InvalidArguments parentPid=0`).

**Evidence:**
- Im integrierten Lauf vor dem Nit-Fix stehen in `fix1/runs/4ea26d2fe0ec44e0b5bb2547a8be14ef/diagnostic-logs/application.log` acht `InvalidArguments`-Zeilen und eine `TimedOut`-Zeile. Sieben davon kommen aus dem Self-Test. Die Prüfung wäre also auch ohne Apphost-Log grün gewesen.
- In GREEN `de7fbdbc…/diagnostic-logs/application.log` stehen jetzt genau eine `InvalidArguments`- und eine `TimedOut`-Zeile.

Der Fix ist richtig. Die Unterscheidungskraft hängt aber an einer Konvention und nicht an der Prüfung selbst.

**Suggestion:** Die Treffer genau zählen, also je Gate genau eine Zeile verlangen. Dann fällt ein Rückfall im Self-Test sofort auf.

### 2. [nit] Der neue LostReady-Zweig im OCE-Catch hat keine Regression und gilt auch für normale Proben
**Location:** `RegionOverlay.ToolbarDiagnostics.cs:356`

**Finding:** `else if (ChromeState != FrameChromeState.Ready) InvalidateToolbarProbe(Reason.LostReady);` greift nicht nur bei einer Folgeprobe. Auch bei einer normalen Probe wird ein solcher OCE jetzt als `Unknown(LostReady)` veröffentlicht statt wie bisher als `ReferenceInvalid`. Die neue Regression `MissingRepeatInteractionDuringCapture` deckt nur den Changed-Zweig ab. Die vorhandenen LostReady-Tests (`ToolbarProbeRegressionChecks.cs:250`, `:434`) rufen `InvalidateToolbarProbe` direkt per Reflection auf.

**Evidence:** Der Zweig ist kaum erreichbar:
- Chrome-Wechsel laufen über den Trace und `ScheduleToolbarProbe` (`RegionOverlay.Diagnostics.cs:174` → `:113`/`:120`). Dort wird die Generation synchron erhöht.
- Beim Schließen läuft zuerst `InvalidateToolbarProbe(Reason.Closed)` (`:510`), bevor `_closed` wirkt.

Der Catch sieht danach also `generation != _probeGeneration`. Die Reihenfolge Deadline → LostReady → Changed → ReferenceInvalid ist korrekt. Es ist kein Fehler, sondern eine kleine ungetestete Verhaltensänderung, die das Intent („Deadline und LostReady bleiben getrennt“) beansprucht.

**Suggestion (optional):** Einen Fall ergänzen, bei dem `s.Capture` den Chrome-Zustand verlässt. Alternativ im Report festhalten, dass dieser Zweig defensiv und ungetestet ist.

## Geprüfter Ausführungspfad für den Kernfix (ohne Befund)

1. Die Folgeprobe startet mit `_toolbarProbeKey = _missingRepeatKey` (`:419` → `BeginToolbarWait`).
2. Im Capture-Callback wird `IsMouseOverCache` bzw. `IsKeyboardFocusWithinCache` gesetzt. `_toolbar.IsMouseOver` liest dieses Flag.
3. Bei `:315-316` wird das Ergebnis in die Evidence übernommen. Bei `:317` scheitert `ToolbarRequestCurrent`, weil Hover/Fokus im Key steht (`:105`), und wirft einen OCE.
4. Im Catch ist die Deadline noch offen und der Chrome-Zustand Ready. `MissingRepeatActive` ist wahr, und `_missingRepeatKey` weicht vom aktuellen Key ab. Deshalb folgt `InvalidateChangedToolbarProbe()`.
5. `InvalidateChangedToolbarProbe()` setzt `Relation = Changed` und ruft `InvalidateToolbarProbe(ReferenceInvalid)` auf. Daraus wird `RepeatAbort.Changed` (`:383`), und `:465` lässt `Relation` unverändert.
6. `AbortMissingRepeat` gibt `_missingRepeatOriginalRequest` und den Timer frei. Das Original, `FirstMissing` und `Last` bleiben unberührt, weil nicht veröffentlicht wird.

Die Abfrage im Catch ist gleichwertig zu der in `ToolbarRequestCurrent`, weil der Repeat-Key gleich dem Probe-Key ist. Das Budget bleibt einmalig: `AutoRequests` wird nur in `ScheduleMissingRepeat` erhöht, und weil der autoKey Hover und Fokus ausschließt, startet keine Auto-Probe.

**Beleg für den Test:**
- RED `f7b13338…/self-test/self-test.json`: genau eine fehlgeschlagene Suite mit der Meldung „…must remain Changed… IsMouseOverCache“, zehn Suites bestanden.
- GREEN: elf Suites bestanden.

Die Reflection über `UIElement.WriteFlag` ist WPF-intern. Ändert sich das, schlägt der Test laut fehl (über `Enum.Parse` bzw. `!`), statt still zu bestehen.

## Zuordnung der R2-Punkte

| R2-Punkt | R3-Status |
|---|---|
| Opus W1: Hover/Fokus während des Repeats wird Unavailable | **Behoben** (Pfad oben, RED schlägt fehl, GREEN besteht) |
| Sol/Opus W2: Pfadguard des integrierten Runners | **Behoben.** Der Guard prüft nur `src/KairosCapture/KairosCapture.csproj` unter `RepositoryRoot`; die Ausgabe hängt an `$PSScriptRoot`. Der integrierte Lauf `4ea26d2f` sowie RED und GREEN liefen mit `runner = …\2026-10-29-toolbar-r3\fix1\verify.ps1` und `repositoryRoot = kapture`. |
| Opus Nit 3: künstliche InvalidArguments-Logs aus dem Self-Test | **Behoben** (`RestartSelfChecks.cs:56` mit `log: _ => { }`; GREEN-Log hat genau eine Zeile je Gate). Die Absicherung dazu ist Nit 1 oben. |
| Opus Nit 4: „sichtbarer Balloon“ im Kurzbericht | **Behoben** (`toolbar-missing-r3.md:74`: „seine tatsächliche Sichtbarkeit ist bisher nicht belegt“) |
| Opus Nit 5 sowie Opus R1-3/4/5 | Unverändert Noted bzw. Dismissed; kein neuer Bezug zum Fix |

## Echte Restgates (durch dieses Review nicht geschlossen)

- **Echter Tray-Neustart:** genau eine neue PID, derselbe Pfad, Settings und Hotkey; Sichtbarkeit des Fehler-Balloons.
- **Strg+Umschalt+F12 am echten RegionOverlay-HWND:** Mark, Ergebnis und Kontext gehören zusammen; gemessene Summarygröße im Vergleich zu ≈182.361 B.
- **Reale Toolbar:** rechtsbündig, mit Clamps, Flip und Crop auf der echten Mixed-DPI-Anordnung.
- **Deployment** am Standardpfad mit Backup.
- **Frischer unabhängiger Sol-xhigh-Endverifier** am identischen integrierten Artefakt (DLL `1A575E24…`, MVID `23ec07d3-…`). Die Artefaktidentität habe ich nicht neu gemessen.
- **Die ursprüngliche Missing-Ursache bleibt offen.**

**Provider, Modell, Effort:** Anthropic Claude Opus 5.5 (`claude-opus-5-5`) im Claude-Code-Harness, mit dem Effort, den der Harness gesetzt hat. `models.md` sieht für die Rolle „interrogate reviewers“ `codex/gpt-6.1-sol xhigh` bzw. `codex/gpt-6-astra high` vor. Dieses Review ersetzt keinen dieser Plätze; ob es als Opus-Panelrolle zählt, entscheidet der Lead.
