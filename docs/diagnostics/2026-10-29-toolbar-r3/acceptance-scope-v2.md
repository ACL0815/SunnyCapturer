# Verbindliche Abnahmeänderung des Nutzers

Der Nutzer hat nach dem ersten Endverifier ausdrücklich folgende Fortsetzung beauftragt. Der Tool-Zugang wird nicht repariert. Deployment erfolgt per Shell. Vor dem Beenden müssen die Fenster und der Prozesszustand der konkreten laufenden Kairos-Instanz belegen, dass kein Overlay offen ist. Der Standardordner wird vorher in einen timestampierten Geschwisterordner gesichert. Der geprüfte Release wird an den exakten Standardpfad geliefert und dort einmal gestartet. PID, Pfad und OverlayDiagnosticsEnabled=true sind nachzuweisen.

Zwei reale Abnahmegruppen werden ausdrücklich als pending user acceptance geführt. Sie werden nicht als tatsächlich bestanden ausgegeben.

1. Tray-Neustart per Nutzerklick, einschließlich neuer einzelner PID am selben Pfad und zugehöriger Livebeobachtungen.
2. Rechtsbündige Toolbar im echten Overlay. Auf ausdrückliche Nachfrage hat der Nutzer F12 am echten HWND, reale Renderwerte und tatsächliche Summarygröße dieser Gruppe zugeordnet und deren Status pending user acceptance vor dem Commit bestätigt. Der echte Aufnahmehotkey und die übrigen visuellen Toolbarfälle gehören zu diesem zusammenhängenden Bedienablauf.

Alle übrigen technischen, Quellen-, Artefakt- und Deploymentkriterien müssen grün sein. Nach bestandenem Verifier unter diesem geänderten Umfang ist der lokale Commit erlaubt. Kein Push.

Die Nutzeranleitung hat höchstens sechs Schritte. Sie enthält einen PowerShell-Einzeiler für die Prüfung nach dem Tray-Klick auf genau eine neue PID aus dem Standardpfad. Sie enthält außerdem einen Einzeiler nach einer Aufnahme. Dieser liest dieselbe letzte overlay-sessions.log-Zeile genau einmal und zeigt Auswahl, Toolbar-Bounds und ihre rechte Ausrichtung, marks/firstMarked*, reale Renderwerte sowie die UTF8-Zeilengröße. Ein Schritt verlangt Ctrl+Shift+F12 bei offenem Overlay und danach das Beenden der Aufnahme. Unbeobachtete reale Werte bleiben bis dahin offen.

Diese ausdrückliche Nutzerentscheidung ersetzt den bisherigen Blocker für Deployment und Commit. Die alte Verifier-Matrix bleibt als historischer Nachweis unverändert. Eine neue unabhängige Prüfung bewertet den angepassten Umfang und das reale ausgelieferte Standardartefakt.
