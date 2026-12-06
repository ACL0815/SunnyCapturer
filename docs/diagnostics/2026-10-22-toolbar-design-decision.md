# Diagnoseentwurf für die fehlende Toolbar

Die Basis ist Kandidat B von Opus. Der unabhängige Astra-Vergleich empfiehlt dieselbe Basis mit sechs begrenzten Korrekturen. Kandidat A von Sol trägt strengere Mess- und Lebensdauerregeln bei. Seine pro Sitzung ersetzten Checkpoint-Dateien werden verworfen, weil der Auftrag eine kompakte Zusammenfassungszeile je Sitzung verlangt.

Die Umsetzung verwendet einen zusätzlichen Sitzungslog mit eigener Rotation. Sie übernimmt den letzten Ready-Zustand aus den vorhandenen Snapshots, getrennt von Vor-Schließen und Endzustand. Die vorhandenen Identitäts-, Geometrie- und Monitorbeobachtungen bleiben maßgeblich.

Die tatsächlichen Bildschirmpixel werden mit zwei Erwartungen verglichen. Eine Erwartung enthält die Toolbar, die andere den korrekt abgedunkelten eingefrorenen Hintergrund. Nur hinreichend unterscheidbare Pixel liefern ein Ja oder Nein. Fehler, unklare Verdeckung, fehlende Kontrollpixel oder unzureichender Kontrast bleiben unbekannt. RenderTargetBitmap ist nur eine Erwartung und kein Darstellungsbeleg. Direkter BitBlt verwendet SRCCOPY und CAPTUREBLT gemäß dem Baseline-Versuch.

Die Messung wartet kurz auf verschiedene Rendering-Zeitstempel, läuft mit unveränderlichen Eingaben im Hintergrund und verwirft Ergebnisse nach Lage-, Layout- oder Darstellungsänderungen. Eine prozessweite native Aufnahmesperre, begrenzte Warteschlange und Fristen begrenzen die Arbeit. Das Schließen wartet nicht auf Pixelaufnahme oder Dateizugriff. Die Zusammenfassungszeile wird genau einmal zur asynchronen Speicherung übergeben. Ein Prozessabbruch oder Schreibfehler bleibt eine benannte Aufbewahrungsgrenze.

Die native Probe verwendet den bewährten separaten, nicht aktivierenden und durchklickbaren WPF-Host mit dem realen Visual Tree. Das Produkt-Overlay wird nicht gezeigt. Die Probe prüft die produktive Aufnahme und Klassifikation mit vorhandener, absichtlich fehlender, uneindeutiger und verdeckter Toolbar. Vordergrund und vorhandene Kairos-Prozesse bleiben erhalten.

Die historischen Belege rechtfertigen keinen Produktfix. Die Ursache bleibt offen. Frische Familienreviews und ein unabhängiger Sol-xhigh-Verifier prüfen den integrierten Stand vor einem lokalen Commit.

## Quellen

- Kandidat A liegt im zugewiesenen Worktree t3-34f1372a unter docs/diagnostics/2026-10-22-toolbar-design.md.
- Kandidat B liegt im zugewiesenen Worktree t3-7da875c7 unter docs/diagnostics/2026-10-22-toolbar-design.md.
- Der vollständige Vergleich steht in 2026-10-22-toolbar-design-review.md.
- Die sichere native Baseline steht in 2026-10-22-toolbar-baseline/README.md.

## Prüfbare Einheiten

1. Sitzungsmodell und unabhängige Speicherung mit Lebensdauer- und Retentionstests.
2. Pixelvergleich und native Aufnahme mit Fehler-, Unklarheits- und Geometrietests.
3. Kurze Einbindung nach Ready und für Strg+Umschalt+F12 mit Stale- und Schließtests.
4. Isolierter Build, bestehende Selbsttests und sichere native Probe.
5. Familienreview, gegebenenfalls geprüfte Korrekturrunden und frischer unabhängiger Endverifier.
