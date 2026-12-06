# Origin-Integration des Toolbar-Diagnosestands

Die Integration ist auf `dev` abgeschlossen. Copy und Check aus `origin/dev` bleiben zusammen mit dem lokalen Cause-fix-r2 erhalten. Der isolierte Release-Build, alle zehn Self-Test-Suiten und die Fixture-Kompilierung bestehen. Dieser Worker hat keine unabhängige Review oder Verifikation durchgeführt.

Der Auftrag endet bei dieser Integration. Finding A bleibt OPEN. Die zwei verbrauchten Review-Fix-Runden bleiben verbraucht. Die weitere Sol-max-Diagnose gehört dem Lead. Es gibt keine neue Performancekorrektur und keine neue Laufzeitmessung der nativen Fixture.

## Quellen und Identität

Das einzige beschriebene Checkout ist `C:/Users/Axel_desktop/.t3/projects/kapture`. Vor dem Eingriff stimmten alle 28 Dateien mit [Cause-fix-r2-Integration](../2026-10-22-toolbar-causal-fix-r2-integration.json) überein.

- Branch bleibt `dev`.
- Alter HEAD und Merge-base sind `4a888a07fd5bd7ab8cbe9e8f0529ae6e39ea7750`.
- Neuer HEAD und unverändertes lokales `origin/dev` sind `b44a54a279f267f6e4c2305e6cae462c992f0665`.
- Das bestehende Tracking `origin/master` bleibt erhalten.
- Der erhaltene Stash ist `2c16f5ca77ef12b9885f217b525eb44a0face0a9`, bei Abschluss `stash@{0}`.
- Sein Index-Tree entspricht dem ursprünglichen Index-Tree `cdaef08c6437538a9168a7035f5934970a3670ad`.
- [pre-index.bin](pre-index.bin) bewahrt den ursprünglichen Index zusätzlich als Datei auf.

[pre-state.json](pre-state.json) enthält den anfänglichen Status, die Indexeinträge, Trees und Inhaltsidentitäten. Git hat 22 Unicode-Pfade zunächst quotiert ausgegeben. [unicode-path-supplement.json](unicode-path-supplement.json) ergänzt deren Identitäten nach dem Apply. Diese unveränderten getrackten Dateien haben zwischen beiden Git-Refs keinen Diff. Das Manifest kennzeichnet diese nachträgliche Ergänzung.

Die Erhaltungsprüfung deckt insgesamt 827 ursprüngliche Pfade ab. Davon stehen 805 Inhaltsidentitäten unmittelbar im Pre-Snapshot und 22 in der gekennzeichneten Unicode-Ergänzung. Genau neun ursprüngliche Dateien unterscheiden sich inhaltlich durch die autorisierte Integration und Anpassung. Alle anderen ursprünglichen Dateien bleiben bytegleich. Von den 28 Cause-fix-r2-Dateien bleiben 23 bytegleich. Die übrigen fünf sind die beiden zusammengeführten Dateien, beide angepassten Tests und die erforderliche Projektdatei. Alle 17 historischen Evidenzdateien des vorherigen Integrationsrecords stimmen weiterhin mit dessen SHA-256-Werten überein.

## Integration und Erhaltung

`git stash push --include-untracked`, `git merge --ff-only origin/dev` und `git stash apply` gaben jeweils Exitcode 0 zurück. Der Stash wurde ohne `--index` angewendet. `pop`, `drop`, Reset, Clean, Discard, Fetch, Push und Commit wurden nicht ausgeführt. Direkt nach der Sicherung war das Checkout sauber. Der ursprüngliche Index bleibt im zweiten Stash-Elterncommit erhalten. Die ursprüngliche Staging-Aufteilung wurde durch Apply verändert. [integration-manifest.json](integration-manifest.json) enthält jeden Unterschied der Indexeinträge.

Der erste Stash-Apply war konfliktfrei. Git änderte dabei Zeilenenden durch `core.autocrlf`. [stash-byte-preservation.json](stash-byte-preservation.json) dokumentiert 46 Wiederherstellungen auf die ursprüngliche SHA-256. [exact-byte-recovery.json](exact-byte-recovery.json) dokumentiert weitere Wiederherstellungen. Die beiden parent-eigenen TSV-Dateien haben wieder exakt ihre ursprünglichen Bytes, einschließlich ihrer gemischten Zeilenenden. Inhaltliche Einträge wurden nicht geändert.

Bei der Byte-Rekonstruktion wurden vorübergehend auch alte Fassungen von Upstream-Dateien übernommen. Ein anschließender atomarer Patch-Versuch scheiterte an der lokal geänderten `RegionOverlay.cs`, ohne Dateien teilweise anzuwenden. Vier nicht überlappende Upstream-Dateien wurden danach per Git-Diff und Git-Apply erneut integriert. Die beiden zusammengesetzten Dateien wurden mit `git merge-file` aus Stash, altem HEAD und `origin/dev` erneut gebildet. Beide Operationen waren konfliktfrei. [semantic-merge](semantic-merge) enthält Base, Local, Incoming und Resultat mit ihren im Manifest verzeichneten Identitäten.

Die fünf ausschließlich von Upstream betroffenen Dateien entsprechen dem neuen HEAD. `RegionOverlay.cs` enthält zusätzlich weiterhin die Diagnoseinitialisierung, den gemeinsamen Effektbesitzer `_toolbarSurface`, Close-Intent und Summary-Lifecycle. `OverlaySelfChecks.cs` enthält die Upstream-Copy-Tests und den lokalen `ToolbarProbe`-Zeilentyp. Die Diagnoseberechnung in `ToolbarProbeReference.cs` und `RegionOverlay.ToolbarDiagnostics.cs` bleibt bytegleich zu Cause-fix-r2.

Die neuen lokalen Anpassungen betreffen drei Dateien. `ToolbarProbeRegressionChecks.cs` prüft die echten Aktionsbuttons einschließlich Trenner und die gemessene `lastReady`-Geometrie im bestehenden Summary-Schema. `tests/ToolbarProbeFixture/Program.cs` prüft dieselben echten Buttons bei den bereits dynamischen Referenzlayouts. `KairosCapture.csproj` schließt reguläres `bin` und `obj` auch bei externen Build-Ausgaben aus.

## Belege

Der erste isolierte Build gab Exitcode 1 mit 34 Fehlern für doppelte generierte Definitionen zurück. Der externe `BaseIntermediateOutputPath` hatte die bestehenden regulären `obj`-Dateien wieder in die SDK-Dateiliste aufgenommen. [verification/attempt-01](verification/attempt-01) erhält Logs, Binlog, Befehl und Manifest des Fehlversuchs. Dieser Versuch führte keine Self-Tests aus.

Nach dem expliziten Ausschluss enthält die ausgewertete Compile-Liste 35 Quelldateien und keine Dateien aus regulärem `bin` oder `obj`. [compile-item-check.json](compile-item-check.json) dokumentiert die Prüfung. Der zweite Build gab Exitcode 0 mit null Warnungen und null Fehlern zurück. Danach bestanden capture, editor, overlay, toolbar-probe, openai, shell, settings, hotkey, ocr-result und tray. [verification/baseline-run.json](verification/baseline-run.json) und [self-test.json](verification/self-test/self-test.json) enthalten die exakten Befehle und Ergebnisse.

Die neue Offscreen-Prüfung protokolliert für ihr konkretes 1024-mal-768-Szenario eine Toolbar mit Breite 1000 und Höhe 54. Diese Werte stammen aus `ActualWidth` und `ActualHeight`. Sie sind keine festen Sollwerte im Test. Die Reihenfolge lautet Ocr, Trenner, Close, Pin, Save, Copy, Check. Die Upstream-Prüfung der Bedienbarkeit bei Breiten 800, 1024 und 1440 bleibt aktiv und besteht innerhalb der Overlay-Suite.

Die historische Geometrie `1020x54` gehört ausschließlich zum alten aufgezeichneten Vorfall. Sie ist keine aktuelle Fixture-Invariante. Die nativen Fixture-Layouts und ihre Bildparität wurden in diesem Auftrag nicht ausgeführt. Die Fixture verwendet weiterhin die tatsächlichen Buttons sowie die jeweils gemessenen Rechtecke. Ihre neuen Aktionsprüfungen sind kompiliert, aber nicht durch einen nativen Fixture-Lauf verifiziert.

Die Fixture-Kompilierung gab Exitcode 0 mit null Warnungen und null Fehlern zurück. [fixture-compile.json](fixture-compile.json) enthält den exakten `dotnet build`-Aufruf mit `KairosAssembly`, separatem `bin`, separatem `obj` und Binlog. Die kopierte Produkt-DLL in der Fixture ist bytegleich zum gerade gebauten Produkt.

- Produkt-DLL SHA-256 ist `F8C901C4A299504A6E5CD90A9C7AF3F66231D049ED0A7DF68E61E5C34D0595A1`.
- Fixture-DLL SHA-256 ist `8F2BD01A2A4E74C0358359765A336D1627CB2354DCD14A1BFA17D1562C9535B9`.
- SDK ist `C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe`, Version `10.0.401`.

Der explizite Verifikationsaufruf war dieser Befehl aus dem Hauptcheckout.

```powershell
pwsh -NoProfile -File docs/diagnostics/2026-10-22-toolbar-implementation/run-verification.ps1 -DotnetPath C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe -ExpectedHead b44a54a279f267f6e4c2305e6cae462c992f0665 -OutputDirectory C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-22-toolbar-origin-integration/verification
```

Die Fixture wurde ausschließlich über [compile-fixture.ps1](compile-fixture.ps1) kompiliert. Dieser Helfer startet keinen nativen Runner. [write-manifest.ps1](write-manifest.ps1) prüft Inhaltsidentitäten, historischen Evidenzerhalt, Stash, Branch, Builds, Suiten, DLL-Identitäten und Prozessende erneut. Er schreibt nur die eigenen Integrationsnachweise.

## Grenzen und nächster Schritt

[processes-before.json](processes-before.json) und [processes-after.json](processes-after.json) zeigen dieselbe vorhandene Produktinstanz mit PID 64188 und demselben Startzeitpunkt. Es bleiben keine eigenen Build-, Self-Test- oder Fixture-Prozesse übrig. Die Ausgaben liegen ausschließlich unter dem neuen Diagnoseverzeichnis. Benutzerinstanz, Zwischenablage, Benutzereinstellungen und Live-Logs wurden nicht angesprochen. Kein tatsächliches `RegionOverlay`-HWND und keine native Fixture-Serie wurden gestartet. Die Self-Tests verwendeten die bestehende isolierte Diagnostik.

Finding A und die historische Ursache bleiben OPEN. Die tatsächliche Rückkehr des Vordergrundfensters, positive Produkt-HWND-Abbildung, native Referenzparität und die übrigen vorher dokumentierten Hardwaregrenzen bleiben ungeprüft. Der unterbrochene Kommentar-Gate gilt nicht als bestanden. Die partielle P2-Meldung zu `Start-Process`-Argumentarrays bei Pfaden mit Leerzeichen bleibt OPEN. Dieser Integrationslauf nutzte Pfade ohne Leerzeichen und änderte den Runner nicht.

Der Lead kann den Fix-Diff und diese Identitäten für die verbleibende kombinierte Review-Fix-Runde verwenden. Die frische Sol-max-Diagnose zu Finding A läuft in ihrem eigenen unveränderlichen Ausgangsstand weiter. Dieser Worker gibt keine Freigabe zum Merge, Release oder Versand.

Die angewendeten Prinzipien waren Model the Domain, Sequence Work into Verifiable Units, Test Behavior, Not Implementation und Prove It Works. Sie führten zur Nutzung der vorhandenen Summary-Datenform, zur Sicherung vor dem Fast-forward und zu Prüfungen echter Buttons und gebauter Artefakte. Build the Lever führte zu den wiederholbaren Nachweishelfern.

Dispatch-Ledger. Alle Schritte liefen in-thread als Implementierungsworker auf `gpt-6.1-sol` mit `xhigh`. Der Auftrag verbot Delegation und Panels. Es wurden keine Kindaufträge gestartet.
