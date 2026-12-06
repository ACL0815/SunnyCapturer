# Zweite Fixrunde

R2 umfasst drei Produktdateien mit 31 hinzugefügten und drei entfernten Zeilen gegenüber dem geprüften ersten Fixstand. Die Missingursache bleibt offen. Diese Runde korrigiert die Diagnose eines Zustandswechsels während der passiven Folgeprobe.

Ein während des Capture-Callbacks gesetzter Hover- oder Fokuswert ändert den vollständigen Gültigkeitsschlüssel. Der bisherige OCE-Pfad verlor diese beobachtete Änderung und schrieb Unavailable. Der neue Pfad unterscheidet Deadline, verlorenes Ready und eine beobachtete Schlüsseländerung. Andere ungültige Referenzen behalten Unavailable. Die Regression verlangt außerdem unveränderte Originalbefunde, genau zwei Requests und die Freigabe von Timer und Referenz.

Der echte Produkt-Apphost mit neuem Test und bisheriger Produktlogik endet im RED-Lauf mit Exit 1. Genau toolbar-probe scheitert mit MissingRepeatInteractionDuringCapture und IsMouseOverCache. Die übrigen zehn Suites bestehen. Der Prüfskript-Exit 0 bedeutet, dass dieser erwartete Fehler korrekt beobachtet wurde. Der RED-Quellstand ist über source-before.json und source-after.json gebunden.

- RED-Lauf ist ../fix1/runs/f7b13338186940a584cbf030e0f96fa2.
- GREEN-Lauf ist ../fix1/runs/de7fbdbce60747ef8f906bc4911d382a. Sein Runner endet mit Exit 0. Alle elf Suites bestehen, einschließlich beider Hover-/Fokusvarianten. Build und Publish melden null Warnungen und Fehler. Die Prozessfixture besteht zweimal mit jeweils vier Fällen im gleichen Parentordner. Die negativen Produkt-Apphost-Gates liefern jeweils den erwarteten Exit 2 mit passenden Logs. verified.json bestätigt unveränderte Quellen über den gesamten Lauf.
- full-product.patch enthält alle 18 Produktdateien gegen d68d01b.
- fix-only.patch enthält nur die drei Änderungen gegen den geprüften R2-Eingang.
- patch-manifest.json bindet Quell- und Patchhashes. Beide Patches wurden vorwärts rekonstruiert und rückwärts auf Anwendbarkeit geprüft. Der Index bleibt unverändert.

Der kleine angenommene Logging-Nit nutzt die vorhandene Logger-Injektion bei sieben ungültigen Selftest-Argumenten. Echte Produkt-Apphost-Gatefehler werden weiterhin mit zugeordneten Logs geprüft.

Der verschobene Prüfrunner validiert jetzt das Projekt unter RepositoryRoot. Er verlangt keinen historischen Worker-Unterordner mehr. Der bereits abgeschlossene integrierte Lauf 4ea26d2fe0ec44e0b5bb2547a8be14ef bestand alle elf Suites und sämtliche Prozessfälle. Der GREEN-Lauf verwendet denselben integrierten Einstiegspunkt mit dem neuen Produktstand und besteht ebenfalls. Die historischen identity.ps1, package.cjs und summarize.cjs unter fix1 sind als historische Erzeugungshilfen gekennzeichnet.

Der saubere Releaseordner artifacts/KairosCapture-toolbar-r3-release-20261029-final enthält ausschließlich die zwölf publizierten Dateien. Der Prüfunterordner .verification wurde nicht übernommen. Alle kopierten Dateihashes stimmen mit dem geprüften Staging überein. staging-manifest.json enthält ihre Größen und SHA256-Werte. Die DLL hat SHA256 1A575E248EF77D060B22BE2B7E6B296A1BA2118734862A2AC15919141B18EABA und MVID 23ec07d3-d7e0-4662-bf5c-864f9b78c6ae. Dies ist noch kein Deployment. Die Standardinstanz PID 33224 läuft weiterhin unverändert. Der Settingshash bleibt 66D71E58C392D08A6F109F4E2CC740DB14E7840DA2B3F3B1A06547070AAA4671.

Die zuvor versuchte separate Reflection-Testhülle ist kein RED-Beleg. Ein Argumentfehler verhinderte zunächst den Build. Ein zweiter Aufruf warf bereits bei der WPF-Initialisierung. Ein weiterer Lauf lieferte kein Resultat. Diese Vorläufe bleiben unter r2-hover-fix erhalten und werden nicht als zusätzliche Produktfehler gezählt. Der reguläre Produkt-Apphost lieferte anschließend den eindeutigen RED-Nachweis.

Das aktuelle Computer-Use-Inventar ist zusätzlich durch einen fehlenden nativen Pipezugang blockiert. cua.listWindows meldete am 29. Oktober 2026 gegen 12:22 CET wörtlich `Computer Use native pipe is unavailable: failed to connect native pipe: Das System kann die angegebene Datei nicht finden. (os error 2)`. Es wurden keine UI-Eingaben gesendet. Das ist kein Produktfehlernachweis. Die reale UI-Abnahme und der Overlay-Off-Nachweis bleiben offen.

Fix Root Causes bestimmte die Behandlung der beobachteten Schlüsseländerung. Prove It Works bestimmte den RED-Nachweis über den Produkt-Apphost. Die Umsetzung dieser kleinen Reviewbefunde erfolgte in-thread auf codex/gpt-6.1-sol mit xhigh und serviceTier default gemäß der Orchestratorvorgabe.
