# Isoliertes Check-Rückkehr-Fixture

Das Fixture startet über einen eigenen Einstieg. Es lädt keine Nutzereinstellungen, registriert keinen Hotkey und nutzt keine echte Zwischenablage.

`--safe <absoluter Ausgabeordner>` lädt Theme, Icons und Glass aus dem Produkt. Der Modus prüft den echten `CaptureService` mit synthetischem Bild, injiziertem Clipboard-Sink und einem Ersatz für die modale Anzeige. Die WPF-Overlays bleiben unangezeigt und werden nach erfolgreicher Kopie geschlossen. Owner und Overlay müssen durchgehend ohne HWND bleiben. Der Modus prüft außerdem verzögerte Zielankunft, Timeout und Abbruch ohne erneutes Senden. Er verändert weder Eingabe noch Vordergrund oder Z-order. Alle Protokolle liegen im angegebenen Ausgabeordner.

`--native <absoluter Ausgabeordner>` ist ein ausdrücklich separater Modus. Er installiert ereignisbasierte Tastatur- und Mausbeobachter vor der einmaligen Prüfung mit `GetLastInputInfo`. Weniger als 600 Sekunden Inaktivität ergeben `pending (idle window)` ohne sichtbare Fenster oder Fokusänderung. Das Fixture wartet nicht auf Inaktivität und fragt sie nicht in einer Schleife ab.

Vor späteren sichtbaren oder aktivierenden Aktionen prüft es die Inaktivität erneut. Eigene Eingaben tragen einen Marker und das native Injected-Flag. Jede andere Eingabe bricht den Test ab. Der Abschluss versucht jede möglicherweise gehaltene eigene Taste unabhängig freizugeben, schließt nur die eigenen Fenster und stellt den ursprünglichen Vordergrund bestmöglich wieder her. Abgewiesene Key-up-Ereignisse und Fokuswiederherstellung bleiben als Grenze im Ergebnis sichtbar.

Der native Test besitzt zwei Fenster in getrennten Kindprozessen und einen echten Owner. Er verwendet `CaptureService.CaptureEditedAsync`, den normalen modalen `ShowDialog` und ein synthetisches Produkt-Overlay. Der Clipboard-Sink bleibt injiziert. Fenster und Eingabebeobachter bleiben während der begrenzten Zielbeobachtung bestehen. Dispatcher-Beruhigung und Beobachtungen vor und nach dem einmaligen Senden teilen ein monotones Budget von höchstens 500 ms. `checks.json` trennt Eingabeannahme, bestätigte Rückkehr und unbestätigte Übermittlung samt Timeout oder Abbruch. Ein erfolgreicher Build oder der sichere Modus beweist keine native Rückkehr.

Baue `CheckReturnFixture.csproj` mit dem für das Produkt vorgesehenen .NET-10-SDK. Verwende für den späteren nativen Lauf dessen `dotnet.exe` mit `CheckReturnFixture.dll` oder setze `DOTNET_ROOT` für den Apphost auf diese Laufzeit. Der native Modus wurde während der Implementierung nicht ausgeführt.
