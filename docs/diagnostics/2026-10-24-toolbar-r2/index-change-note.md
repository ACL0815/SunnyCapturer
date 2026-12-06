# Autorisierte Indexänderung während des Off-Nachweises

Der Runner hat am 24.10.2026 um 01:12:52 UTC ausschließlich 49 ausgeschlossene Pfade mit `git restore --staged -- <explizite Pfade>` aus dem Index entfernt. Das setzt die ausdrückliche Commitvorgabe um. Alle 49 Dateien blieben auf der Platte. `initial-index-exclusions.txt` enthält die Pfade. `initial-index.txt` sichert den Eingangszustand.

Der Off-Worker lief zu diesem Zeitpunkt noch. Sein Schutzmanifest erfasst daher eine Indexänderung durch den Runner. Sie stammt nicht vom Worker und ist kein Diagnose-Off-Fehler. Seine sechs Szenarien und alle darin enthaltenen Assertions haben Exitcode 0. `review-source-check.json` bestätigt unveränderte Inhalte sämtlicher 24 geprüften Quelldateien.

Vorheriger Index-SHA256 `E6F6BB2C5452C858037C259C646D090D9F753E4A12655BD0DC2E2F057AF117A3`.

Neuer Index-SHA256 `1BF8A9CF04C95414086E8BB38B95F164E5DEB5626549C3EF0549752349ADB76D`.

Die unveränderte Off-Evidenz bleibt erhalten. Der frische Endverifier bewertet ihre Laufzeitbefunde und prüft den eigenen Eingang und Abschluss erneut. Nach Start dieses Endverifiers bleibt der Index bis zu dessen Abschluss unverändert.
