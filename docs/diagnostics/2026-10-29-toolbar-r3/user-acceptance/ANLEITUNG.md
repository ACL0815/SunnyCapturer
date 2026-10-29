# Prüfe den echten Tray-Neustart und das Overlay

P1 ist PID **26460**, gestartet am 29.10.2026 um 13:14:37.6170047 CET. Verwende PowerShell 7.5 oder neuer. Die folgenden Prüfungen lesen nur Prozesse und Logs. Beide Bediengruppen bleiben bis zu deiner Beobachtung offen.

1. Klicke am echten Kairos-Tray-Icon auf **Neu starten**. Warte fünf Sekunden. Prüfe, dass genau ein Tray-Icon sichtbar bleibt und die Einstellungen erhalten sind.

2. Führe danach diesen Einzeiler aus. Er verlangt genau eine neue PID nach P1 aus dem Standardpfad, den R3-DLL-Hash und unveränderte Settings. Ein Exitcode 2 oder `NOT ACCEPTED` bedeutet eine offene oder fehlgeschlagene Prüfung.

   ```powershell
   & 'C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-toolbar-r3\user-acceptance\Test-TrayRestart.ps1' -BaselinePid 26460 -BaselineStartUtc '2026-10-29T12:14:37.6170047Z'
   ```

3. Öffne mit **Strg+Alt+A** eine echte Aufnahme. Ziehe eine Auswahl und prüfe die Toolbar am rechten Auswahlrand. Verschiebe und vergrößere die Auswahl bis an beide seitlichen Ränder und den unteren Rand. Prüfe Clamps, den Wechsel über die Auswahl und den passenden Glas-Ausschnitt. Wiederhole auf Monitoren mit unterschiedlicher Skalierung, falls vorhanden.

4. Lasse das echte Overlay geöffnet. Drücke **Ctrl+Shift+F12 genau einmal** und warte zwei Sekunden ohne weitere Eingaben. Beende danach die Aufnahme. Wiederhole für weitere Monitorfälle jeweils Schritte 3 bis 5 mit einer neuen Aufnahme und genau einer Markierung.

5. Führe nach jeder beendeten Aufnahme diesen Einzeiler innerhalb von zehn Minuten aus. Er liest die letzte Logzeile einmal als Bytes. Er zeigt Build, Prozess, Capture, Zeilenhash, marks und firstMarked*, passende Evidence- und Kontext-IDs sowie Auswahl, Toolbar, Clamps, Flip, Crop und Renderwerte mit Statuscodes aus derselben Probephase. `jsonBytes` zählt JSON ohne Zeilenende. `storedLineBytes` zählt die gespeicherte Zeile einschließlich des tatsächlich gefundenen CRLF. Eine später abgebrochene unmarkierte Probe steht gesondert unter `unavailableProbes` und ersetzt den gültigen Mark-Befund nicht. Alte oder fehlende Zeilen erhalten keine R3-Abnahme.

   ```powershell
   & 'C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-toolbar-r3\user-acceptance\Show-OverlaySession.ps1'
   ```

6. Gib dem Lead beide Ausgaben und deine sichtbaren Beobachtungen weiter. Nenne Monitor und Skalierung je Aufnahme sowie fehlende Toolbar, falsche Position oder Crop-Abweichungen. Der Lead ordnet F12 zusätzlich dem gruppierten `SnapshotRequested` im Verboselog zu und dokumentiert das Ergebnis der beiden Bedienprüfungen.
