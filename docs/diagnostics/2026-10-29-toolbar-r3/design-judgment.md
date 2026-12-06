**A als Basis wählen, den Neustart aber verbindlich auf die schlankere Variante reduzieren.** `Process.Start` mit `ArgumentList`, Parent-PID, exakter Creationtime und sofort geöffnetem `Process.SafeHandle` reicht für die geforderte Übergabe durch Prozessende. Ein eigener `Main`, `STARTUPINFOEX`, Handlevererbung und Bs Lease-/Event-Protokoll sind dafür nicht notwendig.

[A](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/design-a.md), [B](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/design-b.md) und [Grounding](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/grounding.md) wurden vollständig gelesen und mit dem relevanten Code auf HEAD `d68d01b` abgeglichen. Die Punkte bewerten die eingereichten Entwürfe und Prüfpläne, keinen bereits erbrachten Laufzeitnachweis.

| Kriterium, jeweils 0–4 | A | B | Begründung |
|---|---:|---:|---|
| 1. Ressourcenfreigabe, gleicher EXE-Pfad, ein Relaunch bei Doppelklick und Fehlern | 4 | 4 | Beide verlangen tatsächliches Parent-Ende, begrenzen das Warten und beschreiben einen gegen Mehrfachklick gesperrten Start. Bs zusätzliche Freigabebestätigung ist für diese Zusage entbehrlich. |
| 2. Kleiner, wartbarer Diff und klare Owner | 2 | 1 | A hält den Exit beim bisherigen Owner, erweitert aber unnötig EntryPoint und Win32-Startcode. B verteilt zusätzliche Protokollzustände über Startup, Restart und Exit. |
| 3. Probegebundener, begrenzter Kontext ohne Renderingänderung oder neue Off-Kosten | 4 | 4 | Beide binden unveränderlichen Kontext an konkrete Ergebnisse, begrenzen Retention und erhalten das Diagnose-Gate. |
| 4. Red/Green- und Artefaktprüfbarkeit einschließlich F12 | 2 | 3 | B benennt RED für die Position und detailliertere Prozessfehlerfälle. Beiden fehlt die ausdrückliche F12-Abnahme am echten Produktfenster mit Prüfung des neuen Kontextes. |
| 5. Scope, Settings, Autostart, Clamps und Crop | 4 | 3 | Beide erhalten Geometrie- und Settingsregeln. B ergänzt eine nicht verlangte Clean-Release-/Crash-Policy und wechselt ohne zwingenden Grund auf Schema 2. |
| **Summe** | **16/20** | **15/20** | **A gewinnt knapp. Seine Vereinfachung ist Bestandteil der Synthese.** |

Die schlankere Übergabe soll folgende Regeln erfüllen:

1. `MainWindow` besitzt den einzigen Exit-/Restart-Guard. Er wird auf dem Dispatcher vor jedem möglichen `await` gesetzt. Settings werden mit Fehlerweitergabe gespeichert. Ein sicherer Speicher- oder Startfehler lässt den Parent aktiv. Nach erfolgreichem Start wird der Guard bei späteren Bereinigungsfehlern nicht zurückgesetzt.
2. Genau ein `Process.Start` verwendet den validierten Apphost aus `Environment.ProcessPath`, `UseShellExecute=false`, dessen Verzeichnis und `ArgumentList`. Übergeben werden ausschließlich Restartkennung, Parent-PID und die exakt serialisierte Erzeugungszeit, beispielsweise `StartTime.ToUniversalTime().Ticks`. `ArgumentList` übernimmt das Escaping. [Microsoft-Dokumentation](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.processstartinfo.argumentlist?view=net-10.0).
3. Das Child prüft die Restartargumente ganz am Anfang von `App.OnStartup`, vorzugsweise vor `base.OnStartup`. Es öffnet unmittelbar `parent.SafeHandle`, liest **danach** die Creationtime und behält dasselbe `Process`-Objekt bis zum abgeschlossenen Warten.
4. Ist der Parent nachweislich bereits beendet oder gehört die PID zu einer anderen Creationtime, ist der ursprüngliche Parent beendet. Dann darf der Startup fortfahren. Bei identischer Identität wartet das Child mit endlichem `WaitForExit` auf diesen stabilen Handle.
5. Timeout, Zugriffsfehler, nicht lesbare Creationtime und ungültige Argumente führen zum Fehlerexit mit anschließendem `return`. Insbesondere ist `AccessDenied` kein Beleg für einen bereits beendeten Parent. Private Argumente gelangen nicht in den normalen Diagnose-/Produktparser.
6. Erst danach laufen Autostartprüfung, Settings-Laden, Tray und Hotkey an.

Diese Reihenfolge schließt das relevante PID-Suchrennen. Im .NET-10-Code hält `SafeHandle` den geöffneten Handle im `Process`-Objekt. `StartTime` und `WaitForExit` verwenden anschließend diesen vorhandenen Handle. Windows hält Prozesshandles auch nach Prozessende gültig. Daraus folgt für diesen Auftrag, dass die Handlevererbung keinen notwendigen zusätzlichen Schutz liefert. [Process.cs](https://raw.githubusercontent.com/dotnet/runtime/v10.0.0/src/libraries/System.Diagnostics.Process/src/System/Diagnostics/Process.cs), [Process.Windows.cs](https://raw.githubusercontent.com/dotnet/runtime/v10.0.0/src/libraries/System.Diagnostics.Process/src/System/Diagnostics/Process.Windows.cs), [Windows-Prozesshandles](https://learn.microsoft.com/en-us/windows/win32/procthread/process-handles-and-identifiers).

Der bestehende [Startup](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/App.xaml.cs:27) erzeugt MainWindow, Tray und Hotkey erst innerhalb von `OnStartup`. [App.xaml](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/App.xaml:1) besitzt keinen `StartupUri`. Ein früher Gate in diesem Override genügt deshalb. Ein zusätzlicher EntryPoint wäre eine Architekturpräferenz.

Aus B sollen zwei konkrete Grafts übernommen werden:

- Der Start über `ProcessStartInfo.ArgumentList` und die zentrale Capture-Sperre während des angenommenen Neustarts. Im heutigen [Capture-Eingang](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/MainWindow.xaml.cs:334) wird `_exiting` noch nicht geprüft. Damit werden auch Hotkey, Tray-Linksklick und Countdown vom selben Zustand erfasst.
- Die explizite Child-Clip-Beobachtung mit Rundungsradien und Transformation sowie getrennte Status-/Fehlercodes für Style und ExStyle. As `ProbeEvidence` bleibt der gemeinsame Retentionscontainer. Schema 1 wird additiv erweitert.

Echte Integrationsrisiken sind die Fehlerbehandlung und Handle-Lifetime. Der heutige [Exitpfad](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/MainWindow.xaml.cs:377) erreicht `ExitApplication()` bei einer vorherigen Exception nicht zuverlässig. Der angenommene Neustart muss deshalb trotz Bereinigungsfehlern bis `Shutdown` gelangen. Ein bereits gestartetes Child darf dabei keinen zweiten Start auslösen. Bei A kommen vermeidbare ABI-, Attributlisten- und Handlevererbungsrisiken hinzu. Bei B sind Mutex-Threadbindung, Abandonment und Armed-/Abort-Reihenfolge zusätzliche Protokollpflichten. Das sind konkrete Fehlerflächen, keine nachgewiesenen Bugs der noch nicht implementierten Skizzen.

Vor Abnahme sind diese Nachweise verbindlich:

- **RED/GREEN** für Rechtsausrichtung und fehlende Kontextretention. Clamps, vertikaler Flip, Wrapping und `CroppedBitmap.SourceRect` müssen zusammenpassen. Späte Worker, andere Revisionen, Mark-Eviction und Closed dürfen Erstbefunden keinen späteren Kontext zuordnen.
- **Echter Prozessnachweis** am publizierten Apphost, auch mit Leerzeichen im Pfad. Der Parent bleibt nach Hotkey-Dispose künstlich am Leben; das Child darf noch keine Produktinitialisierung beginnen. Dazu kommen Parent-Ende vor Child-Eintritt, abweichende Creationtime, Mehrfachklick, Startfehler, Bereinigungsfehler und Timeout ohne verspäteten Produktstart.
- **F12 am echten RegionOverlay-HWND.** Strg+Umschalt+F12 muss bei Diagnose an genau einen Mark mit passender Ergebnis-/Kontextidentität erzeugen, auch im Textfeld und während Output-Pending. Diagnose aus und falsche Modifier dürfen keine neue Diagnosearbeit auslösen. Der vorhandene [Key-Adapter-Test](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/OverlaySelfChecks.cs:788) ist ausdrücklich offscreen.
- Danach alle zehn Suiten, warnungsfreier Release und realer Tray-Neustart auf demselben integrierten Artefakt. PID, EXE-Pfad, Hotkey und erhaltene Settings einschließlich Diagnosepräferenz werden geprüft.

Die Missingursache bleibt offen. Ein appweiter Singleton gehört nicht in diese Synthese. Garantiert wird ein Startversuch pro angenommenem Neustartauftrag; ein CLR- oder Startupfehler kann weiterhin verhindern, dass eine neue Instanz läuft.

Das **Laziness Protocol** begründet den Verzicht auf beide zusätzlichen Übergabeprotokolle. **Model the Domain** begründet `ProbeEvidence` als Retentionscontainer. **Make Operations Idempotent** begründet den einmal gesetzten Restart-Guard. **Prove It Works** begründet die Prozess- und F12-Abnahme.

Dispatch-Ledger. Cross-Judge in-thread auf Codex `gpt-6.1-sol`, max, gemäß beauftragter Poolausnahme. Keine Weiterdelegation, keine Dateiänderung und keine Laufzeittests durchgeführt.
