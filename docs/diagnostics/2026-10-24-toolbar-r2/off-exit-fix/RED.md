The retained actual Release DLL reproduces the completed-queue shutdown defect before the product patch.

The artifact is `../off-proof/build/bin/KairosCapture.dll`. Its SHA256 is `3911AD62B2803EF5EDE1C1229D54B720D91F765408B44AC6B8F59CA18E6883B6`.

Each scenario used its own STA process and instantiated the actual `KairosCapture.App` without `Run`, `InitializeComponent`, or `OnStartup`. Reflection invoked its protected `OnExit` method. No window was created or shown by the harness. The never-used queue was the actual initial `Task.CompletedTask`.

| Scenario | Actual assertion result | Process exit | Interpretation |
| --- | --- | --- | --- |
| completed-never-used | Failed | 1 | OnExit could not return until the gate-holder watchdog released SessionQueueGate. |
| completed-used | Failed | 1 | The same lock was taken for an explicitly completed task. |
| pending-completes | Passed | 0 | An accepted synthetic queued write completed before OnExit returned. |
| pending-bounded | Passed | 0 | OnExit returned with an accepted write still blocked, retaining the bounded drain. |

Both RED failures contain the exact assertion `OnExit blocked on SessionQueueGate for a completed queue.` The holder waited for an OnExit-return event while holding the private gate. Its finite watchdog released the gate to let the failing process finish. The assertion checks synchronization order. It does not measure or claim latency.

The external synthetic sink returned a Written result in memory and did not append diagnostic rows. Raw results and exact executable argument arrays are in `red/*.json` and `red/commands.json`.

The reproducible command from the checkout root was:

```powershell
& 'C:/Program Files/PowerShell/7/pwsh.exe' -NoProfile -File 'docs/diagnostics/2026-10-24-toolbar-r2/off-exit-fix/run-lock-checks.ps1' -Artifact 'docs/diagnostics/2026-10-24-toolbar-r2/off-proof/build/bin/KairosCapture.dll' -Phase red
```
