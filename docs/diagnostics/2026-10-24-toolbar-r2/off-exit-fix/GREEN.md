All four functional checks passed against the newly built actual Release DLL. Its SHA256 is `D81711C828A3D71ACC153D9B51618B5E3095CF7B953D88B9DDC014154B046C35`.

| Scenario | Actual result | Process exit | Evidence |
| --- | --- | --- | --- |
| completed-never-used | OnExit returned while SessionQueueGate remained held. The holder watchdog did not expire. | 0 | green/completed-never-used.json |
| completed-used | OnExit returned while SessionQueueGate remained held. The completed queue reference remained unchanged. | 0 | green/completed-used.json |
| pending-completes | The real QueueOverlaySession accepted a write to the synthetic sink. OnExit waited, then returned after the write completed. | 0 | green/pending-completes.json |
| pending-bounded | OnExit returned while the accepted write remained blocked. Releasing the sink then completed the write and cleared the pending count. | 0 | green/pending-bounded.json |

Each case used a separate STA process. The actual App was constructed without startup, resources initialization, or an Application.Run call. The harness invoked actual protected OnExit by reflection. All GREEN cases recorded no application windows, MainWindow, or tray before and after the call. All recorded IsExiting as true afterward.

The pending-completes case observes the calling STA thread in a wait state before it releases the synthetic sink. The pending-bounded case leaves that sink blocked until OnExit returns. Neither pending-write case used a sink watchdog release. The sink only returned an in-memory Written result. It did not access user data or diagnostic logs.

The assertions check synchronization and completion order. They do not report a latency, throughput, or speedup. The bounded-drain control proves return before the external sink watchdog. The exact source guard check proves that the retained drain call still uses `TimeSpan.FromMilliseconds(250)`.

The original isolated Release build and self-test command exited zero. The build reported zero warnings and zero errors. The SDK was 10.0.401. The expected and actual HEAD were both `b44a54a279f267f6e4c2305e6cae462c992f0665`.

All ten existing self-tests passed with empty error arrays in `build/self-test/self-test.json`:

- capture.
- editor.
- overlay.
- toolbar-probe.
- openai.
- shell.
- settings.
- hotkey.
- ocr-result.
- tray.

The current-code check in `guard-check.json` passed. It verifies the exact selected guard and a byte-for-byte comparison with the captured original file after only the specified string replacement.
