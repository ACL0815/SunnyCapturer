Baseline vor Änderungen am Commit `d68d01b4f4de5e5a2f76e8cbd0171350c58927d5`.

Der Releasebuild besteht mit Exitcode 0, null Warnungen und null Fehlern. Alle zehn registrierten Offline-Selbsttest-Suiten bestehen. Diese Ausführung ist die Baseline und keine Endverifikation nach Änderungen.

Der isolierte Worktree ist `C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-c0ea95b4`. Sämtliche erzeugten Dateien liegen unter `docs/diagnostics/2026-10-29-toolbar-r3-baseline/`. Es gab keine Weiterdelegation und keinen Commit.

Der Runner begann am 29.10.2026 um 00:36:29 und endete um 00:37:56, jeweils Europe/Berlin mit UTC+01:00. Die unveränderten Prozessaufzeichnungen stehen in [baseline-run.json](baseline-run.json).

Die Voraussetzungen stammen aus `global.json`, `scripts/build.ps1`, dem Produktprojekt und dem vorhandenen isolierten Verifikationsrunner. `global.json` verlangt SDK `10.0.401`, `rollForward=latestPatch` und `allowPrerelease=false`. Das Ziel ist `net10.0-windows` mit WPF und Windows Forms, RID `win-x64`, frameworkabhängig. Die private Installation unter `C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe` meldet SDK `10.0.401`, MSBuild `18.9.11+e34a38d2a` und `Microsoft.WindowsDesktop.App 10.0.12` für x64. Es wurde kein SDK installiert. [sdk-info.stdout.log](sdk-info.stdout.log) enthält die tatsächlich gelesenen SDK- und Runtimeinformationen.

Das Produktprojekt unterdrückt bereits `WFO0003`. Die Baseline verwendet diese vorhandene Projektkonfiguration. Der Aufruf fügt keine weitere Warnungsunterdrückung hinzu. [build.stdout.log](build.stdout.log) enthält `0 Warnung(en)` und `0 Fehler`. [build.stderr.log](build.stderr.log) ist leer.

Der ausgeführte Einstiegspunkt war das vorhandene Script mit einem abweichenden Ausgabeordner. Das Arbeitsverzeichnis war der oben genannte Worktree.

```powershell
& 'C:\Program Files\PowerShell\7\pwsh.exe' -NoProfile -File '.\docs\diagnostics\2026-10-22-toolbar-implementation\run-verification.ps1' -DotnetPath 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe' -ExpectedHead 'd68d01b4f4de5e5a2f76e8cbd0171350c58927d5' -OutputDirectory 'C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-c0ea95b4\docs\diagnostics\2026-10-29-toolbar-r3-baseline'
```

Der Einstiegspunkt beendet sich mit Exitcode 0. [runner.stdout.log](runner.stdout.log), [runner.stderr.log](runner.stderr.log) und [runner.exitcode.txt](runner.exitcode.txt) halten das Ergebnis fest.

Die folgenden Befehle zeigen die exakten ausführbaren Dateien und Argumente der drei Kindprozesse. Der Runner startet sie mit `ProcessStartInfo.ArgumentList` und `UseShellExecute=false`. Er wartet jeweils auf das Prozessende und liest den tatsächlichen Exitcode. Die Argumentarrays, Prozess-IDs, Startzeiten, Endzeiten und vollständige Umgebung stehen in [baseline-run.json](baseline-run.json).

```powershell
& 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe' --info

& 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe' build 'C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-c0ea95b4\src\KairosCapture\KairosCapture.csproj' -c Release -r win-x64 --self-contained false --nologo '-p:BaseIntermediateOutputPath=C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-c0ea95b4\docs\diagnostics\2026-10-29-toolbar-r3-baseline\obj\' '-p:MSBuildProjectExtensionsPath=C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-c0ea95b4\docs\diagnostics\2026-10-29-toolbar-r3-baseline\obj\' '-p:OutputPath=C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-c0ea95b4\docs\diagnostics\2026-10-29-toolbar-r3-baseline\bin\' -p:UseSharedCompilation=false -nodeReuse:false '-bl:C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-c0ea95b4\docs\diagnostics\2026-10-29-toolbar-r3-baseline\build.binlog'

& 'C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-c0ea95b4\docs\diagnostics\2026-10-29-toolbar-r3-baseline\bin\KairosCapture.exe' --self-test 'C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-c0ea95b4\docs\diagnostics\2026-10-29-toolbar-r3-baseline\self-test'
```

Alle drei Kindprozesse melden Exitcode 0. Der Self-Test-Prozess mit PID `40384` ist beendet. Die zehn registrierten Suiten erscheinen vollständig in [suite-inventory.txt](suite-inventory.txt) und [self-test/self-test.json](self-test/self-test.json).

- `capture` besteht mit leerer Fehlerliste.
- `editor` besteht mit leerer Fehlerliste.
- `overlay` besteht mit leerer Fehlerliste.
- `toolbar-probe` besteht mit leerer Fehlerliste. Diese Suite ruft auch `ToolbarProbeRegressionChecks.Run()` auf.
- `openai` besteht mit leerer Fehlerliste.
- `shell` besteht mit leerer Fehlerliste.
- `settings` besteht mit leerer Fehlerliste.
- `hotkey` besteht mit leerer Fehlerliste.
- `ocr-result` besteht mit leerer Fehlerliste.
- `tray` besteht mit leerer Fehlerliste.

Der JSON-Bericht meldet `passed=true`, `exitCode=0` und zehn Suiten. [self-test.stderr.log](self-test.stderr.log) ist leer. [self-test.stdout.log](self-test.stdout.log) enthält die Toolbar-Layoutausgabe, die Summary-Länge und den bestandenen asynchronen Konstruktorcheck. Diese Ausgaben werden hier nicht als Performancemessung bewertet.

Die isolierte [diagnostic-logs/application.log](diagnostic-logs/application.log) enthält Meldungen aus den absichtlich negativen Shell-Testfällen. Die Fälle prüfen unlesbare synthetische Zugangsdaten, einen belegten Session-Lock und den Abbruch des injizierten Browser-Callbacks. Die Logeinträge nennen `CredentialsUnreadable`, `SessionBusy` und `System.InvalidOperationException` am Callback. Das sind keine Compilerwarnungen und keine fehlgeschlagenen Suiten. Die entsprechenden Tests stehen in `AppDiagnostics.CheckOpenAiReset`, `CheckOpenAiRecoveredReset`, `CheckOpenAiStoreStatus` und `CheckOpenAiStartupRetry`.

Der Runner setzt `DOTNET_CLI_HOME`, alle NuGet-Cachepfade, `TEMP`, `TMP`, `DOTNET_BUNDLE_EXTRACT_BASE_DIR` und `KAIROS_DIAGNOSTIC_LOG_DIRECTORY` prozesslokal auf Unterordner dieses Baselineverzeichnisses. Die Settings-Suite verwendet einen expliziten temporären Dateipfad. Die diagnostischen Fenster verwenden neue Settingsobjekte und isolierte Services. Der Diagnosezweig startet vor normalem Tray-, Hotkey- und Autostart-Setup.

[safety-before.json](safety-before.json) und [safety-after.json](safety-after.json) dokumentieren die Grenzen des Laufs. Die persönliche `settings.json` hat davor und danach SHA256 `66D71E58C392D08A6F109F4E2CC740DB14E7840DA2B3F3B1A06547070AAA4671`. Die produktive Parent-Instanz bleibt PID `33224` mit derselben Startzeit und demselben EXE-Pfad. Es wurde kein produktiver Prozess beendet oder gesteuert. Es gab keinen Publish- oder Deploy-Aufruf.

Der Runner meldet `sourceFilesUnchanged=true`. Der abschließende Vergleich `git diff --name-only HEAD` ist leer. Der einzige unversionierte Pfad ist dieses Baselineverzeichnis. Der ursprüngliche Worktree war vor dem Anlegen der Evidenz sauber.

Die zentralen Artefakte haben folgende SHA256-Hashes. [SHA256SUMS.txt](SHA256SUMS.txt) enthält außerdem die Hashes aller Ergebnisdateien und der Dateien im Buildverzeichnis, ohne Cache- und Tempverzeichnisse.

- `bin/KairosCapture.exe` hat `E8D63C8B56BEBA1FFF2F8E0CFD17B20DF17B52398CD45F2D08A56D995E5CC94B`.
- `bin/KairosCapture.dll` hat `F6C5B97E988FCEBF6A41B0E10170C7157F8F1E8AD2102FFC4258EE64C58F0733`.
- `self-test/self-test.json` hat `A09C894DE11844736941B93AC27604CA0B3C8D2BDEEAE60531929EAC2AE420AB`.
- `build.binlog` hat `05D57B3DD84822CE82F2309F6342EF343AEA44F8A8FBC3B4B4D96AE9382FC575`.

Die Baseline deckt die vorhandenen Offline-Selbsttests ab. Sie belegt keine reale Desktopaufnahme, keine Änderung der Zwischenablage, keinen echten Browserlogin und keine Live-OCR-Anfrage. Mixed-DPI-Hardware, native Benutzerinteraktion und der ursprüngliche Toolbarfehler sind damit nicht abgenommen. Die sichtbare native `ToolbarProbeFixture` ist keine weitere Offline-Suite und wurde nicht gestartet. Die Renderkommandos sind Vorschauausgaben und wurden für diesen Baselineauftrag nicht zusätzlich ausgeführt.

`Prove It Works` bestimmte die Prüfung der frisch erzeugten EXE über den echten Prozess-Exitcode und den JSON-Bericht. `Sequence Work into Verifiable Units` bestimmte die Reihenfolge SDK-Prüfung, Releasebuild, Offline-Selbsttests und abschließender Integritätsvergleich. Die vorhandenen Runner wurden unverändert wiederverwendet. Sämtliche Arbeit erfolgte in diesem Worker, ohne Weiterdelegation.
