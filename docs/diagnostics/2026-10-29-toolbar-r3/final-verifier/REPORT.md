# Unabhängige Endprüfung des integrierten R3-Stands

Gesamtergebnis ist **could not run**. Die Offline-Prüfungen sind grün. Die verbindlichen realen Gates sind wegen des fehlenden nativen Windows-Bedienzugangs ungeprüft. Keine Gesamtfreigabe und kein Deployment.

Die Ursache der Missing-Befunde in PID 72288, Captures 19 und 24, bleibt offen. Die geprüften Änderungen erweitern die Diagnose und ändern die Toolbarposition. Sie belegen keine Renderingkorrektur.

Provider codex, Modell gpt-6.1-sol, Effort xhigh, serviceTier default. Die aktuelle T3-Modellkonfiguration wurde lesend abgefragt. Dieser Auftrag lief vollständig in-thread ohne Weiterdelegation. Keine Produktfixes, Commits, Pushes oder PRs.

## Identität des geprüften Stands

Arbeitsverzeichnis ist `C:\Users\Axel_desktop\.t3\projects\kapture`. Branch ist dev, Base und HEAD sind d68d01b4f4de5e5a2f76e8cbd0171350c58927d5. Der integrierte Produktstand ist uncommittet. Zwölf versionierte Dateien sind geändert und sechs Produktdateien neu. Der Index ist unverändert.

Der frisch aus Git erzeugte vollständige Produktpatch ist bytegleich zum kanonischen Patch. SHA256 ist 5B31193449D11816315B1C8A144036B9A020ACA66EC553B91A82712FB66C058B. Alle 18 Dateihashes und Größen stimmen mit patch-manifest.json überein. Alle 54 Quellen stimmen mit dem belegten integrierten GREEN-Stand überein. Der Patch wurde zusätzlich rückwärts auf Anwendbarkeit geprüft.

Der geprüfte Release liegt unter `C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-toolbar-r3-release-20261029-final`. Er enthält exakt zwölf Dateien und keine Unterordner. Insbesondere gibt es dort kein .verification. Alle zwölf Hashes und Größen stimmen mit staging-manifest.json überein. Die DLL hat SHA256 1A575E248EF77D060B22BE2B7E6B296A1BA2118734862A2AC15919141B18EABA und direkt aus PE-Metadaten gelesene MVID 23ec07d3-d7e0-4662-bf5c-864f9b78c6ae.

Vor- und Nachidentität sowie alle Vergleichsergebnisse stehen in before-identity.json, after-identity.json und unchanged.json. Der vollständige Snapshotordner, Settingshash, alle 54 Quellen, alle Release- und Standarddateien, Indexhash, stash@{0}, .gitignore, Autostart, Shortcut und fremde R3-Evidenz bleiben unverändert.

## Ausgeführte Prüfungen

Der vollständige relevante Gesamtdiff wurde in fünf lückenlosen Blöcken gelesen. Die 18 Dateien und alle entfernten Zeilen sind einbezogen. Gelesen wurden außerdem der Kurzbericht, review-decision-r1.md, review-decision-r2.md, review-decision-r3.md, review-sol-r3.md, review-opus-r3.md, retention-decision.md, real-verification-scope.md, ui-deploy-preparation.md und r2-final/REPORT.md.

Der SDK-Aufruf verwendet C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe, Version 10.0.401. Build und Publish sind frisch und isoliert. Der Release-Build meldet null Warnungen und null Fehler. Der unveränderte vorgegebene Release-Apphost wurde danach mit --self-test gestartet. Alle elf Suites bestehen. Der getrennte frische Build ist ein Buildnachweis. Er wird nicht als byteidentische Reproduktion des mit anderen Intermediate-Pfaden erzeugten Releases ausgegeben.

Der historische portable Runner wurde vollständig gelesen, aber nicht unverändert ausgeführt. Er würde bestehendes Staging und fremde Evidence unter fix1 überschreiben. Der eigene verify.ps1 verwendet ausschließlich diesen Evidenzordner und einen neuen Artefaktordner. Seine Prozessaufrufe, PIDs, exakten Argumente, Zeitintervalle und Exits stehen in runs/f2a2effe03a24796adfdad85dec2d19e/commands.json. CLI-Home, NuGet-Pakete und Caches, TEMP, TMP, Build- und Publishausgabe liegen unter `C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42`. KAIROS_DIAGNOSTIC_LOG_DIRECTORY liegt je Prüfung im eigenen Evidenzordner.

Die Prozessfixture läuft zweimal unter einem Parentordner mit Leerzeichen. Beide Läufe erhalten eigene GUID-Unterordner. Je vier Fälle bestehen. Sie prüfen Warten auf Parent-Ende, bereits beendeten Parent, geänderte Creationtime und Timeout. Die Fixture verwendet die aktuelle AppRestart.cs. Sie ersetzt den echten Tray-Klick nicht.

Drei echte negative Release-Apphost-Aufrufe enden mit erwartetem Exit 2. InvalidArguments wurde für eine ungültige PID und für zusätzliche Argumente geprüft. TimedOut wurde gegen den lebenden Prüfprozess mit exakten Creationticks geprüft. Jeder Aufruf hat einen eigenen vorher nicht vorhandenen Logordner und genau eine vollständige Zeile 1. Deren Zeit liegt im jeweiligen erfassten Prozessintervall. Der Timeout meldet 15017 ms bei 15000 ms Limit. Die Kind-PIDs sind 72648, 64760 und 27028. Das Produktlog enthält selbst keine Kind-PID. Die Zuordnung erfolgt deshalb ausdrücklich über den exklusiven Ordner und den aufgezeichneten Prozesslebenszeitraum. Keine Contains-Prüfung und keine fremde Selftestzeile wird akzeptiert.

Der zusätzliche unabhängige Parser prüft am tatsächlichen synthetischen Release-Output elf Result-Slots, elf Evidence und 22 Kontextkörper. Er kontrolliert eindeutige Evidence-IDs, Sequenz, Revision, Kontextreferenzen sowie monotone Frame-, Referenz-, Capture- und Recheckzeiten. Build-MVID und PID der Summary passen zum frischen Release-Selftest PID 43808. Das belegt die Datenverträge im Offline-Artefakt, keine Livepräsentation.

Die neun Offline-Positionsfälle decken drei Auswahlgeometrien bei Breiten 800, 1440 und 2400 ab. Die Tests prüfen Rechtsausrichtung, Clamps, vertikalen Flip und dieselbe Glas-Crop-Position. Die Repeattests prüfen beide Folgeverdikte, nominelle Verzögerung, nur einen Repeat im Sechserbudget, Originalerhalt, Changed bei Hover und Fokus während Capture, geänderte Referenzen, Unavailable, Off, Deadline, Close, Shutdown und verspätete Worker. Der defensive LostReady-Zweig im OCE-Catch bleibt ohne eigene neue Regression, wie im R3-Review vermerkt.

## Gemessene Retention und Grenzen

Die frische synthetische Maximalsummary hat 156014 UTF8-Bytes ohne Zeilenende. Nach Änderung der Capture-ID und tatsächlichem Writer-Append beträgt die größte Zeile einschließlich CRLF 156221 Bytes. Die Größe bleibt unter der Vergleichsgrenze von circa 182361 Bytes. Zwei Summarysegmente mit jeweils 4194304 Bytes ergeben höchstens 8388608 Bytes.

Die externe Prüfung kontrolliert alle 109 protokollierten Appends und vier Rotationen. Die letzten 24 IDs bleiben nach jedem Append vorhanden. Nach der ersten Rotation beträgt der kleinste Bestand 27 Sitzungen. Der über den ganzen Lauf angegebene Mindestwert 24 umfasst den ersten Aufbau bei Capture 24. Nach 24 maximal großen Zeilen bleiben 445000 Bytes pro Segment frei. Die zuletzt tatsächlich geschriebenen Segmente haben 4061725 und 781105 Bytes. Beide enthalten vollständige parsebare Zeilen, deren IDs den letzten Rotationsbeobachtungen entsprechen. Die Segmenthashes stehen in independent-output-checks.json.

Diese Werte stammen aus der synthetisch vollständig gefüllten Maximalfixture. Sie enthält vier synthetische Monitore und 22 projizierte Kontextkörper. Ihre Known-Werte für Rendering, Style, Layered und UsesPerPixelOpacity sind Testdaten. Die reale HWND-Summarygröße und reale Renderwerte konnten nicht gemessen werden. Beliebig größere Visualbäume oder Monitorinventare sind durch diese Messung nicht garantiert.

## Konkreter UI-Blocker und unverändertes Produkt

Die aktuelle CUA-Inventur und der dokumentierte alternative sky.list_windows-Aufruf melden denselben Fehler. Der genaue Text lautet Computer Use native pipe is unavailable: failed to connect native pipe: Das System kann die angegebene Datei nicht finden. (os error 2). CUA meldet zusätzlich The browser access host is unavailable. Toolbelege und geprüfte API-Aufrufe stehen in ui-access.json. Ein Infrastruktur-Retry war bereits vor diesem Auftrag dokumentiert. Es gab keine Schleife, keinen Toolumbau und keine UI-Eingabe.

Ein leerer Appkatalog oder MainWindowHandle 0 beweist Overlay-Off nicht. Es wurden weder unbekannte Fensterobjekte konstruiert noch Shell-UIAutomation, SendInput, SendMessage oder Tray-Callbacks als Ersatz eingesetzt. Die Native-Fixture wurde nur gebaut. Kein Fixtureaufruf wird als echte UI-Abnahme gezählt.

P0 bleibt genau PID 33224 mit Start 2026-10-28T21:10:52.701474Z, Parent explorer.exe PID 13928 und unverändertem Standardpfad artifacts\KairosCapture-win-x64\KairosCapture.exe. Autostart HKCU Run KairosCapture und die Startmenü-Verknüpfung zeigen weiter dorthin. Der konkrete frühere Shellstartweg bleibt offen. Settingshash bleibt 66D71E58C392D08A6F109F4E2CC740DB14E7840DA2B3F3B1A06547070AAA4671, OverlayDiagnosticsEnabled=true und Hotkey Strg+Alt+A. Sensible Settingsinhalte wurden nicht ausgegeben.

Overlay-Off ist nicht positiv belegt. Daher wurde der Produktprozess nicht beendet und der Standardordner nicht ausgetauscht. Es gibt kein vorgetäuschtes Backup, Deployment, P1 oder P2. Die unveränderte Standarddateiliste vor und nach dem Lauf ist erhalten.

Offen bleiben der echte Tray-Klick und sein PID-/Pfad-/Parent-Ende-Nachweis, das einzelne Tray-Icon, der echte Hotkey, die sichtbare rechtsbündige Toolbar samt Mixed-DPI-Randfällen und Glas-Crop, Strg+Umschalt+F12 am echten RegionOverlay-HWND mit genau einem gruppierten SnapshotRequested und passenden Result-/Evidence-/Kontextidentitäten sowie die echten Renderwerte und UTF8-Summarybytes. Textfeld und falsche Modifier bleiben als ergänzende Livekontrollen ebenfalls ungeprüft.

Der RestartFailed-Event und die produktive ShowBalloonTip-Verkabelung sind geprüft. Ein sichtbarer Fehler-Balloon wurde nicht beobachtet. Es wurde kein riskanter Livefehler erzeugt. OutputPending ist nach real-verification-scope.md kein zusätzliches Pflichtgate. Synchroner Dispatcher und besitzender Dateidialog begrenzen eine gleichzeitig am Overlay verarbeitete Taste. Die Offscreen-Keyadaptertests werden nicht als realer HWND-Tastendruck ausgegeben.

Die kleinste zunächst notwendige menschliche Aktion ist, den nativen Windows-Computer-Use-Zugang für diese Sitzung wiederherzustellen. Ein manueller Tray-Rechtsklick allein behebt die fehlende Pipe nicht. Wenn die Pipe wieder erreichbar ist und weiterhin kein Taskleistenfenster angeboten wird, ist einmalig ein manueller Rechtsklick auf das echte Kairos-Tray-Icon der nächste kleine Schritt. Anschließend kann nur anhand eines tatsächlich zurückgegebenen Menüfensters weitergeprüft werden. Keine laufende Auswahl blind schließen und den Prozess nicht vorsorglich beenden.

## Prüfhilfenkorrektur

Der erste Nachvergleich von identity.ps1 endete mit Exit 1 ausschließlich bei runtime. ConvertFrom-Json wandelte den UTC-String zu System.DateTime um. Der Vergleich einer rückserialisierten Zeit mit dem unveränderten String meldete dadurch eine Abweichung. before-identity.json und after-identity-attempt1.json enthalten dieselbe tatsächliche Prozessidentität. Die eigene Prüfhilfe verwendet jetzt DateKind String. Der frische Nachvergleich endet mit Exit 0 und allen 17 Feldern true. Der erste Fehlvergleich bleibt in unchanged-attempt1.json erhalten. Keine Produktänderung war dafür nötig.

## Vollständige Produktdateiliste und Diffstat

Der vollständige Patch umfasst 18 Dateien mit 1383 hinzugefügten und 57 entfernten Zeilen. Die menschenlesbare Original-Diffstat steht zusätzlich in product-diffstat.txt.

| Datei | Zeilen | Bytes | SHA256 |
|---|---:|---:|---|
| src/KairosCapture/App.OverlayDiagnostics.cs | +1 / -1 | 6116 | E661492FDB08FC0CE06ACF1CF32AC5B6CE08B0571D124F8A1740A851B922FCC7 |
| src/KairosCapture/App.xaml.cs | +27 / -13 | 11751 | 74FEF0A51ABF827D5DF4696FB18F8F3B0FA9A4F5011349DA9DA6CCF075709535 |
| src/KairosCapture/AppDiagnostics.cs | +5 / -3 | 50102 | F674BDE1C73DA52B03644B172CF74659613F35DE1EEE3D89599D6A05B7D21458 |
| src/KairosCapture/Capture/OverlaySelfChecks.cs | +31 / -1 | 153802 | 76FBA691D1EFB0495B15EC4E345892032F06C1E098B4BD0737076422B57F8DB4 |
| src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs | +3 / -1 | 37334 | 849FE373107FE060A58F1527DE9C246CBEF29D538C2068BDEC52D6BF83254695 |
| src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs | +223 / -19 | 38926 | BF45F4B70DF2FF324D606488B03A8CBB46079119A34BC8F4E07A5E243C09874E |
| src/KairosCapture/Capture/RegionOverlay.cs | +3 / -1 | 44515 | D9968F3EB7135CE02887D9E9E95581432302A9973B8A0F84B310F057D17BC0A4 |
| src/KairosCapture/Capture/ToolbarProbeRegressionChecks.cs | +303 / -3 | 41384 | 69F85EFF274260E361926A7CF6FEE6BD2615A6E832DD5FF7B4E188462E48B409 |
| src/KairosCapture/Capture/ToolbarProbeSelfChecks.cs | +18 / -8 | 22880 | D636644A66A3A209F148776C33F534741EA4139300615F8F700B5262227E3CC5 |
| src/KairosCapture/MainWindow.xaml.cs | +43 / -6 | 21151 | 64F8D971C2811BE4991C9264FDE91C9C5894BF7A4960A0CE71C061BAC2182009 |
| src/KairosCapture/TrayMenu.cs | +4 / -1 | 10001 | 0066B9BEEC9EA94E2607D288EC98397AE2DC7D7B8693EA80CBEC4DC25BE4A82F |
| tests/ToolbarProbeFixture/Program.cs | +2 / -0 | 29737 | 99AED62522F1F9CB3F5C1873DE41BCC04E055B0E1E10336EFFC24A531E706AF7 |
| src/KairosCapture/AppRestart.cs | +98 / -0 | 4476 | 756108240144BD06BB8C81171087C4948F2C1C986B19820FD8573BE72224351B |
| src/KairosCapture/Capture/RegionOverlay.ProbeEvidence.cs | +183 / -0 | 13194 | 27224681B4FAF372FE5B81EF135C61287FAEE0A30C177B82CA94E6207A5CE584 |
| src/KairosCapture/Capture/ToolbarProbeMaximumChecks.cs | +211 / -0 | 17051 | EDB430E5653DF5E4A2BAB27D5DBFCA511A7531EF3872384C88692C1F6F384378 |
| src/KairosCapture/RestartSelfChecks.cs | +117 / -0 | 7263 | 256F6A6C9A94B4B02BA61A19A86B10C5F6DEA932824262EC302DA8E9C6CE2176 |
| tests/RestartProcessFixture/Program.cs | +99 / -0 | 6040 | 6DF8B615420F453E27E3103DB0AA7484318B2A5F3110CB46AEF4965381146042 |
| tests/RestartProcessFixture/RestartProcessFixture.csproj | +12 / -0 | 408 | 3788C3882B5EA21BA6DFF792C114877A1A36CAA16C2F17A3A793BA69E4A687D7 |

## Vollständige Releasedateiliste

| Datei | Bytes | SHA256 |
|---|---:|---|
| KairosCapture.deps.json | 5584 | A8969B7229D7AF3F8FBF12C3007DE1287DF4F7C5E04E7E25019BA2C0EA180223 |
| KairosCapture.dll | 1148928 | 1A575E248EF77D060B22BE2B7E6B296A1BA2118734862A2AC15919141B18EABA |
| KairosCapture.exe | 262656 | E8D63C8B56BEBA1FFF2F8E0CFD17B20DF17B52398CD45F2D08A56D995E5CC94B |
| KairosCapture.pdb | 205012 | C901E0FE0F3ED2506C619A706129771691E3F23F5A1C57D52B8EAF9D31026C93 |
| KairosCapture.runtimeconfig.json | 519 | 96BC2946DFF8790400D652EC7F8DE7BB043E954980D59470C112788B68A1FBD3 |
| Microsoft.Bcl.Cryptography.dll | 19248 | 91C6BAB93638C268569A38BC87770A5E3EF9932676F5B7A6D47AEF4208062925 |
| Microsoft.Extensions.DependencyInjection.Abstractions.dll | 64288 | A0106A638FACAE621F870EDA720CB6C980C1D5D49C2F4351134E3FE043B9291B |
| Microsoft.Extensions.Logging.Abstractions.dll | 65184 | 29E6BFAF5CE079AD4D70DC547D966038992A7428DF6E726084EB9010EC837715 |
| Microsoft.IdentityModel.Abstractions.dll | 19264 | 46F14D67DFC1894EB24D80282895526DB25A854AF227EEE2FA06A0383FD09E4C |
| Microsoft.IdentityModel.JsonWebTokens.dll | 174384 | B48515AEAA4A8FADC5FCACB45978C808A4D5BBFFAF74F8894CC57C0769A9FB9E |
| Microsoft.IdentityModel.Logging.dll | 38192 | 90B6FA70F28A3B7711FE95AA30A0C5551F1E6AA28565187AA7B3681194215C84 |
| Microsoft.IdentityModel.Tokens.dll | 416024 | 84409B8C3A52313FE4F4F621FCE39544F42074109E870AC2631E627C8B70210F |

## Tatsächliche Produkt- und SDK-Befehle

Alle Befehle liefen mit dem integrierten Repository als WorkingDirectory. Die vollständige Umgebung steht in environment.json. Absolute Argumente, Prozesszeiten und stdout/stderr-Pfade stehen zusätzlich in commands.json.

### sdk-version

PID 69388, Exit 0, Timeout False.

```powershell
& 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe' '--version'
```

### build

PID 47028, Exit 0, Timeout False.

```powershell
& 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe' 'build' 'C:\Users\Axel_desktop\.t3\projects\kapture\src\KairosCapture\KairosCapture.csproj' '-c' 'Release' '-r' 'win-x64' '--self-contained' 'false' '--nologo' '-p:BaseIntermediateOutputPath=C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\obj\' '-p:MSBuildProjectExtensionsPath=C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\obj\' '-p:OutputPath=C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\bin\' '-p:UseSharedCompilation=false' '-nodeReuse:false' '-bl:C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-toolbar-r3\final-verifier\runs\f2a2effe03a24796adfdad85dec2d19e\build.binlog'
```

### publish

PID 36972, Exit 0, Timeout False.

```powershell
& 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe' 'publish' 'C:\Users\Axel_desktop\.t3\projects\kapture\src\KairosCapture\KairosCapture.csproj' '--no-build' '--no-restore' '-o' 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\publish' '-c' 'Release' '-r' 'win-x64' '--self-contained' 'false' '--nologo' '-p:BaseIntermediateOutputPath=C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\obj\' '-p:MSBuildProjectExtensionsPath=C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\obj\' '-p:OutputPath=C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\bin\' '-p:UseSharedCompilation=false' '-nodeReuse:false'
```

### release-self-test

PID 43808, Exit 0, Timeout False.

```powershell
& 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-toolbar-r3-release-20261029-final\KairosCapture.exe' '--self-test' 'C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-toolbar-r3\final-verifier\runs\f2a2effe03a24796adfdad85dec2d19e\self-test'
```

### process-fixture-publish

PID 64984, Exit 0, Timeout False.

```powershell
& 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe' 'publish' 'C:\Users\Axel_desktop\.t3\projects\kapture\tests\RestartProcessFixture\RestartProcessFixture.csproj' '-c' 'Release' '-r' 'win-x64' '--self-contained' 'false' '-o' 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\fixture with spaces' '-p:BaseIntermediateOutputPath=C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\process-obj\' '-p:MSBuildProjectExtensionsPath=C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\process-obj\' '-p:OutputPath=C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\process-bin\' '-p:UseSharedCompilation=false' '-nodeReuse:false'
```

### process-cases-1

PID 15452, Exit 0, Timeout False.

```powershell
& 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\fixture with spaces\KairosCapture.exe' 'C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-toolbar-r3\final-verifier\runs\f2a2effe03a24796adfdad85dec2d19e\process cases with spaces'
```

### process-cases-2

PID 7844, Exit 0, Timeout False.

```powershell
& 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\fixture with spaces\KairosCapture.exe' 'C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-toolbar-r3\final-verifier\runs\f2a2effe03a24796adfdad85dec2d19e\process cases with spaces'
```

### native-fixture-build

PID 42356, Exit 0, Timeout False.

```powershell
& 'C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe' 'build' 'C:\Users\Axel_desktop\.t3\projects\kapture\tests\ToolbarProbeFixture\ToolbarProbeFixture.csproj' '-c' 'Release' '-r' 'win-x64' '--self-contained' 'false' '-p:KairosAssembly=C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-toolbar-r3-release-20261029-final\KairosCapture.dll' '-p:BaseIntermediateOutputPath=C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\native-obj\' '-p:MSBuildProjectExtensionsPath=C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\native-obj\' '-p:OutputPath=C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\toolbar-r3-final-verifier-20261029-7cfa22754661405f8549ff270e2e4b42\native-bin\' '-p:UseSharedCompilation=false' '-nodeReuse:false'
```

### apphost-invalid-private

PID 72648, Exit 2, Timeout False.

```powershell
& 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-toolbar-r3-release-20261029-final\KairosCapture.exe' '--restart-parent' 'invalid' '1'
```

### apphost-invalid-extra

PID 64760, Exit 2, Timeout False.

```powershell
& 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-toolbar-r3-release-20261029-final\KairosCapture.exe' '--restart-parent' '1' '1' '--settings'
```

### apphost-parent-timeout

PID 27028, Exit 2, Timeout False.

```powershell
& 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-toolbar-r3-release-20261029-final\KairosCapture.exe' '--restart-parent' '39716' '639288710488282557'
```

## Prüfdateien

verification-matrix.md enthält jedes Gate mit Befehl, Exit und Belegpfad. generated-files.json enthält die vollständige Liste mit Größen und SHA256 aller eigenen Evidenz- und Artefaktdateien zum Abschluss. source-read-manifest.json hält die gelesenen Primärbelege und ihre Hashes fest.

Prove It Works bestimmte die Verwendung des unveränderten Release-Apphosts und die Trennung von Offlinebelegen und echter UI. Dispatch-Ledger. Endverifikation in-thread auf codex/gpt-6.1-sol mit xhigh und serviceTier default gemäß ausdrücklichem Auftrag. Keine Delegation.

