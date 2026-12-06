# Integriere den uncommitteten Patch

Die Basis ist `d68d01b4f4de5e5a2f76e8cbd0171350c58927d5`. [product.patch](product.patch) enthält ausschließlich die geänderten und neu hinzugefügten Files unter `src` und `tests`. Generierte Belege und Stagingdateien sind ausgeschlossen. [patch-manifest.json](patch-manifest.json) hält Patchhash und Quellhashes fest. [diffstat.txt](diffstat.txt) enthält die vollständige Dateiliste mit Änderungsumfang.

Prüfe den Patch im Parent gegen dessen noch uncommitteten Zustand. Führe die folgenden Befehle erst im Integrationsschritt des Hauptchats aus.

```powershell
git -C 'C:\Users\Axel_desktop\.t3\projects\kapture' apply --check 'C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-627f68b5\docs\diagnostics\2026-10-29-toolbar-r3-implementation\product.patch'
git -C 'C:\Users\Axel_desktop\.t3\projects\kapture' apply 'C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-627f68b5\docs\diagnostics\2026-10-29-toolbar-r3-implementation\product.patch'
```

`git apply` verwendet hier weder `--index` noch `--cached`. Neue Quell- und Testfiles bleiben unversioniert. Die Parent-Belege unter `docs/diagnostics/2026-10-29-toolbar-r3` werden nicht verändert.

Lasse danach den unabhängigen Endverifier das integrierte Artefakt prüfen. Die offenen UI- und Deploymentprüfungen stehen im [Implementierungsbericht](REPORT.md). Ein erneuter Build im Parent kann wegen anderer Quellpfade eine andere deterministische MVID erzeugen. Verwende dafür ein neues Manifest. Commit und Deployment bleiben bis zur Freigabe des Hauptchats geschlossen.
