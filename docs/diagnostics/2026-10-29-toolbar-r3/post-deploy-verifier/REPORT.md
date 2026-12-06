# Unabhängige Post-Deployment-Endprüfung

**Gesamtentscheidung ist FAIL unter acceptance-scope-v2.md.** Ein technisches Helferkriterium ist rot. Der Summaryhelfer weist einen gültigen abgeschlossenen manuellen Mark zurück, sobald zusätzlich eine unabhängig abgebrochene letzte Probe ihre historischen Kontexte noch nicht besitzt. Alle übrigen bewerteten technischen Kriterien sind grün. Genau zwei reale Bediengruppen bleiben pending user acceptance. Ein Commit wäre laut Nutzerumfang nach technischer Freigabe vor der realen Abnahme erlaubt. Diese Freigabe ist wegen H1 noch nicht erreicht. Dieser Verifier erstellt selbst keinen Commit.

Der konkrete Befund mit Wiederholungsbefehl steht in [FINDING-H1.md](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/FINDING-H1.md). Jede Prüfzeile mit Befehl, Exit und Beleg steht in [verification-matrix.md](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/verification-matrix.md). Die frühere final-verifier-Matrix bleibt als historischer overall could not run-Nachweis erhalten.

Provider ist codex, Modell gpt-6.1-sol, Effort xhigh. Frischer unabhängiger Verifier, kein Implementierer oder Runner. Alle Arbeiten erfolgten in-thread. Es gab keine Weiterdelegation, Produkt- oder Nutzerhelferfixes, GUI-Eingaben, Toolreparatur, erneutes Deployment, produktiven Neustart, Commit, Push oder PR.

## Technischer Befund und Repro

Der unveränderte ausgelieferte Producer erzeugt in der isolierten offscreen Testhülle einen abgeschlossenen markierten Ambiguous/MixedPixels-Befund mit seq 6, evidence 6 und Ready-Revision 2. Danach startet eine Auswahländerung eine neue automatische Probe. Schließen während WaitingFrames liefert lastProbe seq 9, evidence 8, Unknown/Closed mit zwei null-Phasen. Der Mark bleibt vollständig erhalten. Der Helfer löst sechs gültige Markphasen auf, setzt aber wegen der beiden fehlenden lastProbe-Kontexte global NOT ACCEPTED. [partial-producer-repro.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/partial-producer-repro.json)

Die identische Kontrollfolge ohne spätere Probe besteht. Ein zusätzlicher Datenkontrollfall lässt nur lastProbe weg und besteht ebenfalls. Die Nullable-Phasen im Producer sind hier vertragsgemäß. Der Befund betrifft die Bewertung gültiger Teildaten im Helfer. Er beweist weder einen kaputten Mark noch einen Renderingfehler.

Der direkte Wiederholungsbefehl lautet `& 'C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-toolbar-r3\post-deploy-verifier\Reproduce-PartialSummary.ps1'`. Tatsächlicher Exit ist 1. Er liest die gesicherten rohen Producerzeilen und startet keinen Prozess. Die vollständige unabhängige Helfersuite `& 'C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-toolbar-r3\post-deploy-verifier\Test-Helpers.ps1'` endet ebenfalls mit 1. 120 von 121 Assertions sind grün. Genau H1 ist rot. [helper-independent-results-v2.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/helper-independent-results-v2.json)

Die gültige Teilzeile hat 12712 JSON-Bytes und 12714 gespeicherte Bytes einschließlich CRLF. Ihr SHA256 ist C40893E494C272173ED8912E8D576D8E43942907112D68CA348180D1A7FCE492. Das sind ausdrücklich offscreen Fixturewerte. Die echte R3-HWND-Summarygröße und die echten F12-/Renderwerte bleiben offen.

## Quellen- und Artefaktidentität

Arbeitsverzeichnis ist `C:\Users\Axel_desktop\.t3\projects\kapture`. Branch ist dev. Base und HEAD sind d68d01b4f4de5e5a2f76e8cbd0171350c58927d5. Die Änderungen sind uncommittet. Zwölf versionierte Produktdateien sind geändert, sechs Produktdateien und vier Dokumentations-/Helferdateien sind neu. Der Index bleibt unverändert.

Der vollständige Produktpatch wurde frisch aus Git erzeugt und stimmt bytegleich mit dem vollständig gelesenen 1997-zeiligen Patch überein. SHA256 ist 5B31193449D11816315B1C8A144036B9A020ACA66EC553B91A82712FB66C058B. Alle 18 Produktdateihashes passen zum Manifest. Die tatsächliche Dateimenge unter src und tests ohne bin/obj umfasst 54 Dateien und stimmt mit dem integrierten GREEN-Stand sowie der früheren unabhängigen Prüfung überein. [regenerated-patch.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/regenerated-patch.json); [independent-evidence-audit.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/independent-evidence-audit.json)

Standard ist `C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64`. Release ist `C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-toolbar-r3-release-20261029-final`. Beide enthalten exakt dieselben zwölf Dateien ohne Unterverzeichnisse und stimmen mit staging-manifest.json überein. Direkt aus den PE-Metadaten gelesene MVID ist 23ec07d3-d7e0-4662-bf5c-864f9b78c6ae. Die DLL hat SHA256 1A575E248EF77D060B22BE2B7E6B296A1BA2118734862A2AC15919141B18EABA. [before-identity.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/before-identity.json); [after-identity.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/after-identity.json)

## Deployment, Backups und laufender Prozess

Das bereits erfolgte Deployment wurde ausschließlich lesend geprüft. Die nativen Inventare vor Backup und vor beiden Stopguards enthalten je 852 Fenster und 17 unsichtbare P0-Fenster. Enumeration und Metadaten sind vollständig, die Produktthreads stimmen vor und nach jedem Guard überein. Die unabhängige transitive Owner-/Parentprüfung findet keine weiteren zugeordneten Fenster. Overlay-, Ausgabe- und Speicherdialoge fehlen. [independent-evidence-audit.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/independent-evidence-audit.json)

Der zweite Stopguard endet um 2026-10-29T12:14:31.2859064Z. Der gehaltene P0-Prozesshandle wird um 12:14:31.6785112Z beendet. P0 endet um 12:14:31.8154160Z mit Prozess-Exit -1. Der zugehörige Shellschritt hatte Exit 0. Danach waren null Produktprozesse vorhanden. Das geprüfte Deploy.ps1 und seine Receipts dokumentieren einen einzigen Shellstart ohne Argumente oder Runtime-Sonderpfade.

Die aktuelle einzige Normalinstanz ist weiterhin PID 26460 mit nativer Creationtime 2026-10-29T12:14:37.6170047Z, Parent-PID 21792 und exakt dem Standard-Apphost. CIM zeigt 2026-10-29T12:14:37.6170040Z. Die Differenz von sieben 100-ns-Ticks entspricht der CIM-Mikrosekundenauflösung. P0s alte Identität lebt nicht mehr. Es gab in diesem Prüfzeitraum keinen tatsächlichen Nutzerneustart, der eine neue P1-Nachfolgeidentität verlangt hätte.

Die geladenen Module liegen unter C:\Program Files\dotnet\host\fxr\10.0.12 und shared\Microsoft.NETCore.App\10.0.12 sowie shared\Microsoft.WindowsDesktop.App\10.0.12. Die Module sind hostfxr, hostpolicy, coreclr und wpfgfx_cor3. Die Produkt-DLL wird vom Standardpfad geladen. Normale Modulpfade sind frisch aus P1 gelesen, der ursprüngliche besondere-Umgebung-Ausschluss stammt aus dem geprüften Deploymentbeleg.

Das verwendete vollständige Backup liegt unter artifacts\KairosCapture-win-x64-before-r3-20261029-131428-5827415. Das erste erhaltene Backup liegt unter artifacts\KairosCapture-win-x64-before-r3-20261029-131342-2028816. Beide enthalten exakt die zwölf alten Standarddateien mit den gespeicherten Ausgangshashes. Ihre getrennten Settingsordner tragen jeweils KairosCapture-settings-before-r3 mit demselben Zeitstempel und enthalten den erwarteten settings.json-Hash. Es sind keine Reparse-Punkte vorhanden.

Der erste Deploymentversuch hatte Exit 1 vor Stop oder Start und startAttempts=0. Seine neun Ticks Unterschied zwischen CIM- und nativer P0-Creationtime erklären den sicheren Abbruch. Das vollständige erste Backup-Paar bleibt erhalten. Der korrigierte zweite Deploymentversuch ist der einzige produktive Start.

Die tatsächlichen Settings besitzen weiterhin 784 Bytes und SHA256 66D71E58C392D08A6F109F4E2CC740DB14E7840DA2B3F3B1A06547070AAA4671. OverlayDiagnosticsEnabled ist true, Hotkey ist Strg+Alt+A. Sensible Inhalte wurden nicht ausgegeben. HKCU Run KairosCapture zeigt unverändert auf den Standard-Apphost. Der Startmenüshortcut hat unveränderten SHA256 45AB2E0A3DA39FEEB4CC05A1FF8014F08101DC11C3A65E8CEC64EB84F3E238CB und dasselbe Ziel ohne Argumente. [after-identity.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/after-identity.json)

## Ausgeführte Tests und übernommene Belege

Der Standard-Apphost wurde direkt mit folgendem Befehl ausgeführt. TEMP, TMP und KAIROS_DIAGNOSTIC_LOG_DIRECTORY lagen ausschließlich im neuen erlaubten Verifier-Artefaktordner. [suite-run.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/suite-run.json)

```powershell
& 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64\KairosCapture.exe' '--self-test' 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\post-deploy-verifier-20261029-124224-410644cb4486432e8a076c9ddefe0c94\self-test'
```

Der diagnostische Prozess hatte PID 73260, Start 2026-10-29T12:42:24.8143577Z, Ende 2026-10-29T12:43:42.8299197Z und Exit 0. Alle elf Suites bestehen. capture, editor, overlay, toolbar-probe, openai, shell, settings, hotkey, ocr-result, tray und restart sind passed. Danach blieb allein P1 PID 26460. Dieser kurzlebige diagnostische Prozess zählt nicht als P2 oder Tray-Nachweis.

Das SDK unter C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe meldet 10.0.401. Der vorhandene isolierte Produktbuild und Publish mit null Warnungen und Fehlern werden nach vollständiger Identitätsbindung übernommen. Dasselbe gilt für zweimal vier Prozessfixturefälle, drei getrennte negative Apphost-Gates mit Exits 2, die unabhängig geparsten Evidence-/Kontextdaten und die Retentionsbelege. Die neue Prüfung hat deren tatsächliche Dateien, Gatezeilen, Identitäten und Zeitintervalle gelesen. Keine alte Prüfung wird als neu ausgeführte Liveprüfung ausgegeben. [independent-evidence-audit.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/independent-evidence-audit.json)

Die übernommene unabhängige Retentionsprüfung enthält elf retained Slots, elf Evidence, 22 Kontextkörper, 109 Appends, vier Rotationen und mindestens 27 retained Sitzungen nach der ersten Rotation. Zwei Segmente sind auf je 4194304 Bytes begrenzt. Die damalige Maximalfixture hatte 156014 JSON-Bytes und maximal 156221 gespeicherte Zeilenbytes. Das belegt die synthetische Fixture, keine beliebig großen Monitorinventare und keine tatsächliche R3-HWND-Summarygröße. Der defensive LostReady-Zweig im OCE-Catch bleibt entsprechend dem gelesenen R3-Review ohne neue eigene Regression.

## Unabhängige Helferprüfung

Der echte Neustarthelfer wurde vor dem Nutzerklick ausgeführt. Er liefert erwartungsgemäß Exit 2 und NOT ACCEPTED wegen bestehender Baseline-PID und nicht neuer Startzeit. Zehn unabhängige reine Prozessfälle prüfen Einzelinstanz, PID, Zeitpunkt, beide Pfadbeobachtungen und CIM-Präzision. Sieben zusätzliche top-level API-Mocks prüfen den gültigen späteren Fall und die Ablehnung von falschem DLL-Hash, Settingshash, deaktivierter Diagnose, doppelter Instanz, falschem Pfad und Baseline-PID. Die Mocks sind ausschließlich synthetische Daten. [helper-command-results.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/helper-command-results.json); [actual-restart-before-click.stdout.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/actual-restart-before-click.stdout.json)

Der echte Summaryhelfer lehnt die tatsächlich letzte alte Zeile korrekt ab. Sie gehört Build 74acdb64-0cee-48c5-9037-311c89dda4aa, PID 72288 und Capture 24. Deren 8282 JSON- und 8284 gespeicherte Bytes sind historische Werte. Fehlender Log und fremde Fixturedatei liefern ebenfalls erwarteten Exit 2. [actual-last-log.stdout.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/actual-last-log.stdout.json)

Read-LastSummaryLine verwendet einen ReadAllBytes-Aufruf. Derselbe Bytepuffer liefert letzte physische Zeile, JSON, CRLF-Größe und beide Hashes. Unabhängige Tests prüfen exakte UTF8-Bytes, Offset nach einer vorigen Zeile, tatsächliches CRLF, LF und fehlendes Ende, ungültiges UTF8 und eine kaputte letzte Zeile. Es gibt kein Zurückfallen auf eine frühere gültige Zeile. Mehrbyteige Größe 漢字 🐢 wurde verwendet.

Fünf tatsächliche offscreen WPF-Desktopbreiten von 480, 800, 1024, 1440 und 2400 Pixeln erzeugen 15 gemessene Auswahlfälle. Die tatsächlich gemessenen Toolbargrößen umfassen 456×162, 776×90, 1000×54 und 1020×54. Der Helfer besteht alle Fälle einschließlich Wrap, linkem Clamp, vertikalem Flip und Clamp sowie dem tatsächlich gemessenen Glas-Crop. Selection und Toolbar.Calculated werden aus demselben historischen Kontext gelesen. Absichtlich unbrauchbare nativeAtEnd-, dpiAtEnd- und lastReady-Sentinels beeinflussen die Ausgabe nicht. NativeFailure-Code 5 und NoPresentationSource bleiben unverändert erhalten. [helper-fixtures-v2\measured-layout-results.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/helper-fixtures-v2/measured-layout-results.json)

Die Anleitung hat genau sechs nummerierte Schritte und beide Einzeiler. Sie verlangt F12 bei offenem Overlay und danach das Beenden der Aufnahme. Beide Helfer parsen ohne Fehler und besitzen keine normalen Kommentare. Der erwähnte H1 ist der einzige rote technische Helferfall. [commit-scope-checks.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/commit-scope-checks.json)

## Grenzen und unveränderte Bereiche

Genau zwei Gruppen bleiben pending user acceptance.

1. Echter Tray-Klick auf Neu starten und zugehörige Livebeobachtung. Neue einzelne PID am selben Standardpfad, ein sichtbares Tray-Icon, erhaltene Einstellungen und zugehörige Beobachtungen bleiben offen.

2. Echtes Overlay mit Hotkey, rechtsbündiger Toolbar, Mixed-DPI, Clamps, Flip, Glas-Crop, Ctrl+Shift+F12 am echten HWND, gruppiertem SnapshotRequested und passender Identitäts-/Kontextkette, realen Renderwerten und tatsächlicher R3-Summarygröße. Die ergänzenden Textfeld-/Modifierkontrollen gehören zu diesem Bedienablauf.

Die ursprüngliche Missing-Ursache bleibt offen. Die vorhandenen Änderungen ergänzen die Diagnose und ändern die Toolbarposition. Diese Prüfung behauptet keine Renderingkorrektur. Pending-Werte und offscreen Fixturewerte werden nicht als real bestanden ausgegeben.

Der Nachvergleich enthält alle 17 Felder mit true. Alle 54 Quellen, die 22 beabsichtigten Commitdateien, zwölf Standard- und zwölf Releasedateien, beide Backups, Settings, Autostart, Shortcut, HEAD, Index, stash@{0}, .gitignore und 1933 fremde R3-Evidenzdateien bleiben unverändert. [unchanged.json](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/post-deploy-verifier/unchanged.json)

Die eigene erste Producerhülle erreichte vor einer Ausgabe ein Zeitlimit. Nur ihr eigener Prozess PID 66740 wurde beendet. Der zweite Versuch lieferte beide Producerzeilen, scheiterte danach in der eigenen Reflection-Auswahl der Cancel-Überladung. Der dritte Versuch verwendete eine einfache Application und wählte die Überladung anhand der Parameterzahl. Er endet mit Exit 0 und null Buildwarnungen/-fehlern. Alle drei Versuche bleiben erhalten und zählen nicht als Produktfehler oder zusätzliche Fixrunden.

Der erste eigene historische Gate-Audit verglich einen UTC-Zeitstempel mit lokal interpretierten DateTime.Ticks und meldete fälschlich fail. Nach explizitem ToUniversalTime ist der Audit grün. Der erste JSON-Befund und die erste Skriptfassung bleiben erhalten. Die reine Prozessfixture wurde anschließend ebenfalls mit explizit normalisierter UTC-Baseline erneut geprüft. Die H1-Entscheidung blieb unverändert. Es wurde keine Produkt- oder Nutzerhelferdatei geändert.

## Vollständige 22-Dateiliste mit Hashes und Stat

Die Produktdateien umfassen +1383/-57. Zusammen mit Kurzbericht, Anleitung und zwei Helfern sind es 22 Dateien mit +1694/-57. Erzeugte JSON, Manifeste, Fixtures, Logs, Outputs und die Verifierdateien gehören nicht zu diesen 22 Commitdateien.

| Datei | Zeilen | Bytes | SHA256 |
|---|---:|---:|---|
| src/KairosCapture/App.OverlayDiagnostics.cs | +1 / -1 | 6116 | E661492FDB08FC0CE06ACF1CF32AC5B6CE08B0571D124F8A1740A851B922FCC7 |
| src/KairosCapture/App.xaml.cs | +27 / -13 | 11751 | 74FEF0A51ABF827D5DF4696FB18F8F3B0FA9A4F5011349DA9DA6CCF075709535 |
| src/KairosCapture/AppDiagnostics.cs | +5 / -3 | 50102 | F674BDE1C73DA52B03644B172CF74659613F35DE1EEE3D89599D6A05B7D21458 |
| src/KairosCapture/AppRestart.cs | +98 / -0 | 4476 | 756108240144BD06BB8C81171087C4948F2C1C986B19820FD8573BE72224351B |
| src/KairosCapture/Capture/OverlaySelfChecks.cs | +31 / -1 | 153802 | 76FBA691D1EFB0495B15EC4E345892032F06C1E098B4BD0737076422B57F8DB4 |
| src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs | +3 / -1 | 37334 | 849FE373107FE060A58F1527DE9C246CBEF29D538C2068BDEC52D6BF83254695 |
| src/KairosCapture/Capture/RegionOverlay.ProbeEvidence.cs | +183 / -0 | 13194 | 27224681B4FAF372FE5B81EF135C61287FAEE0A30C177B82CA94E6207A5CE584 |
| src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs | +223 / -19 | 38926 | BF45F4B70DF2FF324D606488B03A8CBB46079119A34BC8F4E07A5E243C09874E |
| src/KairosCapture/Capture/RegionOverlay.cs | +3 / -1 | 44515 | D9968F3EB7135CE02887D9E9E95581432302A9973B8A0F84B310F057D17BC0A4 |
| src/KairosCapture/Capture/ToolbarProbeMaximumChecks.cs | +211 / -0 | 17051 | EDB430E5653DF5E4A2BAB27D5DBFCA511A7531EF3872384C88692C1F6F384378 |
| src/KairosCapture/Capture/ToolbarProbeRegressionChecks.cs | +303 / -3 | 41384 | 69F85EFF274260E361926A7CF6FEE6BD2615A6E832DD5FF7B4E188462E48B409 |
| src/KairosCapture/Capture/ToolbarProbeSelfChecks.cs | +18 / -8 | 22880 | D636644A66A3A209F148776C33F534741EA4139300615F8F700B5262227E3CC5 |
| src/KairosCapture/MainWindow.xaml.cs | +43 / -6 | 21151 | 64F8D971C2811BE4991C9264FDE91C9C5894BF7A4960A0CE71C061BAC2182009 |
| src/KairosCapture/RestartSelfChecks.cs | +117 / -0 | 7263 | 256F6A6C9A94B4B02BA61A19A86B10C5F6DEA932824262EC302DA8E9C6CE2176 |
| src/KairosCapture/TrayMenu.cs | +4 / -1 | 10001 | 0066B9BEEC9EA94E2607D288EC98397AE2DC7D7B8693EA80CBEC4DC25BE4A82F |
| tests/RestartProcessFixture/Program.cs | +99 / -0 | 6040 | 6DF8B615420F453E27E3103DB0AA7484318B2A5F3110CB46AEF4965381146042 |
| tests/RestartProcessFixture/RestartProcessFixture.csproj | +12 / -0 | 408 | 3788C3882B5EA21BA6DFF792C114877A1A36CAA16C2F17A3A793BA69E4A687D7 |
| tests/ToolbarProbeFixture/Program.cs | +2 / -0 | 29737 | 99AED62522F1F9CB3F5C1873DE41BCC04E055B0E1E10336EFFC24A531E706AF7 |
| docs/diagnostics/2026-10-29-toolbar-missing-r3.md | +92 / -0 | 15610 | 1B0BC4CAC1A4F884EB8FEE41547511F28714BA746616CE0B22FAEDBE74C42355 |
| docs/diagnostics/2026-10-29-toolbar-r3/user-acceptance/ANLEITUNG.md | +23 / -0 | 2543 | D05894E8B5A503BAA574678E3E11EDA70D00C97DEA9A5B4BADE70A1F86CFE2A1 |
| docs/diagnostics/2026-10-29-toolbar-r3/user-acceptance/Test-TrayRestart.ps1 | +38 / -0 | 3223 | C1CD2762326575878CEA4FA8C06B3B7E367C94310F71383CFC9CA57C42A0341A |
| docs/diagnostics/2026-10-29-toolbar-r3/user-acceptance/Show-OverlaySession.ps1 | +158 / -0 | 11426 | 9952E19469ABC45B86178732DA97E04389096FC063C86DF26F5C30A2737655DC |


## Vollständige Standard- und Releasedateiliste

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


## Vollständige alte Standarddateien in beiden Backups

Die folgende Dateiliste ist in beiden oben genannten Backupordnern identisch. Je Settingsbackup liegt settings.json separat mit dem oben genannten unveränderten Settingshash. before-identity.json enthält außerdem beide absoluten Backupverzeichnisse und sämtliche Einzelvergleiche.

| Datei | Bytes | SHA256 |
|---|---:|---|
| KairosCapture.deps.json | 5584 | A8969B7229D7AF3F8FBF12C3007DE1287DF4F7C5E04E7E25019BA2C0EA180223 |
| KairosCapture.dll | 915968 | 4C0130D79853FDFEC375E0CFE35383603CA49DFB6CB4F6A1C6AF7DCD5E9D0C18 |
| KairosCapture.exe | 262656 | 345C382DE0C1666A1E3C20DA91B112BBA7202AEE52F95DF526010266B9B92F10 |
| KairosCapture.pdb | 160712 | C6870923641820D027A210D68BA612C5D0E6F840E5AE1737D9F97B4C1978DCED |
| KairosCapture.runtimeconfig.json | 519 | 96BC2946DFF8790400D652EC7F8DE7BB043E954980D59470C112788B68A1FBD3 |
| Microsoft.Bcl.Cryptography.dll | 19248 | 91C6BAB93638C268569A38BC87770A5E3EF9932676F5B7A6D47AEF4208062925 |
| Microsoft.Extensions.DependencyInjection.Abstractions.dll | 64288 | A0106A638FACAE621F870EDA720CB6C980C1D5D49C2F4351134E3FE043B9291B |
| Microsoft.Extensions.Logging.Abstractions.dll | 65184 | 29E6BFAF5CE079AD4D70DC547D966038992A7428DF6E726084EB9010EC837715 |
| Microsoft.IdentityModel.Abstractions.dll | 19264 | 46F14D67DFC1894EB24D80282895526DB25A854AF227EEE2FA06A0383FD09E4C |
| Microsoft.IdentityModel.JsonWebTokens.dll | 174384 | B48515AEAA4A8FADC5FCACB45978C808A4D5BBFFAF74F8894CC57C0769A9FB9E |
| Microsoft.IdentityModel.Logging.dll | 38192 | 90B6FA70F28A3B7711FE95AA30A0C5551F1E6AA28565187AA7B3681194215C84 |
| Microsoft.IdentityModel.Tokens.dll | 416024 | 84409B8C3A52313FE4F4F621FCE39544F42074109E870AC2631E627C8B70210F |


Prove It Works bestimmte den direkten Lauf am ausgelieferten Standard-Apphost, den frischen Prozess-/Hashvergleich und den Repro über den wirklichen Producer. Ausführung in-thread gemäß ausdrücklichem Verifierauftrag auf codex/gpt-6.1-sol mit xhigh. Keine Delegation.

