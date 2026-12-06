# Entscheidung zu Review R1 und Diagnosezusatz

R1 hat den Gesamtdiff geprüft. Sol lief mit xhigh, Opus mit high und fastMode=false. Es gibt keine Critical-Befunde. Vier Warning-Befunde werden in einer gebündelten ersten Fixrunde bearbeitet.

| Befund | Entscheidung | Grund |
|---|---|---|
| Sol 1, alte Fixture-Steuerdateien beim Wiederholungslauf | Act on | Wiederholbarer Prozessnachweis muss mit demselben Ausgabeordner funktionieren. |
| Sol 2, verschobener Prüfrunner findet Repo nicht | Act on | Ein übergebener ausführbarer Beleg muss seinen Checkout explizit oder über Git korrekt auflösen. Historische Originalausgaben bleiben erhalten. |
| Opus 1, 163403 statt 10397 Zeichen pro Testsummary | Act on | Neue Details dürfen die für den Vorfall benötigte Sitzungsretention nicht auf ungefähr zwölf solche Sitzungen reduzieren. Kompakte probegebundene Kontexte und einmalige Serialisierung werden verlangt. |
| Opus 2, unsichtbarer Neustartfehler | Act on | Child-Gatefehler müssen protokolliert werden; Parentfehler müssen vom Tray aus sichtbar werden. |
| Opus 3, abgebrochenes SessionEnding | Noted | Vorbestehender Abmeldeabbruchpfad. Der konkrete neue Restartpfad wird unabhängig geprüft. Kein allgemeiner SessionEnding-Umbau im Auftrag. |
| Opus 4, künstliche Self-Test-Logeinträge | Noted | Die tatsächlichen Prüfaufrufe isolieren Diagnoselogs. Ein allgemeiner Umbau der bestehenden Self-Test-Logging-Policy gehört nicht zum Patch. |
| Opus 5, redundante Revisionprüfung und Clipanteile | Dismissed als Blocker | Die Identitätsprüfung schützt vor falsch zugeordneten konkreten Workerresultaten. Die Kontexte werden ohnehin verkleinert. Keine breitere Accessor-/Reflection-Bereinigung. |

Der Lead hat Terra ausdrücklich als Hypothesenquelle ergänzt. Dessen Bericht ist kein Ursachenbeleg. Der [frische Diagnoseprüfer](terra-experiment-decision.md) empfiehlt eine einmalige passive Wiederholungsprobe nach nominell 1000 ms. Sie verwendet denselben Owner und dieselbe Pipeline. Originalbefund, eigene Folgeidentität, tatsächlicher Abstand, Referenzrelation und Abbruchgrund bleiben getrennt erhalten. Das zählt zum bestehenden Sechserbudget. Geänderte Referenz, Busy, Close, Timeout oder Shutdown erzeugen keinen weiteren Versuch.

Zusätzlich werden nur wenige fehlende Felder zu Per-Pixel-Opacity, Bedienfeld-Schatten und Hardware-Texturlimit ergänzt. Erzwungene Invalidierung, Cache-/Effectwechsel und SoftwareOnly bleiben ausgeschlossen. Der Diagnosezusatz verändert keinen Renderpfad zur vermeintlichen Fehlerbehebung. Er ist eine Ergänzung des bestehenden, bereits entworfenen ProbeEvidence-Owners. Eine zweite Arena über dieselbe Eigentumsgrenze ist nicht nötig.

Fixrunde 1 verbindet die angenommenen Reviewbefunde mit diesem autorisierten Diagnosezusatz. Danach wird der Fixdiff erneut von frischen Reviewern und das integrierte reale Produkt von einem frischen unabhängigen Sol-xhigh-Verifier geprüft. Das Höchstbudget bleibt drei Fixrunden.
