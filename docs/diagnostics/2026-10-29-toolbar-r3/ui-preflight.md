# Lesender UI-Vorlauf

Der Runner hat den computer-use-Skill sowie guidance.md und confirmations.md vollständig gelesen. `@oai/sky` lässt sich über den vorhandenen node_repl initialisieren. `list_windows` und `list_apps` funktionieren. Es wurde kein Fenster aktiviert und keine Eingabe gesendet.

Die sichtbare Fensterliste enthält kein KairosCapture-Fenster und keine Taskleiste. Der Appkatalog führt den Standardpfad ohne Fenster und mit isRunning=false. Dieser Katalogwert ist kein Prozessnachweis. Die lesende CIM-Abfrage hat PID 33224 am Standardpfad bestätigt. Der native cua_repl-Zugang liefert dieselbe begrenzte Windows-Fensterinventur.

Für die spätere Verifikation dürfen diese Inventargrenzen nicht als fehlende Kairos-Instanz interpretiert werden. Der Verifier muss die echte Prozessliste und Overlayfenster prüfen. Für den Trayzugriff kann eine gezielte native Prüfhülle erforderlich sein, falls die vorhandenen fenstergebundenen Computer-Use-APIs die Shell-Taskleiste weiter nicht anbieten. Der reale Klick und dessen Auswirkungen müssen unabhängig belegt werden. Eine fehlende UI-Automationsfläche ist kein bestandener Test.

Dieser Vorlauf ersetzt weder eine Interaktion noch Screenshot-, Overlay- oder Tray-Abnahme.
