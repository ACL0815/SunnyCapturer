# Dritte Fixrunde. H1 im Nutzer-Summaryhelfer

Der unabhängige Post-Deployment-Verifier hat H1 über den unveränderten ausgelieferten Producer belegt. Ein vollständig abgeschlossener manueller Mark kann neben einer späteren unmarkierten Unknown/Closed-Probe ohne historische Phasen bestehen. Die nullable Producer-Phasen sind vertragsgemäß. Der Helfer verlangte bisher für jeden retained Slot beide Phasen und wies deshalb die gültige Zeile ab. Der Produktcode ist nicht betroffen.

Der Runner hat diese kleine dritte Review-Fixrunde direkt ausgeführt. Die beiden vorherigen Fixrunden betrafen den Produkt-/Diagnosestand. Das Budget von höchstens drei Fixrunden bleibt erhalten. H1 ist ein neuer Helferfall mit einem belegten Sollverstoß, kein weiterer Retentions- oder Renderingfehler.

Der korrigierte Helfer unterscheidet verpflichtende Mark-Evidence von unmarkierten Unknown-Ergebnissen ohne gestartete Capturephase. Fehlende Phasen solcher optionaler Ergebnisse werden als unavailableProbes mit unverändertem Resultat und vorhandenen Referenzen ausgegeben. Jeder vorhandene Kontext wird weiterhin vollständig durch dieselben Prüfungen geprüft. Mark-Slots, firstMarked-Slots und alle Aliasse derselben markierten Evidence bleiben verpflichtend. Identität, vorhandene ContextIds, Revision, Bounds und Crop bleiben strikt. Captured-Ergebnisse und Pixelverdikte dürfen die Ausnahme nicht verwenden. Fehlende Capturezeiten werden nicht mit tatsächlichen Capturezeiten verwechselt.

Der erhaltene Producer-Repro wurde vor der Korrektur erneut ausgeführt. RED endet mit Exit 1 und genau den beiden fehlenden lastProbe-Phasen. Die unveränderten rohen Producerzeilen sind weiterhin synthetische Offscreen-Belege. Sie sind kein realer F12-Nachweis.

| Prüfung | Exit | Beleg |
|---|---:|---|
| Reproduce-PartialSummary.ps1 gegen alten Helfer | 1 erwartet | red.exit.txt, red.stdout.txt, red-producer-repro.json |
| Derselbe Repro gegen endgültigen Helfer | 0 | final-green.exit.txt, final-green.stdout.txt, final-green-producer-repro.json |
| Kopierte unveränderte unabhängige Helfersuite | 0 | 121/121, final-green-suite.stdout.txt und helper-independent-results-v2.json |
| Zusätzliche Mark-/Alias-/Teilphasen-Grenzen | 0 | 12/12, Test-H1Boundaries.ps1, boundaries.exit.txt, boundary-results.json |

Die Prüfhilfen und suite-run.json wurden vor dem Aufruf in diesen eigenen Ordner kopiert. Die alten Verifierbelege wurden nicht überschrieben. Der erste grüne Zwischenstand nutzte eine separate Prüfung optional vorhandener ContextIds. Vor Review wurde diese Duplikation entfernt. Der endgültige Stand nutzt für alle vorhandenen Kontexte denselben bisherigen Prüfpfad und wurde erneut vollständig grün geprüft. Beide Zwischenbelege bleiben erhalten.

Die Anleitung bleibt bei sechs Schritten. Sie erklärt die gesonderte unavailableProbes-Ausgabe. Der vollständige Produktpatch, die 54 Produktquellen, der ausgelieferte Release, P1 und die Backups wurden nicht geändert. Diese beiden korrigierten Nutzerdateien benötigen nun Fixdiff-Review und eine frische unabhängige Schlussprüfung unter acceptance-scope-v2.md. Kein Commit vor deren PASS.

Fix Root Causes bestimmte die Unterscheidung zwischen nullable optionaler und erforderlicher Mark-Evidence. Prove It Works bestimmte den RED/GREEN-Nachweis mit dem tatsächlichen Producer-Repro. In-thread auf codex/gpt-6.1-sol, reasoningEffort xhigh und serviceTier default, gemäß Orchestratorvorgabe für kleine Reviewbefunde.
