# Integrierter Prüfeinstieg

verify.ps1 ist der ausführbare Einstieg. RepositoryRoot benennt den Checkout ausdrücklich. Der korrigierte Runner validiert das Produktprojekt an diesem Pfad und protokolliert seinen tatsächlichen eigenen Pfad samt Hash.

Der vollständige integrierte Lauf steht unter runs/4ea26d2fe0ec44e0b5bb2547a8be14ef. Er besteht mit Exit 0. Der Bericht ../integrated-runner-result.json enthält den tatsächlichen Runnerhash und alle Kommandocodes. Der Produktstand dieses Laufs entspricht Fixrunde 1 vor der nachfolgenden Hover-Korrektur aus Review R2.

REPORT.md und die übrigen Manifeste beschreiben den ursprünglichen Workerlauf unter t3-3063fea9. identity.ps1, package.cjs und summarize.cjs sind dessen erhaltene Erzeugungshilfen mit historischen Pfaden. Sie sind kein portabler Prüfeinstieg und werden bei der integrierten Wiederholung nicht ausgeführt. Historische Ergebnisdateien und ihre Herkunft werden nicht umgeschrieben.
