R1 ergibt **zwei `warning`-Befunde zur Prüfbarkeit**. Im produktiven Restart-, Toolbar- und Diagnosecode habe ich keinen weiteren konkreten Fehler gefunden. Das ist keine Artefaktfreigabe.

1. **`warning` – Die Prozessfixture scheitert bei Wiederholung mit demselben Ausgabeordner.**

   **Location.** [Program.cs:36](C:/Users/Axel_desktop/.t3/projects/kapture/tests/RestartProcessFixture/Program.cs:36), insbesondere die Assertion in Zeile 57.

   **Ursache und Evidence.** Die Fixture verwendet feste Dateinamen `ready`, `release` und `result.json`. Sie erzeugt den Ordner, entfernt vorhandene Dateien aber nicht. Im übergebenen `final/process-cases/wait-for-exit` sind alle drei Dateien erhalten. Beim erneuten Aufruf mit diesem Ausgabeordner ist `!File.Exists(result)` in Zeile 57 deshalb bereits durch den vorherigen Lauf falsch. Zusätzlich lässt die alte `release`-Datei den neuen synthetischen Parent sofort enden. Der Gesamtprüfer verwendet denselben Ausgabeordner bei jedem Aufruf.

   Das folgt direkt aus Quellcode und vorhandenen Dateien. Ich habe keinen Wiederholungslauf gestartet.

   **Vorschlag.** Für jeden Fixturelauf einen frischen Unterordner erzeugen oder die drei eigenen Steuerdateien vor dem Prozessstart gezielt zurücksetzen. Anschließend zweimal mit demselben übergeordneten Ausgabeordner prüfen.

   **Betroffene Abnahme.** Wiederholbarer Prozessnachweis für Parent-Warten und Timeout. Der dokumentierte erste erfolgreiche Lauf wird dadurch nicht widerlegt.

2. **`warning` – Der übergebene Gesamtprüfer findet aus seinem jetzigen Speicherort das Repository nicht.**

   **Location.** [verify.ps1:4](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/implementation/verify.ps1:4). Dieser Befund betrifft den zusätzlichen Prüfbeleg außerhalb des 16-Datei-Produktpatchs.

   **Ursache und Evidence.** `$PSScriptRoot` liegt jetzt in `docs/diagnostics/2026-10-29-toolbar-r3/implementation`. Drei Elternverzeichnisse ergeben `C:\Users\Axel_desktop\.t3\projects\kapture\docs`. Zeile 5 sucht damit unter `kapture\docs\docs\diagnostics\...` nach dem Hilfsskript. Die rein lesende Pfadauflösung bestätigt, dass weder dieser Helper noch das relativ dazu berechnete Projekt existiert. Der Aufruf bricht bereits vor dem `try`-Block ab.

   **Vorschlag.** Den Checkoutpfad an den integrierten Speicherort anpassen oder als expliziten Parameter übernehmen. Den dokumentierten Aufruf anschließend aus genau diesem Verzeichnis prüfen.

   **Betroffene Abnahme.** Die im [Implementierungsbericht](C:/Users/Axel_desktop/.t3/projects/kapture/docs/diagnostics/2026-10-29-toolbar-r3/implementation/REPORT.md:55) zugesagte ausführbare Gesamtprüfung lässt sich mit dem übergebenen Skript unverändert nicht wiederholen. Die historischen Worker-Ergebnisse werden dadurch nicht widerlegt.

Die offenen Artefaktgates bleiben gesondert bestehen:

- Echter Tray-Klick auf „Neu starten“ am integrierten Produkt-Apphost. Nach Parent-Ende müssen genau eine neue Produktinstanz, derselbe EXE-Pfad, erhaltene Settings einschließlich Diagnosepräferenz und ein funktionierender Aufnahmehotkey belegt sein.
- Strg+Umschalt+F12 am echten `RegionOverlay`-HWND, einschließlich Textbearbeitung und Output-Pending. Mark, Ergebnis und Kontext müssen zusammengehören. Diagnose aus und falsche Modifier brauchen ihre Negativkontrollen.
- Sichtprüfung der Rechtsausrichtung, Clamps, vertikalen Umschaltung und des Glas-Crops auf der tatsächlichen Mixed-DPI-Anordnung.
- Unabhängige Endverifikation und Auslieferungsnachweis am Standardpfad mit Backup und eindeutiger Artefaktidentität.

Der vollständige Patch und alle 16 aktuellen Dateihashes stimmen mit dem genannten Manifest überein. HEAD bleibt `d68d01b4f4de5e5a2f76e8cbd0171350c58927d5`; der Indexdiff ist leer. Ich habe Quellcode, Tests, Entscheidungsbelege und gespeicherte Resultate gelesen, keine Tests oder Produktprozesse gestartet und keine Dateien geändert. Die Missing-Befunde in Captures 19 und 24 sind im Originalsnapshot nachvollziehbar. Ihre Ursache bleibt offen.

Das Prinzip **Prove It Works** bestimmte die Trennung zwischen gespeicherten Worker-Ergebnissen und ausstehender Produktabnahme.

Dispatch-Ledger. Review R1 in-thread auf Codex `gpt-6.1-sol`, xhigh. Keine Delegation.
