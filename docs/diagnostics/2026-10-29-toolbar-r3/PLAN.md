# Toolbar R3 Arbeitsplan

Abnahme gilt nur für denselben integrierten Stand und das daraus veröffentlichte Artefakt. Die fehlende Darstellung gilt entweder als ursächlich belegt und mit RED/GREEN geprüft oder ausdrücklich als offen mit gezielter zusätzlicher Sitzungstelemetrie.

1. Ausgangsstand und Remote prüfen. Bestehende unversionierte Belege, Snapshot und Stash erhalten.
2. Captures 19 und 24 feldweise mit Drawn vergleichen. Komposition, F12, Neustart und Startquelle im Code und in den erhaltenen Belegen untersuchen.
3. Zwei unterschiedliche Entwurfsskizzen erstellen und unabhängig bewerten. Neustartübergabe und begrenzte Sitzungstelemetrie vor der Umsetzung festlegen.
4. In isoliertem Arbeitsbaum implementieren. Regressionen für Tray-Neustart und rechte Ausrichtung sowie gegebenenfalls belegte Fehlerursache nachweisen. Alle Selbsttests und warnungsfreien Release prüfen.
5. Kommentarprüfung und unabhängiges Gegenreview durchführen. Höchstens drei Fixrunden. Jede Fixrunde am echten Artefakt nachprüfen.
6. Release sichern und am bestehenden Standardpfad ersetzen, sobald kein Overlay offen ist. Diagnosepräferenz erhalten. Frischer unabhängiger Verifier prüft Gesamtdiff, alle Suites, realen Tray-Neustart und echte rechtsbündige Toolbar. Matrix auf Disk.
7. Nach bestandenem Verifier nur autorisierte Quellen, Tests und Bericht auf dev committen. Keine generierten Belege committen. Kein Push und kein PR.

Der Umfang umfasst vier zusammenhängende Einheiten. Das größte unbekannte Risiko ist die fehlende Komposition trotz intern sichtbarer Toolbar. Der Neustart hat eine Prozessübergabe als zweiten Risikopunkt. Die rechte Ausrichtung ist geometrisch klar. Die Auslieferung ist durch Sicherung und den bestehenden EXE-Pfad rückgängig zu machen.

Der Durchsatz-Checkpoint liegt nach der Bestandsaufnahme und den Entwurfsskizzen. Dann werden nur durch Belege gestützte Änderungen freigegeben. Der Nutzer hat die reversible Auslieferung ausdrücklich autorisiert.
