# Tatsächliche Provider und Modelle

| Schritt | Provider/Modell | Effort und Geschwindigkeit |
|---|---|---|
| P-Stack-Runner und Integration, Fixrunden 2 und 3, lokaler Abschluss | codex/gpt-6.1-sol | xhigh, serviceTier default |
| Frühere Runner-Zwischenphase seit dem damaligen weiter, laut Nutzerkorrektur | codex/gpt-6.1-terra | xhigh, priority; anschließend auf Sol xhigh/default korrigiert |
| Bestandsaufnahme und Sitzungsvergleich | codex/gpt-6.1-sol | high, default |
| Ausgangsbuild und Baseline-Suiten | codex/gpt-6.1-sol | xhigh, default |
| Entwurfskandidaten A und B | codex/gpt-6.1-sol | xhigh, default; abgewiesene Astra-Konfigurationen wurden nicht als ausgeführter Entwurf gezählt |
| Unabhängiger Entwurfsjudge | codex/gpt-6.1-sol | max, default, freigegebene Judge-Poolausnahme |
| Externe Hypothesenanalyse als Nutzereingabe | codex/gpt-6.1-terra | max laut Nutzer; keine Kausalbelege daraus abgeleitet |
| Produktimplementierung und ihre Regressionen | codex/gpt-6.1-sol | xhigh, default |
| Retentionsdiagnose und erfolgreiche erste Fixrunde | codex/gpt-6.1-sol | xhigh, default |
| Lesender UI-/Deploymentvorlauf vor neuer Modellzuordnung | codex/gpt-6.1-sol | xhigh, default |
| Kommentarprüfung des ursprünglichen Produktpatchs | codex/gpt-6.1-sol | xhigh, default |
| Spätere Kommentarprüfungen, Fixdiffs und Nutzerhelfer | codex/gpt-6.1-terra | xhigh, default |
| Sol-Code-Reviews R1 bis R4 | codex/gpt-6.1-sol | xhigh, default |
| Gegenfamilienreviews R1 bis R4 | claudeAgent/claude-opus-5-5 | effort high, fastMode false; ausdrücklich vom Nutzer festgelegt und in T3-Metadaten bestätigt |
| Reales Shell-Deployment und Nutzer-Prüfhilfen | codex/gpt-6.1-sol | xhigh, default |
| Sämtliche frischen unabhängigen End-/Post-Deployment-/H1-Verifier | codex/gpt-6.1-sol | xhigh, default |

Abgewiesene Targets, Providerabbrüche und historische Zwischenstände sind im append-only dispatch.tsv erhalten. Sie zählen nicht als bestandene Prüfung. Die erste Modellzuordnung galt bis zur ausdrücklichen Nutzeränderung; laufende Worker wurden deshalb nicht rückwirkend umgeordnet.
