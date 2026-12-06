# Ursachenanalyse der fehlenden Toolbar vom 29. Oktober 2026

## Ergebnis

Die Ursache ist offen. Am besten passen erstens ein verloren gegangener oder verzögerter Update-Bereich zwischen WPF und der Bildschirmkomposition, zweitens eine Störung beim Rendern der Toolbar-Effekte und drittens ein größen- oder geräteabhängiger Renderpfad des monitorübergreifenden Fensters. Keine der drei Ursachen ist durch die vorhandenen Daten bewiesen.

Die zwei Fehlproben sprechen gegen einen einfachen Layout-, Fokus- oder Z-Order-Fehler. Bei beiden sind die ausgewerteten Toolbar-Pixel mit dem abgedunkelten eingefrorenen Hintergrund vereinbar, während zwei Kontrollbereiche an den Auswahl-Handles stimmen. Der WPF-Referenzbaum konnte die Toolbar rendern. Das grenzt den Fehler auf einen Unterschied zwischen diesem Referenzpfad und der Bildschirmaufnahme ein. Es beweist weder, dass jedes Toolbar-Pixel fehlte, noch an welcher Stelle der Unterschied entstand.

Die Messung von Capture 19 erfolgte am 25. Oktober um 00:31:54.861 CEST, nicht um 00:31:44. Letzteres ist der Sitzungsbeginn. Bei Capture 24 liegt die Messung um 00:35:30.723 CEST, der Sitzungsbeginn um 00:35:27. Die entsprechenden UTC-Zeiten sind am 24. Oktober 22:31:54.861 und 22:35:30.723. Alle Zeitvergleiche berücksichtigen die damals noch gültige Sommerzeit.

## Umfang und Beweiskette

Die einzige geschriebene Datei ist dieser Bericht. Es wurden keine Builds, Git-Schreiboperationen, Änderungen an Windows-Einstellungen oder bewussten Starts oder Stopps von Anwendungen oder Diensten vorgenommen. Die System- und Registry-Abfragen waren lesend.

Die maßgebliche Datei ist %LOCALAPPDATA%\KairosCapture\logs-snapshot-20261029-missing\overlay-sessions.log. Sie enthält 24 JSON-Zeilen mit demselben Run e6f8b5dd-4233-403a-909f-1f17496bf55e, Prozess 72288 und Build-MVID 74acdb64-0cee-48c5-9037-311c89dda4aa. Prozessbeginn ist 2026-10-24T15:23:27.4445682Z. Die Zählung über alle Sitzungen ergibt 15 Drawn-, zwei Missing-, keine Ambiguous- und 35 Unknown-Ergebnisse. Das sind Ergebniszählungen, keine Ausfallrate. Unknown umfasst auch Abschluss- und abgebrochene Prüfungen.

Die MVID der archivierten Datei artifacts/KairosCapture-toolbar-diagnostics-20261024-r2/KairosCapture.dll stimmt mit dem Log überein. Ihr SHA-256 ist 96DA3909F96C505667A326EA307FE37C882CA298443BE878DE7195139C51BE5A und stimmt mit [dem Release-Manifest](2026-10-24-toolbar-r2/release-manifest.json) überein. Die aktuellen Dateien RegionOverlay.cs, RegionOverlay.Diagnostics.cs, RegionOverlay.ToolbarDiagnostics.cs, ToolbarScreenProbe.cs, ToolbarProbeReference.cs und KairosCapture.csproj stimmen per SHA-256 mit [dem dokumentierten Quellstand des Releases](2026-10-24-toolbar-r2/source-after-off-fix.json) überein. Für andere hier angesprochene Dateien ist diese Quellzuordnung nicht separat durch Hashvergleich nachgewiesen.

Die zwei ausführlichen Dateien im Snapshot gehören zu Prozess 33224 und einem Run vom 28. und 29. Oktober. Sie enthalten die Detailereignisse der Captures 19 und 24 nicht. Insbesondere lassen sich daraus keine damaligen Gestenzeitpunkte oder die zeitliche Entwicklung des konkreten Fehlbilds rekonstruieren. Die frühere [Untersuchung vom 22. Oktober](2026-10-22-toolbar-missing.md) und die [Runde 2](2026-10-24-toolbar-r2/how-report.md) beschreiben den Diagnosepfad und seine Grenzen.

## Vergleich der Sitzungen

Alle Koordinaten in der Tabelle sind physische Bildschirmkoordinaten. Die Reihenfolge der nativen Felder lautet visible, cloaked, topmost, foreground, foregroundOwnProcess, occluded und windowDpi. Alle Statusfelder sind Known und alle zugehörigen Fehlercodes 0. Die Werte vor und nach der Aufnahme stimmen jeweils überein.

| Capture und Probe | Zeitpunkt CEST | Toolbar-Rechteck | Ergebnis | Unterscheidbare Pixel: present / absent | Kontrollbereiche | Native Felder vor und nachher | Aufnahmedauer |
|---|---|---|---|---|---|---|---:|
| 1, letzte Probe | 24.10. 17:24:09.494 | 1262, 1017, 1020, 54 | Drawn | 2930: 2920 / 0 | nicht für Drawn geprüft | 1, 0, 1, 1, 1, 0, 96 | 23,30 ms |
| 9, letzte Probe | 24.10. 20:04:16.903 | -2702, 2581, 1020, 54 | Drawn | 1566: 1556 / 0 | nicht für Drawn geprüft | 1, 0, 1, 1, 1, 0, 96 | 25,60 ms |
| 18, letzte Probe | 25.10. 00:31:40.450 | -1839, 2030, 1020, 54 | Drawn | 3052: 3040 / 6 | nicht für Drawn geprüft | 1, 0, 1, 1, 1, 0, 96 | 22,67 ms |
| 19, erste Missing-Probe | 25.10. 00:31:54.862 | 1513, 1050, 1020, 54 | Missing | 1378: 0 / 1378 | 2 von 2 | 1, 0, 1, 1, 1, 0, 96 | 45,31 ms |
| 19, letzte Probe | 25.10. 00:32:17.309 | 916, 1238, 1020, 54 | Drawn | 1186: 1174 / 0 | nicht für Drawn geprüft | 1, 0, 1, 1, 1, 0, 96 | 20,19 ms |
| 24, erste Missing-Probe | 25.10. 00:35:30.723 | -1131, 1524, 1020, 54 | Missing | 3051: 0 / 3051 | 2 von 2 | 1, 0, 1, 1, 1, 0, 96 | 24,31 ms |

Der Algorithmus gibt Drawn vor dem Kontrollvergleich zurück. ControlsMatched = 0 bei Drawn bedeutet deshalb nicht, dass dort die Kontrollen fehlgeschlagen sind. Für Missing verlangt der Code unter anderem zwei passende Kontrollfelder, eine gültige Monitorabdeckung, ein stabiles Fenster und ein nicht minimiertes Fenster. Iconic wird in den serialisierten Vorher- und Nachher-Feldern nicht einzeln ausgegeben. Der Missing-Zweig setzt jedoch voraus, dass es bei beiden Prüfungen Known und 0 war. Die Status- und Geometrieprüfung steht in [ToolbarScreenProbe.cs](../../src/KairosCapture/Capture/ToolbarScreenProbe.cs#L85).

Die Probe vergleicht drei getrennte 32-mal-32-Pixel-Bereiche innerhalb der Toolbar, nicht jedes Pixel des 1020-mal-54-Rechtecks. Sie verwendet GetDC und BitBlt mit CAPTUREBLT. Die Referenz für absent ist das abgedunkelte eingefrorene Desktopbild. Die Referenz für present entsteht mit VisualBrush und RenderTargetBitmap aus der WPF-Szene. Die Referenz wird vor und nach der Bildschirmaufnahme erneut erstellt und auf Gleichheit geprüft. Das ist starke Evidenz für einen Unterschied zwischen WPF-Referenz und GDI-Aufnahme. Ein Fehler des Aufnahmewegs oder ein nicht präsentierter Frame bleibt möglich. Die Methode steht in [ToolbarProbeReference.cs](../../src/KairosCapture/Capture/ToolbarProbeReference.cs#L23) und [ToolbarScreenProbe.cs](../../src/KairosCapture/Capture/ToolbarScreenProbe.cs#L175).

Capture 19 hat drei Ready-Eintritte, 18 Kompositions-Callbacks mit 18 unterschiedlichen Zeitstempeln und über die Sitzung verteilt drei Drawn-, ein Missing- und zwei Unknown-Ergebnisse. Die letzte Drawn-Probe liegt 22,45 Sekunden nach Missing an einem anderen Rechteck. Die Werte beweisen deshalb eine spätere erfolgreiche Darstellung innerhalb derselben Sitzung, aber keine spontane Erholung derselben unveränderten Auswahl.

Capture 24 hat einen Ready-Eintritt und drei verschiedene Kompositions-Zeitstempel während des Wartens. Die letzte Ergebniszeile ist Unknown/Closed. Das zuvor separat gespeicherte firstMissing bleibt ein gültiges Missing und darf nicht durch den Abschlusszustand ersetzt werden. Eine Wiederholungsprobe bei unveränderter Auswahl fehlt. Beide Captures enthalten keine manuelle Markierung.

Die Summen chromeOnRenderAfterReady und compositionCallbacksDuringWait sind Sitzungszähler. Insbesondere lassen sich die 18 Callbacks bei Capture 19 nicht alle der Missing-Probe zuordnen. FrameChrome.OnRender zeichnet Auswahlrahmen und Handles, nicht die Toolbar. CompositionTarget.Rendering läuft laut [Microsoft-Dokumentation](https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.compositiontarget.rendering) vor dem Rendern und bestätigt keine tatsächliche Bildschirmpräsentation. Drei verschiedene Callbacks widerlegen somit keine Present-Verzögerung.

Die summierte Referenzerstellung und deren Recheck dauern bei Capture 19 95,06 beziehungsweise 77,90 ms über mehrere Versuche. Der längste einzelne Referenz-Callback dauert 10,19 ms. Capture 24 meldet 14,16 und 16,87 ms sowie höchstens 5,57 ms pro Callback. Capture 18 mit Drawn meldet 16,83 und 14,16 ms sowie höchstens 5,98 ms. Die Sitzungswerte sind keine einzelnen Frame- oder Präsentationslatenzen. Die Unterschiede belegen keine Ursache.

Das letzte WPF-Ready-Snapshot von Capture 24 zeigt Visible, IsVisible = true, effektive Opacity 1 und 1020 mal 54 Pixel am gleichen Rechteck wie die Fehlprobe. Es wurde etwa 1,4 Sekunden nach der Fehlprobe aufgenommen und ist kein zweiter Pixelbefund. Bei Capture 19 gehört lastReady zu einem späteren, anderen Rechteck. Die genauen Visible- und Opacity-Werte am ersten Missing lassen sich aus diesem letzten Sitzungsfeld allein nicht rekonstruieren. Die Referenzerstellung verlangte aber ein gültiges Measure und Arrange sowie drei sichtbare bedienbare Button-Bereiche. Der Diagnosepfad prüfte außerdem den Gültigkeitsschlüssel erneut.

Alle 24 End-Snapshots melden dasselbe Overlay-Rechteck (-3840, 0, 7680, 3760), Window-DPI 96 und Prozess- und Thread-Awareness 2 mit PerMonitorV2 = 1. Die Fenstersichtbarkeit im End-Snapshot ist nach dem Schließen 0. Bei den beiden tatsächlichen Missing-Proben ist sie vorher und nachher 1. Das widerspricht sich nicht.

| Monitor laut Vorfallslog | Bildschirmrechteck | DPI | Einordnung |
|---|---|---:|---|
| Primär | 0, 0, 3840, 1600 | 96 | Missing 19 und Drawn 1 sowie spätere Drawn-Probe 19 |
| Unten | 0, 1600, 3840, 2160 | 240 | Keine Zuordnung eines hier ausgewerteten gespeicherten Missing |
| Links | -3840, 541, 3840, 2160 | 144 | Missing 24 sowie Drawn 9 und 18 |

Ein bestimmter Monitor oder eine feste Position erklärt diese Befunde nicht. Zwei Fehler auf verschiedenen Monitoren und erfolgreiche Proben auf denselben Monitoren belegen aber auch nicht, dass Position, DPI oder Monitorübergänge überhaupt keinen Einfluss haben.

### Übersicht aller 24 Sitzungen

Die Tabelle zeigt alle gespeicherten Ergebniszählungen. Die Spalte Callbacks enthält die Gesamtzahl und die Zahl unterschiedlicher Zeitstempel. Ambiguous ist in jeder Sitzung 0. Ein Unknown ist kein Fehlernachweis. Die Zusammenfassung speichert nicht für jedes frühere Drawn-Ergebnis alle Einzelheiten; bei einem späteren Unknown/Closed kann eine vorherige Drawn-Probe nur noch in der Zählung stehen.

| Capture | Ready-Eintritte | Drawn | Missing | Unknown | Callbacks | Letztes Ergebnis |
|---:|---:|---:|---:|---:|---:|---|
| 1 | 1 | 1 | 0 | 0 | 3 / 3 | Drawn |
| 2 | 1 | 0 | 0 | 3 | 8 / 8 | Unknown/Closed |
| 3 | 1 | 1 | 0 | 1 | 3 / 3 | Unknown/Closed |
| 4 | 1 | 1 | 0 | 1 | 3 / 3 | Unknown/Closed |
| 5 | 1 | 1 | 0 | 1 | 3 / 3 | Unknown/Closed |
| 6 | 2 | 1 | 0 | 2 | 6 / 6 | Unknown/Closed |
| 7 | 1 | 1 | 0 | 1 | 3 / 3 | Unknown/Closed |
| 8 | 1 | 0 | 0 | 2 | 3 / 3 | Unknown/Closed |
| 9 | 1 | 1 | 0 | 0 | 3 / 3 | Drawn |
| 10 | 1 | 1 | 0 | 1 | 3 / 3 | Unknown/Closed |
| 11 | 1 | 0 | 0 | 2 | 3 / 3 | Unknown/Closed |
| 12 | 2 | 0 | 0 | 2 | 6 / 6 | Unknown/Closed |
| 13 | 2 | 0 | 0 | 2 | 6 / 6 | Unknown/Closed |
| 14 | 2 | 0 | 0 | 2 | 4 / 4 | Unknown/Closed |
| 15 | 2 | 0 | 0 | 2 | 6 / 6 | Unknown/Closed |
| 16 | 2 | 0 | 0 | 2 | 4 / 4 | Unknown/Closed |
| 17 | 3 | 1 | 0 | 2 | 9 / 9 | Unknown/Closed |
| 18 | 1 | 1 | 0 | 0 | 3 / 3 | Drawn |
| 19 | 3 | 3 | 1 | 2 | 18 / 18 | Drawn |
| 20 | 1 | 0 | 0 | 2 | 3 / 3 | Unknown/Closed |
| 21 | 1 | 0 | 0 | 2 | 3 / 3 | Unknown/Closed |
| 22 | 1 | 1 | 0 | 1 | 3 / 3 | Unknown/Closed |
| 23 | 1 | 1 | 0 | 1 | 3 / 3 | Unknown/Closed |
| 24 | 1 | 0 | 1 | 1 | 3 / 3 | Unknown/Closed |

## Windows-Fakten und ihre Grenzen

Die folgenden Fakten stammen aus lesenden Abfragen am 29. Oktober nach einem Neustart. Sie beschreiben nicht automatisch den Zustand am 25. Oktober. Der Rechner wurde laut Win32_OperatingSystem am 28. Oktober um 22:02:10 CET gestartet.

| Befund | Ergebnis | Lesender Beleg |
|---|---|---|
| Windows | Windows 11 Pro, Version 10.0.26300, 64 Bit | Befehl W1 |
| GPU | Win32_VideoController und Win32_PnPSignedDriver melden eine AMD Radeon RX 5700 XT mit Treiber 32.0.21045.5002 von Advanced Micro Devices, Inc., Treiberdatum 17.08.2026, INF oem33.inf. Eine zweite GPU erschien in diesen Abfragen nicht. | W1 |
| Bildwiederholrate | Win32_VideoController meldet aktuell 3840 mal 2160 bei 60 Hz. Das ist eine Controller-Angabe und keine verlässliche Tabelle der aktuellen oder historischen Modi aller Monitore. | W1 |
| Monitorinventar | WmiMonitorID meldet aktuell zwei aktive Kennungen, PHL 328E1 und GSM 38GN950. Screen.AllScreens meldet im Kontext der lesenden PowerShell nur DISPLAY1 mit 2560 mal 1440. Die Abfragen liefern damit keine gemeinsam verifizierte aktuelle Monitorzuordnung. DPI-Virtualisierung oder der Desktopkontext können unterschiedliche Sichtweisen erzeugen; die konkrete Ursache ist hier nicht festgestellt. Das Vorfallslog belegt für den 25. Oktober drei Monitore. | W2 |
| .NET und WPF | Installiert sind aktuell unter anderem Microsoft.NETCore.App und Microsoft.WindowsDesktop.App 10.0.12. Die archivierte Runtimeconfig fordert net10.0 und beide Frameworks ab 10.0.0. Welche Patchversion Prozess 72288 damals tatsächlich lud, ist nicht aufgezeichnet. | W3 |
| HAGS | HwSchMode existiert unter GraphicsDrivers aktuell nicht. Daraus lässt sich der effektive HAGS-Status nicht sicher bestimmen. | W4 |
| MPO | Unter HKLM\SOFTWARE\Microsoft\Windows\Dwm existiert aktuell kein OverlayTestMode. Das beweist weder, dass MPO aktiv ist, noch den Status während des Vorfalls. | W4 |
| WPF-Beschleunigung | HKCU\Software\Microsoft\Avalon.Graphics existiert aktuell ohne Werte, insbesondere ohne DisableHWAcceleration. RenderCapability.Tier, ProcessRenderMode und HwndTarget.RenderMode des damaligen Prozesses sind nicht protokolliert. Tier ist eine Fähigkeitsklasse und kein Nachweis, wie jedes einzelne Element tatsächlich gerendert wurde. | W4 |
| GPU-Präferenz | Unter UserGpuPreferences steht aktuell nur eine explizite Anwendungseinstellung für MPC-HC. Eine explizite KairosCapture-Einstellung wurde dort nicht gefunden. | W4 |
| HDR und VRR | DirectXUserGlobalSettings enthält aktuell AutoHDREnable=1 und SwapEffectUpgradeEnable=1. Das ist eine globale Präferenz, kein Beweis für aktives HDR auf einem bestimmten Monitor oder für den damaligen Zustand. Aktives HDR, Auto-HDR pro Monitor und VRR konnten nicht bestimmt werden. Der lesende Zugriff auf GraphicsDrivers\Configuration wurde verweigert. | W4 und W5 |
| Transparenz und Animation | EnableTransparency = 1 und MinAnimate = 1. Letzteres betrifft die Animation beim Minimieren und Maximieren und belegt nicht den Gesamtstatus aller Windows-Animationen. VisualFXSetting ist unter dem geprüften Schlüssel nicht vorhanden. | W4 |
| Laufende Overlays und Hilfsprogramme | Zum Abfragezeitpunkt liefen RadeonSoftware, Microsoft Teams und KairosCapture. In der Namenssuche erschienen keine Prozesse mit Screenpipe-, OBS-, Magnify-, GameBar-, Discord-, Steam-, RTSS-, ShareX- oder Snagit-Namen. Dies ist weder ein vollständiger Hook-Nachweis noch eine Aussage über den 25. Oktober. | W6 |

Die QueryDisplayConfig-API kann Displaypfade und Modi in einem geeigneten Desktopkontext liefern. Mit DisplayConfigGetDeviceInfo lassen sich weitere gerätebezogene Angaben abfragen. Ein entsprechender Messwert pro Monitor liegt für den Vorfall nicht vor. Die API und ihre Kontext- und DPI-Grenzen sind in [Microsofts QueryDisplayConfig-Dokumentation](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-querydisplayconfig) beschrieben.

### Ereignisprotokolle

Die aktivierten System- und Application-Protokolle reichen derzeit bis vor den 24. Oktober zurück. Für 25. Oktober, 00:28 bis 00:38 CEST, lieferte die vollständige Zeitfilterabfrage in beiden Protokollen keine Ereignisse. Im erweiterten Fenster 24. Oktober 23:00 bis 25. Oktober 01:00 fanden sich zehn System- und 14 Application-Ereignisse. Darunter war kein Treffer auf die geprüften Display-, DWM-, DxgKrnl-, AMD-, TDR-, Display-Driver- oder LiveKernelEvent-Muster. Das belegt keinen aufgezeichneten Treiberreset um die zwei Fehlproben. Es schließt einen nicht protokollierten Grafikfehler nicht aus.

Die aktuell vorhandenen Diagnosekanäle Microsoft-Windows-Dwm-Udwm, Dwm-Redir, Dwm-Dwm, Dwm-Core, Dwm-Compositor und Dwm-API sowie DxgKrnl/Diagnostic, /Performance, /Power und /Contention sind deaktiviert. Es lagen dort keine auswertbaren Ereignisse vor. In den geprüften zugänglichen WER-Archiv- und Queue-Verzeichnissen gab es anhand des Verzeichnisnamens und LastWriteTime keine passende LiveKernel-, DWM- oder Kairos-Meldung im Zeitfenster 23:00 bis 01:00. Der benutzerspezifische WER-Pfad war nicht vorhanden oder nicht zugänglich. Diese Suche ist keine vollständige forensische WER-Auswertung. Das gesicherte application.log enthält im UTC-Fenster 22:28 bis 22:38 keine Zeilen.

## Renderpfad des Overlays

[CaptureService.cs](../../src/KairosCapture/Capture/CaptureService.cs#L53) blendet das Owner-Fenster aus, ruft DwmFlush vor der Desktopaufnahme auf, erstellt das Overlay und zeigt es modal mit ShowDialog. Dieses DwmFlush bestätigt nicht die spätere Toolbar-Präsentation.

[RegionOverlay.cs](../../src/KairosCapture/Capture/RegionOverlay.cs#L114) setzt WindowStyle.None, Topmost, einen schwarzen Hintergrund und ein einziges Canvas über die virtuellen Desktopgrenzen. Der Konstruktor setzt AllowsTransparency nicht. Der implizite Window-Style in Theme.xaml setzt es ebenfalls nicht. Der [WPF-Quelltext](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs) registriert dafür den Standardwert false. Die Behauptung, dieses Overlay sei allein wegen AllowsTransparency ein per-pixel-alpha Layered Window, wird daher vom untersuchten Quellpfad nicht gestützt. Der tatsächliche WS_EX_LAYERED-Bitwert des Vorfalls ist nicht protokolliert und bleibt zu messen. Das separate Popup in Theme.xaml verwendet AllowsTransparency; es ist nicht die Toolbar selbst.

Die Szene enthält das eingefrorene Vollbild, den Editor, FrameChrome und anschließend die Toolbar. RefreshRegion setzt im Ready-Zustand die Toolbar auf Visible und ruft PositionToolbar auf. Diese Methode misst die Toolbar, setzt Position und Clip, erzeugt für den Hintergrund ein CroppedBitmap und weist es _glassImage zu. Das Bild erhält BlurEffect und BitmapCache. Ein getrenntes Geschwisterelement _toolbarSurface trägt die eigentlichen Bedienelemente. Sein GlassPanel-Style setzt einen DropShadowEffect. Ein isolierter Fehler nur im Hintergrundbild erklärt daher nicht ohne zusätzliche Wirkung das gleichzeitige Fehlen der Buttons. Der runde Clip betrifft dagegen den gemeinsamen Toolbar-Inhalt.

Das Fenster umfasst 28.876.800 Pixel. Ein einzelner 32-Bit-Puffer dieser Größe benötigt rechnerisch etwa 110,16 MiB, ohne weitere Puffer, Caches und Metadaten. Das ist eine Größenordnung, keine Messung des tatsächlichen Grafikspeichers. Die Toolbar selbst ist 1020 mal 54 Pixel groß. Ein Überschreiten einer konkreten Hardware-Texturgrenze oder ein Allocation-Fehler ist nicht nachgewiesen. Laut [Microsofts WPF-Rendering-Tiers-Dokumentation](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/graphics-rendering-tiers) können Oberflächen oberhalb einer gerätespezifischen Texturgrenze auf Software-Rendering zurückfallen. Die Dokumentation nennt keine für diesen Rechner gemessene Grenze.

## Priorisierte Hypothesen

### 1. Unvollständiger oder verzögerter Update-Bereich im WPF- bis DWM-Pfad

**Dafür.** Die Bedienelemente existieren im WPF-Referenzbild, die GDI-Probe sieht an den unterscheidbaren Stellen nur den Zustand ohne Toolbar, und die FrameChrome-Kontrollen bleiben sichtbar. Das passt zu einem partiell nicht aktualisierten Bereich. RefreshRegion ändert Visibility, Position, Clip und Bildquelle innerhalb desselben Ablaufs; eine dynamische Update- oder Present-Reihenfolge kann nur manche Aufnahmen betreffen. Ein [offener WPF-Fehlerbericht zu Dirty-Rectangle-Glitches unter GPU-Last](https://github.com/dotnet/wpf/issues/4480) beschreibt einen ähnlichen Mechanismus. Er belegt weder denselben Fehler noch seine Gültigkeit für diese .NET-10-Instanz.

**Dagegen oder offen.** Die Logs enthalten weder Dirty-Rects noch eine Present-Bestätigung. Die spätere Drawn-Probe von Capture 19 verwendet ein anderes Rechteck. Es ist unbekannt, ob eine unveränderte fehlende Toolbar mit der Zeit erscheint. Das WPF-Referenzbild verwendet einen anderen, softwarebasierten Renderweg als die echte Anzeige.

**Gezielter Test.** Bei einer neuen, unveränderten Missing-Situation dieselben Bereiche nach etwa 0, 200, 1000 und 3000 ms erneut abtasten und alle Zeitpunkte mit Ready-Revision, MouseUp, Render-Callback und Probe speichern. Danach einmal einen gezielten visuellen Zustand oder eine Invalidation der Toolbar ändern und eine weitere Probe nehmen. Eine Reparatur nach der gezielten Änderung stützt einen Update-Fehler, beweist aber für sich allein keinen bestimmten WPF- oder DWM-Defekt. ETW für WPF, DWM und DxgKrnl kann anschließend die konkrete Present- und Dirty-Rect-Kette eingrenzen.

### 2. Effekt-, Cache- oder Clip-Pfad der Toolbar

**Dafür.** Die Toolbar kombiniert eine neue CroppedBitmap-Quelle mit BlurEffect und BitmapCache. Das separate Bedienfeld hat zusätzlich einen DropShadowEffect. Der Clip wird bei jeder Positionierung neu gesetzt. Diese Konstruktion kann Render- und Cachepfade anders beanspruchen als FrameChrome. Das erklärt grundsätzlich auch, warum die Handles sichtbar sind.

**Dagegen oder offen.** Das CroppedBitmap liegt nur im Hintergrundbild. Ein isoliert fehlendes Bild sollte das separate Bedienfeld nicht vollständig ausblenden. Die Probe misst drei Punkte innerhalb der sichtbaren Button-Flächen. Ein einfacher falscher Radius an den äußeren Ecken erklärt sie nicht. Vorhandene Referenzen und gültige Layoutgrößen belegen keinen konkreten Fehler in Effect, Cache oder Clip. Der im Code genutzte BlurEffect ist nicht das veraltete BitmapEffect; dessen allgemeine Software-Rendering-Aussagen dürfen nicht unbesehen übertragen werden.

**Gezielter Test.** In einem späteren Diagnose-Build nacheinander nur BitmapCache, nur BlurEffect und nur den DropShadowEffect des Bedienfelds deaktivieren. Varianten getrennt und mit gleicher Monitoranordnung sowie wiederholten Captures vergleichen. Erst danach den gemeinsamen Clip isoliert variieren. Eine einzelne Variante, die den Fehler reproduzierbar beseitigt, grenzt den Pfad ein. Sie beweist noch keinen Fehler der betreffenden Klasse selbst.

### 3. Großes Fenster, gemischte DPI und geräteabhängiger Renderpfad

**Dafür.** Ein 7680-mal-3760-Fenster, ein vollflächiger Screenshot und drei verschiedene Monitor-DPI beanspruchen mehr Ressourcen und möglicherweise andere Beschleunigungs- oder Presentpfade als ein kleines Einzelmonitorfenster. Ein zeitabhängiger Fallback oder Ressourcen- und GPU-Last kann intermittierend auftreten. Die GPU und ihr Treiber sind als heutige Systemfakten bekannt.

**Dagegen oder offen.** Dieselbe Desktopgeometrie und dieselbe Window-DPI stehen in allen 24 Sitzungen. Zwei Fälle liegen auf verschiedenen Monitoren, und erfolgreiche Proben liegen ebenfalls auf dem Primär- und linken Monitor. Es gibt keinen belegten Allocation-Fehler, TDR oder Treiberreset. Es wurde keine Texture-Maximalgröße oder tatsächliche GPU-Auslastung von Prozess 72288 gemessen.

**Gezielter Test.** In einer späteren isolierten Diagnosevariante den RenderMode für das Overlay auf SoftwareOnly setzen und mit Default bei sonst gleicher Anordnung und gleichen Aufnahmeschritten vergleichen. Gleichzeitig das Ergebnis und die Latenz erfassen. Eine Verbesserung grenzt den Hardwarepfad ein, identifiziert aber noch keinen spezifischen Treiber. Anschließend die Gesamtfläche als eigene Variable testen, etwa ein einzelnes Monitorfenster gegen das große Fenster. Microsoft beschreibt SoftwareOnly als Renderpräferenz in der [RenderMode-Dokumentation](https://learn.microsoft.com/en-us/dotnet/api/system.windows.interop.rendermode).

### 4. Probe zu früh oder GDI-Aufnahme unterscheidet sich von der Anzeige

**Dafür.** Drei WPF-Callbacks sind keine Present-Bestätigung. Der Screenshot nutzt GDI, während die Referenz mit RenderTargetBitmap erstellt wird. HDR, MPO oder ein Desktopkontext können grundsätzlich andere Aufnahmewege beeinflussen. Die vorhandenen Daten weisen jedoch weder aktives MPO noch HDR am Vorfallstag nach.

**Dagegen oder offen.** Die zwei unabhängigen FrameChrome-Kontrollen passen jeweils. Die Probe sieht konsistent den erwarteten Hintergrund statt zufälliger oder schwarzer Pixel. Der Nutzer meldet zudem tatsächlich eine fehlende Toolbar. Diese Indizien machen einen reinen Klassifikationsfehler weniger attraktiv, schließen ihn aber nicht aus. Es gibt keine gleichzeitige zweite Aufnahmemethode und keinen Präsentationszeitstempel.

**Gezielter Test.** Bei derselben unveränderten Auswahl zeitnah einen zweiten Desktop-Capture über DXGI Desktop Duplication oder Windows Graphics Capture mit einer GDI-Probe und einer tatsächlichen Sichtbeobachtung vergleichen. Zeitstempel und Monitorpfad mitspeichern. Jede Methode kann eigene Grenzen haben; ein physisches Bildschirmfoto wäre ein unabhängiger zusätzlicher Vergleich. Microsoft beschreibt [Desktop Duplication](https://learn.microsoft.com/en-us/windows-hardware/drivers/display/desktop-duplication-api) als eigenen DXGI-Aufnahmepfad.

### 5. Geometrie, Fokus, Z-Order oder externe Hooks

**Dafür.** Ein fehlerhafter Clip, ein überlagerndes Fenster oder ein externes Overlay kann sichtbare Pixel verändern. Die aktuelle Radeon-Software und Teams sind nur Anhaltspunkte für spätere Inventarisierung.

**Dagegen oder offen.** Die Missing-Proben melden vor und nachher Visible, Topmost, Foreground, nicht cloaked und keine vom Prüfer gefundene Verdeckung. Die gemessenen Rechtecke liegen jeweils auf einem Monitor. Die Referenz kennt gültige Layoutgrößen und sichtbare Button-Bereiche. Die Occlusion-Prüfung untersucht Fensterrechtecke und ist kein Beweis gegen jeden Hook, jede Hardware-Ebene oder kurzlebige Änderung zwischen den Zeitpunkten. Ein historischer Prozess- oder Hook-Snapshot fehlt.

**Gezielter Test.** Für jede Probe die gesamte Clip-Kette, die tatsächliche WS_EX_LAYERED-Flagge, UsesPerPixelOpacity und die HWND-Reihenfolge inklusive Zeitstempel protokollieren. Bei reproduzierbarem Fehler ein Inventar der zu diesem Zeitpunkt aktiven Overlay- und Aufnahmeprogramme erfassen. Die Konfiguration nicht allein aufgrund der aktuellen Prozessliste ändern.

## Empfohlene nächste Schritte

1. Die nächste Fehlersitzung mehrfach bei unverändertem Zustand messen. Pro Messung Ready-Revision, MouseUp, tatsächliche Toolbar-Geometrie, die drei Sample-Bereiche, Kontrollbereiche und die Zeitabstände ab Ready speichern. Das unterscheidet kurzes Warten von einem stabilen fehlenden Update.
2. Parallel zu GDI einen zweiten, zeitlich zugeordneten Capture-Pfad sowie nach Möglichkeit eine Sichtbeobachtung aufnehmen. Die drei 32-mal-32-Bereiche und Kontrollpixels getrennt als Diagnoseartefakt speichern, sofern der Inhalt dafür freigegeben ist.
3. RenderCapability.Tier, RenderOptions.ProcessRenderMode, HwndTarget.RenderMode, HwndTarget.UsesPerPixelOpacity, WS_EX_LAYERED, Monitor-ID, DPI, HDR- und VRR-Zustand und Bildwiederholrate direkt in der betroffenen Prozess- und Desktopumgebung protokollieren. Die eingestellte Renderpräferenz getrennt vom tatsächlich beobachteten Renderpfad führen.
4. Den isolierten SoftwareOnly-Vergleich sowie die getrennten Cache-, Blur-, Shadow- und Clip-Varianten ausführen. Für jede Variante sowohl Missing- als auch Drawn-Ergebnisse und die gleiche Nutzerinteraktion erfassen. Keine systemweiten Registry-Änderungen als ersten Test verwenden.
5. Bleibt die Differenz bestehen, eine zeitlich begrenzte WPF-, DWM- und DxgKrnl-ETW-Aufnahme um eine reproduzierte Fehlprobe analysieren. Die derzeit deaktivierten Diagnosekanäle erklären die vorhandene Beweislücke; ihre Aktivierung wurde nicht vorgenommen.

## Reproduzierbare lesende Befehle

Die folgenden PowerShell-Befehle entsprechen den verwendeten Abfragen. Sie verändern keine Registrywerte.

### W1. Betriebssystem und Grafiktreiber

~~~powershell
Get-CimInstance Win32_OperatingSystem |
    Select-Object Caption,Version,BuildNumber,OSArchitecture,LastBootUpTime
Get-CimInstance Win32_VideoController |
    Select-Object Name,Status,PNPDeviceID,DriverVersion,DriverDate,VideoProcessor,CurrentHorizontalResolution,CurrentVerticalResolution,CurrentRefreshRate
Get-CimInstance Win32_PnPSignedDriver -Filter "DeviceClass='DISPLAY'" |
    Select-Object DeviceName,DriverVersion,DriverDate,DriverProviderName,InfName,DeviceID
~~~

### W2. Monitorinventar und PowerShell-Desktop

~~~powershell
Get-CimInstance -Namespace root\wmi -ClassName WmiMonitorID |
    ForEach-Object {
        [pscustomobject]@{
            Instance = $_.InstanceName
            Active = $_.Active
            Name = ($_.UserFriendlyName | Where-Object { $_ } | ForEach-Object { [char]$_ }) -join ''
        }
    }
Add-Type -AssemblyName System.Windows.Forms
[System.Windows.Forms.Screen]::AllScreens |
    Select-Object DeviceName,Bounds,WorkingArea,Primary
~~~

### W3. Frameworks und Runtimeconfig

~~~powershell
Get-ChildItem "$env:ProgramFiles\dotnet\shared\Microsoft.WindowsDesktop.App" -Directory |
    Select-Object -ExpandProperty Name
Get-ChildItem "$env:ProgramFiles\dotnet\shared\Microsoft.NETCore.App" -Directory |
    Select-Object -ExpandProperty Name
Get-Content 'artifacts\KairosCapture-toolbar-diagnostics-20261024-r2\KairosCapture.runtimeconfig.json' -Raw
~~~

### W4. Einzelne Registrywerte

~~~powershell
$paths = @(
    'HKLM:\SOFTWARE\Microsoft\Windows\Dwm',
    'HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers',
    'HKCU:\Software\Microsoft\Avalon.Graphics',
    'HKCU:\Software\Microsoft\DirectX\UserGpuPreferences',
    'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects',
    'HKCU:\Control Panel\Desktop\WindowMetrics',
    'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
)
foreach ($path in $paths) {
    if (Test-Path -LiteralPath $path) {
        $key = Get-Item -LiteralPath $path
        "$path : $($key.GetValueNames() -join '|')"
        Get-ItemProperty -LiteralPath $path |
            Select-Object * -ExcludeProperty PSPath,PSParentPath,PSChildName,PSDrive,PSProvider
    }
}
~~~

### W5. Farb- und Displaykonfiguration

~~~powershell
Get-Item -LiteralPath 'HKLM:\SYSTEM\CurrentControlSet\Control\GraphicsDrivers\Configuration'
Get-ItemProperty -LiteralPath 'HKCU:\Software\Microsoft\DirectX\UserGpuPreferences'
~~~

Der erste Befehl meldete bei dieser Untersuchung "Requested registry access is not allowed." Dies ist eine Zugriffsgrenze, kein negativer HDR-Befund.

### W6. Begrenztes Prozessinventar

~~~powershell
Get-Process |
    Where-Object {
        $_.ProcessName -match 'screenpipe|capture|magnify|obs|nvidia|overlay|gamebar|discord|steam|medal|snagit|sharex|radeon|rtss|afterburner|teams|zoom|recorder'
    } |
    Select-Object ProcessName,Id,StartTime,Path
~~~

### Ereignisprotokolle und historische Sitzungen

~~~powershell
$start = [datetime]::new(2026,10,25,0,28,0,[DateTimeKind]::Local)
$end = [datetime]::new(2026,10,25,0,38,0,[DateTimeKind]::Local)
foreach ($log in 'System','Application') {
    Get-WinEvent -FilterHashtable @{ LogName=$log; StartTime=$start; EndTime=$end }
    Get-WinEvent -LogName $log -Oldest -MaxEvents 1
    Get-WinEvent -LogName $log -MaxEvents 1
}
Get-WinEvent -ListLog '*Dwm*' -Force | Select-Object LogName,IsEnabled,RecordCount
Get-WinEvent -ListLog '*DxgKrnl*' -Force | Select-Object LogName,IsEnabled,RecordCount

$start = [datetime]::new(2026,10,24,23,0,0,[DateTimeKind]::Local)
$end = [datetime]::new(2026,10,25,1,0,0,[DateTimeKind]::Local)
foreach ($log in 'System','Application') {
    $events = @(Get-WinEvent -FilterHashtable @{ LogName=$log; StartTime=$start; EndTime=$end })
    $events.Count
    $events | Where-Object {
        $_.ProviderName -match 'display|dwm|dxg|amdkmd|amd|error reporting|kernel-pnp' -or
        $_.Message -match 'TDR|LiveKernelEvent|display driver|Anzeigetreiber|amdkmdag|nvlddmkm|dwm\.exe|KairosCapture'
    } | Select-Object TimeCreated,Id,ProviderName,Message
}

$roots = @(
    'C:\ProgramData\Microsoft\Windows\WER\ReportArchive',
    'C:\ProgramData\Microsoft\Windows\WER\ReportQueue',
    "$env:LOCALAPPDATA\Microsoft\Windows\WER\ReportArchive",
    "$env:LOCALAPPDATA\Microsoft\Windows\WER\ReportQueue"
)
foreach ($root in $roots) {
    if (Test-Path -LiteralPath $root) {
        Get-ChildItem -LiteralPath $root -Directory |
            Where-Object {
                $_.Name -match 'LiveKernel|DWM|Kairos|Hardware' -and
                $_.LastWriteTime -ge [datetime]'2026-10-24T23:00' -and
                $_.LastWriteTime -lt [datetime]'2026-10-25T01:00'
            } | Select-Object Name,LastWriteTime
    }
}

$appLog = Join-Path $env:LOCALAPPDATA 'KairosCapture\logs-snapshot-20261029-missing\application.log'
Select-String -LiteralPath $appLog -Pattern '^2026-10-24T22:(2[8-9]|3[0-7]):'

$path = Join-Path $env:LOCALAPPDATA 'KairosCapture\logs-snapshot-20261029-missing\overlay-sessions.log'
$sessions = @(Get-Content -LiteralPath $path | ForEach-Object { $_ | ConvertFrom-Json })
$sessions | Where-Object { $_.capture -in 19,24 } |
    Select-Object capture,startUtc,endUtc,lastReady,chromeOnRenderAfterReady,
        compositionCallbacksDuringWait,distinctCompositionTimestampsDuringWait,
        nativeAtEnd,firstMissing,lastProbe,verdictCounts,marks |
    ConvertTo-Json -Depth 15
~~~

### MVID und Quelldateivergleich

~~~powershell
Add-Type -AssemblyName System.Reflection.Metadata
$path = (Resolve-Path 'artifacts\KairosCapture-toolbar-diagnostics-20261024-r2\KairosCapture.dll').Path
$stream = [IO.File]::OpenRead($path)
try {
    $pe = [System.Reflection.PortableExecutable.PEReader]::new($stream)
    try {
        $metadata = [System.Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
        $metadata.GetGuid($metadata.GetModuleDefinition().Mvid)
    }
    finally { $pe.Dispose() }
}
finally { $stream.Dispose() }
Get-FileHash -LiteralPath $path -Algorithm SHA256

$recorded = Get-Content 'docs\diagnostics\2026-10-24-toolbar-r2\source-after-off-fix.json' -Raw | ConvertFrom-Json
foreach ($path in @(
    'src/KairosCapture/Capture/RegionOverlay.cs',
    'src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs',
    'src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs',
    'src/KairosCapture/Capture/ToolbarScreenProbe.cs',
    'src/KairosCapture/Capture/ToolbarProbeReference.cs',
    'src/KairosCapture/KairosCapture.csproj'
)) {
    $entry = $recorded | Where-Object path -eq $path
    [pscustomobject]@{
        Path = $path
        Current = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        Recorded = $entry.after
    }
}
~~~
