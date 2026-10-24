# Fehlende Overlay-Werkzeugleiste am 22. Oktober 2026

Die Ursache bleibt **OFFEN**. Gegenstand ist das gemeldete zeitweise Fehlen der Toolbar nach dem Aufziehen einer Auswahl. Der gesicherte Snapshot enthält ausschließlich **16:51:10.2677741 bis 16:51:34.7830933 CEST**, Captures **38 bis 41**. Der vom Nutzer bestätigte Fehler gegen **16:49** fehlt. Die erhaltenen Logs belegen interne Zustände und Geometrie, aber keine sichtbaren Toolbar-Pixel. Keine dieser Sessions erhält deshalb ein visuelles Erfolgs- oder Fehlerlabel.

Der Bericht übernimmt die autoritativen [forensischen Befunde](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-22-toolbar-forensic-evidence.md) und die [Code-Einordnung](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-22-toolbar-grounding.md). Nachprüfungen lesen ausschließlich den gesicherten Snapshot und Repository-Dateien. Live-Logs und die laufende Anwendung bleiben unberührt.

## Entscheidung und Prüfung vom 24.10.2026

Runde 2 übernimmt den integrierten Quelldiff und ergänzt ausschließlich einen Guard vor dem App-Exit-Drain für die gesondert erlaubte Off-Bedingung. Der vollständige unabhängige [Opus-Review](2026-10-24-toolbar-r2/opus-review.md) umfasst den integrierten Stand vor diesem Einzeilenpatch mit 24 Dateien und +2817/-20 Zeilen. Es gibt keine P0/P1. Zwei P2 in Runner-Fehlerpfaden und neun P3 bleiben auf ausdrückliche Anweisung ungefixt. Es gibt keinen weiteren Performanceversuch. Der frische unabhängige Endverifier prüfte den Endstand einschließlich des Off-Patches. Ein unabhängiger nativer Ergänzungsnachweis schließt dessen einziges fehlendes Pflichtgate. Die [Matrix](2026-10-22-toolbar-verifier-matrix.md) urteilt **PASS WITH ACCEPTED LIMITATIONS**.

Gate A ist nach Entscheidung des Leads eine bekannte Einschränkung mit Performance-Patchstopp. Die festgelegte Beschreibung lautet: "Diagnosemodus kann nach Ready einmalig etwa 40 ms UI-Arbeit verursachen". Das ist kein gemessener Grenzwert für die gesamte Produktlatenz. Weitere Zustandswechsel, Validity-Key- und Abschlussserialisierung verursachen im aktivierten Diagnosemodus ebenfalls Arbeit. Kleine Renderziele begrenzen die besuchte WPF-Scene nicht. Die Ursache sämtlicher Laufzeittails bleibt ungeklärt.

Der Bildschirmnachweis ist ausschließlich Opt-in. Bei Diagnose aus am Beginn einer Sitzung endet `InitializeDiagnostics` vor `_liveTrace` und Handlern (`RegionOverlay.Diagnostics.cs:85`). `InitializeToolbarDiagnostics` endet vor Session und Shutdown-Abo (`RegionOverlay.ToolbarDiagnostics.cs:59`). Der Trace-Pfad endet vor Snapshot und Probeplanung (`RegionOverlay.Diagnostics.cs:157`). Referenzaufbau und Capture (`RegionOverlay.ToolbarDiagnostics.cs:243` und `:270`), Timer (`:185`) und Rendering-Abo (`:152`) werden nicht erreicht. F12 umgeht das Gate nicht (`RegionOverlay.Diagnostics.cs:150`). Schließen und Summary prüfen die fehlende Session (`RegionOverlay.ToolbarDiagnostics.cs:330` und `:347`).

Der [isolierte Laufzeitnachweis](2026-10-24-toolbar-r2/off-proof/summary.json) übt vier Off-Szenarien und zwei On-Kontrollen am neu gebauten Release aus. Alle Szenarien haben Exitcode 0. Off ruft keinen Referenz-, Capture-, Native-Reader-, Trace- oder Session-Sink auf. Off erzeugt keine diagnostischen Dispatcher-Posts, Timer, ausstehenden Requests oder Frame-Abonnements. Die On-Kontrollen aktivieren dieselben Hooks erfolgreich. Unshown-WPF-Tests und Source-Analyse ergänzen einander. Ein Produkt-HWND wurde nicht gezeigt.

Synchrone Null-Guards und der bestehende Anomalielog bei einer abgebrochenen Geste bleiben vorhanden. Für die wörtliche Off-Bedingung ist die bisher unbedingte Queue-Sperre beim App-Ende beseitigt. `OnExit` prüft `_sessionWrites.IsCompleted`, bevor `DrainOverlaySessions` aufgerufen wird. Eine unbenutzte oder abgeschlossene Queue verursacht dadurch weder Sperre noch Warten. Noch ausstehende akzeptierte Diagnosewrites behalten ihren begrenzten Drain. Der funktionale [RED/GREEN-Gegenbeleg](2026-10-24-toolbar-r2/off-exit-fix/HANDOFF.md) prüft tatsächliche alte und neue Release-DLLs. Zwei Completed-Fälle schlagen im alten Stand fehl. Alle vier Fälle bestehen mit dem Guard, einschließlich beider Pending-Kontrollen. Die Präferenz gilt pro Overlay-Sitzung und wird beim nächsten Start erneut gelesen.

Der separate Off-Schutzcheck meldet FAIL mit Exitcode 2 ausschließlich wegen einer autorisierten Indexänderung des Runners während des Tests. Der Nachweis für Bedingung 1 ist getrennt davon PASS. Der Runner hat 49 ausgeschlossene Pfade ohne Dateilöschung aus dem Index entfernt. Sämtliche Produkttests und Quelleinträge bleiben unverändert. [index-change-note.md](2026-10-24-toolbar-r2/index-change-note.md) ordnet die Belege zu. Der frische Endverifier prüft seinen Eingang und Abschluss separat.

Die beiden bestätigten P2 sind `compile-fixture.ps1:19` und `test-runner-arguments.ps1:33`. Ein dynamisch wirksames `break` aus einem per Dot-Source ausgeführten Rumpf kann jeweils eine übergeordnete Schleife beziehungsweise das Skript verlassen und trotz fehlgeschlagenem Schritt Exitcode 0 erzeugen. Die Befunde werden dokumentiert und nicht korrigiert. Der Endverifier prüft reale Ergebnisse und Artefakte zusätzlich zum Exitcode.

Der frische native Funktionslauf scheiterte zunächst an einer Fixture-Voraussetzung. Seine 1024 Pixel breite Testfläche konnte die nach außen gerundete Referenzkante bei gemessenen 1000.0000000000018 Toolbar-Pixeln nicht aufnehmen. Ein unabhängiger Ergänzungsprüfer verwendet dieselbe frische Produkt-DLL und ausschließlich in seiner eigenen Testhülle 1280 statt 1024 Pixel Breite. Der [Harness-Diff](2026-10-24-toolbar-r2/native-retry/harness-only.diff) enthält nur diesen Wert. Der [eine kontrollierte Wiederholungslauf](2026-10-24-toolbar-r2/native-retry/native-result/result.json) erreicht Drawn, Missing mit zwei Goldkontrollen, Ambiguous/MixedPixels und Unknown/Occluded mit Exitcode 0. Produktionscode, Klassifikation und Assertions bleiben unverändert. Der erste fehlgeschlagene Versuch bleibt als Evidenz erhalten.

Die P3 betreffen CAPTUREBLT, konservative Verdeckung, ReferenceInvalid, das Auto-Probe-Limit, synchrone Diagnosearbeit, Runner-Timeouts, SDK-/rg-Voraussetzungen, einen Off-Test nach dem dritten Frame sowie InternalsVisibleTo. Einzelheiten und Grenzen stehen im vollständigen Review und in der [aktuellen Übergabe](2026-10-22-toolbar-final-handoff.md). Die folgenden forensischen Abschnitte sowie die Abschnitte zur ersten Integration beschreiben den historischen Stand. Ihre damaligen offenen Freigaben werden durch Runde 2 bewertet.

## Zeitbezug, Identität und Abdeckung

Angefragt war das lokale Zeitfenster **16:45 bis 16:52 am 22.10.2026**. `Record()` erfasst `DateTimeOffset.UtcNow` und schreibt das Feld `utc`. Die Rohwerte tragen `+00:00`. Die Windows-Zeitzone `W. Europe Standard Time` ergibt an diesem Datum `+02:00`. Damit gilt beispielsweise `2026-10-22T14:51:10.2677741+00:00` = `2026-10-22T16:51:10.2677741+02:00`. Beleg sind `overlay-diagnostics.log.previous:1` und [RegionOverlay.Diagnostics.cs:277](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:277), insbesondere Zeilen 280 und 291. Alle folgenden Uhrzeiten sind CEST.

Die untersuchten Dateien liegen unter `C:\Users\Axel_desktop\AppData\Local\KairosCapture\logs-snapshot-20261022-1649`. Der Verzeichnisname belegt keinen Inhalt um 16:49.

| Datei | Bytes | JSONL-Zeilen | SHA-256 |
|---|---:|---:|---|
| `overlay-diagnostics.log.previous` | 8.374.794 | 10.551 | `17801d218354a0708447bfa1e58ce52f769975d5a42203e5ab0b321763dd290f` |
| `overlay-diagnostics.log` | 2.479.350 | 3.117 | `b8b336bc19b88e41f75cfd347c79c0a97ba02adda34ef7a03b8b00ab0dab4f7a` |

Alle 13.668 Zeilen sind parsebar. Die 304 erhaltenen Ereignisbatches enthalten lückenlos `part=0..parts-1`, übereinstimmende Metadaten und jeweils einen abschließenden `Complete`-Datensatz. Alle Zeilen melden `writeFailures=0` und `lastWriteCode=0`. Diese Integrität gilt für den erhaltenen Ausschnitt. Sie belegt keine vollständige Aufbewahrung des angefragten Zeitfensters.

Alle Datensätze tragen dieselbe Laufidentität, bereits sichtbar in `overlay-diagnostics.log.previous:1` und `overlay-diagnostics.log:1`.

| Feld | Wert |
|---|---|
| `run` | `e0e21dbd-db73-4473-aac8-c8b874a763d6` |
| `process` | `64188` |
| `processStartUtc` | `2026-10-21T15:31:22.6098923Z` |
| `build` | `0e662fac-0880-4e6f-a064-1d9cb56e2fe8` |
| Untersuchte Quellbasis | `dev`, Commit `4a888a07fd5bd7ab8cbe9e8f0529ae6e39ea7750` |

`build` ist die Modul-MVID, wie [RegionOverlay.Diagnostics.cs:271](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:271) zeigt. Die Logs beweisen keine Zuordnung dieser Binärdatei zu einem Git-Commit. Die relevanten untersuchten Quelldateien entsprachen dem genannten HEAD. Quelltext-Zeilennummern in diesem historischen Bericht beziehen sich auf diese Basis; sie lassen sich mit git show 4a888a0:<Pfad> prüfen.

Die Rotation behält nur die aktuelle Datei und einen Vorgänger. Beim Überschreiten von 8 MiB überschreibt der nächste Wechsel `.previous`. Das erklärt die begrenzte Aufbewahrung, datiert aber keine konkret verlorene Session. Beleg ist [App.OverlayDiagnostics.cs:13](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/App.OverlayDiagnostics.cs:13), Zeilen 50 und 51. Vollständige Batches und fehlende frühere Sessions sind damit vereinbar.

## Sämtliche erhaltenen Sessions im angefragten Fenster

| Capture | Erhaltener Zeitraum CEST | Exakte Abdeckung | Aufgezeichneter Ablauf |
|---|---|---|---|
| 38 | 16:51:10.2677741 bis 16:51:11.5994315 | `overlay-diagnostics.log.previous:1` bis `:3747`, seq 55 bis 137 | Beginn mitten in `Dragging/New`. Reguläres `MouseUp`, danach `Ready` und Schließen. Sessionbeginn und Capture-Anforderung fehlen. |
| 39 | 16:51:12.6181659 bis 16:51:13.7622047 | `overlay-diagnostics.log.previous:3748` bis `:4541`, seq 1 bis 18 | `Created` bis `WindowClosed`. Durchgehend `Empty` vor dem Schließen. Keine Auswahlgeste, keine Capture-Anforderung, kein `Ready`. |
| 40 | 16:51:27.3136721 bis 16:51:30.1503779 | `overlay-diagnostics.log.previous:4542` bis `:10027`, seq 1 bis 122 | `Created` bis `WindowClosed`. Eine `New`-Geste. Capture-Anforderung erfolgreich bei `:5201`. Reguläres `MouseUp`, danach `Ready`. |
| 41 | 16:51:33.0470006 bis 16:51:34.7830933 | `overlay-diagnostics.log.previous:10028` bis `:10551`, seq 1 bis 12, dann `overlay-diagnostics.log:1` bis `:3117`, seq 13 bis 81 | `Created` bis `WindowClosed`. Eine `New`-Geste. Capture-Anforderung erfolgreich bei `overlay-diagnostics.log:136`. Reguläres `MouseUp`, danach `Ready`. |

Die Rotation trennt Capture 41 zwischen vollständigen Ereignissen. `ContentRendered`, seq 12, endet in `overlay-diagnostics.log.previous:10551`. `GestureBegan`, seq 13, beginnt in `overlay-diagnostics.log:1`. Capture 38 ist am Anfang abgeschnitten. Für den Rest von 16:45 bis 16:52 liegt kein weiterer erhaltener Sessionbeleg vor.

## Fehler und Erfolg lassen sich nicht einzelnen Captures zuordnen

| Vergleichsfall | Beleg | Zulässige Aussage |
|---|---|---|
| Fehlende Toolbar gegen 16:49 | Bestätigte Nutzerbeobachtung, außerhalb beider Snapshot-Dateien | Der Fehler wurde beobachtet. Session-ID und interne Zustände fehlen. |
| Funktionierende Versuche zwischen 16:49 und 16:51 | Nutzerbericht ohne visuelle Zuordnung zu einer Capture-ID | Erfolgreiche Versuche wurden beobachtet. Capture 38, 40 oder 41 darf nicht einzeln als Erfolg bezeichnet werden. |
| Captures 38, 40 und 41 | Die nachfolgenden Ereignis- und Geometrietabellen | Die aufgezeichneten Zustände erreichen `Ready` und eine angeordnete Toolbar. Ihre tatsächliche Sichtbarkeit bleibt unbekannt. |
| Capture 39 | `overlay-diagnostics.log.previous:3748` bis `:4541` | Ohne Auswahl ist keine Toolbar zu erwarten. Das ist kein belegter Toolbar-Ausfall. |
| Beendetes Screenpipe | Nutzerkontext, keine Screenpipe-Prozessdaten in diesen Logs | Weder zeitliche Zuordnung noch Kausalität zum Fehler ist belegt. |

## MouseUp, CaptureLost und Fokus

Die drei Auswahl-Sessions zeigen dieselbe Reihenfolge. Zwei `VisibilityChanged`-Ereignisse gehen `GestureEnded` voraus. Danach folgen `CaptureLost`, `Rendered`, `ToolbarMeasured` und `Closing`.

In der nächsten Tabelle gilt jeweils das vorangestellte Log für alle Zeilenangaben derselben Zeile. Die Uhrzeiten beginnen alle mit `16:51:`.

| Capture und Log | Erstes `Ready` | `GestureEnded` | `CaptureLost` | `Rendered` in `Ready` | `ToolbarMeasured` | `Closing` |
|---|---|---|---|---|---|---|
| 38, `overlay-diagnostics.log.previous` | 10.6428812, Zeile 3106 | 10.6487128, Zeile 3196 | 10.6516022, Zeile 3242 | 10.6537774, Zeile 3288 | 10.6563732, Zeile 3334 | 11.5303514, Zeile 3380 |
| 40, `overlay-diagnostics.log.previous` | 29.0407205, Zeile 9386 | 29.0487783, Zeile 9476 | 29.0510532, Zeile 9522 | 29.0552964, Zeile 9568 | 29.0588585, Zeile 9614 | 30.0865952, Zeile 9660 |
| 41, `overlay-diagnostics.log` | 33.9306296, Zeile 2476 | 33.9397583, Zeile 2566 | 33.9415236, Zeile 2612 | 33.9439641, Zeile 2658 | 33.9485090, Zeile 2704 | 34.6902255, Zeile 2750 |

Alle drei `GestureEnded`-Zustände enthalten `end=MouseUp`, `gesture=None`, `active=true` und `capture=true`. Die folgenden `CaptureLost`-Zustände enthalten `source=Overlay`, `gesture=None`, `end=MouseUp` und `capture=false`. Das entspricht der absichtlichen Freigabe nach Gestenabschluss. [RegionOverlay.cs:503](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:503) setzt `_gesture=None`, aktualisiert die Auswahl und protokolliert `GestureEnded`, bevor Zeile 527 `_releaseCapture()` aufruft. Die erhaltenen Capture-Verluste belegen keine unterbrochene Geste.

Ab Aktivierung bis zum Schließen bleibt `active=true`. Die Deaktivierung folgt jeweils erst auf `Closed`.

| Capture | `Closed` | Nachfolgendes `Deactivated` mit `chrome=Closed` |
|---|---|---|
| 38 | `overlay-diagnostics.log.previous:3518` | `overlay-diagnostics.log.previous:3656` |
| 39 | `overlay-diagnostics.log.previous:4317` | `overlay-diagnostics.log.previous:4452` |
| 40 | `overlay-diagnostics.log.previous:9798` | `overlay-diagnostics.log.previous:9936` |
| 41 | `overlay-diagnostics.log:2888` | `overlay-diagnostics.log:3026` |

`ContentRendered data=0` bei Capture 40 in `overlay-diagnostics.log.previous:5021` ist kein Renderfehler. Das Feld enthält den Rückgabewert von `Activate()`, siehe [RegionOverlay.cs:265](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:265). Der Zustand meldet bereits `active=true`. Captures 39 und 41 melden dort `data=1`.

Keine erhaltene Session meldet `GestureCancelled`, `ReleasedMove`, `SecondPress`, `PointerUpIdle`, `CursorReadFailed`, `DpiChanged`, `PlacementFailed`, `OutputFailed` oder `SnapshotRequested`. Es gibt keine protokollierte Ausgabeoperation. Der Auslöser des Schließens ist nicht aufgezeichnet.

## Renderbeobachtung und Zeitabstände

Jede Auswahl-Session enthält genau ein `Rendered`-Ereignis in `Ready`. Capture 38 meldet Render 56 mit Revision 59 bei `overlay-diagnostics.log.previous:3288`. Capture 40 meldet Render 49 mit Revision 51 bei `overlay-diagnostics.log.previous:9568`. Capture 41 meldet Render 28 mit Revision 31 bei `overlay-diagnostics.log:2658`. Alle drei melden acht eingereichte Handles und die aktuelle Revision.

Der Marker stammt aus `FrameChrome.OnRender`, siehe [RegionOverlay.cs:764](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:764), Zeilen 778 bis 787. Er erfasst Zeichnungsaufrufe für Auswahlrahmen und Handles. Die Toolbar ist ein separates Scene-Kind, siehe [RegionOverlay.cs:215](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:215). Der Marker zählt weder präsentierte Compositor-Frames noch sichtbare Toolbar-Pixel. Periodische Messungen nach `Ready` und eine Präsentationsbestätigung fehlen.

Die Abstände verwenden monotone `ticks` bei `frequency=10.000.000`. Die Berechnung lautet `1000 * (ticksB - ticksA) / frequency`. Die Werte messen Ereigniszeitpunkte, keine Bildschirmlatenz. Für Gestenbeginn gelten `overlay-diagnostics.log.previous:5066` und `overlay-diagnostics.log:1`. Die übrigen Bezugspunkte stehen in der Ereignistabelle.

| Capture | Gestenbeginn bis Ende | Ende bis Capture-Verlust | Ende bis `Rendered` | Ende bis `ToolbarMeasured` | Erstes `Ready` bis `Closing` |
|---|---:|---:|---:|---:|---:|
| 38 | Beginn fehlt | 2,8893 ms | 5,0647 ms | 7,6604 ms | 887,4670 ms |
| 40 | 571,2346 ms | 2,2756 ms | 6,5186 ms | 10,0808 ms | 1045,8708 ms |
| 41 | 338,3725 ms | 1,7655 ms | 4,2061 ms | 8,7511 ms | 759,5936 ms |

Bei den drei `Rendered`-Snapshots hat die Toolbar noch `actualWidth=0`, `actualHeight=0` und `arrangeValid=false`. Ihre gewünschte Größe beträgt bereits 1020 × 54, ihre angeforderte Sichtbarkeit ist `Visible`. Erst die jeweils folgenden `ToolbarMeasured`-Snapshots zeigen gültiges Layout und volle Größe. Dieser gemeinsame Zwischenzustand belegt keine dauerhaft fehlende Toolbar. Die Reihenfolge passt zu [RegionOverlay.cs:549](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:549), wo Sichtbarkeit vor Positionierung und Arrangement gesetzt wird.

## Toolbar-Geometrie, Monitore und DPI

Alle Rechtecke verwenden `(x,y,Breite,Höhe)`. Scene-Koordinaten beziehen sich auf den virtuellen Desktop mit Ursprung `(-3840,0)`. Die Bildschirmabbildung addiert diesen Ursprung.

| Capture | Auswahl in Scene-Koordinaten | Angeordnete Toolbar in Scene-Koordinaten | Toolbar auf dem Bildschirm | Konkrete Belege |
|---|---|---|---|---|
| 38 | `(5199,175,1224,962)` | `(5199,1149,1020,54)` | `(1359,1149,1020,54)` | Auswahl `overlay-diagnostics.log.previous:3196`, Toolbar `:3344`, Schließzustand `:3390` |
| 40 | `(6122,315,1486,1018)` | `(6122,1345,1020,54)` | `(2282,1345,1020,54)` | Auswahl `overlay-diagnostics.log.previous:9476`, Toolbar `:9624`, Schließzustand `:9670` |
| 41 | `(4762,380,894,860)` | `(4762,1252,1020,54)` | `(922,1252,1020,54)` | Auswahl `overlay-diagnostics.log:2566`, Toolbar `:2714`, Schließzustand `:2760` |

Bei `ToolbarMeasured` und `Closing` melden alle drei Toolbars `Visible=true`, `isVisible=true`, `effectiveOpacity=1`, gültige Messung und Anordnung sowie tatsächliche Größe **1020 × 54**. Berechnete, beobachtete, auf den Bildschirm abgebildete und geclippte Rechtecke stimmen überein. Alle Toolbars liegen zwölf Pixel unter der Auswahl, vollständig auf dem primären Monitor und innerhalb seiner Arbeitsfläche. Keine erhaltene Auswahl prüft die Platzierung oberhalb.

Die gemeinsame Umgebung ist wie folgt aufgezeichnet.

| Messgröße | Wert |
|---|---|
| Natives Overlay und Client-Bildschirmrechteck | `(-3840,0,7680,2160)` |
| Fenster-DPI | 96 |
| Fenster- und Scene-Skalierung | Jeweils 1 |
| Device- und Scene-to-Client-Transformation | Identität |
| Prozess- und Thread-Awareness | Jeweils 2, `perMonitorV2=1` |
| Primärer Monitor | `(0,0,3840,1600)`, Arbeitsfläche `(0,0,3840,1552)`, DPI 96 |
| Sekundärer Monitor | `(-3840,0,3840,2160)`, Arbeitsfläche `(-3840,0,3840,2088)`, DPI 144 |

Die exakten Umgebungsbelege sind `overlay-diagnostics.log.previous:3289` bis `:3290` und `:3331` bis `:3332` für Capture 38, `:4228` bis `:4229` und `:4269` bis `:4270` für Capture 39, `:9569` bis `:9570` und `:9611` bis `:9612` für Capture 40 sowie `overlay-diagnostics.log:2659` bis `:2660` und `:2701` bis `:2702` für Capture 41. Der Desktop hat unterschiedliche Monitor-DPI. Die erhaltenen Sessions zeigen weder einen DPI-Wechsel noch eine falsch platzierte Toolbar.

## Grenzen der Ursachenbewertung

`measuredScreen` bezeichnet aus WPF-Geometrie und Client-Ursprung berechnete Bildschirmkoordinaten. Es liest keine Pixel, siehe [RegionOverlay.Diagnostics.cs:195](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:195), Zeilen 195 bis 227 und 254 bis 261. Auch `Visible`, Opazität 1 und gültiges Layout beweisen deshalb keine Präsentation.

Die Clip-Beobachtungen melden für Vorfahren oberhalb von `_scene` `TransformFailure` bei deaktiviertem `clipToBounds`. Belege sind `overlay-diagnostics.log.previous:3347` bis `:3351`, `:9627` bis `:9631` und `overlay-diagnostics.log:2717` bis `:2721`. Der dort ungültige Transformationsweg leert den aufgezeichneten effektiven Clip nicht. Der gerundete Clip des Toolbar-Kindes ist lediglich `BoundsOnly`. Diese Diagnosegrenzen sind keine belegte Ausfallursache.

`PositionToolbar()` begrenzt an das gesamte virtuelle Rechteck, siehe [RegionOverlay.cs:575](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:575). Bei ungleichen Monitorhöhen kann andere Auswahlgeometrie in einen Bereich ohne Monitor fallen. Keines der erhaltenen Toolbar-Rechtecke liegt dort. Eine unvollendete Geste wäre ein anderer Mechanismus. Die hier erhaltenen Auswahlgesten enden regulär mit `MouseUp`. Beide Mechanismen bleiben ohne Verbindung zum Fehler um 16:49.

Snapshot-Erfassung und Schreiben erfolgen synchron in UI-Callbacks. Belege sind [RegionOverlay.Diagnostics.cs:156](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:156), Zeilen 277 bis 303, und [App.OverlayDiagnostics.cs:23](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/App.OverlayDiagnostics.cs:23), einschließlich Mutex-Wartezeit bis 100 ms und `Flush()`. Eine dadurch verursachte Störung wurde hier nicht gemessen. Neue Messungen müssen ihre eigene Dauer ausweisen.

Für spätere Pixelbelege ist der vor dem Overlay eingefrorene Desktop die Vergleichsbasis. [CaptureService.cs:62](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/CaptureService.cs:62) erfasst ihn, Zeile 157 friert ihn ein. Die Toolbar verwendet einen Ausschnitt daraus als Glashintergrund, siehe [RegionOverlay.cs:583](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:583). Dieser Ausschnitt und ein WPF-Offscreen-Render ersetzen keine Bildschirmaufnahme nach `Ready`. Ein Pixelvergleich muss Toolbar-Steuerelemente von Abdunklung, Auswahlrahmen und Unschärfe unterscheiden.

Ein Ursachenfix ist mit diesen Daten nicht begründet. Die fehlende Aufzeichnung des tatsächlichen Fehlerfalls und die fehlende Präsentationsbeobachtung halten die Ursache offen.

## Nachrechnen mit ausschließlich lesenden Befehlen

Der folgende PowerShell-Block liest nur die beiden Snapshot-Dateien. Er prüft Hashes, Batch-Integrität, Identität und Sessionabdeckung. Er gibt außerdem die Ereignisbelege und alle Zeitabstände erneut aus. Die Ausgabezeilen `file` und `line` beziehen sich auf die unveränderten Quelldateien.

```powershell
$snapshotRoot = 'C:\Users\Axel_desktop\AppData\Local\KairosCapture\logs-snapshot-20261022-1649'
$files = @(
	(Join-Path $snapshotRoot 'overlay-diagnostics.log.previous'),
	(Join-Path $snapshotRoot 'overlay-diagnostics.log')
)
Get-FileHash -LiteralPath $files -Algorithm SHA256 | Format-List
$zone = [TimeZoneInfo]::FindSystemTimeZoneById('W. Europe Standard Time')
[TimeZoneInfo]::ConvertTime(
	[DateTimeOffset]'2026-10-22T14:51:10.2677741+00:00', $zone
).ToString('o')
$rows = @(foreach ($file in $files) {
	$line = 0
	foreach ($text in [IO.File]::ReadLines($file)) {
		$line++
		$r = $text | ConvertFrom-Json -ErrorAction Stop
		$r.utc = [regex]::Match($text, '"utc":"([^"]+)"').Groups[1].Value
		$r.processStartUtc = [regex]::Match($text, '"processStartUtc":"([^"]+)"').Groups[1].Value
		$r | Add-Member -NotePropertyName file -NotePropertyValue ([IO.Path]::GetFileName($file))
		$r | Add-Member -NotePropertyName line -NotePropertyValue $line
		$r
	}
})
$envelope = @(
	'schema','run','build','process','processStartUtc','capture','seq',
	'ticks','frequency','utc','event','source','data','parts','writeFailures','lastWriteCode'
)
$batches = @($rows | Group-Object run,capture,seq)
foreach ($batch in $batches) {
	$parts = @($batch.Group)
	$first = $parts[0]
	if ($parts.Count -ne $first.parts -or $parts[-1].value.type -ne 'Complete') {
		throw "Unvollstaendiger Batch $($batch.Name)"
	}
	for ($i = 0; $i -lt $parts.Count; $i++) {
		if ($parts[$i].part -ne $i) { throw "Teilluecke $($batch.Name)" }
		foreach ($field in $envelope) {
			if ($parts[$i].$field -ne $first.$field) { throw "Metadatenfehler $field" }
		}
	}
}
if (@($rows | Where-Object { $_.writeFailures -ne 0 -or $_.lastWriteCode -ne 0 }).Count) {
	throw 'Protokollierte Schreibfehler'
}
$events = @($rows | Where-Object part -eq 0)
'JSONL={0}, Batches={1}' -f $rows.Count,$batches.Count
$rows | Group-Object file | Select-Object Name,Count | Format-Table -AutoSize
$events | Select-Object run,build,process,processStartUtc -Unique | Format-List
$rows | Group-Object capture | ForEach-Object {
	$g = $_.Group
	$a = $g[0]
	$b = $g[-1]
	[pscustomobject]@{
		capture = $_.Name
		start = [TimeZoneInfo]::ConvertTime([DateTimeOffset]$a.utc,$zone).ToString('o')
		end = [TimeZoneInfo]::ConvertTime([DateTimeOffset]$b.utc,$zone).ToString('o')
		first = '{0}:{1} seq={2}' -f $a.file,$a.line,$a.seq
		last = '{0}:{1} seq={2}' -f $b.file,$b.line,$b.seq
	}
} | Format-List
$events | Where-Object {
	$_.event -in @('GestureBegan','GestureEnded','CaptureLost','ToolbarMeasured','Closing','Closed','Deactivated') -or
	($_.event -eq 'Rendered' -and $_.value.chrome -eq 'Ready')
} | Select-Object capture,event,utc,file,line,ticks | Format-Table -AutoSize
foreach ($capture in 38,40,41) {
	$e = @($events | Where-Object capture -eq $capture)
	$begin = $e | Where-Object event -eq 'GestureBegan' | Select-Object -First 1
	$end = $e | Where-Object event -eq 'GestureEnded' | Select-Object -First 1
	$ready = $e | Where-Object { $_.value.chrome -eq 'Ready' } | Select-Object -First 1
	[pscustomobject]@{
		capture = $capture
		gestureMs = if ($begin) { '{0:F4}' -f (1000 * ($end.ticks - $begin.ticks) / $end.frequency) } else { 'Beginn fehlt' }
		readyToClosingMs = '{0:F4}' -f (1000 * (($e | Where-Object event -eq 'Closing').ticks - $ready.ticks) / $end.frequency)
		readyRenderCount = @($e | Where-Object { $_.event -eq 'Rendered' -and $_.value.chrome -eq 'Ready' }).Count
	} | Format-List
	foreach ($name in 'CaptureLost','Rendered','ToolbarMeasured') {
		$b = $e | Where-Object { $_.event -eq $name -and $_.value.chrome -eq 'Ready' } | Select-Object -First 1
		'{0} Ende bis {1} = {2:F4} ms' -f $capture,$name,(1000 * ($b.ticks - $end.ticks) / $end.frequency)
	}
}
Get-FileHash -LiteralPath $files -Algorithm SHA256 | Format-List
```

Einzelzeilen und Quellbasis lassen sich damit nachlesen. `$files` stammt aus dem vorigen Block. Die Git-Befehle laufen im zugewiesenen Checkout.

```powershell
$line = 3344
([IO.File]::ReadAllLines($files[0]))[$line - 1]
git -C 'C:\Users\Axel_desktop\.t3\projects\kapture' rev-parse HEAD
git -C 'C:\Users\Axel_desktop\.t3\projects\kapture' diff HEAD -- src/KairosCapture/Capture/RegionOverlay.cs src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs src/KairosCapture/App.OverlayDiagnostics.cs
git -C 'C:\Users\Axel_desktop\.t3\projects\kapture' show 4a888a0 -- src/KairosCapture/App.OverlayDiagnostics.cs src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs
```

## Stand nach Review-Korrekturrunde 1

Die historische Analyse oberhalb dieses Abschnitts bleibt unverändert. Die Ursache bleibt OPEN. Der Snapshot enthält nur Captures 38 bis 41 von 16:51:10 bis 16:51:34 CEST und keinen Fehlerfall um 16:49. Keine historische Session erhält ein visuelles Erfolgs- oder Fehlerlabel. Diese Änderungen betreffen additive Diagnose.

Der aktuelle [Review-Fix-Handoff](2026-10-22-toolbar-review-fix-r1/HANDOFF.md) enthält Kopiernachweise, RED- und GREEN-Ergebnisse, Dateihashes, Korrekturdiff und Abdeckungsgrenzen. Der ursprüngliche Implementierungsstand mit Binärdateien und Messungen bleibt im historischen Checkout t3-ee715f40 erhalten. Aktuelle Prüfungen werden aus der integrierten Repository-Wurzel gestartet.

Bei aktivierter Overlay-Diagnose erhält jede geschlossene Sitzung genau eine asynchron eingereihte OverlaySession-Zeile. Der unabhängige Sitzungslog behält 1 MiB je Segment und einen Vorgänger. Die ausführlichen Logs behalten unabhängig 8 MiB je Segment und einen Vorgänger. Die Zusammenfassung bewahrt lastReady, Vor-Schließen-Zustand, Endzustand, native Fakten und feste Probe-Gründe. firstMissing und Verdict-Zähler erhalten konkrete automatische Fehlbefunde trotz Lifecycle-Unknowns, späterem Drawn und Closed. Konkrete markierte Fehler behalten native Fakten auch nach Mark-Eviction. Lifecycle-Abbrüche zählen als Unknown und belegen keine fehlenden Pixel. Die ausführlichen ToolbarProbed-Ereignisse tragen den tatsächlichen Verdict und Grund.

Die Frame-Wartephase verwaltet Anmeldung, Timer, Generation und verschiedene Rendering-Zeitstempel gemeinsam. Ready vor Quellenverfügbarkeit und Änderungen nach dem dritten Frame beginnen einen gültigen neuen Wait. SnapshotRequested startet keine automatische Anfrage. F12 besitzt seine manuelle Sequenz und UTC. Hover und Fokus bleiben Gültigkeitsevidenz und lösen allein keine neue automatische Probe aus.

Aufbau und Erscheinungs-Recheck verwenden drei getrennte 32-mal-32-Scene-Patches an angeordneten Controls. Jeder Render läuft in einem eigenen Dispatcher-Callback. Der native Messbereich, vollständige Buffer, Abdunklung, Ausschlüsse, zwei Goldkontrollen und alle Klassifikationsschwellen bleiben erhalten. Ein ungültiger Schlüssel stoppt Arbeit vor dem nächsten Render. Generation, Schließen und monotone Deadline gelten über alle Yields. Ein Callback ist weiterhin synchron, seine gemessene Dauer ist keine präemptive Grenze. Ein langsamer WPF-Aufruf kann während seiner Laufzeit nicht unterbrochen werden. Die Messungen belegen keine allgemeine Produktlatenz.

Die Runner zeichnen HEAD und den aufgelösten SDK-Pfad auf. ExpectedHead ist eine optionale explizite Prüfung. Die SDK-Auflösung verwendet DotnetPath, sonst die vorhandene .tools\dotnet-sdk-path.txt, sonst PATH mit Prüfung gegen global.json. Bei einem unpassenden PATH-SDK muss DotnetPath auf eine passende Installation zeigen. Die Fixture verwendet den isolierten Produkt-Build aus dem ersten Schritt. Ein sauberer Checkout benötigt beide Schritte in dieser Reihenfolge. Binärdateien, Zwischenstände, Caches und Testausgaben bleiben unter docs/diagnostics.

~~~powershell
& .\docs\diagnostics\2026-10-22-toolbar-implementation\run-verification.ps1
& .\docs\diagnostics\2026-10-22-toolbar-implementation\run-screen-fixture.ps1
~~~

Beide Runner akzeptieren -DotnetPath und -OutputDirectory. Der erste akzeptiert zusätzlich -ExpectedHead. Bei abweichendem OutputDirectory muss derselbe Wert an beide Schritte gehen. Ein neuer Commit erfordert keine Scriptänderung.

Die sichere native Probe prüft ToolbarProbeReference.CreateAsync, produktive Aufnahme, Klassifikation und Verdeckung im nicht aktivierenden, durchklickbaren Host. Der Rendering-Adapter und die Ablehnung einer unzulässigen Darstellung ohne Produkt-HWND werden zusätzlich gezielt geprüft. Erfolgreiches Mapping eines echten RegionOverlay-HWND, Aktivierung, Hardware-Compositor-Varianten, Mixed-DPI-Übergänge, HDR und der historische Fehler bleiben explizite Lücken. Eine 7680-mal-2160-Szene in einem kleinen sicheren Viewport misst die Referenzkomponente und belegt keine vollständige native Desktop-Integration.

Für den nächsten Vorfall muss die Diagnose vor der Aufnahme eingeschaltet sein. Während der sichtbaren Anomalie Strg+Umschalt+F12 drücken und die Sitzung anschließend beenden. Beide Sitzungssegmente und beide ausführlichen Segmente sichern. Run, Build, Prozessidentität, Capture, Mark-Sequenz und UTC verbinden die Belege. lastReady getrennt vom Endzustand lesen. Bei drawn=null gilt der feste Grund. Auch ein gemessenes Missing benennt keine Ursache. Schreibfehler, Prozessabbruch und ein begrenzter App-Drain bleiben Aufbewahrungsgrenzen.

Parent-Integration, Kommentarprüfung, Korrekturdiff-Review beider Familien, frischer unabhängiger Sol-xhigh-Endverifier und Datenträgermatrix bleiben vor einem lokalen Commit erforderlich. Die Implementierungstests dieses Workers sind keine unabhängige Verifikation. Es wurde kein Commit, Push oder PR erstellt.

## Integrierter Stand nach der letzten Korrekturrunde vor Runde 2

Der Arbeitsstand liegt auf `dev` bei HEAD und `origin/dev` `b44a54a279f267f6e4c2305e6cae462c992f0665`. Die gemeinsame Ausgangsbasis vor Integration war `4a888a07fd5bd7ab8cbe9e8f0529ae6e39ea7750`. Der Sicherungs-Stash `2c16f5ca77ef12b9885f217b525eb44a0face0a9` bleibt erhalten. Der [Integrationsnachweis](2026-10-22-toolbar-origin-integration/HANDOFF.md) dokumentiert Copy, Check, Rückkehrabsicht, neue Tests und die Erhaltung beider Seiten.

Die Aktionsreihenfolge lautet nun Ocr, Trenner, Close, Pin, Save, Copy, Check. Diagnose und Tests verwenden die tatsächlichen Controls und gemessene Geometrie. Die historischen 1020 mal 54 sind ausschließlich ein Messwert des früheren Builds. Sie sind keine aktuelle Layoutvorgabe.

Die [letzte Korrekturrunde](2026-10-22-toolbar-final-fix-r3/HANDOFF.md) behebt zwei weitere belegte Fehler. Während einer laufenden Probe wird genau ein letzter geänderter automatischer Schlüssel vorgemerkt. Nach Rückkehr nach Idle wird der Zustand frisch geprüft und innerhalb des vorhandenen Limits neu eingeplant. Eine verworfene alte Anfrage bleibt Unknown. Manuelle Marks, Schließen und Deadline behalten ihre eigenen Regeln. Die drei Diagnose-Runner erhalten Prozessargumente über `ProcessStartInfo.ArgumentList`. Leerzeichen und andere Literalzeichen werden an der Prozessgrenze erhalten. Alte Fehler, korrigierte Prüfungen und Identitäten stehen in den Belegen der Runde. Der [Kopiernachweis](2026-10-22-toolbar-final-fix-r3-integration.json) bestätigt alle 43 Produktdateien gegenüber dem getesteten Workerstand.

Die Verzögerungsanforderung bleibt offen. Sol max hat zusätzliche Prozesszählung der früheren Fixture in sieben von zehn warmen Maxima nachgewiesen. Diese Maxima sind deshalb keine reinen Produktlatenzen. Ein tatsächlicher langer RTB-Rest bleibt ungeklärt. Astra hat auf dem integrierten Stand gezeigt, dass jeder kleine Renderaufruf auch außerhalb der Sample-Patches liegende Testvisuals besucht. Kleine Zielbilder begrenzen die synchrone Arbeit am Scene-Quellbaum nicht. Die Diagnoseleiter hat keine hinreichende kleine Lösung belegt. Diese Befunde werden weder dem historischen Toolbar-Fehler als Ursache zugeordnet noch als Nachweis unmerklicher Verzögerung ausgegeben.

Alle drei erlaubten Review-Fixrunden sind verbraucht. Es gibt keinen weiteren Performancepatch in diesem Auftrag. Die nächste Entscheidung zu diesem Fall gehört Opus im Hauptchat. Der unabhängige Opus-Familienreview ist zusätzlich durch das gemeldete Wochenlimit bis 24.10.2026 um 03:00 Europe/Berlin blockiert. Der [Blockernachweis](2026-10-22-toolbar-review-opus-integrated-r2-blocked.md) dokumentiert den ausgefallenen Review. Implementierungstests und Diagnose-Worker ersetzen ihn nicht. Ein frischer unabhängiger Endverifier prüft diesen integrierten Stand und muss die offenen Grenzen in seiner Matrix ausweisen. Es gibt keine Commit- oder Releasefreigabe.

Für den nächsten Vorfall ist die laufende Benutzerinstanz zu unterscheiden. Sie wurde nicht beendet oder ersetzt und enthält die neue Pixelprobe nicht automatisch. Bereits dort sollten die lokale Uhrzeit mit Sekunden, die sichtbare Beobachtung und ein Snapshot mit Strg+Umschalt+F12 festgehalten werden. Direkt nach Beenden der betroffenen Overlay-Sitzung beide ausführlichen Logsegmente sichern. Spätere Aufnahmen können diese Dateien wieder verdrängen.

Nach Freigabe eines Builds mit dieser Diagnose ist das konkrete Vorgehen:

1. In den Einstellungen `Diagnose: Aufnahme-Overlay protokollieren` einschalten.
2. Während die Toolbar sichtbar fehlt, Strg+Umschalt+F12 drücken. Etwa zwei Sekunden warten und die lokale Uhrzeit mit Sekunden sowie die sichtbare Beobachtung notieren.
3. Die betroffene Overlay-Sitzung beenden, damit ihre Zusammenfassung zur Speicherung eingereiht wird.
4. `overlay-sessions.log`, `overlay-sessions.log.previous`, `overlay-diagnostics.log` und `overlay-diagnostics.log.previous` aus `%LOCALAPPDATA%\KairosCapture\logs\` sofort in einen neuen Sicherungsordner kopieren. Bei gesetztem `KAIROS_DIAGNOSTIC_LOG_DIRECTORY` gilt dessen Verzeichnis. Vorhandene Sicherungen erhalten.
5. Die Mark-Sequenz in der Sitzung über Run, Build, Prozessstart, Capture und UTC zuordnen. `drawn=null` ist mit seinem Grund als unbekannt zu lesen. Ein Missing ist ein Pixelbefund und noch keine Ursache.

Die Warteempfehlung ist keine Latenzgarantie. Verdeckung, nicht unterstützte Abbildung, Capture-Fehler, fehlende Kontrollpixel oder Fristablauf bleiben explizit Unknown. Session-Schreibfehler und Prozessabbruch können die Persistenz verhindern. Callback-Zähler sind keine Bestätigung tatsächlich präsentierter Compositor-Frames.
