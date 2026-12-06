Die neuen Daten belegen zwei konkrete `Missing`-Pixelbefunde. **Die Ursache bleibt offen.** Die gespeicherten nativen Fensterzustände unterscheiden Missing nicht von Drawn. Die entscheidende Lücke liegt zwischen dem gültigen WPF-Zustand, seiner Referenzdarstellung und den tatsächlich aufgenommenen Bildschirmpixeln. Die vom Nutzer verworfene Position-/Taskleistenhypothese habe ich nicht weiterverfolgt.

Ausschließlich lesend untersucht. Keine Dateien geändert, keine Anwendung gestartet, keine Prozesse beendet, keine UI betätigt und keine weitere Delegation durchgeführt. HEAD ist `d68d01b4f4de5e5a2f76e8cbd0171350c58927d5`.

**1. Neue Evidenz und Kernvergleich.**

Die einzige neu ausgewertete Logdatei ist [overlay-sessions.log](C:/Users/Axel_desktop/AppData/Local/KairosCapture/logs-snapshot-20261029-missing/overlay-sessions.log:1). Sie enthält 24 parsebare Sessionzeilen, ausschließlich PID `72288`, Run `e6f8b5dd-4233-403a-909f-1f17496bf55e`, Build-MVID `74acdb64-0cee-48c5-9037-311c89dda4aa`. Ihr SHA-256 blieb vor und nach der Untersuchung gleich, `900CD1D7C02007C44C8C5BD5970608CE10535FA3B8198CCC289177CBB5CDB7D8`.

Die Ereignisse liegen am **24.10. UTC beziehungsweise 25.10. CEST**, nicht am 29.10. Der Snapshotname ist keine Ereignisdatierung. Alle folgenden Uhrzeiten sind CEST.

Die wichtigsten erhaltenen Einzelbefunde sind:

- **Capture 18, Drawn-Vergleich.** `lastProbe.seq=100`, Revision `47`, Aufnahme um `00:31:40.449842`. `discriminative=3052`, `present=3040`, `absent=6`, `controlsMatched=0`, `drawn=true`, `reason=None`, `code=0`. Messbereich `(-1839,2030,1020,54)`. Aufnahmeaufwand `22,6707 ms`. [Logzeile 18](C:/Users/Axel_desktop/AppData/Local/KairosCapture/logs-snapshot-20261029-missing/overlay-sessions.log:18).
- **Capture 19, Missing.** `firstMissing.seq=497`, Revision `239`, Aufnahme um `00:31:54.8618231`. `discriminative=1378`, `present=0`, `absent=1378`, `controlsMatched=2`, `drawn=false`, `reason=None`, `code=0`. Messbereich `(1513,1050,1020,54)`. Aufnahmeaufwand `45,3114 ms`. `firstNonDrawn` enthält denselben Befund. [Logzeile 19](C:/Users/Axel_desktop/AppData/Local/KairosCapture/logs-snapshot-20261029-missing/overlay-sessions.log:19).
- **Capture 19, später Drawn.** `lastProbe.seq=835`, Revision `384`, Aufnahme um `00:32:17.3092271`. `discriminative=1186`, `present=1174`, `absent=0`, `controlsMatched=0`, `drawn=true`. Messbereich jetzt `(916,1238,1020,54)`. Aufnahmeaufwand `20,1918 ms`. Das belegt einen späteren Erfolg innerhalb derselben Sitzung, aber **keine spontane Heilung bei unveränderter Geometrie**. Revision und Messbereich sind verschieden. [Logzeile 19](C:/Users/Axel_desktop/AppData/Local/KairosCapture/logs-snapshot-20261029-missing/overlay-sessions.log:19).
- **Capture 24, Missing.** `firstMissing.seq=336`, Revision `165`, Aufnahme um `00:35:30.7233935`. `discriminative=3051`, `present=0`, `absent=3051`, `controlsMatched=2`, `drawn=false`, `reason=None`, `code=0`. Messbereich `(-1131,1524,1020,54)`. Aufnahmeaufwand `24,3098 ms`. `firstNonDrawn` enthält denselben Befund. [Logzeile 24](C:/Users/Axel_desktop/AppData/Local/KairosCapture/logs-snapshot-20261029-missing/overlay-sessions.log:24).

`controlsMatched=0` beim Drawn-Befund ist kein Kontrollfehler. Der Klassifikator gibt Drawn vor der Kontrollauswertung zurück. Missing verlangt mindestens 90 % Absent-Evidenz und zwei passende Goldkontrollen. Beide Fehlerbefunde erreichen hier **100 % Absent unter den diskriminierenden Samplepixeln** und beide Kontrollen. Die Evidenz betrifft die ausgewerteten Patches, keine gespeicherte Vollaufnahme der gesamten Toolbar. [ToolbarScreenProbe.cs:116](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/ToolbarScreenProbe.cs:116), [ToolbarProbeReference.cs:90](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/ToolbarProbeReference.cs:90).

Über alle 24 Sitzungen summieren sich die gespeicherten Verdict-Zähler auf 15 Drawn, 2 Missing, 0 Ambiguous und 35 Unknown. Das sind Ergebniszählungen einschließlich Lifecycle-Unknowns, keine Zahl unabhängiger visueller Fehlversuche. Alle `marks` sind leer.

**2. Feldvergleich von Fensterzustand, Ready, Timing und Abschluss.**

Für Capture 18 Drawn, Capture 19 Missing, Capture 19 später Drawn und Capture 24 Missing sind die gespeicherten `before`- und `after`-Felder **vollständig gleich**:

- `visible=1`.
- `cloaked=0`.
- `topmost=1`.
- `foreground=1`.
- `foregroundOwnProcess=1`.
- `occluded=0`.
- `clientScreen=(-3840,0,7680,3760)`.
- `windowDpi=96`.
- Sämtliche zugehörigen Statusfelder sind `Known`, sämtliche Codes `0`.

Damit zeigen die gespeicherten Vorher-/Nachher-Abfragen weder Verstecken, Cloaking, Verlust von Topmost/Vordergrund noch erkannte Verdeckung als Unterscheidungsmerkmal. Sie schließen keine beliebigen, zwischen diesen Abfragen liegenden Vorgänge aus. Die Verdeckungsprüfung durchsucht die Z-Reihenfolge und prüft schneidende Fensterrechtecke. Sie misst keine vollständige optische Transparenz. [ToolbarScreenProbe.cs:198](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/ToolbarScreenProbe.cs:198), [ToolbarScreenProbe.cs:216](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/ToolbarScreenProbe.cs:216).

Ready- und Renderbeobachtungen unterscheiden sich folgendermaßen:

- **Capture 18.** `readyEntries=1`, `chromeOnRenderAfterReady=1`, Composition-Callbacks und unterschiedliche Composition-Zeitstempel jeweils `3`. `started=1`, `completed=1`, `stale=0`. Verdict-Zähler `Drawn=1`, sonst `0`.
- **Capture 19.** `readyEntries=3`, `chromeOnRenderAfterReady=3`, Composition-Callbacks und unterschiedliche Zeitstempel jeweils `18`. `started=5`, `completed=4`, `stale=2`. Verdict-Zähler `Drawn=3`, `Missing=1`, `Unknown=2`. Die 18 Callbacks sind Sitzungsaggregate. Sie lassen sich in dieser Datei nicht dem Missing einzeln zuordnen.
- **Capture 24.** `readyEntries=1`, `chromeOnRenderAfterReady=1`, Composition-Callbacks und unterschiedliche Zeitstempel jeweils `3`. `started=1`, `completed=1`, `stale=0`. Verdict-Zähler `Missing=1`, `Unknown=1`.

Bei diesen drei Sitzungen sind `abandonedAtClose`, `autoSuppressed`, `markOverflow`, `verboseWriteFailures`, `verboseLastWriteCode`, `priorSessionWriteFailures` und `priorSessionWriteSuppressions` jeweils `0`. Die beiden Stale-Ereignisse von Capture 19 sind deshalb kein Beleg, dass sein **erhaltener** Missing-Befund stale war. Der produktive Veröffentlichungspfad prüft Generation, Deadline, Ready, Gültigkeitsschlüssel und Referenz erneut. [RegionOverlay.ToolbarDiagnostics.cs:259](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs:259).

Die Zeitmessungen bedeuten:

- Capture 18 startet seine Drawn-Aufnahme `3025,6929 ms` nach Sitzungsbeginn.
- Capture 19 startet Missing nach `10165,5982 ms` und den erhaltenen späteren Drawn nach `32611,2875 ms`.
- Capture 24 startet Missing nach `3103,3320 ms`.

Diese aus monotonen Ticks berechneten Werte messen **Sitzungsbeginn bis Aufnahmebeginn**. Ready-bis-Aufnahme oder Ende-der-Geste-bis-Präsentation lässt sich daraus nicht berechnen.

Die kumulierten Referenzkosten betragen für Build/Recheck `16,8273/14,1636 ms` bei Capture 18, `95,0558/77,9047 ms` bei Capture 19 und `14,1621/16,8730 ms` bei Capture 24. Der höchste einzelne Referenzcallback beträgt `5,9815`, `10,1941` beziehungsweise `5,5739 ms`. Capture 19 enthält mehrere Probes. Seine Summen sind keine Dauer einer einzelnen Probe und keine Produktlatenz.

Vor dem Schließen speichern alle drei `preCloseChrome=Ready`, `preCloseGesture=None`, `gestureEnd=MouseUp`, `editing=true`, `ocr=false`, `failureCode=0`, `rawAccepted=false`. Danach gilt `terminalChrome=Closed`, `terminalGesture=None`.

- Capture 18 endet nach `5743,6696 ms` mit `Cancelled`, `closeIntent=CancelButton`.
- Capture 19 endet nach `52664,4796 ms` ebenfalls mit `Cancelled`, `CancelButton`.
- Capture 24 endet nach `4602,5996 ms` mit `Copied`, `OutputCompleted`.

Capture 24s abschließendes `lastProbe=Unknown/Closed` überschreibt **nicht** den zuvor separat erhaltenen Missing-Befund. `Copied` verrät nicht, ob Enter, Strg+C, Copy, Check oder ein anderer Copy-Pfad verwendet wurde. [RegionOverlay.cs:410](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:410), [RegionOverlay.cs:642](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:642).

**3. Monitor, DPI, Bounds und ausdrücklich fehlende Felder.**

Die vollständigen `nativeAtEnd`- und `dpiAtEnd`-Objekte sind zwischen Captures 18, 19 und 24 feldgleich. Sie enthalten drei Monitore:

- Primärmonitor `(0,0,3840,1600)`, Arbeitsfläche `(0,0,3840,1552)`, DPI `96×96`.
- Unterer Monitor `(0,1600,3840,2160)`, Arbeitsfläche `(0,1600,3840,2040)`, DPI `240×240`.
- Linker Monitor `(-3840,541,3840,2160)`, Arbeitsfläche `(-3840,541,3840,2088)`, DPI `144×144`.

Capture 19s Missing liegt auf dem Primärmonitor. Capture 24s Missing und Capture 18s Drawn liegen auf dem linken Monitor. Beide Monitorbereiche liefern somit keinen einfachen Missing-/Drawn-Unterschied. Die Fenster-DPI bleibt bei `96`. Prozess-/Thread-Awareness sind `2`, `PerMonitorV2=1`.

`lastReady` meldet bei allen drei Sitzungen `Visibility=Visible`, `IsVisible=true`, `EffectiveOpacity=1`, `ActualWidth=1020`, `ActualHeight=54`. Die letzten berechneten Scene-Bounds sind:

- Capture 18 `(2001,2030,1020,54)`, gemessen auf dem Bildschirm `(-1839,2030,1020,54)`.
- Capture 19 `(4756,1238,1020,54)`, Bildschirm `(916,1238,1020,54)`.
- Capture 24 `(2709,1524,1020,54)`, Bildschirm `(-1131,1524,1020,54)`.

**`lastReady` ist der letzte Ready-Snapshot, kein am Missing festgehaltener WPF-Snapshot.** Besonders bei Capture 19 gehört er zur späteren Geometrie. [RegionOverlay.ToolbarDiagnostics.cs:65](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs:65).

Am Ende melden alle drei `nativeAtEnd.Visible=0`, `Iconic=0` und `dpiAtEnd.ToDevice.Status=NoPresentationSource`. Das entsteht nach dem Schließen und ist auch beim Drawn-Vergleich vorhanden. `WindowX/Y` und `SceneX/Y` sind `1`; `SceneToClient` ist die Identität. Die DPI-Wechselwerte `Previous` und `Current` sind `NotObserved`. Diese Endwerte erklären keinen vorherigen Missing-Befund. Die Summary nimmt ausdrücklich den letzten terminalen Snapshot. [RegionOverlay.cs:710](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:710), [RegionOverlay.ToolbarDiagnostics.cs:345](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs:345).

In der erlaubten Datei fehlen insbesondere:

- Ready-Eintrittszeit, MouseUp-Zeit und einzelne Composition-Zeitpunkte je Probe.
- Ein WPF-Snapshot **zum jeweiligen Missing**, einschließlich Selection, Measure-/Arrange-Gültigkeit, RenderSize, effektiver Clip-Geometrie und Transformationen.
- `_glassImage.Source`, CroppedBitmap-Quellrechteck, Bildmaße und Cachezustand zum Fehlerzeitpunkt.
- Render-Tier, RenderMode, vollständiger Extended Window Style und `WS_EX_LAYERED`.
- Eine tatsächliche Präsentationsbestätigung von WPF/Renderthread/DWM.
- Die beiden weiteren Drawn-Einzelbefunde von Capture 19. Die Summary bewahrt ihre Anzahl, aber nur den letzten Einzelbefund.
- Der Drawn-Einzelbefund von Capture 23. Dort bleiben `Drawn=1` und die späteren `Unknown/Closed`-Daten, aber keine Drawn-Aufnahmezeit und keine Drawn-`before/after`-Fakten.
- Manuelle F12-Marks, deren Resultate und eine zeitlich zugeordnete menschliche Beobachtung.

**4. Architektur von Visible bis zu Bildschirmpixeln.**

Der Capturepfad versteckt zunächst das Einstellungsfenster, ruft `DwmFlush()` auf und erfasst den Desktop als eingefrorene Bitmap. Erst danach entsteht das `RegionOverlay`. Dieser Flush liegt **vor** der Toolbar und ist keine Bestätigung ihrer späteren Präsentation. Das Overlay erscheint modal über `ShowDialog()`. [CaptureService.cs:50](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/CaptureService.cs:50), [CaptureService.cs:140](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/CaptureService.cs:140).

`ChromeState.Ready` ergibt sich aus offenem Editing-Overlay, keiner aktiven Framegeste und einer mindestens zwei Pixel großen Auswahl. Beim Gestenabschluss setzt der Code zuerst `_gesture=None`, aktualisiert die Darstellung und gibt danach den Maus-Capture frei. [RegionOverlay.cs:82](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:82), [RegionOverlay.cs:507](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:507).

`RefreshRegion()` setzt die Toolbar auf `Visible`, misst und positioniert sie und invalidiert ausdrücklich `_chrome`. Die Toolbar erhält ihren Layout-/Darstellungsbedarf durch die geänderten WPF-Eigenschaften. Dieser Pfad enthält keinen expliziten Toolbar-Renderflush und keine Präsentationsquittung. [RegionOverlay.cs:554](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:554).

Die Scene enthält übereinander Desktopbild, Editor, `FrameChrome`, Größenchip und Toolbar. `FrameChrome.OnRender()` zeichnet Abdunklung, Auswahlrahmen und goldene Griffe. **Die Toolbar ist ein separates Scene-Kind.** Deshalb beweist ein Chrome-OnRender-Zähler keine gerenderten Toolbar-Steuerelemente. [RegionOverlay.cs:130](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:130), [RegionOverlay.cs:776](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:776).

Die Toolbar selbst besteht aus:

- `_glassImage` mit `BlurEffect`, Radius `18`, und `BitmapCache(1)`.
- Darüber `_toolbarSurface` mit GlassPanel-Stil und den Controls.
- Einem umgebenden Grid und einem gerundeten Clip auf `_toolbar.Child`.

`PositionToolbar()` erzeugt eine neue eingefrorene `CroppedBitmap` aus dem **ursprünglichen Desktopbild** und setzt sie als `_glassImage.Source`. Das ist ein simulierter Glashintergrund, kein live vom Compositor bezogener Desktopausschnitt. Der gerundete Child-Clip umfasst auch Surface und Controls. Die Scene hat zusätzlich `ClipToBounds=true`; der Editor besitzt einen eigenen Auswahlclip. [RegionOverlay.cs:210](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:210), [RegionOverlay.cs:573](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:573), [Glass.xaml:15](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Glass.xaml:15).

Der Produktcode aktiviert beim `RegionOverlay` weder `AllowsTransparency` noch einen besonderen `RenderMode`. Die Toolbar besitzt kein eigenes HWND. Glass-Transparenz innerhalb der WPF-Scene bedeutet daher keine explizite Layered-Window-Konfiguration des Produkt-Overlays. Die **Fixture** verwendet dagegen absichtlich ein transparentes, layered, durchklickbares und nicht aktivierendes Hostfenster. Deren Erfolg beweist nicht die Gleichheit aller Produkt-Compositorbedingungen. [RegionOverlay.cs:114](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:114), [Program.cs:322](C:/Users/Axel_desktop/.t3/projects/kapture/tests/ToolbarProbeFixture/Program.cs:322).

Die Zusatzdiagnose wartet auf drei unterschiedliche `CompositionTarget.Rendering`-Zeitstempel. Danach plant sie Referenzaufbau auf Dispatcher-Priorität `Background`. Eine Scene-Referenz entsteht aus drei separat gerenderten `32×32`-Patches mittels `VisualBrush` und `RenderTargetBitmap`. Anschließend liest ein Worker native Bildschirmpixel samt zwei Griffkontrollen. Nach Rückkehr folgen ein Dispatcher-Yield und ein erneuter Referenzvergleich. Die Frame-Wartefrist beträgt `500 ms`, die anschließende Probe-Frist `1200 ms`. Diese Callbacks und Offscreen-Renders sind keine DWM-Präsentationsquittungen. [RegionOverlay.ToolbarDiagnostics.cs:143](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs:143), [ToolbarProbeReference.cs:23](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/ToolbarProbeReference.cs:23), [ToolbarScreenProbe.cs:179](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/ToolbarScreenProbe.cs:179).

F12 läuft lokal über `OnPreviewKeyDown`, vor den Text-/Output-Guards. Nur exakt Strg+Umschalt+F12 bei aktivierter Diagnose führt den RoutedCommand aus. Dieser schreibt `SnapshotRequested` und startet eine manuelle Probe mit eigener Sequenz. Es ist kein global registrierter Diagnosehotkey. Bei Diagnose aus existieren weder Command-Binding noch Toolbar-Session; F12 umgeht das Gate nicht. Im untersuchten Snapshot wurde kein Mark gespeichert. [RegionOverlay.cs:396](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:396), [RegionOverlay.Diagnostics.cs:83](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:83), [RegionOverlay.Diagnostics.cs:150](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:150).

**5. Standard-EXE, Startauslöser und Neustartverhalten.**

Die lesende Prozessabfrage bestätigt PID `33224` mit:

- EXE `C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64\KairosCapture.exe`.
- Keinen wirksamen Kommandozeilenargumenten.
- Prozessstart `28.10.2026, 22:10:52.701474 CET`.
- Elternprozess PID `13928`, `explorer.exe`.

Als direkte Startkonfigurationen wurden gefunden:

- `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, Wert `KairosCapture`, mit exakt dieser Standard-EXE.
- `%APPDATA%\Microsoft\Windows\Start Menu\Programs\KairosCapture.lnk`, ebenfalls mit dieser EXE, ohne Argumente und mit deren Verzeichnis als Arbeitsverzeichnis.
- Keine geplante Aufgabe, deren Name, Pfad oder direkte Action auf `KairosCapture` beziehungsweise das Projektverzeichnis verweist.

**Welcher dieser Wege PID 33224 konkret gestartet hat, bleibt offen.** Explorer als Elternprozess unterscheidet Autostart und manuellen Shellstart nicht.

Die Standarddateien auf Platte sind weiterhin der ältere Stand:

- Standard-DLL-MVID `0e662fac-0880-4e6f-a064-1d9cb56e2fe8`.
- Standard-DLL-SHA-256 `4C0130D79853FDFEC375E0CFE35383603CA49DFB6CB4F6A1C6AF7DCD5E9D0C18`.
- Standard-EXE-SHA-256 `345C382DE0C1666A1E3C20DA91B112BBA7202AEE52F95DF526010266B9B92F10`.

Diese Hashes entsprechen den im R2-Manifest ausdrücklich erhaltenen Altdateien. Die separate Diagnose-DLL hat dagegen MVID `74acdb64-0cee-48c5-9037-311c89dda4aa`, passend zum Snapshot, und SHA-256 `96DA3909F96C505667A326EA307FE37C882CA298443BE878DE7195139C51BE5A`. Das ist eine Zuordnung der Dateien auf Platte und des Snapshot-Builds; ich habe keine In-Memory-Assembly aus PID 33224 extrahiert. [release-manifest.json:60](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-24-toolbar-r2/release-manifest.json:60), [release-manifest.json:83](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-24-toolbar-r2/release-manifest.json:83).

Die EXE startet frameworkabhängig eine .NET-10-WindowsDesktop-Anwendung. Ohne Argumente initialisiert der aktuelle Quellpfad MainWindow, Tray und Aufnahmehotkey. `--self-test` nimmt einen getrennten Diagnosepfad. [runtimeconfig.json:2](C:/Users/Axel_desktop/.t3/projects/kapture/artifacts/KairosCapture-win-x64/KairosCapture.runtimeconfig.json:2), [App.xaml.cs:27](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/App.xaml.cs:27).

Im aktuellen WPF-Code gibt es **keinen Single-Instance-Guard, keinen Instanz-Mutex und keinen automatischen Relaunch**. Der Mutex `Global\KairosOverlay…` schützt ausschließlich Logdateischreibvorgänge. `_capturing` schützt vor parallelen Captures innerhalb eines Prozesses. [App.OverlayDiagnostics.cs:77](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/App.OverlayDiagnostics.cs:77), [CaptureService.cs:28](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/CaptureService.cs:28).

Eine zweite Instanz kann deshalb entstehen und anschließend am bereits belegten globalen Aufnahmehotkey scheitern. Der Fehler wird als Status gemeldet, nicht durch Übergabe an die erste Instanz gelöst. Während Capture oder modaler Blockierung wird der Hotkey abgemeldet und später wieder registriert. [MainWindow.xaml.cs:125](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/MainWindow.xaml.cs:125), [GlobalHotkey.cs:125](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/GlobalHotkey.cs:125).

Das Schließen des Einstellungsfensters versteckt es normalerweise nur. Vollständiges Beenden läuft über Tray „Beenden“, `RequestExitAsync`, Hotkey-Dispose und `Shutdown`. Der Build-Runner prüft das Standardziel auf Dateisperre und fordert bei laufender Anwendung Beenden über das Tray; er beendet sie nicht selbst. [TrayMenu.cs:51](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/TrayMenu.cs:51), [MainWindow.xaml.cs:377](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/MainWindow.xaml.cs:377), [scripts/build.ps1:13](C:/Users/Axel_desktop/.t3/projects/kapture/scripts/build.ps1:13).

Ein Start des separaten Diagnose-Releases migriert den Autostart nicht. `RefreshAutostartPath()` akzeptiert dafür nur das stabile Verzeichnis `KairosCapture-win-x64`. Das erklärt, weshalb die bestehenden Startwege weiterhin zum alten Standardartefakt führen. [App.xaml.cs:76](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/App.xaml.cs:76).

**6. Tests, Ursachenbewertung und kleinstes Telemetrie-Delta.**

Die zehn Self-Test-Suiten sind `capture`, `editor`, `overlay`, `toolbar-probe`, `openai`, `shell`, `settings`, `hotkey`, `ocr-result` und `tray`. Overlay-Tests prüfen reale WPF-Controls, geroutete Ereignisse und Offscreen-Rendering, ohne Produktfenster zu zeigen. Toolbar-Tests ergänzen Klassifikation, Mapping, Queue-Lifecycle, Deadlines, Retention, Mark-Zuordnung und Erhalt früherer Missing-Befunde. [AppDiagnostics.cs:84](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/AppDiagnostics.cs:84), [OverlaySelfChecks.cs:23](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/OverlaySelfChecks.cs:23), [ToolbarProbeRegressionChecks.cs:23](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/ToolbarProbeRegressionChecks.cs:23).

R2 dokumentiert bestandene zehn Suiten, Off-/On-Kontrollen, Exit-Lockfälle und gezielte Assertions. Der erste native Lauf scheiterte an einer Fixture-Breitenvoraussetzung. Der unabhängige Ergänzungslauf mit breiterem Host bestand Drawn, Missing, Ambiguous und Occluded. Er zeigte weiterhin **kein echtes RegionOverlay-HWND**. Hardware-Compositorvarianten, Mixed-DPI-Übergänge und reale Eingabelatenz blieben offen. Zwei bekannte P2 betreffen falsche Erfolgs-Exitcodes in Runner-Fehlerpfaden. [verifier-final/HANDOFF.md:7](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-24-toolbar-r2/verifier-final/HANDOFF.md:7), [native-retry/HANDOFF.md:11](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-24-toolbar-r2/native-retry/HANDOFF.md:11), [opus-review.md:34](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-24-toolbar-r2/opus-review.md:34). Ich habe diese Tests nicht erneut ausgeführt.

**Belegte Aussage.** Bei zwei Aufnahmen sah der native Capturepfad an sämtlichen diskriminierenden Toolbar-Samplepixeln den erwarteten abgedunkelten Hintergrund, während zwei unabhängige goldene Framekontrollen vorhanden waren. Gleichzeitig blieben die erfassten nativen Fensterzustände vor und nach der Aufnahme unauffällig.

**Offene Hypothesen.** Eine Abweichung zwischen WPF-Visualbaum und dargestellter Composition ist damit vereinbar. Dazu könnten Render-/Cache-/Clip-/Invalidierungszustände gehören. Auch eine nicht vollständig erfasste Besonderheit des Screen-Capture-/Referenzpfads bleibt möglich. Kein erhaltener Datensatz trennt diese Möglichkeiten kausal. Weder `_glassImage`, Blur/BitmapCache, Render-Tier, Layered Windows noch Dispatcher-Timing sind als Ursache belegt.

Meine Empfehlung ist ein **begrenzter, an konkrete Probe-Ergebnisse gebundener Kontextblock**, ohne zusätzliche Aufnahme und ohne Verhaltensfix:

1. `firstDrawn` zusätzlich zu `firstMissing` erhalten. Damit bleiben Erfolg und Fehler innerhalb derselben Sitzung vergleichbar, auch wenn `lastProbe` später `Unknown/Closed` wird.
2. Zum erhaltenen Ergebnis den zugehörigen kompakten WPF-Kontext speichern. Vorhandene Toolbar-Beobachtungen zu Layout, RenderSize, Transformation und Clip können wiederverwendet werden. Ergänzen sollten ihn `_glassImage`-Source-Typ, Pixelmaße, Crop-Rechteck und CacheMode. `lastReady` allein reicht dafür nicht.
3. Pro Probe monotone Ready-/Revisionszeit, letzte Chrome-OnRender-Zeit und die drei Composition-Zeitpunkte erhalten. Render-Tier, angeforderter Hwnd-RenderMode und `WS_EX_LAYERED` reichen einmal pro Sitzung.

Das schließt die beobachtete Zuordnungslücke. Weitere native `visible/cloaked/topmost/foreground/occluded`-Felder bringen hier wenig, weil sie bereits vollständig erhalten und gleich sind. Mehr RTB-Renders oder erzwungene Invalidierungen würden die Messung verändern, bevor die Ursache bekannt ist.

Dispatch-Ledger. In-thread als beauftragter how-explorer/explainer. Keine Unterdelegation.
