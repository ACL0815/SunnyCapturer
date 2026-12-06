Der frische Review des Arbeitsbaums gegen HEAD `b44a54a279f267f6e4c2305e6cae462c992f0665`, einschließlich der ungetrackten Quelldateien, ergibt **0 akzeptierte Kommentar- oder Stilbefunde und 1 bestätigten P2-Korrektheitsbefund**.

- Die vorgeschlagene Kommentarlöschzahl beträgt **0**.
- Die tatsächliche Löschzahl beträgt **0**. Ich habe keine Datei verändert.
- Es gibt **0 `MUST KILL`-Flags**.

Der P2-Befund betrifft weiterhin Pfade mit Leerzeichen in den konfigurierbaren Runnern. Diese drei Stellen reichen rohe Argumentarrays an `Start-Process -ArgumentList` weiter:

- [run-verification.ps1, Zeile 57](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-22-toolbar-implementation/run-verification.ps1:57).
- [run-screen-fixture.ps1, Zeile 36](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-22-toolbar-implementation/run-screen-fixture.ps1:36).
- [run-series.ps1, Zeile 42](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-22-toolbar-causal-fix-r2/run-series.ps1:42), im Symbol `Invoke-Recorded`.

`Start-Process` verbindet die Arrayelemente mit Leerzeichen und erhält deren Argumentgrenzen nicht automatisch. Enthaltene Leerzeichen benötigen zusätzliches Quoting. Das ist in der [Microsoft-Dokumentation zu `ArgumentList`](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.management/start-process?view=powershell-7.5#-argumentlist) ausdrücklich beschrieben.

Damit werden bei einem zulässigen Ausgabepfad wie `<checkout>/docs/diagnostics/toolbar probe` die daraus gebildeten MSBuild-Argumente aufgespalten. Auch der native Fixture-Aufruf übergibt das Ausgabeverzeichnis ungeschützt. Die Fixture verlangt in [Program.cs, Zeile 36](C:/Users/Axel_desktop/.t3/projects/kapture/tests/ToolbarProbeFixture/Program.cs:36) genau zwei Argumente und beendet einen solchen aufgespaltenen Aufruf mit Exitcode 2. Das ist ein statisch bestätigter Befund aus dem aktuellen Code und der dokumentierten Aufrufsemantik. Ich habe ihn auftragsgemäß nicht ausgeführt. Die Argumentgrenzen müssen an allen drei Aufrufstellen erhalten bleiben. Dies ist **ein gemeinsamer Befund**, keine drei separaten Findings.

Die neue Unterdrückung `WFO0003` in [ToolbarProbeFixture.csproj, Zeile 10](C:/Users/Axel_desktop/.t3/projects/kapture/tests/ToolbarProbeFixture/ToolbarProbeFixture.csproj:10) akzeptiere ich. Die Fixture läuft über WPF, verwendet das bestehende PerMonitorV2-Manifest und nutzt WinForms hier für `Screen`. Die [Regelbeschreibung](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/compiler-messages/wfo0003) verlangt die WinForms-Konfigurationsform. Für hybride WPF-Anwendungen bestätigt ein Framework-Mitwirkender die Unterdrückung als zulässige Lösung im [WPF-Repository](https://github.com/dotnet/wpf/issues/6811#issuecomment-1187415545). Daraus folgt kein `MUST KILL`.

Der Kommentar- und Suppressionsumfang umfasste 17 aktuelle Quell- und Projektdateien:

- Unter `src/KairosCapture/` wurden `App.OverlayDiagnostics.cs`, `App.xaml.cs`, `AppDiagnostics.cs` und `KairosCapture.csproj` geprüft.
- Unter `src/KairosCapture/Capture/` wurden `OverlaySelfChecks.cs`, `RegionOverlay.cs`, `RegionOverlay.Diagnostics.cs`, `RegionOverlay.ToolbarDiagnostics.cs`, `ToolbarProbeReference.cs`, `ToolbarProbeRegressionChecks.cs`, `ToolbarProbeSelfChecks.cs` und `ToolbarScreenProbe.cs` geprüft.
- Unter `tests/ToolbarProbeFixture/` wurden `Program.cs`, `CompleteCallbackMeasurement.cs`, `FullReferenceBaseline.cs`, `Round1Reference.cs` und `ToolbarProbeFixture.csproj` geprüft.

Hinzu kamen zehn aktuelle Diagnosehelfer. Das waren die drei Implementierungsrunner einschließlich `verification-environment.ps1`, die vier Cause-fix-r2-Helfer, `analyze-evidence.mjs` aus Review-fix-r1 sowie `compile-fixture.ps1` und `write-manifest.ps1` aus der Origin-Integration.

Ausgelassen wurden generierte Evidenzdateien, gespeicherte Diffs als Reviewgegenstand, `before`- und semantische Snapshotkopien, unveränderte Upstream-Kommentare und historische Baseline-Runner. Handoff, Matrizen und gespeicherte Fix-Diffs dienten nur der Einordnung.

Weitere Korrektheitsbefunde erhebe ich in diesem begrenzten Review nicht. Finding A und die historische Ursache bleiben offen. Es gab keine Builds, Tests, UI- oder Prozessinteraktionen und keine Delegation. Dieser Bericht enthält keine unabhängige Artefaktverifikation und keine Gesamtfreigabe.
