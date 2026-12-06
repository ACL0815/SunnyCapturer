Ich empfehle **höchstens eine automatische Wiederholungsprobe nach dem ersten gültigen Missing pro Sitzung**, nominell nach 1000 ms. Das ist innerhalb des gewählten Owners ein sinnvolles zeitliches Experiment. Es trennt die drei Ursachenfamilien noch nicht kausal. Terra habe ich vollständig als Hypothesenquelle gelesen, anschließend R3-Grundlagen und aktuellen Code geprüft. Keine Dateien oder Runtime verändert, keine Weiterdelegation, R1 unberührt.

Der konkrete Hook ist [PublishToolbarResult](/C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.ToolbarDiagnostics.cs:332). Dort liegt das Ergebnis nach Generation-, Deadline-, ValidityKey- und Referenzprüfung vor. Den Repeat beim ersten Missing unabhängig von automatischer oder manueller Herkunft vormerken. Die bisherigen Felder `FirstMissing` und `FirstMarkedMissing` behalten ihre Bedeutung und Originaldaten.

Minimal genügt ein nullable `MissingRepeat`-Datensatz in `ToolbarSession` mit Ursprungssequenz/-generation, Revision, geplantem Starttick, endlichem Status, Vergleichsrelation, Abbruchgrund und eigenem `ProbeEvidence`. Null bedeutet noch nicht ausgelöst. Nach Vormerkung wird dieser Platz nie erneut freigegeben. Ursprünglichen vollständigen ValidityKey und Request nur bis Abschluss intern halten, keine Pixelarrays zusätzlich serialisieren.

Die Verzögerung kann eine zusätzliche Phase des vorhandenen DispatcherTimers verwenden. Danach dieselbe Pipeline einschließlich 500-ms-Framefrist, 1200-ms-Probenfrist und OffGate nutzen. Den tatsächlichen Capture-Abstand aus monotonen Ticks protokollieren. Der Repeat zählt gegen das bestehende Sechserbudget; andernfalls `AutoLimit` festhalten.

Zwei Details sind entscheidend:

- Bei geändertem Key oder Revision abbrechen. Die vorhandenen Zweige in `ScheduleToolbarProbe` und `ObserveCompositionFrame` beginnen bei Änderungen erneut zu warten. **Der Repeat darf diesen Wechsel auf eine neue Referenz nicht übernehmen.**
- Eine eigene Sequenz und Generation vergeben. Die Ursprungssequenz ist ausschließlich eine Relation. Sonst kann die sequenzbasierte Mark-Zuordnung das Ergebnis einer alten F12-Markierung ersetzen.

Gleiche Revision und Toolbar-Bounds reichen nicht. Zusätzlich die ursprüngliche und neue Referenz über [SameReference](/C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/ToolbarProbeReference.cs:173) vergleichen, einschließlich Present-/Absent-Pixeln, Maske und Kontrollbereichen. Vergleichsrelation `Same/Changed/Unavailable` separat vom Verdict behalten. Bei Busy, Closed, LostReady, Superseded oder Deadline gibt es keinen erneuten Versuch.

Die Aussagekraft bleibt begrenzt:

- **Update-/Timing-Hypothese.** Missing gefolgt von Drawn bei gleicher Referenz stützt einen zeitabhängigen Unterschied und widerlegt dauerhafte GDI-Abwesenheit über beide Messzeitpunkte. Erneutes Missing schwächt eine kurze einmalige Startverzögerung, beweist aber weder durchgehende Abwesenheit noch einen verlorenen Dirty-Rect.
- **Effekt-/Cache-/Clip-Hypothese.** Wechselnde Ergebnisse bei identischen beobachteten Einstellungen widersprechen nur der engen Annahme, diese statische Konfiguration erzwinge immer Missing. Intermittierende Effekt-, Cache- oder Clipfehler bleiben möglich.
- **Größen-/Gerätehypothese.** Dimensionen unter dem gemeldeten Texturlimit widerlegen nur eine unmittelbare Überschreitung durch diese Eingangsmaße. Sie schließen Ressourcenmangel, größere interne Effektflächen oder andere Gerätepfade nicht aus.

In [ReadProbeContext](/C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.ProbeEvidence.cs:37) fehlen dafür wenige günstige Felder. Ergänzen würde ich `HwndTarget.UsesPerPixelOpacity`, `_toolbarSurface.Effect` samt Shadow-Radius/-Tiefe/-Opacity und Cache-Typ/-Skalierung. `UsesPerPixelOpacity` ist direkt lesbar. [Microsoft-Dokumentation](https://learn.microsoft.com/en-us/dotnet/api/system.windows.interop.hwndtarget.usesperpixelopacity). Dazu beide Dimensionen von `MaxHardwareTextureSize`; bei mehreren Geräten liefert die API deren Minimum. [Microsoft-Dokumentation](https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.rendercapability.maxhardwaretexturesize).

Aussagekräftige Regressionen sollten Request-Anzahl und serialisierte Summary prüfen. Missing→Missing erzeugt insgesamt nur einen Repeat, auch nach weiteren Missing. Missing→Drawn erhält Original und Folgebeleg getrennt. Geometrie-, Referenz- und Hover-/Fokusänderungen ergeben `Changed`. Busy, Close, Shutdown und verspätete Workerantworten erzeugen keine Folgearbeit oder alte Markzuordnung. Off erzeugt weder Timer, Referenzarbeit, Capture noch Summary. Diese Tests habe ich nicht ausgeführt.

Nur manuelles Strg+Umschalt+F12 benötigt weniger Code, liefert aber keinen standardisierten Abstand und verlangt Nutzeraufmerksamkeit. Es bleibt als menschlicher Beobachtungsanker sinnvoll.

Eine zweite GDI-Aufnahme ist keine unabhängige Präsentationsbestätigung. Auch zusätzliche RTB-Referenzarbeit ist ein möglicher Beobachtungseinfluss. WGC/DXGI verdienen erst für einen gezielten Vergleich der Capture-Pfade den zusätzlichen D3D-/WinRT-Lifecycle-, Zeitzuordnungs- und Farbformat-Aufwand. [WGC](https://learn.microsoft.com/en-us/windows/apps/develop/media-authoring-processing/screen-capture), [DXGI](https://learn.microsoft.com/en-us/windows/win32/direct3ddxgi/desktop-dup-api). Erzwungene Invalidation würde den untersuchten Zustand verändern und bleibt außerhalb dieses Diagnosezusatzes.

Laziness Protocol bestimmt die Wiederverwendung des Owners. Model the Domain bestimmt den endlichen Repeat-Datensatz. Test Behavior bestimmt die Summary-Regressionen. Dispatch-Ledger. In-thread gemäß delegiertem Prüfauftrag.
