# Unabhängiger Abgleich des historischen Berichts

Geprüft wurden ausschließlich `C:/Users/Axel_desktop/AppData/Local/KairosCapture/logs-snapshot-20261022-1649/overlay-diagnostics.log.previous` und `overlay-diagnostics.log`. Es gab keinen Zugriff auf Live-Logs, ursprüngliche Logdateien oder andere Snapshots. Beide SHA-256-Werte stimmen vor und nach dem Lesen mit dem Auftrag überein. Der [maschinenlesbare Nachweis](historical-evidence.json) enthält Datei und Zeile für Ereignisse und Geometrie. [51 zusätzliche Faktenassertionen](report-contract-check.json) gleichen die konkreten Berichtaussagen unabhängig ab.

Alle 13668 JSON-Zeilen sind parsebar. 304 Batches haben alle Parts, konstante Envelopewerte und einen Complete-Abschluss. `writeFailures` und `lastWriteCode` sind durchgehend null. Diese Integrität gilt für den erhaltenen Ausschnitt. Sie belegt keine vollständige Aufbewahrung des angefragten Fensters.

Die Rohzeiten liegen zwischen `2026-10-22T14:51:10.2677741+00:00` und `2026-10-22T14:51:34.7830933+00:00`. Europe/Berlin hat an diesem Datum UTC+02:00. Das ist 16:51:10.2677741 bis 16:51:34.7830933 CEST. Der bestätigte Fehler gegen 16:49 fehlt. Der Verzeichnisname ist kein Zeitbeleg. Es gibt in diesem Snapshot keine weiteren Sessions des angefragten lokalen Fensters von 16:45 bis 16:52.

Capture | Erhaltene CEST-Zeit | Konkrete Dateizeilen | Zulässige Aussage
--- | --- | --- | ---
38 | 16:51:10.2677741 bis 16:51:11.5994315 | previous 1 bis 3747, seq 55 bis 137 | Anfang mitten in Dragging. Sessionbeginn und Captureanforderung fehlen. MouseUp, Ready und Close sind erhalten.
39 | 16:51:12.6181659 bis 16:51:13.7622047 | previous 3748 bis 4541, seq 1 bis 18 | Created bis WindowClosed. Empty, keine Auswahlgeste, kein CaptureRequested und kein Ready.
40 | 16:51:27.3136721 bis 16:51:30.1503779 | previous 4542 bis 10027, seq 1 bis 122 | Created bis WindowClosed, eine Auswahl, CaptureRequested erfolgreich in Zeile 5201, MouseUp und Ready.
41 | 16:51:33.0470006 bis 16:51:34.7830933 | previous 10028 bis 10551, danach log 1 bis 3117, seq 1 bis 81 | Created bis WindowClosed. Erfolgreiches CaptureRequested in log Zeile 136. Die Rotation liegt zwischen vollständigen Ereignissen.

`previous` bezeichnet stets `overlay-diagnostics.log.previous`. `log` bezeichnet stets `overlay-diagnostics.log` im genannten Snapshot.

Capture und Datei | Erstes Ready | GestureEnded | CaptureLost | Rendered in Ready | ToolbarMeasured | Closing
--- | --- | --- | --- | --- | --- | ---
38 previous | 3106 | 3196 | 3242 | 3288 | 3334 | 3380
40 previous | 9386 | 9476 | 9522 | 9568 | 9614 | 9660
41 log | 2476 | 2566 | 2612 | 2658 | 2704 | 2750

Alle drei Auswahlgesten enden mit MouseUp, ohne verbleibende Geste und mit aktivem Fenster. Danach verliert Overlay die absichtlich freigegebene Mauscapture. Die Deaktivierung folgt erst auf Closed. Für Capture 39 entsprechen Closed und Deactivated previous 4317 und 4452. Für 38 sind es 3518 und 3656, für 40 9798 und 9936, für 41 log 2888 und 3026. `ContentRendered data=0` von 40 in previous 5021 ist der Rückgabewert von Activate, kein Renderfehler. Der Zustand ist dort bereits active=true.

Capture | GestureBegan bis Ende | Ende bis CaptureLost | Ende bis Rendered | Ende bis ToolbarMeasured | Ready bis Closing
--- | --- | --- | --- | --- | ---
38 | Beginn fehlt | 2,8893 ms | 5,0647 ms | 7,6604 ms | 887,4670 ms
40 | 571,2346 ms | 2,2756 ms | 6,5186 ms | 10,0808 ms | 1045,8708 ms
41 | 338,3725 ms | 1,7655 ms | 4,2061 ms | 8,7511 ms | 759,5936 ms

Diese Werte wurden aus den monotonen Ticks bei 10000000 Hz nachgerechnet. Sie messen Ereignisabstände und keine Bildschirm- oder Eingabelatenz. Die Rendered-Snapshots haben tatsächliche Toolbargröße null und ungültiges Arrangement. Erst ToolbarMeasured zeigt volle Anordnung. Das belegt keine dauerhaft fehlende Toolbar. Der Marker stammt vom FrameChrome und ist kein sichtbarer Toolbar-Pixelbeleg.

Capture | Auswahl in Scene-Koordinaten | Historische Toolbar auf Bildschirm | Geometriebeleg
--- | --- | --- | ---
38 | 5199,175,1224,962 | 1359,1149,1020,54 | previous 3344 und 3390
40 | 6122,315,1486,1018 | 2282,1345,1020,54 | previous 9624 und 9670
41 | 4762,380,894,860 | 922,1252,1020,54 | log 2714 und 2760

Bei ToolbarMeasured und Closing stimmen gemessene und berechnete Rechtecke überein. Die drei historischen Toolbars liegen zwölf Pixel unter der Auswahl, vollständig auf dem primären Monitor. Visibility, IsVisible, effektive Opazität 1 und gültige ActualSize belegen Layout, keine Präsentation. Keine erhaltene Auswahl prüft Oberhalb-Platzierung.

Historisch aufgezeichnet sind ein virtueller Desktop von -3840,0 mit 7680 mal 2160, Fenster-DPI 96, identische Abbildungsmatrizen, ein primärer 96-DPI-Monitor und ein sekundärer 144-DPI-Monitor. Beispiele stehen in previous 3289 bis 3290 und 3331 bis 3332, previous 4228 bis 4229 und 4269 bis 4270, previous 9569 bis 9570 und 9611 bis 9612 sowie log 2659 bis 2660 und 2701 bis 2702. Keine dieser Sessions belegt einen DPI-Wechsel oder eine falsche Platzierung. Die heutigen Monitore des Fixtures werden nicht rückwirkend auf diesen Snapshot übertragen.

Run ist `e0e21dbd-db73-4473-aac8-c8b874a763d6`, Prozess 64188 mit Start `2026-10-21T15:31:22.6098923Z`. `build=0e662fac-0880-4e6f-a064-1d9cb56e2fe8` ist eine Modul-MVID. Sie ist keine Commit-SHA und belegt keine Zuordnung zum früheren Quellcommit. Der Bericht kennzeichnet Quellzeilen als Bezug auf die ursprüngliche Merge-base. Die entsprechenden aktuellen Verträge wurden zusätzlich gelesen.

Keine der vier Sessions erhält ein visuelles Erfolgs- oder Fehlerlabel. 39 ist ohne Auswahl kein belegter Toolbar-Ausfall. Der Nutzerbericht zu funktionierenden Versuchen erlaubt keine Zuordnung zu 38, 40 oder 41. Screenpipe wurde durch den Nutzerkontext ausgeschlossen. Das ist kein Prozessbeweis aus diesen Logs. Historische Ursache und tatsächlicher Fehler gegen 16:49 bleiben OPEN. Es wurde kein historischer Produktfix vorgenommen.
