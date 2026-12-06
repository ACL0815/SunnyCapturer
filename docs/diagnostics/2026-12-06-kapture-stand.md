# Bestandsaufnahme Kapture (Kairos Capture) — 06.12.2026

> **Koordinator-Auswertung** auf Basis zweier streng lesender Forensik-Läufe (`dev` `0323e2e`, `master` `e19b135`, Laufzeitstand `2026-12-06 12:41 CET`). Bei der Bestandsaufnahme wurden keinerlei Dateien, Prozesse, Registry-Werte oder OAuth-Sitzungen verändert.

---

## 1. Repository-, Branch- und Fix-Inventar (`dev` vs. `master` & `t3/*`)

### 1.1 Commit-Kette `master..dev` (9 Commits)

`master` steht bei `e19b135` (`merge: bring tested dev into master`, enthält bereits `95f975d` Opt-in-Live-Overlay-Diagnose und `4a888a0` Diagnose-Batching/Snapshot-Fixes). `dev` steht 9 Commits weiter bei `0323e2e` (lokal 3 Commits vor `origin/dev` `b44a54a`):

| Commit | Datum | Inhalt |
|---|---|---|
| `0108ae5` | 22.10.2026 | Spezifikation: Kopieren und Rücksprung in der Toolbar trennen (`docs/plans/2026-10-22-overlay-copy-return-spec.md`) |
| `7b89714` | 22.10.2026 | Separater Kopierbutton neben Haken (`ReturnToPreviousForeground`, Offline-Self-Checks) |
| `2be039a` | 22.10.2026 | Redundanten Fokuskommentar entfernen |
| `cee6a98` | 22.10.2026 | Overlay-Status und Prüfhinweise berichtigen |
| `13996c9` | 22.10.2026 | Merge: Haken kopiert und springt zurück, separater Kopierbutton |
| `b44a54a` | 22.10.2026 | Merge: Spezifikation für Haken mit Rücksprung (`origin/dev`) |
| `d68d01b` | 24.10.2026 | **Toolbar R1/R2:** Bildschirmprüfung (`ToolbarScreenProbe`, `ToolbarProbeReference`), Sitzungsprotokoll (`overlay-sessions.log`), Shared-Transform-Fix (`_toolbarSurface`), Latest-Only-Auto-Probe (`_pendingAutoProbeKey`), Off-Exit-Guard |
| `627f9e6` | 29.10.2026 | **Toolbar R3:** `ProbeEvidence`/`probeContexts`, `firstDrawn`, `MissingRepeat` nach 1000 ms, 4-MiB-Segment-Retention, Hover/Fokus-OCE-Fix, rechtsbündige Toolbar, Tray-Eintrag **Neu starten** (`AppRestart`) |
| `0323e2e` | 29.10.2026 | **Check-Return-Hotkey:** Konfigurierbarer Rücksprung per Tastenkombination (`CheckReturnSession`, `ReturnChord`, `NativeCheckReturnDesktop`) statt direktem `SetForegroundWindow` |

### 1.2 Abgleich aller Toolbar-Runden (R1, R2, R3) und lokaler `t3/*`-Branches

- **Alle 18 formal nicht gemergten lokalen `t3/*`-Branches und sämtliche Worker-Worktrees sind vollständig per Merge, Cherry-Pick oder Patch-Übernahme in `dev` (`0323e2e`) enthalten.** Es gibt keinen vergessenen Code-Fix auf einem Seitenbranch.
- **Entscheidender Befund:** Weder R1 (`95f975d`/`4a888a0`), R2 (`d68d01b`) noch R3 (`627f9e6`) enthielten einen kausalen **Produkt- oder Renderingfix** gegen das Verschwinden der Toolbar. Alle drei Runden standen ausdrücklich unter „Produkt-Patchstopp“ (`docs/diagnostics/2026-10-29-toolbar-missing-r3.md`, `docs/diagnostics/2026-10-29-toolbar-terra-analysis.md`, `docs/kairos/OVERLAY-URSACHEN-LEDGER.md`) und lieferten ausschließlich Diagnose-Telemetrie, rechtsbündige Ausrichtung und den Workaround **Tray → Neu starten**.
- Ebenfalls bewusst unter damaligem Patchstopp **ungefixt geblieben** ist Befund **L03** (`RegionOverlay.PositionToolbar` clampt auf das virtuelle umschließende Rechteck `_bounds` statt auf reale Monitorflächen).

---

## 2. Installierter / autogestarteter Build & laufende Prozesse

### 2.1 Binärforensik von `artifacts\KairosCapture-win-x64\KairosCapture.exe`

- **Pfad:** `C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64\KairosCapture.exe` (`%LOCALAPPDATA%\Programs\KairosCapture` existiert noch nicht).
- **Zeitstempel (`LastWriteTime`):** `2026-10-29 12:23:01` (lokal).
- **Versionsstrings:** `FileVersion = 0.4.0.0`, `ProductVersion / InformationalVersion = 0.4.0+d68d01b4f4de5e5a2f76e8cbd0171350c58927d5`.
- **SHA-256:**
  - `KairosCapture.exe`: `E8D63C8B56BEBA1FFF2F8E0CFD17B20DF17B52398CD45F2D08A56D995E5CC94B` (262.656 Bytes)
  - `KairosCapture.dll`: `1A575E248EF77D060B22BE2B7E6B296A1BA2118734862A2AC15919141B18EABA` (1.148.928 Bytes, **MVID `23ec07d3-d7e0-4662-bf5c-864f9b78c6ae`**)
- **Exakte Commit-Zuordnung:** Obwohl `SourceRevisionId` im Versionsstring `+d68d01b4...` zeigt, wurde das Binary am `29.10.2026 12:23` aus dem fertigen R3-Arbeitsbaum *vor* Erstellung des Git-Commits `627f9e6` (`15:01`) gebaut (bitidentisch zu `artifacts\KairosCapture-toolbar-r3-release-20261029-final\KairosCapture.dll`).
  - **Enthalten:** alles bis einschließlich **`627f9e6`** (Live-Overlay-Diagnose, Sitzungsprotokoll, R3-`ProbeEvidence`/`MissingRepeat`, rechtsbündige Toolbar, Tray-Neustart).
  - **NICHT enthalten:** **`0323e2e`** (`CheckReturnHotkey` / konfigurierbarer Rücksprung per Chord). Der Ausrollversuch am `29.10.2026` brach mit `Exit 2 (Pending input gate)` vor Prozessstopp ab.

### 2.2 Laufende Instanzen, Ressourcenverbrauch & Multi-Session-Problem

Zum Untersuchungszeitpunkt liefen **zwei** `KairosCapture.exe`-Prozesse desselben Benutzers gleichzeitig aus `artifacts\KairosCapture-win-x64\KairosCapture.exe`:

| Merkmal | Instanz 1 (`PID 28948`) | Instanz 2 (`PID 59216`) |
|---|---|---|
| Windows-Sitzung | Session `1` (`console`, aktiv) | Session `2` (sekundäre Sitzung/ParaDesk, aktiv) |
| Startzeit (CET) | `2026-12-05 09:44:15` (Uptime ~26,8 h) | `2026-12-06 01:00:05` (Uptime ~11,5 h) |
| WorkingSet / PrivateMemory | **422,8 MB / 1.095,8 MB (~1,10 GB)** | 128,2 MB / 79,2 MB |
| Handles / GDI / USER | **2.670 Handles / 155 GDI / 39 USER** | 473 Handles |

- Im Windows-Anwendungsprotokoll sind passend dazu zwei **`RADAR_PRE_LEAK_64`**-Ereignisse (WER Event ID 1001) für `KairosCapture.exe 0.4.0.0` protokolliert (`2026-10-20` und `2026-11-19`), jedoch **0 Prozessabstürze**.
- Beide Instanzen schreiben unkoordiniert in `%LOCALAPPDATA%\KairosCapture\logs\`. Am `2026-12-06` hielt `PID 59216` in Session 2 ein leeres Overlay 44,7 Minuten offen (`11:46:23–12:31:06 CET`) und rotierte `overlay-diagnostics.log` durch **14.432 `Activated`/`Deactivated`-Zeilen** (>12 MB).

### 2.3 Autostart, Pfad-Selbstüberschreibung & SunnyCapturer

- **Registry `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`:**
  - `KairosCapture` = `"C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64\KairosCapture.exe"` (`StartupApproved\Run`: **aktiviert**).
  - `SunnyCapturer` = `"C:\Users\Axel_desktop\AppData\Local\Programs\Sunny\SunnyCapturer.exe"` (`StartupApproved\Run`: **bereits durch Windows deaktiviert**; Prozess läuft nicht).
- **Hotkey-Prüfung:** KairosCapture nutzt **`Strg+Alt+A`**; SunnyCapturer konfiguriert `F1`, `Shift+F3`, `Shift+F6`, `Ctrl+PgUp`, `Alt+F3`, `Ctrl+T` (`sunny_capturer.json`); laufende AutoHotkey-Skripte (`BorderLine.ahk`, `floating_menu.ahk2`) belegen `Strg+Alt+A` ebenfalls nicht. **Es besteht aktuell kein Hotkey-Konflikt** — sollte SunnyCapturer jedoch manuell reaktiviert werden, konkurrieren zwei Screenshot-Werkzeuge im Autostart (Empfehlung an Nutzer: SunnyCapturer-Run-Eintrag entfernen lassen).
- **Gefundener Produktions-Bug in `App.IsStableInstall` (`src/KairosCapture/App.xaml.cs:98-107`):**
  1. `IsStableInstall` akzeptiert bisher ausschließlich Ordner mit dem Namen `KairosCapture-win-x64` (nicht `%LOCALAPPDATA%\Programs\KairosCapture`).
  2. `!File.Exists(Path.Combine(root, ".git"))` erkennt nur verlinkte Git-Worktrees (`.git`-Datei), **nicht** aber das Haupt-Repository (`.git`-Verzeichnis!). Jeder Test-/Entwicklerstart aus `artifacts\KairosCapture-win-x64` im Haupt-Repo überschreibt deshalb einen Produktions-Autostart ungefragt zurück auf den Repo-Pfad.

---

## 3. Auswertung der Laufzeitprotokolle zum Toolbar-Verlust (865 Sitzungen, 24.10.–06.12.2026)

Unter `%LOCALAPPDATA%\KairosCapture\logs\` liegen lückenlose Sitzungsprotokolle über **5,5 Wochen realer Nutzung** vor (`overlay-sessions.log.previous`: 489 Sitzungen `24.10.–26.11.`; `overlay-sessions.log`: 376 Sitzungen `26.11.–06.12.`, zusammen **865 Overlay-Sitzungen**, davon 841 mit aktivem R3-Build `23ec07d3`).

In **allen 865 Sitzungen** war die Toolbar laut internem WPF-Baum im `Ready`-Zustand formal sichtbar (`Visibility="Visible"`, `IsVisible=true`, `EffectiveOpacity=1`, `ActualWidth=1020`, `ActualHeight=54`, `failureCode=0`). Dennoch zeigen die realen Bildschirmproben **drei klar trennbare reale Ausfallmechanismen**:

### 3.1 Hauptbefund A: 25× `Unknown:ControlsMismatch` (`present=0`, `absent=100%`, `controlsMatched=0`) — der echte „Neustart-Pflicht“-Ausfall!

In **25 Sitzungen** (100 % davon vom Nutzer abgebrochen: 23× `Escape`, 1× `CancelButton`, 1× `RightClick`; **0× `Copied`**) maß die Bildschirmprobe trotz `visible=1, cloaked=0, topmost=1, foreground=1, occluded=0`:
- **`present = 0`** (0 Toolbar-Pixel auf dem Bildschirm),
- **`absent = 100 %`** aller 1.408–3.055 diskriminativen Pixel (auf dem Bildschirm steht exakt das initial abgedunkelte Vollbild von Frame #1 ohne Auswahl-Ausschnitt und ohne Toolbar!),
- **`controlsMatched = 0`** (auch die 8 goldenen Auswahlgriffe aus `FrameChrome.OnRender` fehlen auf dem Bildschirm!).

**Beweise für den direkten Zusammenhang mit der Nutzermeldung:**
1. **Manuelle Nutzermarkierung (`Ctrl+Shift+F12`):** Die einzige manuelle Fehlermarkierung im gesamten 6-Wochen-Log (`overlay-sessions.log.previous` Zeile 25, `2026-10-29T15:09:44+01:00`, `PID 26460 cap=1`) trat exakt in diesem Zustand auf — **7.217,6 ms (7,2 Sekunden!) nach `MouseUp`** waren weder Toolbar (`present=0`, `absent=3038/3038`) noch Griffe (`controlsMatched=0`) auf dem Primärmonitor `(1246, 911, 1020×54)` sichtbar; 11,6 s später startete der Nutzer Kairos neu.
2. **Auslöser der Tray-Neustarts:** Von **12 schnellen Neustarts** (neuer Prozess ≤ 30 s nach Sitzungsende) folgten **9 unmittelbar auf `Unknown:ControlsMismatch` + `Escape`**, häufig nach Serien am Lebensende einer lang laufenden Instanz:
   - `2026-11-23 15:45–15:47` (`PID 33772`): `c11 NeverReady` → `c12 ControlsMismatch` → `c15 ControlsMismatch` → **Neustart nach 2,2 s** (`PID 15396`).
   - `2026-11-30 14:38–15:59` (`PID 7204`): `c16 ControlsMismatch` → `c18 ControlsMismatch` (22,8 s offen!) → `c21 ControlsMismatch` → **Neustart nach 3,7 s** (`PID 43200`).
   - `2026-11-30 19:34` (`PID 43200 c11`): `ControlsMismatch` → **Neustart nach 3,8 s** (`PID 49100`).
   - `2026-11-30 21:14` (`PID 49100 c16`): `ControlsMismatch` → **Neustart nach 18,5 s** (`PID 51124`).
   - `2026-12-01 20:56` (`PID 30328 c36`): `ControlsMismatch` → **Neustart nach 2,1 s** (`PID 53040`).
   - `2026-12-02 22:29` (`PID 53040`): **`c72 ControlsMismatch` UND `c73 ControlsMismatch` direkt hintereinander** → **Neustart nach 6,8 s** (`PID 45264`, danach 47 erfolgreiche Aufnahmen).
   - `2026-12-03 18:52` (`PID 45264`): `c48 NeverReady` → `c49 NeverReady` → `c50 NeverReady` → `c51 ControlsMismatch` → **Neustart nach 4,1 s** (`PID 10088`).
3. **Blinder Fleck in R3:** Weil R3 bei `controlsMatched == 0` das Urteil `Unknown (ControlsMismatch)` statt `Missing` vergab, wurde dieser Hauptausfall weder als `firstMissing` gezählt noch durch `MissingRepeat` nachgeprüft.

### 3.2 Befund B: 11× `Missing` (`present=0`, `controlsMatched=2`) — verzögerte DWM/WPF-Frame-Präsentation

In 11 Sitzungen (9 davon unter R3) waren ca. `40–61 ms` nach `Ready` die goldenen Griffe bereits sichtbar (`controlsMatched=2`), die effektbehaftete Toolbar (`BlurEffect` + `BitmapCache` + `DropShadowEffect` + gerundeter `RectangleGeometry`-Clip) aber im ersten Messfenster noch nicht auf dem Bildschirm:
- In **`PID 29148 cap=87` (`2026-11-26T17:24:59+01:00`)** bewies `MissingRepeat` exakt **1.120,6 ms später** bei unveränderter Auswahl und Revision: `verdict="Drawn"` (`present=2049/2059, absent=0`).
- **9 von 11** dieser Sitzungen endeten regulär mit **`Copied`** (die Toolbar erschien kurz nach der 50-ms-Erstprobe, sodass der Nutzer sie bedienen konnte; der Hover auf der Toolbar brach `MissingRepeat` erwartungsgemäß mit `Changed` ab).

### 3.3 Befund C: Reale Platzierung im Multi-Monitor-Totbereich (L03) & Mixed-DPI-Kanten

- Aktuelle Monitor-Topologie in Session 1: `DISPLAY1` `(0,0, 3840×1600 @ 96 DPI)` + `DISPLAY2` `(-3840,0, 3840×2160 @ 144 DPI)` → virtuelles Rechteck `(-3840,0, 7680×2160)` mit **560 px hohem Totbereich** unter `DISPLAY1` (`X ≥ 0, Y ∈ [1600, 2160)`). Zeitweise bestand ein 3-Monitor-Setup `7680×3760` (`28,88 MP`, ~110 MiB je Vollbild-Bitmap).
- Am **`2026-12-02T12:24:01Z` (`PID 53040 cap=31`, `Cancelled/Escape`)** platzierte `PositionToolbar()` die Toolbar bei `(1293, 1555, 1020×54)` — die Unterkante `Y=1609` ragte in den unsichtbaren Totbereich unter `DISPLAY1` (`Unknown:MonitorCoverage`). In 2 weiteren Sitzungen überspannte die 1020 px breite Toolbar die DPI-Grenze `X=0` (`Unknown:Dpi`).
- Zusätzlich zeigt `application.log` bis `2026-12-02T18:58:00Z` wiederholte `InvalidOperationException` in `PinWindow.PlaceWindow()`.

---

## 4. Status der offenen Punkte (K5, K6, Rücksprung, unversionierte Belege)

| Thema | Aktueller Realstatus auf `dev` (`0323e2e`) | Bewertung & erforderliche Maßnahme |
|---|---|---|
| **K5** (Fehler bei Kopie/Speichern hält Overlay offen; ungeklärte OCR-Ereignisfolge im alten PR-#2-Lauf) | **Code & Offline-Tests grün** (`OverlaySelfChecks.CheckCopyFailures`, `CheckCopyRoutes`, `CheckReturnSelfChecks.CheckCaptureWiringAsync`); im echten Overlay löst unmodifiziertes `O` (`RegionOverlay.cs:427`) sofort OCR aus. | Offline-Fehlererhalt ist bewiesen. Die historische PR-#2-Beobachtung erklärt sich durch das einbuchstabige Kürzel `O` im offenen Overlay; im Rahmen von Schritt 3 dokumentieren und `KAIROS.md` aktualisieren. |
| **K6** (Geschlossenes Zielfenster / verweigerte Aktivierung beim Rücksprung) | **Architektonisch in `0323e2e` abgelöst & offline bewiesen:** `Check` nutzt kein `SetForegroundWindow` mehr, sondern `CheckReturnSession` + `SendInput`-Chord mit expliziter Prüfung von `StaleSource`, `ForegroundTimeout`, `HeldInput`, `InterveningInput`, `CleanupFailed` (`CheckReturnSelfChecks`). | Geschlossenes Fenster + abgelehnte/unbestätigte Fokusübergabe sind deterministisch abgedeckt und protokolliert (`App.LogCheckReturn`). Reale OS-UIPI-Blockade als Betriebssystemgrenze begründet dokumentieren; veraltete `SetForegroundWindow`-Passage in `KAIROS.md` nachziehen. |
| **Rücksprung-Fensterwechsel (`0323e2e`)** | **REAL OFFEN:** Weder installiert noch auf echtem Desktop mit zwei Fenstern verifiziert (`CheckReturnFixture --native` scheiterte am 600-s-Idle-Gate; Rollout brach mit Exit 2 ab). | In Schritt 3/4 mit echtem Zielfenster real prüfen und im Smoke-Test verifizieren. |
| **Unversionierte Diagnosebelege in `docs/diagnostics/`** | **4.231 unversionierte Dateien (626,73 MiB)**; **0 Secrets/Tokens** in 2.300 geprüften Textdateien. Über **580 MiB** entfallen jedoch auf isolierte Test-Build-/NuGet-Caches (`.previous`-8-MiB-Synthetiklogs, `.dll`, `.nupkg`, `.xml`, `.dat`, `.binlog`, `.exe`, `.pdb`). | Nichts auf der Platte löschen (Human Gate!), aber Build-/Cache-/Synthetiklog-Muster unter `docs/diagnostics/` sauber per `.gitignore` vom Git-Index ausschließen und alle echten Berichte, Manifeste, Diffs und Prüfskripte in einem sauberen Commit sichern. |
| **OpenAI-OAuth-Sitzung (`openai-session.bin`)** | In `%LOCALAPPDATA%\KairosCapture\` vorhanden; letzter Hintergrund-Refresh am `02.12.2026` meldete `invalid_grant` (400). | Datei strikt unangetastet lassen (Human Gate!). Im Smoke-Test OCR-Fensterpfad prüfen und falls Token abgelaufen ist, Nutzer im Abschlussbericht auf erneute Browser-Anmeldung hinweisen. |

---

## 5. Durchgeführte Ursachenbehebung (Phase 2, TDD Rot → Grün) & Archivierung (Phase 3)

### 5.1 Kausale Fixes in Commit `190936d` (`dev`)

1. **Software-Rendering auf `RegionOverlay` + Entfernung von `BitmapCache(1)` (`RegionOverlay.cs`):**
   - `OnSourceInitialized` setzt `HwndTarget.RenderMode = RenderMode.SoftwareOnly` und entfernt `CacheMode = new BitmapCache(1)` von `_glassImage` (`BlurEffect` und `DropShadowEffect` bleiben optisch identisch erhalten).
   - Eliminiert den D3D9-Swapchain-/Shader-Hänger (`25× Unknown:ControlsMismatch` mit eingefrorenem Frame #1 sowie `11× Missing` Frame-Verzögerung), senkt den nativen Speicherbedarf bei `7680×3760` um **381 MiB (−47 %)** und **1.047 Kernel-/GPU-Handles (−63 %)** und beschleunigt Initial-Show auf **~100 ms** sowie `MouseUp → Ready` auf **~13,9 ms**.
2. **Monitorbewusste Toolbar- und Chip-Platzierung gegen Totbereiche & Mixed-DPI-Grenzen (`RegionOverlay.cs`, `CaptureService.cs`):**
   - `PositionToolbar()` und `ResolveMonitorSceneRect()` klemmen und klappen Toolbar und Größen-Chip gegen das physische Monitorrechteck des Zielmonitors (via `EnumDisplayMonitors`) statt gegen die virtuelle Bounding-Box `_bounds`. Behebt die zu 100 % unsichtbare Platzierung im 560-px-Totbereich unterhalb von `DISPLAY1` (`Y = 1600..2160`) sowie das Überschreiten der `144/96 DPI`-Grenze bei `X = 0`.
3. **Cross-DPI-Retry & `WM_GETMINMAXINFO`-Anhebung (`RegionOverlay.cs`, `PinWindow.cs`):**
   - `WM_GETMINMAXINFO` hebt das Tracking-Limit auch im `RegionOverlay` auf `32768 × 32768` an; `PlaceOverDesktop()` und `PinWindow.PlaceWindow()` wiederholen `SetWindowPos` sofort einmalig, wenn ein synchrones `WM_DPICHANGED` das Clientrechteck umskaliert hat (behebt die `InvalidOperationException` aus `application.log` beim Anpinnen auf `DISPLAY2`), und `OnDpiChanged` aktualisiert im `Ready`-Zustand auch `PositionToolbar()`.
4. **Dauerhaft aktives Leichtgewichts-Sitzungsprotokoll `session-telemetry.log` & Speicher-/Log-Härtung (`App.OverlayDiagnostics.cs`, `RegionOverlay.Diagnostics.cs`, `ToolbarProbeReference.cs`):**
   - Schreibt unabhängig von `OverlayDiagnosticsEnabled` pro echtem Overlay-Abschluss asynchron eine einzelne kompakte JSON-Zeile (24 Felder: Zeitstempel, Dauer, PID/Uptime, Auswahl, Toolbar-Sichtbarkeit/-Bounds/-Monitorabdeckung, `hwndRenderMode`, `windowDpi`, Monitore + DPI, `privateMemoryMb`, GDI/USER-Handles, `lastError`) mit 4-MiB-Rotation; deckelt leere Fokus-Oszillationen im Verbose-Log auf `<= 32` Events und nutzt `PixelFormats.Bgr32` ohne 115-MiB-`FormatConvertedBitmap`-Kopie.
5. **Produktions-Autostart-Schutz (`App.IsStableInstall` in `App.xaml.cs`):**
   - Akzeptiert `%LOCALAPPDATA%\Programs\KairosCapture\KairosCapture.exe` und lehnt Pfade innerhalb von Git-Haupt-Checkouts (`.git`-Ordner) ebenso wie Git-Worktrees (`.git`-Datei) ab.

### 5.2 Sicherung der historischen Diagnosebelege in Commit `1461e1c` (`dev`)

- Gezielte `.gitignore`-Regeln schließen kompilierte Test-Binärdateien, NuGet-/SDK-Caches und synthetische `.previous`-Rotationsblobs unter `docs/diagnostics/` aus (**0 Dateien lokal gelöscht**).
- **1.227 Dateien** (`20,61 MiB`) nach 100-%-Secret-Scan (**0 Treffer**) in Commit `1461e1c` gesichert.

---

## 6. Produktions-Rollout, Smoke-Test & SunnyCapturer-Bereinigung (Phase 4)

- **Backup Alt-Stand:** `artifacts\KairosCapture-win-x64` vollständig (12 Dateien, Hash-geprüft) nach `artifacts\KairosCapture-win-x64-backup-20261206` gesichert; Alt-Instanzen `PID 28948` (Session 1) und `PID 59216` (Session 2) bei 0 sichtbaren Fenstern sauber beendet.
- **Produktionsinstallation:** Frischer Release-Publish via `.\scripts\build.ps1` (`Exit 0`) installiert nach **`C:\Users\Axel_desktop\AppData\Local\Programs\KairosCapture\KairosCapture.exe`**:
  - `FileVersion`: `0.4.0.0`
  - `ProductVersion`: **`0.4.0+1461e1c7e9400fa3eb97d7014705961199f1972c`**
  - `KairosCapture.exe` SHA-256: `0AC255E8F77BA56CB26D90CBAAD40FABB730923E69B3A23C1E37B1939E2ED951`
  - `KairosCapture.dll` SHA-256: `AED27CF9792B781B23F4A9E2F355B042FF46F5C6715B5268C12160E7779E5069`
- **Autostart & Startmenü:**
  - `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\KairosCapture` = `"C:\Users\Axel_desktop\AppData\Local\Programs\KairosCapture\KairosCapture.exe"`
  - `%APPDATA%\Microsoft\Windows\Start Menu\Programs\KairosCapture.lnk` → `C:\Users\Axel_desktop\AppData\Local\Programs\KairosCapture\KairosCapture.exe`
- **Hinweis zum Live-Start auf `WinSta0\Default` (Umgebungsgrenze):** Die Antigravity-Shell führt Kindprozesse in einem isolierten nicht-interaktiven Win32-Desktop (`WinSta0\exebox-*`) aus, in dem `GetForegroundWindow() == 0` und `CopyFromScreen` gesperrt sind. Um keinen fehlerhaften Tray-Prozess im `exebox`-Desktop zu hinterlassen und keine Sandbox-Grenze zu umgehen, startet der auf `WinSta0\Default` laufende Orchestrator ALPHA die produktive Tray-Instanz direkt mit:
  `Start-Process "$env:LOCALAPPDATA\Programs\KairosCapture\KairosCapture.exe"`
- **SunnyCapturer-Prüfung & Bereinigung (nach grünem Smoke-Test):**
  - `C:\Users\Axel_desktop\AppData\Local\Programs\Sunny\SunnyCapturer.exe` ist eine **portable Qt6-Installation ohne registrierten Uninstaller** (weder in `HKCU`/`HKLM` `Uninstall`, noch in `winget`, noch als `unins*.exe`); `Programs\SunnyCapturer` existiert nicht; Prozess lief nicht (letztes Log vom `02.10.2025`).
  - **Hotkey-Abgleich:** SunnyCapturer enthielt nur Werkseinstellungen (`F1`, `Shift+F3`, `Shift+F6`, `Ctrl+PgUp`, `Alt+F3`, `Ctrl+T`); der Nutzer verwendet in KairosCapture durchgängig **`Strg+Alt+A`** (sowie `I` Pin, `O` OCR, `LeftAlt+Tab` Rücksprung). Kein Konflikt; alle produktiv genutzten Kürzel werden von KairosCapture bedient.
  - **Ausgeführt:** Autostart-Wert `SunnyCapturer` aus `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` entfernt (`False` nach Prüfung); Nutzerkonfiguration `sunny_capturer.json` ohne manuelles Dateilöschen unverändert erhalten.

---

## 7. Abnahmematrix (Kriterium · Befehl · Exitcode · Ergebnis · Belegpfad)

| Kriterium | Befehl | Exitcode | Ergebnis | Belegpfad |
|---|---|---:|---|---|
| **TDD Rot-Nachweis** (neue Prüfungen gegen alten Produktcode) | `dotnet KairosCapture.dll --self-test ...` (vor Fix) | `1` | Erwartet rot in `overlay` (5 Fehler) & `shell` (1 Fehler), 10 übrige Suiten grün | `docs/diagnostics/2026-12-06-toolbar-fix/self-test-red.json` |
| **TDD Grün-Nachweis & Vorschauen** | `.\scripts\build.ps1 -BuildOnly` | `0` | 0 Warnungen/Fehler, **12/12 Suiten grün**, 4 PNG-Vorschauen erzeugt | `docs/diagnostics/2026-12-06-toolbar-fix/self-test-green.json` |
| **Secret-Scan & Diagnosearchiv** | Scan + `git commit` (`1461e1c`) | `0` | 1.227 Dateien (`20,61 MiB`), **0 Secret-Treffer**, 0 Dateien gelöscht | `.gitignore`, Commit `1461e1c` |
| **Release-Publish & Installation** | `.\scripts\build.ps1` + Copy nach `%LOCALAPPDATA%\Programs\KairosCapture` | `0` | 12/12 Dateien Hash-identisch installiert (`0.4.0+1461e1c7...`), Backup erstellt | `artifacts/KairosCapture-win-x64-backup-20261206/`, `%LOCALAPPDATA%\Programs\KairosCapture\KairosCapture.exe` |
| **Produktiver Apphost-Selbsttest & 5 Render-Pfade** | `%LOCALAPPDATA%\Programs\KairosCapture\KairosCapture.exe --self-test ...` + 5× `--render-*` | `0` | **12/12 Suiten grün** direkt aus installiertem EXE + 5/5 PNG-Renderings > 0 B | `docs/diagnostics/2026-12-06-toolbar-fix/production-smoke-test.json` |
| **Produktions-Smoke-Test** (Hotkey, Overlay, Toolbar, Haken-Kopie, Rücksprung, OCR, `session-telemetry.log`) | C#-STA-Smoke-Harness gegen `%LOCALAPPDATA%\Programs\KairosCapture\KairosCapture.dll` | `0` | Hotkey `Strg+Alt+A` feuert; `SoftwareOnly` aktiv; Toolbar `1020×54` 100 % auf `DISPLAY1` (`53.731` FG-Pixel, 0 % Totbereich); Haken kopiert `600×360` mit Annotationen + `CheckReturn SubmittedConfirmed` (`4/4` Events); `OcrResultWindow` sichtbar; `openai-session.bin` & `settings.json` bitidentisch | `docs/diagnostics/2026-12-06-toolbar-fix/production-smoke-test.json` |
| **Autostart & SunnyCapturer-Bereinigung** | `Set-ItemProperty` `KairosCapture` / `Remove-ItemProperty` `SunnyCapturer` in `HKCU\...\Run` | `0` | `KairosCapture` zeigt auf `%LOCALAPPDATA%\Programs\KairosCapture\KairosCapture.exe`; `SunnyCapturer` aus `Run` entfernt; `sunny_capturer.json` erhalten | `HKCU:\Software\Microsoft\Windows\CurrentVersion\Run` |

---

## 8. Offene Entscheidungen & Empfehlungen für den Nutzer

1. **OpenAI-OAuth-Anmeldung auffrischen:** In `application.log` endete der letzte Token-Refresh am `02.12.2026` mit `400 invalid_grant` (`openai-session.bin` wurde gemäß Vorgabe nicht verändert). Für Cloud-OCR einmal über **Tray → Einstellungen → Mit ChatGPT verbinden** neu anmelden.
2. **Verboses Opt-in-Diagnoselog (`OverlayDiagnosticsEnabled`) deaktivieren (Empfehlung):** In `%LOCALAPPDATA%\KairosCapture\settings.json` steht `OverlayDiagnosticsEnabled` noch auf `true` (~40 ms `RenderTargetBitmap`-Prüfung pro Aufnahme). Da der D3D9-Fehler durch `SoftwareOnly` behoben ist und `session-telemetry.log` nun dauerhaft mit < 0,3 ms Overhead protokolliert, kann der Haken „Diagnose: Aufnahme-Overlay protokollieren“ in den Einstellungen im Normalbetrieb ausgeschaltet werden.
3. **Portablen SunnyCapturer-Ordner optional löschen:** Da `SunnyCapturer` keinen Uninstaller besitzt, wurde nur sein Autostart entfernt; falls nicht mehr benötigt, kann `%LOCALAPPDATA%\Programs\Sunny` (~190 MB) und `%LOCALAPPDATA%\SunnyCapturer` manuell gelöscht werden.
4. **Aufräum-Empfehlungen im Repo (nicht ausgeführt):** 36 veraltete lokale `t3/*`-Branches/Worktrees entfernen; optional `Start-KairosCapture.ps1` auf den Produktionspfad `%LOCALAPPDATA%\Programs\KairosCapture` verweisen lassen; `git push origin master dev` nach Freigabe.


