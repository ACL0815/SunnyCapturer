**no findings**

H1 ist im geprüften [Fixdiff](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/h1-fix/fix-only.patch) statisch nachvollziehbar adressiert. Die Ausnahme greift nur für unmarkierte `Unknown`-Ergebnisse mit beiden Capturezeiten exakt null. Mark-Slots, `firstMarked*` und Aliasse markierter Evidence bleiben verpflichtend. Der Identitätscheck erfolgt vor der Ausnahme. Vorhandene Kontexte durchlaufen weiterhin die Prüfung von ContextId, Ready-Zustand, Revision, Bounds und Crop. Ergebnisse mit tatsächlichen Capturezeiten behalten die bisherige Phasenprüfung. Fehlende optionale Phasen erscheinen ausdrücklich als `Unavailable`.

Der gespeicherte [H1-Bericht](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/h1-fix/REPORT.md) dokumentiert RED vor und GREEN nach dem Fix. Daraus erteile ich keine eigene Artefaktfreigabe. Die zwei vereinbarten Bediengruppen bleiben `pending user acceptance`. Synthetische Offscreen-Evidenz bleibt vom realen F12-Nachweis getrennt.

Ausschließlich lesend geprüft. Keine Tests, Datei-, Index- oder Prozessänderungen und keine Weiterdelegation.

Ausgeführt auf `codex/gpt-6.1-sol` mit `reasoningEffort=xhigh`.
