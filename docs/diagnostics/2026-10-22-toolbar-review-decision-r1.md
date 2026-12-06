# Urteil zum ersten Gesamtreview

Die Absicht bleibt additive Diagnose bei offener historischer Ursache. Sol und Opus haben den gesamten relevanten integrierten Diff unabhängig gelesen. Die Freigabe bleibt geschlossen. Es wurde noch keine Review-Korrekturrunde ausgeführt.

## Act on

1. Sol 1 und Opus 4. Die vollständige Referenz wird synchron auf dem Dispatcher erzeugt und beim Akzeptieren erneut aufgebaut. Eine nachträgliche Budgetprüfung verhindert den beobachteten Aufwand nicht. Ein isolierter Prototyp klärt eine kleinere Referenz mit unveränderten Klassifikationsschwellen. Bereits ungültige Zustände dürfen keine zweite Referenz auslösen. Hover und Fokus brauchen eine begründete Trennung zwischen automatischem Auslösen und Gültigkeitsprüfung.
2. Sol 2 und Opus 2. SnapshotRequested darf nicht zuerst eine automatische Anfrage unter der manuellen Sequenz erzeugen. Die manuelle Route muss ihre eigene Anfrage eindeutig besitzen. Eine synthetische Superseded-Meldung darf keinen tatsächlichen markierten Pixelbefund verdrängen. Der neue Test muss einen vorher unbeobachteten geänderten Schlüssel bei Idle abdecken.
3. Sol 3 und Opus 3. Die Frame-Wartephase muss Anmeldung, Timer und Framezähler gemeinsam verwalten. Vor HWND vorbereitete Ready-Auswahlen und Schlüsseländerungen nach dem dritten Callback vor dem Hintergrund-Dispatch dürfen die Beobachtung nicht verlieren. Die beiden Fälle brauchen gezielte Regressionen.
4. Opus 1. Ein tatsächlicher automatischer Missing-Befund muss Lifecycle-Unknowns und spätere Erfolge oder Schließzustände überleben. Ergänze mindestens einen eigenständigen erhaltenen Pixelbefund und Verdict-Zähler. Das ausführliche Protokoll muss den Pixelbefund und seinen festen Grund ebenfalls eindeutig tragen. F12-Markierungen behalten ihre eigenen konkreten Belege.
5. Sol 4 und Opus 6. Die Prüfbefehle müssen nach einem lokalen Commit und im integrierten Checkout funktionieren. HEAD wird aufgezeichnet oder optional explizit geprüft. SDK-Auflösung muss konfigurierbar sein. Die vorbereitenden Build-Schritte und Fixture-Abhängigkeiten müssen aus einem sauberen Checkout reproduzierbar sein. Aktuelle Befehle in den Dokumenten dürfen nicht auf den temporären Worker-Checkout zeigen.
6. Opus 7. Die Abdeckungsbehauptung wird auf die tatsächlich geprüften Methoden begrenzt. Die Safe-Host-Probe prüft derzeit die statische Referenzerzeugung, Aufnahme und Klassifikation. Das eigene Overlay-Mapping, seine echte Rendering-Anmeldung und seine Integrations-Gates sind damit nicht als reale HWND-Prüfung belegt. Ergänze sichere gezielte Integrationstests soweit möglich und benenne verbleibende Lücken. Eine fehlende Prüfung darf nicht als bestanden erscheinen.

## Consider und gebündelte Nits

- Opus 8. Close-Intent und Cancel können als ein Aufruf lesbarer werden. Akzeptiert nur als kleine Änderung mit unverändertem Verhalten und bestehenden Aufrufern.
- Opus 9. InternalsVisibleTo gehört in die Projektmetadaten. Das konstante Prosa-Feld persistence kann aus jeder Zusammenfassungszeile entfallen. Beide Aufräumarbeiten können in derselben geprüften Korrekturrunde erfolgen.

## Dismissed

- Opus 5. Die behauptete Cursor-Flackerwirkung von CAPTUREBLT ist für diese Maschine ausdrücklich ungeprüft. Der Baseline-Versuch belegt hier, dass SourceCopy-only im sicheren Layered-Host Toolbar und Handles nicht erfasste, während CAPTUREBLT korrekte Pixel lieferte. Eine unbelegte allgemeine Nebenwirkung rechtfertigt keinen Wechsel auf den im lokalen Versuch fehlgeschlagenen Aufnahmepfad. Es wird keine Flackerfreiheit behauptet.

## Gemeinsamkeiten und nächste Prüfung

Beide Familien haben F12-Eigenabbruch, verpasste Warte-Anmeldung und Dispatcher-Kosten unabhängig gefunden. Opus ergänzt die automatische Befundaufbewahrung und präzisiert einen weiteren Wartephasen-Race. Die Korrektur bleibt auf diese belegten Mechanismen und die zugehörigen Tests begrenzt. Danach folgen ein Review des Korrekturdiffs mit offenen Befunden, reale Verifikation der geänderten App und ein frischer unabhängiger Endverifier am integrierten Stand.
