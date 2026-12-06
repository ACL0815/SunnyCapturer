# Kandidat B mit elternseitiger Neustart-Lease

## Aufrufe zuerst

Die folgenden Aufrufe sind Entwurf. Die genannten Aufrufstellen existieren in HEAD `d68d01b4f4de5e5a2f76e8cbd0171350c58927d5`.

```csharp
// TrayMenu-Konstruktor, unmittelbar vor Beenden.
Item("Neu starten", "History").Click += async (_, _) =>
	await ((App)Application.Current).RequestRestartAsync(_window);

// App.OnStartup, nach dem getrennten Diagnosepfad und vor RefreshAutostartPath/MainWindow.
string[] startupArgs = _restart.AcquireStartup(e.Args);
// Die bestehende Argumentvalidierung und ShowFromTray-Auswahl lesen danach startupArgs.

// App.OnExit, nach MainWindow.OnClosed, Tray-/Pin-/Log-Bereinigung und base.OnExit.
_restart.CompleteExit(clean: true); // Bei fehlgeschlagener Bereinigung stattdessen clean: false.

// RunToolbarProbeAsync, vorhandener Dispatcherpfad unmittelbar vor Submit und nach Recheck.
var before = ReadProbeContext(generation);
Result result = await _runToolbarProbe!(_pendingToolbarRequest);
// Vorhandenen Yield, Gültigkeitsprüfung und Referenz-Recheck beibehalten.
PublishToolbarResult(new RetainedProbe(result, before, ReadProbeContext(generation)));
```

`RequestRestartAsync` speichert die aktuellen `window.Settings` erfolgreich, bevor es startet. Es nutzt danach genau einmal `Environment.ProcessPath` mit `ProcessStartInfo.UseShellExecute=false`, Arbeitsverzeichnis des EXE-Pfads und `ArgumentList`. Es übernimmt keine Diagnoseargumente. Der Child lädt Settings erst nach `AcquireStartup`. [ArgumentList übernimmt das Escaping](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.processstartinfo.argumentlist?view=net-10.0).

## Datentypen und Grenzen

```csharp
// Neue RestartCoordinator.cs. Alle Protokollnamen und Win32-Details bleiben private.
internal sealed class RestartCoordinator : IDisposable
{
	internal bool IsBusy { get; } // Aus dem Zustand abgeleitet.
	internal Task RequestAsync(MainWindow window) => throw new NotImplementedException();
	internal string[] AcquireStartup(string[] args) => throw new NotImplementedException();
	internal void CompleteExit(bool clean) => throw new NotImplementedException();
	public void Dispose() => throw new NotImplementedException();
	private enum ParentState { Idle, Arming, Exiting, Aborting, Faulted, Released }
	private sealed record Ticket(Guid Nonce, int ParentPid, long ParentStartUtcTicks);
}

// Private Typen im bestehenden RegionOverlay.ToolbarDiagnostics.cs.
private sealed record RetainedProbe(Result Result, ProbeContext? Before, ProbeContext? After);
private sealed record ProbeContext(long Generation, long Sequence, long Revision, long SampleTicks,
	DiagnosticRect Selection, DpiObservation Dpi, ProbeTiming Timing, ProbeElement Toolbar, ProbeElement Scene,
	ChildClipState ChildClip, GlassState Glass, RenderEnvironment Environment);
private sealed record ProbeElement(ElementObservation Value, int OmittedClips);
private sealed record ProbeTiming(long? ReadyTicks, long? RevisionTicks, long? GestureEndTicks,
	long ChromeCountAtReady, ChromeRenderObservation Chrome, int Callbacks, FrameTriple Frames);
private readonly record struct FrameStamp(long CallbackTicks, TimeSpan RenderingTime);
private readonly record struct FrameTriple(FrameStamp? First, FrameStamp? Second, FrameStamp? Third);
private sealed record ChildClipState(ObservationStatus Status, string Kind, DiagnosticRect Rect,
	double RadiusX, double RadiusY, DiagnosticMatrix Transform, bool BoundsOnly);
private sealed record GlassState(ObservationStatus Status, string SourceKind, int PixelWidth,
	int PixelHeight, Int32Rect? SourceRect, bool Frozen, string CacheKind,
	double? RenderAtScale, string EffectKind, double? BlurRadius);
private sealed record RenderEnvironment(DiagnosticNumber Tier, DiagnosticNumber ProcessRenderMode,
	DiagnosticNumber HwndRenderMode, bool AllowsTransparency, StyleObservation Styles);
private sealed record StyleObservation(ObservationStatus StyleStatus, uint Style, int StyleCode,
	ObservationStatus ExStyleStatus, uint ExStyle, int ExStyleCode);
private ProbeContext ReadProbeContext(long generation) => throw new NotImplementedException();
private void PublishToolbarResult(RetainedProbe probe) => throw new NotImplementedException();
```

`StyleObservation` speichert `GWL_STYLE` und `GWL_EXSTYLE` mit getrenntem Status und Fehlercode. `WS_EX_LAYERED` wird daraus abgeleitet. Null bei Timing bedeutet nicht beobachtet, niemals Zeitpunkt null. `RenderEnvironment` beschreibt die angefragten Modi und den beobachteten Tier, keine Präsentationsbestätigung.

## Grounding und Problem

`grounding.md` und `PLAN.md` wurden vollständig gelesen. Zwei Missing-Pixelbefunde sind belegt. Ihre Ursache bleibt OFFEN. Die nativen Zustände unterscheiden Missing nicht von Drawn. `lastReady` ist kein zum Fehler eingefrorener Kontext.

Der Aufrufpfad ist `RefreshRegion → PositionToolbar`, getrennt davon `TraceLiveOnly → ScheduleToolbarProbe → BeginToolbarWait → RunToolbarProbeAsync → PublishToolbarResult → QueueToolbarSummary`. `FrameChrome.OnRender` beobachtet den Rahmen. Die Toolbar ist ein anderes Scene-Kind. Seine Zähler beweisen keine Toolbar-Präsentation. Belege liegen in `RegionOverlay.cs:554`, `:573`, `:776` und `RegionOverlay.ToolbarDiagnostics.cs:143`, `:259`, `:309`.

Der Exitpfad ist `TrayMenu → MainWindow.RequestExitAsync → Close → OnClosed → GlobalHotkey.Dispose`, danach `App.ExitApplication → Shutdown → OnExit`. `OnClosed` setzt `_closed` und entfernt die Hotkeyregistrierung. `AppSettings.Save` schreibt bereits atomar über eine temporäre Datei. Der heutige Prozess besitzt keinen Instanzmutex. Der Logging-Mutex schützt nur Logschreibvorgänge. Belege liegen in `TrayMenu.cs:51`, `MainWindow.xaml.cs:377`, `GlobalHotkey.cs:175`, `App.xaml.cs:214` und `AppSettings.cs:49`.

## Neustartzustand und Freigabe

1. `Idle → Arming` erfolgt auf dem UI-Dispatcher. Wiederholte Klicks starten keinen zweiten Prozess. Während Capture oder modal gesperrtem Hauptfenster bleibt die Aktion deaktiviert und der Handler prüft dieselben Voraussetzungen erneut. Während Arming blockiert der zentrale `CaptureAsync`-Eingang auch Tray-Linksklick, Countdown und Hotkey.
2. Der Coordinator validiert den absoluten `Environment.ProcessPath` und speichert Settings mit Fehlerweitergabe. Er verwendet nicht `SaveSettings()`, das Speicherfehler bisher abfängt. Ohne gültigen Pfad oder erfolgreiche Speicherung bleibt der Parent aktiv.
3. Er erzeugt einen neuen zufälligen Namen `Local\KairosCapture.Restart.<Nonce>` mit einer zunächst elternseitig gehaltenen Mutex-Lease sowie `Armed`- und `Abort`-Events. Namen sind je Übergabe eindeutig. Es entsteht kein allgemeiner Single-Instance-Guard und kein persistentes Lockfile.
4. Ein `Process.Start` erzeugt das Child mit ausschließlich `--restart-handoff <Nonce> <ParentPid> <ParentStartUtcTicks>`. Kein Shellstart, kein Verzeichniswechsel zum Standardrelease, kein wiederholter Start bei unsicherem Ausgang.
5. Das Child öffnet vorhandene Kernelobjekte, erzeugt sie niemals selbst. Es prüft das Ticket, öffnet den Parent-Prozess und hält dessen Handle. Startzeit und EXE-Pfad müssen zum Ticket beziehungsweise eigenen Pfad passen. Erst danach signalisiert es `Armed`. Bis dahin entstehen weder MainWindow, Tray, Settings-Ladevorgang noch Hotkeyregistrierung.
6. Das Child wartet auf `Abort` oder die Lease. Der Parent wartet asynchron auf `Armed` oder Child-Ende. Diese erste Phase hat eine monotone Frist von fünf Sekunden. Nach Armed wechselt der Parent zu `Exiting` und ruft den vorhandenen `window.RequestExitAsync()` auf.
7. `CompleteExit(true)` gibt die Lease erst nach allen genannten Bereinigungen frei. Ein Finally-Pfad ruft bei Bereinigungsfehlern `CompleteExit(false)` auf. Dieser und ein anderer Exit während Arming setzen zuerst Abort. Die Lease bleibt auf dem Dispatcher-Thread und wird dort freigegeben. Parent-Armed-Warten blockiert den Dispatcher nicht. [Mutex besitzt Threadbindung](https://learn.microsoft.com/en-us/dotnet/standard/threading/mutexes).
8. Nach Child-Acquire wartet das Child zusätzlich am bereits geöffneten Parent-Handle auf dessen tatsächliches Ende. Erst dann gibt es seine Lease frei und initialisiert die normale Anwendung. Lease-Acquire bestätigt die Bereinigung, das Prozessende verhindert späte Settings-Schreibvorgänge und sichert die native Hotkeyfreigabe ab.
9. Die Child-Wartephase hat insgesamt höchstens 15 Sekunden ab Armed und läuft vor jedem Fenster synchron auf dem Child-Startthread. Abort wird auch nach erfolgreichem Acquire geprüft. Timeout, Abort, ungültiges Ticket oder `AbandonedMutexException` führen zu einem Fehler-Exit ohne Produktinitialisierung. Abandonment gilt nicht als saubere Freigabe. Nach dem Parent-Ende besteht keine Parent-Hotkey-Race mehr. Ein fremder Hotkeykonflikt bleibt wie bisher sichtbar gemeldet.
10. Vor Exiting führen Startfehler oder fehlendes Armed zu `Aborting`. Der Parent setzt Abort und wartet auf den Child-Exit, bevor Idle wieder zulässig ist. Solange dieser Exit unbestätigt bleibt, ist der Zustand Faulted und nur weiterer Neustart gesperrt. Kein Kill, kein stiller Zweitstart. `CompleteExit` und Dispose sind idempotent.

`RequestRestartAsync` in App übersetzt Coordinatorfehler in Logeintrag und Fensterstatus. Der Coordinator besitzt Start, Ticketparser, Handles, Fristen und Zustandsübergänge gemeinsam. `AcquireStartup` liefert bei normalem Start die bisherigen Argumente und nach gültiger Übergabe eine leere Liste. Der Diagnosepfad benötigt keine Lease. Alle geöffneten Handles bleiben bis zum Ende ihrer Wartephase gültig und werden deterministisch geschlossen. Die Zusage genau einer neuen PID gilt pro angenommenem Neustartauftrag. Bereits parallel manuell gestartete Altinstanzen sind ohne vorhandenen Instanzschutz eine gesonderte Fehlerbedingung.

## Probegebundene Telemetrie

- `ToolbarSession` besitzt skalare monotone Zeiten für Ready-Eintritt, letzte Revisionsänderung und Gestenende. Die bestehenden diagnoseaktiven Beobachtungspfade setzen sie. Beim Ready-Eintritt wird der vorhandene Chrome-Renderzähler als Basis festgehalten. Der Renderkontext enthält Nummer, Tick, Revision und Chrome-Zustand des letzten `FrameChrome.OnRender`.
- `BeginToolbarWait` setzt eine feste FrameTriple und den Callbackzähler je Generation zurück. `ObserveCompositionFrame` übernimmt nur die ohnehin beobachteten ersten drei unterschiedlichen `RenderingTime`-Werte samt monotonen Callbackticks. Bei neuer Geometrie beginnt eine neue Generation. Es gibt keine zusätzliche Rendering-Subscription und keine Verlängerung der vorhandenen Fristen von 500 und 1200 ms.
- Vor dem vorhandenen Workeraufruf und nach dem vorhandenen Recheck entstehen unveränderliche DTOs auf dem Dispatcher. Sie enthalten Selection, DPI-Mapping und Layout über die bestehenden `ElementObservation`-Daten, Maß-/Arrange-Gültigkeit, Größen, Transformationen und Clipbeobachtungen. Die Referenzrevision muss jeweils mit dem Kontext übereinstimmen. Bereits vorhandene Snapshots werden wiederverwendet, wenn sie genau zu diesem Zeitpunkt gehören.
- Der explizite Child-Clip ergänzt Typ, Rechteck, Rundungsradien und Transformation. Andere Geometrien erhalten Bounds und `BoundsOnly=true`. Je Element werden maximal acht Ancestor-Clips mit einem sichtbaren Truncation-Zähler gespeichert. Keine Geometrie-Tessellierung und keine Behauptung pixelgenauer effektiver Clips aus Bounds.
- Glassdaten lesen ausschließlich Source-Typ, Bitmapmaße, vorhandenen `CroppedBitmap.SourceRect`, Freezezustand, BitmapCache und Blurparameter. Renderdaten lesen `RenderCapability.Tier >> 16`, `RenderOptions.ProcessRenderMode`, den vorhandenen `HwndTarget.RenderMode`, `AllowsTransparency` sowie vollständige Styles. Kein `EnsureHandle`, wenn kein PresentationSource vorliegt. Jedes nicht lesbare Feld erhält Status und gegebenenfalls Code.
- Ein RetainedProbe gehört genau zu Sequenz, Generation und Revision. Lifecycle-Unknown ohne gültigen Kontext speichert null. Ein späterer Snapshot wird niemals einem früheren Result zugeordnet. Nach jeder Await gelten die vorhandenen Generation-, Ready-, Deadline-, Schlüssel- und Referenzprüfungen weiterhin.
- `SampleTicks` und die vorhandenen nativen Capture-Start-/Endticks zeigen den zeitlichen Abstand. Before und After begrenzen den Aufnahmeablauf, sind aber keine zum Pixelzeitpunkt simultanen WPF-Messungen. Alle Publish-Aufrufe wechseln auf RetainedProbe, einschließlich Unknown mit null-Kontext. Es bleibt genau eine Veröffentlichungsmethode.
- `Last`, `FirstNonDrawn`, `FirstMissing`, `FirstMarkedNonDrawn` und `FirstMarkedMissing` speichern künftig jeweils das vollständige RetainedProbe. Dazu kommt `FirstDrawn`, unabhängig von automatischer oder manueller Auslösung. Die bisherigen vier Marks bleiben begrenzt. Das ergibt höchstens zehn behaltene Referenzen plus eine aktive Probe. Verdrängte Marks verlieren keine separat behaltenen Erstbefunde.
- `WriteProbeResult` behält die bisherigen Resultfelder an derselben Stelle und ergänzt `contextBefore` und `contextAfter`. `QueueToolbarSummary` schreibt Schema 2 und `firstDrawn`. Keine unbegrenzte Liste, kein zweiter Writer und keine neue Logdatei. Die bestehende Rotation und asynchrone Sessionqueue gelten weiter.
- Alle neuen Lesungen, Uhren, DTOs und Zähler liegen hinter dem bestehenden `_liveTrace`-Gate. Diagnose aus erzeugt keine neuen Hooks, Timer, Kernelabfragen, Allokationen oder Dateizugriffe. Keine neuen RTB-Referenzen, Screenshots, `UpdateLayout`, Invalidierungen, `DwmFlush` oder Änderungen an Cache, Clip, Blur und RenderMode.

## Rechte Position und Modulbesitz

In `PositionToolbar()` wird nur der Ausgangswert für x ersetzt. Bei `Int32Rect Selection` lautet der reale Ausdruck `Selection.X + Selection.Width - size.Width`, entsprechend `Selection.Right - Breite`. Der bestehende Clamp `0..max(0, _bounds.Width-size.Width)` bleibt erhalten. y bleibt unter der Auswahl mit zwölf Pixeln Abstand, klappt bei Bedarf oberhalb um und wird anschließend wie bisher begrenzt.

`Canvas.Left`, `ToolbarBounds` und der bestehende Glass-Crop verwenden denselben endgültigen x-Wert. Die Rundung bleibt `(int)x` und `(int)y`, die Cropgröße bleibt auf die Desktopbitmap begrenzt. Chipposition, Auswahl und Output-Crop ändern sich dadurch nicht. Es entsteht kein neuer Positionsdienst.

Die Implementierung beträfe App und Tray als Anbindung, MainWindow als vorhandenen Exit-/Capture-Eingang und eine neue RestartCoordinator.cs als alleinigen Protokollbesitzer. Die Telemetrie bleibt in den beiden bestehenden Diagnostics-Partials. `RegionOverlay.cs` erhält nur die horizontale Formel und diagnosegebundene Zeitmarken an vorhandenen Übergängen. Die Tests bleiben in `ToolbarProbeRegressionChecks`, `OverlaySelfChecks` und der bestehenden Tray-/Hotkey-Prüfung. Der Coordinator verbirgt Kernelprotokoll und Prozessübergabe hinter drei Operationen.

## Prüfung vor Umsetzung und Abnahme

1. RED für rechtsbündige Position bei schmaler und breiter Auswahl. Linke und rechte Desktopkante, obere und untere Begrenzung, Flip, Fehlertext-Wrapping, negative virtuelle Monitorursprünge und wiederholtes Messen prüfen. Glass-SourceRect muss zum endgültigen ToolbarBounds passen. Bestehende Reachability- und Cropidentitätstests weiter ausführen.
2. Retention mit Drawn, Missing, später anderer Revision, verdrängten Marks und Closed prüfen. `firstDrawn` und `firstMissing` müssen ihren ursprünglichen Kontext behalten. Einen späten Worker nach Supersede beziehungsweise Close liefern lassen und falsche Zuordnung ausschließen. Drei unterschiedliche Compositionzeiten, doppelte Callbacks und Generation-Reset prüfen.
3. Off-Kontrolle über vorhandene Reader-/Sink-Seams und Hookzustand. Keine zusätzlichen Clock-/Native-/Context-Aufrufe bei deaktivierter Diagnose. On-Kontrolle prüft endliche Feldgrößen, Status bei fehlendem HwndSource und gleichbleibende Zahl vorhandener Referenzrender und Probeaufrufe.
4. Neustarttests nutzen echte getrennte Prozesse am publizierten EXE-Pfad. Parent künstlich vor Freigabe anhalten. Child darf weder Settings lesen noch Hotkey registrieren. Nach Freigabe, aber vor Parent-Ende muss die zweite Schranke weiter wirken. Doppel-/Mehrfachklick erzeugt genau einen Process.Start.
5. Startfehler, Pfad mit Leerzeichen, fehlendes Armed, Child-Ende, Timeout, Abort, Parent-Absturz und hängende Bereinigung prüfen. Ein abgebrochener Versuch darf keinen später erwachenden Produktprozess hinterlassen. Die anschließende normale Hotkeyregistrierung und ein echter Capture müssen funktionieren.
6. Realer Tray-Neustart protokolliert alte PID, genau eine neue PID, identischen EXE-Pfad und altes Prozessende. Settings einschließlich Diagnosepräferenz, Hotkey und Speicherpfad vor und nachher vergleichen, ohne Kontoschlüssel zu protokollieren. Alle zehn Self-Test-Suiten und warnungsfreien Release auf demselben integrierten Stand prüfen.
7. Ein echtes RegionOverlay-HWND auf vorhandenen Monitoren und DPI-Skalierungen prüfen. Drawn/Missing mit erhaltenem Kontext vergleichen. Die transparente Fixture bleibt eine Klassifikationsprüfung und beweist keine Produkt-Komposition. Tests dieses Entwurfs wurden hier nicht ausgeführt.

## Abwägung, Alternativen und Auslieferung

Model the Domain bestimmt eine explizite Parent-Zustandsmaschine und das unveränderliche RetainedProbe. Make Operations Idempotent verhindert doppelte Starts und doppelte Freigaben. Boundary Discipline hält Ticketparser und Kernelprotokoll im Coordinator. Diese drei Principle-Skills wurden gelesen. Die Red-Flag-Prüfung ergibt einen Owner pro Zustand, einen Writer pro Summary und einen Startpfad ohne öffentliches Lease-Stufenprotokoll.

Die zusätzliche Lease samt Armed und Abort kostet mehr Code als Kandidat A. Dafür bestätigt der Parent die semantische Freigabe, bevor das Child übernimmt. Ein reines Parent-Handle-Warten besitzt eine kleinere API und verbirgt Prozesslebensdauer gut, unterscheidet aber kein vorbereitetes Child und keine saubere Freigabe. Es bleibt die einfachere Alternative, falls diese Unterscheidung für die Abnahme keinen Wert hat.

Ein fixer Instanzmutex würde auch manuelle Doppelstarts serialisieren, erweitert jedoch das Startverhalten aller Instanzen. Ein Event ohne Acquire bestätigt nur ein Signal und besitzt keine exklusive Übergabe. Ein Dateimarker benötigt zusätzliche Regeln für verwaiste Dateien. Ein fester Sleep bietet keine belastbare Freigabe. Diese Formen werden für B verworfen.

Offene Synthesefrage ist, ob die explizite saubere Freigabe den zusätzlichen Protokollumfang gegenüber A rechtfertigt. Der Entwurf behandelt Parent-Absturz bewusst als fehlgeschlagenen Neustart. Er verspricht keine Crash-Recovery und keinen Renderingfix. Die Arena-Synthese liegt beim Auftraggeber.

Die spätere Auslieferung sichert den kompletten bestehenden Ordner `C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64` samt Hashmanifest. Erst ohne offenes Overlay und nach sauberem Exit samt freigegebenen Dateien wird der geprüfte Publish dort eingesetzt. Anschließend wird genau diese EXE gestartet und unabhängig verifiziert. Settings verbleiben in `%LOCALAPPDATA%\KairosCapture`. Bei Fehlern wird der gesicherte Releaseordner am selben Standardpfad wiederhergestellt. Hier erfolgt kein Deployment.

Nach der Synthese zuerst die Prozessübergabe mit Fehlerfällen am echten Artefakt beweisen, dann Telemetrieretention und Position integrieren. Dieser Auftrag erzeugt nur diese Entwurfsskizze und keinen Commit.

Dispatch-Ledger. Architect-Kandidat B lief in-thread auf Codex, Modell gpt-6.1-sol mit reasoningEffort=xhigh, als im Auftrag benannter Ersatz derselben gpt-Familie. Keine Weiterdelegation.
