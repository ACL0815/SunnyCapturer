# Gewählte Umsetzung

Die unabhängige Bewertung wählt A als Basis und verlangt die Vereinfachung seines Neustartprotokolls. Der Runner stimmt zu. A erzielt 16/20, B 15/20. Beide unveränderten Skizzen sind bei der Prozessübergabe größer als für die geforderte Zusage nötig.

`Process.Start` mit `ArgumentList` startet exakt `Environment.ProcessPath`. Parent-PID und exakte UTC-Erzeugungszeit identifizieren den alten Prozess. Das Child öffnet zuerst `SafeHandle`, liest danach die Creationtime und behält dasselbe Process-Objekt beim begrenzten Warten. Bereits beendeter Parent oder eine andere Creationtime belegen das Ende des ursprünglichen Parents. Zugriffsfehler und Timeout erlauben keinen Produktstart. Das Gate liegt vor normalem Startup einschließlich Settings, Tray und Hotkey. Es gibt keinen zusätzlichen EntryPoint und keinen appweiten Singleton.

MainWindow besitzt den Exit-/Restartguard. Er wird vor einem möglichen await gesetzt und nach erfolgreichem Launch nicht zurückgesetzt. Der bestehende Exit muss auch bei Bereinigungsfehlern Shutdown erreichen. Vor dem Start müssen Settings mit Fehlerweitergabe gespeichert sein. Der zentrale Capture-Eingang berücksichtigt den Exitguard. Tray-Neustart ist während Capture gesperrt.

`ProbeEvidence` bindet unveränderlichen Kontext an die konkrete Probe. Übernommen werden Bs explizite Child-Clip-Beobachtung sowie getrennte Style-/ExStyle-Statuscodes. Die Summary bleibt additiv in Schema 1. Sie bewahrt firstDrawn und die vorhandenen Erstbefunde mit deren Kontext. Die bestehenden Generation-, Referenz- und Deadlineprüfungen bleiben wirksam. Diagnose aus führt keine neue Arbeit aus. Es werden keine Renderaktionen ergänzt.

Nur die X-Ausgangsformel ändert sich auf Auswahlrechtskante minus Toolbarbreite. Bestehende Begrenzung, vertikales Klappen und Glas-Crop verwenden dieselbe endgültige Position.

Die [vollständige Bewertung](design-judgment.md) nennt die verbindlichen Nachweise. Besonders wichtig sind Prozessfehlerfälle, unveränderte Präferenzen, Kontextretention und Strg+Umschalt+F12 am echten Produkt-Overlay. Die Missingursache bleibt offen. Der Nutzer hat die reversible Auslieferung an den vorhandenen Standardpfad mit vorherigem Backup autorisiert.
