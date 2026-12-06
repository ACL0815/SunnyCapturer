# Entscheidung zu Review R2

Sol und Opus haben den Fixdiff unabhängig geprüft. Beide bestätigen die neue Retentionspolicy und die Evidence-Zuordnung. Die ursprüngliche Renderingursache bleibt offen. Reale Artefaktgates sind weiterhin ungeprüft.

| Befund | Entscheidung | Begründung und Nachweis |
|---|---|---|
| Opus 1, Hover oder Fokus während laufender Folgeaufnahme wird Unavailable | Act on | Die OCE-Behandlung muss eine erfolgreich beobachtete Keyänderung als Changed erhalten. Eine neue Regression setzt Hover und Fokus unmittelbar im Capture-Callback. |
| Sol und Opus 2, integrierter Runner-Pfadguard | Behoben | Der Guard validiert jetzt das Projekt unter RepositoryRoot. Der vollständige integrierte Lauf endet mit Exit 0. Siehe integrated-runner-result.json. Historische Erzeugungshilfen bleiben als solche gekennzeichnet. |
| Opus Nit 3, künstliche InvalidArguments-Logs im Self-Test | Act on, klein | Die vorhandene Logger-Injektion wird in der Argumentvalidierungs-Gegenprobe genutzt. Die echten Apphost-Gate-Logprüfungen bleiben erhalten. |
| Opus Nit 4, unbelegter sichtbarer Balloon im Kurzbericht | Behoben | Der Bericht unterscheidet Ereignisprüfung, produktive Verkabelung und bisher nicht beobachtete Sichtbarkeit. |
| Opus Nit 5, defensive Busy-Zweige und Reason-Mapping | Noted | Kein konkreter Produktfehler. Ein allgemeiner Zustands- oder Enum-Refactor wäre für diesen kleinen Fix unnötig. |

Diese kleine zweite Fixrunde erfolgt direkt im Sol-Runner gemäß der aktuellen Orchestratoranweisung für kleine Reviewbefunde. Sie setzt das Höchstbudget von drei Fixrunden nicht zurück. Danach folgt ein frisches Review des kleinen Fixdiffs und die unabhängige Prüfung des vollständigen integrierten realen Artefakts.

Der erste gezielte RED-Harness-Build scheiterte an zusammengezogenen PowerShell-Argumenten, bevor der Produkttest lief. Die korrigierte Prüfhülle verwendet getrennte ArgumentList-Einträge und eindeutige Ausgabeordner. Dieser Hilfsfehler ist kein Produktfehlernachweis. Der unveränderte fehlerhafte Versuch bleibt unter r2-hover-fix/red erhalten.
