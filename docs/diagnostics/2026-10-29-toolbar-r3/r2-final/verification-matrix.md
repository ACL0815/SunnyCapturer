# Umsetzermatrix der zweiten Fixrunde

Dies ist keine unabhängige Endabnahme. Der frische Verifier muss den vollständigen relevanten integrierten Diff und das reale Artefakt eigenständig prüfen. Deployment und reale UI sind offen.

| Kriterium | Befehl | Exitcode | Ergebnis und Belegpfad |
|---|---|---|---|
| RED der neuen Capture-Hover-Regressionsprüfung | Produkt-Apphost --self-test, vollständige Argumente in commands.json | 1 erwartet | Genau toolbar-probe scheitert. Zehn andere Suites bestehen. ../fix1/runs/f7b13338186940a584cbf030e0f96fa2/self-test/self-test.json |
| Releasebuild und Publish | fix1/verify.ps1 -RepositoryRoot C:\Users\Axel_desktop\.t3\projects\kapture -Mode Full | 0 | Null Warnungen und Fehler. ../fix1/runs/de7fbdbce60747ef8f906bc4911d382a/build.stdout.log und commands.json |
| Alle elf Selbsttest-Suites | Publizierter Produkt-Apphost --self-test | 0 | Alle Fehlerlisten leer. Hover und Fokus während Capture bleiben Changed. ../fix1/runs/de7fbdbce60747ef8f906bc4911d382a/self-test/self-test.json |
| Native Parent-Wartefälle und Wiederholbarkeit | Prozessfixture zweimal im gleichen Parent-Ausgabeordner | 0 und 0 | Je vier Fälle bestehen, verschiedene GUID-Unterordner. ../fix1/runs/de7fbdbce60747ef8f906bc4911d382a/verified.json und process-cases |
| Negative Produkt-Gates | Produkt-Apphost mit ungültigen privaten Argumenten und lebendem Parent | 2 und 2 erwartet | Passende InvalidArguments- und TimedOut-Logs. ../fix1/runs/de7fbdbce60747ef8f906bc4911d382a/commands.json und diagnostic-logs/application.log |
| Gleiche Quellen während aller Checks | Source-Identity vor und nach Runner | 0 | sourceUnchanged=true. ../fix1/runs/de7fbdbce60747ef8f906bc4911d382a/verified.json |
| Vollständiger und kleiner Fixpatch | node r2-final/package.cjs, git apply vorwärts und rückwärts, git diff --check, Indexprüfung | 0 | 18 Produktdateien gegen HEAD, drei Fixdateien gegen R2-Eingang. patch-manifest.json |
| Sauberes Release | Kopie der zwölf publizierten Dateien mit SHA256-Vergleich | 0 | staging-manifest.json bindet Dateien und MVID. Kein .verification-Unterordner. |
| Kommentarprüfung und R3-Gegenreview | Frische unabhängige Reviewer | offen | Noch keine abschließende Freigabe. |
| Reales Tray-Restart, F12, Rechtsausrichtung, Mixed-DPI und HWND-Zeilengröße | Reales Produkt am Standardpfad | ungeprüft | Computer-Use-Pipe derzeit nicht verfügbar. Keine Eingaben oder Produktstarts behauptet. |
| Deployment und unabhängiger Endverifier | Sicherung, Standardpfad, frische Verifier-Matrix | ungeprüft | PID 33224 und altes Standardartefakt bleiben aktiv. Kein Commit. |
