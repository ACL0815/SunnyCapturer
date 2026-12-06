Die Ursache des Retentionsverlusts ist belegt. **Das Modell behandelt zwei 1-MiB-Dateien als dauerhaft verfügbare 2 MiB. Die vollständige Segmentrotation garantiert diese Kapazität nicht.** Der ursprüngliche R3-Diff vergrößert zugleich die Zeilen durch mehrfach serialisierte Evidence. Die Prüfungen haben zunächst Zeilengröße und Dateigrenzen geprüft, später nur einen einzelnen Rotationszeitpunkt.

Der letzte Fixstand bleibt **UNGEPRÜFT**. Diese Diagnose hebt weder Patchstopp noch Review- oder Abnahmegates auf. Ich habe ausschließlich gelesen und vorhandene Daten ausgewertet. Keine Dateien geändert, keine Tests oder Produktprozesse gestartet oder beendet.

1. **Die belegte Ursachenkette beginnt bei der Serialisierung.**

   Im ursprünglichen R3-Stand enthält jede `ProbeEvidence` zwei vollständige `OverlaySnapshot`. Mehrere Ergebnisfelder halten dieselbe Evidence. `WriteProbeResult` serialisiert sie jedes Mal vollständig. Belegt ist das im erhaltenen Seed in [ProbeEvidence.cs:27](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-e7ed6dd3/docs/diagnostics/2026-10-29-toolbar-r3-fix1/seed/src/KairosCapture/Capture/RegionOverlay.ProbeEvidence.cs:27) und [ToolbarDiagnostics.cs:402](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-e7ed6dd3/docs/diagnostics/2026-10-29-toolbar-r3-fix1/seed/src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs:402), insbesondere der erneuten Serialisierung bei Zeile 439.

   Die Originalausgaben bestätigen die Vergrößerung. [Baseline, Zeile 2](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/baseline/self-test.stdout.log:2) meldet 10.397 Zeichen. [R3 final, Zeile 2](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/implementation/final/self-test.stdout.log:2) meldet 163.403. Das sind Zeichenmessungen, keine unabhängig belegten UTF-8-Bytegrößen.

   Die Ursache hinter dem unzureichenden Schutz ist im Testvertrag sichtbar. Der Seed erlaubt inzwischen `< OverlaySessionLogLimit / 2`. Der ältere Rotationstest prüft Dateigröße und parsebare Zeilen, aber keine Mindestanzahl erhaltener Sitzungen. Siehe `seed/.../ToolbarProbeSelfChecks.cs:205` und [aktuellen Rotationstest:266](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-e7ed6dd3/src/KairosCapture/Capture/ToolbarProbeSelfChecks.cs:266). Das belegt eine fehlende Retentionsinvariante. Über die damalige Absicht lässt sich daraus nichts ableiten.

2. **62.289 Bytes erfüllen die 64-KiB-Schranke und verlieren trotzdem zu viele Sitzungen.**

   Der echte Writer zählt UTF-8-Bytes einschließlich Zeilenende. Wenn der nächste Append die Grenze überschreitet, ersetzt er `.previous` vollständig durch die bisher aktuelle Datei. Siehe [App.OverlayDiagnostics.cs:77](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-e7ed6dd3/src/KairosCapture/App.OverlayDiagnostics.cs:77), besonders Zeilen 86 und 104.

   Aus der erhaltenen [Maximum-Summary von `7f721…`](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-e7ed6dd3/docs/diagnostics/2026-10-29-toolbar-r3-fix1/runs/7f721c23db42468791cde06d38a4bae5/diagnostic-logs/maximum-toolbar-summary.json) und diesem Code folgt rechnerisch:

   - Nutzdaten `B = 62.289`, gespeicherte Zeile mit CRLF `b = 62.291` Bytes.
   - Pro Segment passen `floor(1.048.576 / 62.291) = 16` Zeilen.
   - Bei Append 33 wird das erste vorherige Segment überschrieben. Übrig bleiben **17** Zeilen.
   - Nach Append 36 bleiben **20** Zeilen.
   - Die nominelle Reserve beträgt dabei noch 602.168 Bytes. Sie verhindert den Verlust durch Segmentersetzung nicht.

   Die Werte 17 und 20 sind eine Rekonstruktion aus gespeichertem Payload und Writercode. Ein erhaltenes Messprotokoll des temporären Maximum-Rotationsverzeichnisses fehlt. Der Test löscht dieses Verzeichnis im `finally`.

   Auch die Opus-Angabe von ungefähr zwölf Sitzungen ist deshalb eine nominelle Gesamtkapazitätsschätzung, keine garantierte Mindestretention.

3. **Der aktuelle Maximum-Test kann einen falschen Erfolg liefern.**

   [MaximumRetention:252](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-e7ed6dd3/src/KairosCapture/Capture/ToolbarProbeRegressionChecks.cs:252) schreibt bei Zeile 310 dieselbe Summary 36-mal und zählt anschließend Zeilen. Er prüft weder jeden Rotationsübergang noch unterschiedliche Sitzungsidentitäten.

   Ein rechnerisches Gegenbeispiel ist eine Summary mit 50 KiB. Nach 36 Appends bleiben 36 Zeilen erhalten. Größenprüfung und nominelle Reservebedingung bestehen. Bei Append 41 bleiben nach der zweiten Rotation jedoch nur 21 Zeilen. Der bestehende Test würde diesen Verstoß gegen 24 Sitzungen übersehen.

   Außerdem ist die Fixture kein vollständiger Größenhöchstfall. Der erhaltene `7f721…`-Payload enthält elf Evidence-Einträge, aber nur elf gespeicherte Kontextkörper und davon vier unterschiedliche. `lastProbe` besitzt keine Referenzkontexte. Der aktuelle Test verlangt lediglich `probeContexts.Length <= 22`. Er erzwingt keine 22 unterschiedlichen, vollständig beobachteten Kontexte.

4. **Die letzte Deduplizierung ist vorhanden, ihre ausreichende Wirkung ist unbewiesen.**

   Der aktuelle Code serialisiert Evidence einmal je Generation und verwendet eine sessionweite Kontexttabelle. Beobachtungszeit und UTC bleiben an jeder Referenz erhalten. Unterschiedliche serialisierte Kontextkörper erhalten unterschiedliche `ContextId`. Siehe [QueueToolbarSummary:501](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-e7ed6dd3/src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs:501) und [CompactEvidence:49](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-e7ed6dd3/src/KairosCapture/Capture/RegionOverlay.ProbeEvidence.cs:49).

   Diese Deduplizierung garantiert keine kleine Zeile. `Snapshot.Render.Number` und `Ticks` gehören zum Gleichheitsvergleich und ändern sich bei tatsächlichen Chrome-Renders. Siehe `RegionOverlay.Diagnostics.cs:146`. Solche Unterschiede dürfen nicht zusammengelegt werden. Bis zu elf erhaltene Evidence mit je zwei unterschiedlichen Kontexten bleiben möglich.

   Ferner reduziert die bereits begonnene Projektion den Datenumfang. `ProbeSnapshot` lässt unter anderem den probezeitlichen vollständigen `Native`-Snapshot, Chip-/FrameChrome-Beobachtungen und Griffrechtecke weg. `SubmittedHandles` enthält nur noch deren Anzahl. `ProbeLayout` entfernt weitere Felder und filtert Clipbeobachtungen. Siehe [ProbeEvidence.cs:33](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-e7ed6dd3/src/KairosCapture/Capture/RegionOverlay.ProbeEvidence.cs:33) und Zeilen 149 bis 170. Ein ausdrücklicher Datenverluststatus fehlt. `nativeAtEnd` ersetzt diese historischen Daten nicht.

   Die Slotzuordnung bleibt im gelesenen Code erkennbar erhalten. `FirstMissing` bezeichnet weiterhin den ersten unmarkierten Missing-Befund. `FirstMarkedMissing` ist getrennt. Die letzten vier Marks besitzen eigene Sequenzen und einen Overflowzähler. Der Repeat hat eigene Sequenz und Generation und überschreibt die ursprünglichen Ergebnisfelder nicht. Siehe `ToolbarDiagnostics.cs:153`, `:387`, `:424` und `:462`.

   Eine zusätzliche semantische Lücke betrifft `ReferenceRelation`. Der allgemeine Exceptionpfad kann `ReferenceInvalid` auslösen, das beim Repeat zu `Changed` wird, obwohl kein erfolgreicher Referenzvergleich vorliegt. Siehe `:358`, `:365` und `:440`. Dieser statische Pfad braucht einen gezielten Unavailable-Fall. Er erklärt den Retentionsverlust nicht.

5. **Die kleinste belegte Korrektur beginnt beim Abnahmetest.**

   Der Test muss den vorhandenen Writer verwenden und nach jedem Append prüfen, ob die letzten 24 unterschiedlichen Capture-Identitäten vollständig erhalten sind. Er muss mehrere Überschreibungen von `.previous` durchlaufen und die Segmentgrößen, Rotationspunkte und erhaltenen IDs protokollieren.

   Für unveränderte vollständige Segmentrotation gelten diese konkreten Grenzen:

   - Nur für mindestens 24 Zeilen ist `B <= 45.588` UTF-8-Bytes eine ausreichende Grenze. Dann passen mindestens 23 Zeilen ins vorherige Segment, dazu kommt die neue Zeile.
   - Als konservative Abnahme für 24 Sitzungen mit 25 Prozent freier Kapazität schlage ich `24 × (B + 2) <= 0,75 × 1 MiB` vor. Daraus folgt **`B <= 32.766` Bytes**. Pro Segment passen dann mindestens 32 maximale Zeilen. Nach einer Rotation bleiben mindestens 33 erhalten.
   - Bei dieser Grenze sind mindestens 129 Appends sinnvoll. Damit werden vier Rotationsübergänge erreicht. Entscheidend bleibt die Prüfung nach jedem Append.

   Die Fixture muss zusätzlich elf unterschiedliche Ergebnisse, 22 unterschiedliche Kontexte, beobachtete HWND-/DPI-Werte und vollständig gefüllte endliche Listen abdecken. Gleiche Kontextdaten dürfen bei unterschiedlichen Beobachtungszeiten teilen. Unterschiedliche Daten müssen getrennt bleiben. Jede Ergebnisreferenz muss genau eine Evidence mit passender Sequenz, Generation und Revision auflösen.

   Ein weiterer Produktionsfix ist noch nicht als ausreichend belegt. Die vorhandene sessionweite Tabelle ist ein Ansatz. Falls ihr nachgewiesener Höchstfall das Budget überschreitet, wäre verlustfreies Teilen unveränderlicher Kontextbestandteile der nächste begründete Ansatz. Weitere Feldlöschungen benötigen einen ausdrücklichen Datenverluststatus.

Das rekonstruierte Fallledger lautet wie folgt. Die `attempt_id` sind hier vergebene Rekonstruktionskennungen. Das kanonische Ledger und seine Ereigniszählung bleiben beim Runner.

- `attempt_id=R3-original`, `verification_id=review-opus-r1`. Wiederholte Vollserialisierung und Retentionsregression belegt. 163.403 und 163.415 Zeichen zählen nicht allein als zwei neue Fixereignisse.
- `attempt_id=fix1-cdf0`, `verification_id=cdf0d4954d814d1ba90a8245bb5bc764`. Echter Lauf, Exit 1. [Bericht:30](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-e7ed6dd3/docs/diagnostics/2026-10-29-toolbar-r3-fix1/runs/cdf0d4954d814d1ba90a8245bb5bc764/self-test/self-test.json:30) belegt 90.665 Bytes über der 64-KiB-Schranke.
- `attempt_id=fix1-b763`, `verification_id=b763a6ebb265490b8cf5fb8827ddb22f`. Echter Lauf, Exit 1. [Bericht:30](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-e7ed6dd3/docs/diagnostics/2026-10-29-toolbar-r3-fix1/runs/b763a6ebb265490b8cf5fb8827ddb22f/self-test/self-test.json:30) belegt eine Kontextidentitätsassertion. Ohne damaligen Quellsnapshot und Payload ist eine Serializerursache gegenüber einem Fixturefehler unbewiesen. Kein weiterer belegter Größen- oder Rotationsverstoß.
- `attempt_id=fix1-7f721`, `verification_id=7f721c23db42468791cde06d38a4bae5`. Echter Lauf, Exit 1. 62.289 Bytes gespeichert. [Bericht:30](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-e7ed6dd3/docs/diagnostics/2026-10-29-toolbar-r3-fix1/runs/7f721c23db42468791cde06d38a4bae5/self-test/self-test.json:30) belegt das Scheitern der Retentionsassertion. Derselbe übergeordnete Retentionsfall wie `cdf0`, aber ein anderer unmittelbarer Sollverstoß.
- `attempt_id=fix1-last-global-contexts`, `verification_id=4f39026130c2423daacba9f12fa89645`. [commands.json](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-e7ed6dd3/docs/diagnostics/2026-10-29-toolbar-r3-fix1/runs/4f39026130c2423daacba9f12fa89645/commands.json) enthält erfolgreiche Build- und Publishberichte. Kein Self-Test-Ergebnis. Der Providerabbruch ist kein neuer Produktfehlernachweis.
- `attempt_id=diagnosis-L1`, `verification_id=static-20261029-L1`. Retentionsmodell statisch geklärt. Aktueller Fix nicht verifiziert. Keine neue Fixrunde.

Für die nächste Messung fehlt zunächst eine belastbare Artefaktidentität. Die drei aktuellen Dateien `RegionOverlay.ProbeEvidence.cs`, `RegionOverlay.ToolbarDiagnostics.cs` und `ToolbarProbeRegressionChecks.cs` weichen vom [Patchmanifest](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-e7ed6dd3/docs/diagnostics/2026-10-29-toolbar-r3-fix1/patch-manifest.json:25) ab. Außerdem hat [verify.ps1](C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-e7ed6dd3/docs/diagnostics/2026-10-29-toolbar-r3-fix1/verify.ps1) aktuell **0 Bytes**. Nach Sicherung von Prüfrunner und Quellidentität braucht es den beschriebenen Rotations- und Semantiknachweis am identischen gebauten Stand.

Der ursprüngliche Missing-Renderingfall bleibt kausal offen, wie im [Ursprungsbericht:3](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-missing-r3.md:3) festgehalten. Der Providerfehler und der leere Prüfrunner sind davon getrennte Infrastruktur- beziehungsweise Beleglücken.

Attack the Premise führte zur Prüfung der 2-MiB-Annahme. Fix Root Causes führte zur Serialisierung und zum fehlenden Retentionsvertrag. Explain the Number führte zur Trennung gemessener Bytes, Zeichen und rechnerisch abgeleiteter Sessionzahlen.

Dispatch-Ledger. Diagnose in-thread auf `codex/gpt-6.1-sol`, xhigh, gemäß Auftrag. Keine Weiterdelegation.
