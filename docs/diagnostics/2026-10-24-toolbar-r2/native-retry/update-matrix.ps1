$ErrorActionPreference = 'Stop'
$matrix = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../2026-10-22-toolbar-verifier-matrix.md'))
$terminal = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'prior-thread-terminal.json') -Raw | ConvertFrom-Json
$summary = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'summary.json') -Raw | ConvertFrom-Json
if (-not $terminal.matrixWriteAllowed -or $null -ne $terminal.thread.activeRunId -or $terminal.recentRuns[0].status -ne 'completed' -or $summary.supplementGate -ne 'PASS') { throw 'Terminal writer and passing supplement are required.' }
$backup = Join-Path $PSScriptRoot 'matrix-before-native-retry.md'
if (Test-Path -LiteralPath $backup) { throw 'Matrix update already prepared. Inspect its retained proof before any other write.' }
$bytes = [IO.File]::ReadAllBytes($matrix)
$originalHash = (Get-FileHash -LiteralPath $matrix).Hash
[IO.File]::WriteAllBytes($backup,$bytes)
$old = [IO.File]::ReadAllText($matrix)
$start = $old.IndexOf('Kriterium | Befehl | Exitcode | Ergebnis + Belegpfad',[StringComparison]::Ordinal)
if ($start -lt 0) { throw 'Original matrix table header unavailable.' }
$intro = @'
# Unabhängiger Endnachweis der Toolbar-Diagnose, Runde 2

Gesamturteil **PASS WITH ACCEPTED LIMITATIONS** für den autorisierten lokalen Commit. Der einmalige freigegebene native Harness-Retry N2 besteht mit Exitcode 0. Damit ist die einzige fehlende Pflichtausführung des vorherigen Endverifiers geschlossen. Alle übrigen Pflichtprüfungen bleiben dessen eigene Ergebnisse. Die beiden P2 und neun P3 bleiben auf ausdrückliche Anweisung ungefixt. Gate A gilt unter bestandenem OFF-Nachweis mit der akzeptierten Einschränkung 'Diagnosemodus kann nach Ready einmalig etwa 40 ms UI-Arbeit verursachen'.

Zwei unabhängige Worker liefen als `codex/gpt-6.1-sol`, xhigh, ohne Delegation. Der vollständige frische Endverifier unter `verifier-final` führte B1/O1/E0/E1/T1/R1/S1/I1/I2 aus. Der getrennte Supplement-Worker unter `native-retry` führte ausschließlich die fehlende native Validierung und deren Identitäts- und Erhaltungsprüfungen aus. Beide sahen denselben unveränderten 24-Dateien-Stand auf `dev`, HEAD `b44a54a279f267f6e4c2305e6cae462c992f0665`, und dieselbe frische Produkt-DLL. Der Supplement-Worker wiederholte keine Unit-Suiten und keinen Produktbuild. [Supplement-HANDOFF](2026-10-24-toolbar-r2/native-retry/HANDOFF.md), [Supplement-Summary](2026-10-24-toolbar-r2/native-retry/summary.json).

Die ursprünglichen Tabellenzeilen bleiben vollständig erhalten und dem ersten Endverifier zugeordnet. N1 mit Exit 1 und die dort nicht erreichten Klassifikationen sind historische Befunde dieses ersten Auftrags. Sie werden nicht in einen Erfolg umgeschrieben. N2 ist der separat autorisierte zweite native Versuch über beide Worker und der einzige Versuch des Supplements. Seine zusätzliche Szenenbreite ist die einzige Fixture-Quelländerung. Der frühere Abbruch beweist keinen Produktfehler. [Exakter Harness-Diff](2026-10-24-toolbar-r2/native-retry/harness-only.diff), [ursprünglicher Abbruch](2026-10-24-toolbar-r2/verifier-final/native-result/result.json).

Vor dem Matrixschreiben bestätigte `t3_thread_read` den richtigen vorherigen Verifier mit abgeschlossenem letztem Run und activeRunId null. [Terminalbeleg](2026-10-24-toolbar-r2/native-retry/prior-thread-terminal.json). Die vorherige Matrix ist bytegenau unter [matrix-before-native-retry.md](2026-10-24-toolbar-r2/native-retry/matrix-before-native-retry.md) erhalten. Die ältere abgebrochene Evidenz unter `2026-10-24-toolbar-r2/verifier` ist weiterhin kein Endurteil.

Alle ursprünglichen Befehlskennungen stehen in [verifier-final/COMMANDS.md](2026-10-24-toolbar-r2/verifier-final/COMMANDS.md). Die neuen Kennungen P2/B2/N2/V2/M2 stehen in [native-retry/COMMANDS.md](2026-10-24-toolbar-r2/native-retry/COMMANDS.md). Die jeweiligen Manifeste enthalten tatsächliche ausführbare Dateien, Argumentarrays, isolierte Umgebung, Prozessidentitäten und Exits. Arbeitsverzeichnis ist `C:/Users/Axel_desktop/.t3/projects/kapture`.

'@
$rows = @'
Supplement, Monitorraum und einzige Fixtureänderung | P2 | 0 | PASS. Arbeitsfläche 3840x2088, eigener Host 1280x640. Ausschließlich Breitenobergrenze 1024 zu 1280 in eigener Program.cs-Kopie, Rückersetzung bytegleich. Keine Geometrieanpassung im Produkt und keine abgeschwächten Assertions. [Preflight](2026-10-24-toolbar-r2/native-retry/geometry-preflight.json), [Diff und Hashes](2026-10-24-toolbar-r2/native-retry/harness-delta.json).
Supplement, Fixturebuild gegen die frische Endverifier-DLL | B2 | 0 | PASS. Explizites SDK, eigene obj/bin/Umgebung, null Warnungen und Fehler. Referenz, lokale DLL und tatsächlich geladene Assembly sind bytegleich, SHA256 D3CDABD63C430AB5D5A9FEEFF4200BBA6C4C0429331E71696144229F3BA9958E. [Befehlsmanifest](2026-10-24-toolbar-r2/native-retry/commands.json), [Binäridentität](2026-10-24-toolbar-r2/native-retry/binary-identity.json).
Supplement, genau ein sicherer nativer Retry | N2 | 0 | PASS. Drawn, Missing mit zwei goldenen Kontrollen, partiell Ambiguous/MixedPixels und Unknown/Occluded tatsächlich erreicht. Vordergrund unverändert, kein Produkt-HWND, keine globale Eingabe und keine gespeicherten Bildpuffer. N1-Exit 1 bleibt erhalten. [Native-Ergebnis](2026-10-24-toolbar-r2/native-retry/native-result/result.json).
Supplement, tatsächliche Referenzgeometrie | N2 und V2 | 0 | PASS. DPI144, Toolbar X164/Y406/Breite1020.0000000000073. Unverändertes RoundOut ergibt Right1185 innerhalb Desktop-Right1304. 3072 eingeschlossene und 2926 unterscheidende Pixel. Keine Rundung oder Snap-Anpassung. [Beobachtete Geometrie und Zählwerte](2026-10-24-toolbar-r2/native-retry/summary.json).
Supplement, gleicher Quellstand über beide unabhängige Worker | P2, I2 und V2 | 0 | PASS. Alle 24 Quellen stimmen mit Eingang und Abschluss des Vorverifiers überein. Gesamte src-Identität AB84B33A8EC701AD026388AAB8B7CA441BA011DA881421DD6B5C52A99EB749C0, kanonischer Patch 4B45927344310D9A5D03883AFBA844A7D547A8190421D7A6DA75007E0465D82A. Nur der früher freigegebene OnExit-Guard unterscheidet sich vom Opus-Stand. [Quellvergleich](2026-10-24-toolbar-r2/native-retry/prior-identity.json), [Patch](2026-10-24-toolbar-r2/native-retry/patch-identity.json).
Supplement, geschützte Dateien und bestehender Prozess | I2 und V2 | 0 | PASS. Alle 196 geschützten Dateien samt Schreibinstanzen und Inventar, PID64188 samt Start/Pfad, Branch, HEAD, Index und Stash unverändert. Keine Live-Loginhalte gelesen. Kein eigener Fixtureprozess verbleibt. [Erhaltung](2026-10-24-toolbar-r2/native-retry/preservation.json), [23 Evidenzprüfungen](2026-10-24-toolbar-r2/native-retry/summary.json).
Supplement, serialisierte Matrixergänzung und Ergebniszuordnung | t3_thread_read, V2 und M2 | 0 | PASS. Vorverifier terminal ohne aktiven Run, alle früheren Zeilen erhalten. Frühere Unit- und Komponentenergebnisse bleiben beim ersten Worker. Insgesamt zwei native Versuche, davon genau einer im Supplement. [Terminalbeleg](2026-10-24-toolbar-r2/native-retry/prior-thread-terminal.json), [Matrixänderung](2026-10-24-toolbar-r2/native-retry/matrix-update.json).
'@
$anchor = 'Vollständiger unabhängiger Opus-Review |'
$tail = $old.Substring($start)
if ([regex]::Matches($tail,[regex]::Escape($anchor)).Count -ne 1) { throw 'Unique insertion anchor unavailable.' }
$new = $intro + "`n" + $tail.Replace($anchor,$rows+"`n"+$anchor)
$oldRows = @($old -split "`r?`n" | Where-Object { $_.Contains(' | ') })
$missing = @($oldRows | Where-Object { -not $new.Contains($_,[StringComparison]::Ordinal) })
if ($missing.Count -ne 0) { throw 'A prior matrix row would be lost.' }
if ((Get-FileHash -LiteralPath $matrix).Hash -ne $originalHash) { throw 'Matrix changed after terminal read. No write performed.' }
[IO.File]::WriteAllText($matrix,$new,[Text.UTF8Encoding]::new($false))
$written = [IO.File]::ReadAllText($matrix)
if ($written -cne $new) { throw 'Matrix write verification failed.' }
[ordered]@{passed=$true;priorWriterThread=$terminal.thread.threadId;priorWriterActiveRun=$terminal.thread.activeRunId;priorWriterLastStatus=$terminal.recentRuns[0].status;beforeSha256=$originalHash;afterSha256=(Get-FileHash -LiteralPath $matrix).Hash;retainedRowCount=$oldRows.Count;missingRows=$missing;addedSupplementRows=7;backup='matrix-before-native-retry.md';overall='PASS WITH ACCEPTED LIMITATIONS';priorNativeExit=1;supplementNativeExit=0;priorOtherPassesNotRerun=$true} | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'matrix-update.json') -Encoding utf8
Write-Output "Matrix PASS WITH ACCEPTED LIMITATIONS. Prior rows retained=$($oldRows.Count), supplement rows=7."
