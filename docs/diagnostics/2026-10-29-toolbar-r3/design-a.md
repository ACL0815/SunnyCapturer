# Kandidat A mit vererbtem Parent-Prozesshandle

## Reale Aufrufe zuerst

```csharp
// TrayMenu.cs, unmittelbar vor "Beenden". Vorhandenes Exit-Symbol verwenden.
Item("Neu starten", "Exit").Click += async (_, _) =>
	await _window.RequestExitAsync(ExitIntent.Restart);
// MainWindow.RequestExitAsync. Der Dispatcher-Guard wird vor jedem await gesetzt.
if (_exiting || _closed || (intent == ExitIntent.Restart && CaptureService.IsCapturing)) return Task.CompletedTask;
_exiting = true;
try { if (intent == ExitIntent.Restart) { Settings.Save(); RestartHandoff.LaunchCurrent(); } }
catch (Exception error) { _exiting = false; /* vorhandener Fehlerstatus; Parent bleibt */ return Task.CompletedTask; }
// Anschließend vorhandener Exitpfad. Close und Dispose, Shutdown in finally sicherstellen.
// Neuer gewählter EntryPoint. Noch keine Application, kein Fenster, kein Tray, kein Hotkey.
[STAThread] static int Main(string[] args) {
	EntryDecision decision = RestartHandoff.Enter(args);
	if (decision is EntryDecision.Abort abort) return abort.ExitCode;
	var app = new App(((EntryDecision.Start)decision).Arguments);
	app.InitializeComponent(); return app.Run();
}
// RegionOverlay.RunToolbarProbeAsync, innerhalb der vorhandenen Generation-/Deadline-Prüfungen.
ProbeReference initial = await CreateToolbarReferenceAsync(sequence, generation, false);
Result result = await _runToolbarProbe!(initial.Request); // vorhandener Capture-Aufruf
ProbeReference recheck = await CreateToolbarReferenceAsync(sequence, generation, true);
PublishToolbarResult(new ProbeEvidence(result, initial.Context, recheck.Context));
```

## Problem und Grounding

Basis ist `dev`, HEAD `d68d01b4f4de5e5a2f76e8cbd0171350c58927d5`. [Grounding](grounding.md) und [Plan](PLAN.md) vollständig gelesen.
Die zwei Missing-Befunde sind belegt. Die Missingursache bleibt **OFFEN**. Chrome-OnRender, Composition-Callbacks und RTB belegen keine Bildschirmpräsentation.
`lastReady` kann bereits zur nächsten Geometrie gehören. Der neue Kontext gehört deshalb zur konkreten Probe und bleibt nach Closed erhalten.
Codebelege sind [Probe-Lifecycle](../../../src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs), [WPF-Beobachtungen](../../../src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs), [Positionierung](../../../src/KairosCapture/Capture/RegionOverlay.cs), [Startup](../../../src/KairosCapture/App.xaml.cs), [Exit](../../../src/KairosCapture/MainWindow.xaml.cs) und [Hotkey](../../../src/KairosCapture/Capture/GlobalHotkey.cs).
Der vorhandene Logmutex schützt nur Logwrites. Das Produkt hat keinen Instanzmutex. Dieses Design führt keinen appweiten Singleton ein.

## Datentypen, Signaturen und Eigentum

Alle neuen Telemetrietypen bleiben privat im bestehenden `RegionOverlay`-Diagnosebereich. `ToolbarScreenProbe.Request` und `Result` bleiben WPF-frei und unverändert. Die APIs unten sind Entwurf.
Modulzuordnung ist `AppEntry.cs` für Main, `RestartHandoff.cs` für das native Protokoll, csproj für StartupObject und `App.xaml.cs` für bereinigte Argumente. MainWindow besitzt Exit, TrayMenu den Eintrag.

```csharp
private readonly record struct ProbeIdentity(long Sequence, long Generation, long Revision);
private readonly record struct CompositionStamp(long ObservedTicks, long RenderingTimeTicks);
private sealed record FrameWindow(CompositionStamp? First, CompositionStamp? Second, CompositionStamp? Third);
private sealed record ProbeTiming(long ReadyObservedTicks, long ReadyRevisionObservedTicks,
	long? GestureEndObservedTicks, ChromeRenderObservation LastChromeRender,
	long WaitCallbacks, FrameWindow DistinctFrames);
private sealed record GlassObservation(GlassSourceKind SourceKind, DiagnosticNumber PixelWidth,
	DiagnosticNumber PixelHeight, DiagnosticRect Crop, DiagnosticNumber SourcePixelWidth,
	DiagnosticNumber SourcePixelHeight, bool? Frozen, CacheKind Cache, DiagnosticNumber CacheScale,
	DiagnosticNumber BlurRadius, DiagnosticNumber ImageWidth, DiagnosticNumber ImageHeight);
private sealed record RuntimeObservation(DiagnosticNumber RenderTier, DiagnosticNumber ProcessRenderMode,
	DiagnosticNumber HwndRenderMode, DiagnosticNumber Style, DiagnosticNumber ExStyle, bool AllowsTransparency);
private sealed record ProbeContext(ProbeIdentity Identity, long ObservedTicks, ProbeTiming Timing,
	DiagnosticRect Selection, ElementObservation Toolbar, ElementObservation Scene,
	DpiObservation Dpi, GlassObservation Glass, RuntimeObservation Runtime, bool ClipsTruncated);
private sealed record ProbeReference(Request Request, ProbeContext Context);
private sealed record ProbeEvidence(Result Result, ProbeContext? BeforeReference, ProbeContext? BeforeRecheck);
private Task<ProbeReference> CreateToolbarReferenceAsync(long sequence, long generation, bool recheck); // not implemented
private void PublishToolbarResult(ProbeEvidence evidence); // not implemented
internal enum ExitIntent { Exit, Restart }
internal Task RequestExitAsync(ExitIntent intent = ExitIntent.Exit); // not implemented
internal App(string[]? startupArguments = null); // not implemented; optional für generierten WPF-Code
internal abstract record EntryDecision {
	internal sealed record Start(string[] Arguments) : EntryDecision;
	internal sealed record Abort(int ExitCode) : EntryDecision;
}
internal static class RestartHandoff {
	internal static void LaunchCurrent(); // not implemented; genau ein CreateProcessW oder Exception
	internal static EntryDecision Enter(string[] arguments); // not implemented; validieren, warten, konsumieren
}
```

`ToolbarSession` besitzt die Retention und den aktiven Versuch. Die bestehende Probephase bleibt die einzige Lifecycle-Zustandsmaschine.
`ProbeEvidence` ersetzt dort die nackten Result-Referenzen, auch in `ManualMark`. `FirstDrawn` kommt hinzu und nimmt den ersten gültigen Drawn aus automatischer oder manueller Probe.
Die Summary erhält additive Felder `firstDrawn` und pro Result `context`. Bisherige Result-Felder, markierte Missing-Retention und Schema 1 bleiben lesbar.
Der neue Kontext enthält nur Metadaten und keine WPF-Objekte oder Bildinhalte. Die vorhandenen Probe-Pixelpakete bleiben unverändert.

## Telemetrie ohne Verhaltensänderung

`CreateToolbarReferenceAsync` nutzt den dort ohnehin gelesenen `OverlaySnapshot`. Der Kontext entsteht vor dem jeweiligen vorhandenen Referenzrender.
Er enthält Selection und Revision, Toolbar- und Scene-Layout, Measure-/Arrange-Gültigkeit, Desired-/Actual-/RenderSize, Canvasposition, Transformationen und Clipbeobachtungen.
Die Cliplisten werden je Element auf acht Einträge begrenzt und mit `ClipsTruncated` gekennzeichnet. Gerundete Clips behalten `BoundsOnly`; daraus wird keine exakte optische Fläche behauptet.
Glasmetadaten lesen `_glassImage.Source`, bei `CroppedBitmap` dessen `SourceRect` und Quellmaße, sowie Freeze, Cache, Blur und Bildgröße. `SourceKind` und `CacheKind` sind feste Enums einschließlich Unknown.
Render-Tier wird als `RenderCapability.Tier >> 16` gelesen. Dazu kommen `RenderOptions.ProcessRenderMode` und der angeforderte `HwndTarget.RenderMode` am bestehenden HWND.
`GWL_STYLE` und `GWL_EXSTYLE` werden vollständig gelesen. `WS_EX_LAYERED` wird aus ExStyle abgeleitet. Native Nullrückgaben erfordern getrennte Fehlercodeprüfung.
Fehlender HwndSource, fehlende Bildquelle und native Fehler erhalten die bestehenden ObservationStatus-Werte. Keine künstliche Null als angeblich gemessener Wert.
Zeitpunkte nutzen dieselbe Stopwatch-Frequenz wie `Result.StartedTicks` und `EndedTicks`. Ready- und Revisionszeiten bezeichnen beobachtete Übergänge, keine Präsentation.
`AccumulateToolbarSession` setzt diese Zeiten aus `_liveTrace.LastTicks` bei Ready-Eintritt, Revisionswechsel und Gestenende. Callbackzähler gehören zum aktuellen Warteversuch.
`LastChromeRender` wird aus `_lastChromeRender` kopiert, mit Nummer, Zeit und Revision. Ein fehlender Render nach Ready bleibt erkennbar.
Nur die vorhandenen drei verschiedenen Composition-Zeitstempel je Warteversuch werden gespeichert, jeweils mit monotoner Callbackzeit. Bei Wait-Restart werden diese drei Slots zurückgesetzt.
Vorbereitungs- und Recheck-Kontext tragen ihre eigene Beobachtungszeit. Sie rahmen den Capturepfad ein und sind kein atomarer WPF-Snapshot während des nativen Pixelzugriffs.
Generation, Sequenz und Revision müssen beim Publizieren passen. Stale wird weiter Unknown. Lifecycle-Unknown erhält nur vorhandenen Versuchskontext oder explizit null.
Es gibt weiterhin sechs automatische Requests, vier Marks und 24 Callbackkosten. Sechs Retentionsslots plus vier Marks halten höchstens zehn unterschiedliche Evidence-Objekte und einen aktiven Versuch.
`FirstDrawn` und die vorhandenen ersten Fehler werden durch spätere Probes und Closed nicht ersetzt. Keine wachsende History oder Dictionary-Zuordnung nach Sequenz.
Bei Diagnose aus entstehen keine neuen Zeitabfragen, Kontextobjekte, nativen Abfragen, Timer, Rendering- oder Layoutabonnements und keine Writes. Alles liegt hinter dem vorhandenen `_liveTrace`-Gate.
Die Änderung fügt keine RTB-Renders, Invalidierungen, Measure-/Arrange-Aufrufe, UpdateLayout, DwmFlush, RenderMode-Wechsel oder Capturewiederholungen hinzu.

## Neustartübergabe durch Prozessende

1. `RequestExitAsync(Restart)` setzt `_exiting` einmal auf dem Dispatcher. Neustart ist während Capture deaktiviert und am Eintritt zusätzlich gesperrt. Wiederholte Klicks starten kein weiteres Child.
2. `Settings.Save()` läuft vor dem Launch und darf Fehler melden. Das vorhandene fehlerfangende `SaveSettings()` allein ist keine Erfolgsgarantie. Alle Präferenzen bleiben erhalten.
3. `LaunchCurrent()` validiert den absoluten `Environment.ProcessPath` als Apphost. Null, fehlender Apphost oder Hostaufruf über dotnet scheitern vor dem Exit. Kein PATH- oder Autostartlookup.
4. Der Parent öffnet einen echten, vererbbaren Handle auf sich mit `SYNCHRONIZE | PROCESS_QUERY_LIMITED_INFORMATION`. Ein Pseudohandle ist unzulässig.
5. Genau ein `CreateProcessW` startet diesen EXE-Pfad als `lpApplicationName`. Die mutable, korrekt zitierte Kommandozeile trägt nur den privaten Handlewert, Parent-PID und Erzeugungszeit.
6. `STARTUPINFOEX` mit `PROC_THREAD_ATTRIBUTE_HANDLE_LIST` enthält ausschließlich diesen Handle. `bInheritHandles=true` und `EXTENDED_STARTUPINFO_PRESENT` sind erforderlich. Umgebung unverändert erben, Arbeitsverzeichnis ist der EXE-Ordner.
7. Nach erfolgreichem CreateProcess schließen sich alle lokalen Prozess-, Thread-, Attributlisten- und Parent-Handle-Ressourcen. `LaunchCurrent` wirft danach keinen Fehler mehr, der einen zweiten Launch erlaubte. Das Child hält seine eigene Referenz.
8. Der neue STA-EntryPoint wird per `StartupObject` gewählt. `Enter` läuft vor `new App`, validiert Handle, Prozessobjekt, PID und Erzeugungszeit und wartet endlich bis zu 30 Sekunden auf den stabilen Handle.
9. Nur `WAIT_OBJECT_0` erlaubt normalen Startup. Fehlende oder widersprüchliche Restartargumente, ungültiger Handle, WAIT_FAILED und Timeout liefern Fehlerexit ohne WPF-Startup. Keine unsichere Fortsetzung bei Timeout.
10. Nach dem Launch führt der Parent den vorhandenen sauberen Exit aus. Lifetime und Accountoperationen abbrechen, MainWindow schließen, Hotkey disposen, Pins und Tray schließen, Diagnoseschreibpfad begrenzt drainen und `Shutdown` auch im Fehlerpfad sicherstellen.
11. Das signalisierte Parent-Prozessobjekt erlaubt dem Child erst nach dem Prozessende den normalen Startup und die Hotkeyregistrierung. Der Handle funktioniert auch bei frühem Parentende und PID-Reuse.
12. `Enter` entfernt die privaten Restartargumente. `App` erhält die bereinigten Argumente per optionalem Konstruktorparameter und verwendet sie in `OnStartup`; normale Self-Test- und Previewargumente bleiben unverändert.

Damit gelten die Übergänge Parent Idle, Launching, Exiting, Exited und Child WaitingParent, Starting, Running oder Aborted.
Ein Launchfehler kehrt vor Lifetime-Cancel zu Idle zurück. Nach erfolgreichem Launch wird kein weiterer Launch versucht. Hängt der Parent, beendet sich das wartende Child nach der Frist.
Das Ziel ist eine neue laufende PID desselben Pfads nach erfolgreicher Übergabe. Externe Parallelstarts oder fremde Hotkeybelegung bleiben normale Konflikte; dieses Design verspricht keine globale Eininstanzregel.
Die Handle-Liste und das Prozesssignal folgen [UpdateProcThreadAttribute](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-updateprocthreadattribute), [CreateProcessW](https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-createprocessw) und [Prozessende](https://learn.microsoft.com/en-us/windows/win32/procthread/terminating-a-process).

## Rechte Ausrichtung und spätere Auslieferung

In `PositionToolbar()` wird nur die X-Ausgangsformel geändert. `Selection` ist `Int32Rect` und hat keine Right-Property. Es gilt `x = Math.Clamp((double)Selection.X + Selection.Width - size.Width, 0, Math.Max(0, _bounds.Width - size.Width))`.
Y bleibt unterhalb mit Abstand 12, klappt bei Platzmangel nach oben und behält seine Clamps. Canvasposition, ToolbarBounds, Clip und bestehender CroppedBitmap-Pfad nutzen dasselbe finale x und y.
Das ist eine unabhängige Geometrieänderung, keine Erklärung oder Behebung von Missing.
Spätere Integration sichert den vollständigen Standardordner mit Hashmanifest und ersetzt erst bei geschlossenem Overlay und freigegebenen Dateien. Ziel ist `C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64`.
Settings, Diagnosepräferenz, Autostartwert und Shortcut bleiben erhalten. Das neue Standardartefakt wird anschließend über denselben Pfad gestartet und verifiziert. Dieser Kandidat deployt nichts.

## Testplan und Grenzen

- `ToolbarProbeRegressionChecks` prüft Drawn, Missing, späteren Revisionswechsel und Closed. Erste Befunde behalten ihren jeweiligen Kontext; alte Taskresultate dürfen keinen neuen Kontext erhalten.
- Doppelte Composition-Zeiten füllen keinen zweiten Slot. Supersede, NoFrames, Deadline, DispatcherShutdown und Mark-Eviction behalten getrennte Gründe und begrenzte Retention.
- Off kontrolliert fehlende Session, Commands, Abonnements, neue Getter-/Nativeaufrufe und Dateien. On vergleicht Requestzahl, Referenzrenderzahl und Timer mit dem bisherigen Pfad.
- Reales RegionOverlay mit echter HWND prüft Kontext samt RenderTier, HwndMode, Styles, Layout und Crop. Die transparente Probe-Fixture allein deckt die Produktkomposition nicht ab.
- Restarttests halten einen eigenen Testparent nach Dispose des Hotkeys weiter am Leben. Das Child darf trotz freiem Hotkey noch nicht starten. Nach Parentende registriert es den Hotkey erfolgreich.
- Weitere Prozessfälle prüfen Parentende vor Child-Eintritt, falsche Handle-/PID-/Zeitangaben, Timeout und CreateProcessfehler. Eine andere laufende PID mit gleicher Nummer wird niemals als Ersatz gesucht.
- Reale Tray-Abnahme prüft Doppelklick, Capture-Sperre, sauberen Parentexit, genau eine neue PID mit identischem ExecutablePath, funktionierenden Aufnahmehotkey und erhaltene Settings einschließlich Diagnosepräferenz.
- `OverlaySelfChecks` prüft breite und schmale Auswahl, beide X-Clamps, Auswahl am unteren Rand, verkleinerte Desktopfläche und Crop.SourceRect aus finalen ToolbarBounds. Ein echtes Mehrmonitoroverlay prüft Bildschirmzuordnung und vertikalen Flip.
- Danach laufen alle zehn vorhandenen Self-Test-Suiten und ein warnungsfreier Release. `CheckTray` muss den zusätzlichen Eintrag samt Capture-Sperre erwarten. Native Assertions laufen am integrierten Artefakt.

## Abwägung, Alternativen und Synthese

Model the Domain bindet Result und Kontext an ein Evidence-Objekt. Make Operations Idempotent begrenzt einen Restartauftrag auf einen CreateProcess-Aufruf.
Die zusätzliche native Startimplementierung und der eigene EntryPoint werden für eine Übergabe ohne PID-Suchrennen akzeptiert. `RestartHandoff` versteckt Handlevererbung, Argumentformat und Wartepolicy hinter zwei internen Aufrufen.
Eine strukturell andere Lösung könnte ein kurzlebiger externer Helper sein, der den Parent abwartet und erst danach die eigentliche neue App startet. Sie vermeidet den App-EntryPoint-Gate, benötigt aber einen dritten Prozess und dessen Launch-/Fehlerbehandlung.
Eine Freigabe per benanntem Event oder appweitem Mutex könnte statt Prozessende einen Ressourcenübergang modellieren. Sie benötigt Besitz-/Crashregeln; ein globaler Singleton würde zusätzlich das heutige Mehrinstanzverhalten ändern.
`Process.Start` mit PID und fester Pause wird verworfen. Beide Aufrufer müssten Timing und PID-Reuse beherrschen; die Prozessfreigabe bliebe unbelegt.
Red-Flag-Prüfung bestanden im Entwurf. Ein Besitzer je Restart und Retention, ein Exitpfad, keine öffentliche Wire-Repräsentation und keine zweite Telemetriepipeline. Die native Komplexität bleibt im Restartmodul.
Offene Risiken für die Integration sind ABI und Handle-Lifetime, die 30-Sekunden-Fehlergrenze und möglicher CLR-Startupfehler nach erfolgreichem CreateProcess. Das Laufzeitartefakt muss diese Pfade prüfen.
Die Missingursache bleibt offen. Die Synthese zwischen A und dem unabhängigen B liegt beim Parent. Erster Umsetzungsschritt ist der isolierte Prozessübergabetest. Dieser Kandidat führt keine Laufzeittests aus.
Dispatch-Ledger. Kandidat A arbeitet in-thread als beauftragter Architect mit `gpt-6.1-sol`, xhigh. Keine Unterdelegation, keine Produktänderung, kein Commit.
