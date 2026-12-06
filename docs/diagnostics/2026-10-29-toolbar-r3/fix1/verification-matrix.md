The actual commands, argument arrays, working directory, PIDs, UTC start times and exit codes are in [commands.json](runs/469896ed21aa40dfa9a20e4cb69233d9/commands.json).

| Criterion | Command | Exit code | Result and evidence |
|---|---|---:|---|
| sdk-version | `C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe` with arguments in commands.json | 0 | Expected 0; timeout=false. [stdout](runs/469896ed21aa40dfa9a20e4cb69233d9/sdk-version.stdout.log) |
| build | `C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe` with arguments in commands.json | 0 | Expected 0; timeout=false. [stdout](runs/469896ed21aa40dfa9a20e4cb69233d9/build.stdout.log) |
| publish | `C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe` with arguments in commands.json | 0 | Expected 0; timeout=false. [stdout](runs/469896ed21aa40dfa9a20e4cb69233d9/publish.stdout.log) |
| self-test | `C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-3063fea9\artifacts\KairosCapture-toolbar-r3-fix1-staging\KairosCapture.exe` with arguments in commands.json | 0 | Expected 0; timeout=false. [stdout](runs/469896ed21aa40dfa9a20e4cb69233d9/self-test.stdout.log) |
| process-fixture-publish | `C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe` with arguments in commands.json | 0 | Expected 0; timeout=false. [stdout](runs/469896ed21aa40dfa9a20e4cb69233d9/process-fixture-publish.stdout.log) |
| process-cases-1 | `C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-3063fea9\artifacts\KairosCapture-toolbar-r3-fix1-staging\.verification\469896ed21aa40dfa9a20e4cb69233d9\fixture with spaces\KairosCapture.exe` with arguments in commands.json | 0 | Expected 0; timeout=false. [stdout](runs/469896ed21aa40dfa9a20e4cb69233d9/process-cases-1.stdout.log) |
| process-cases-2 | `C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-3063fea9\artifacts\KairosCapture-toolbar-r3-fix1-staging\.verification\469896ed21aa40dfa9a20e4cb69233d9\fixture with spaces\KairosCapture.exe` with arguments in commands.json | 0 | Expected 0; timeout=false. [stdout](runs/469896ed21aa40dfa9a20e4cb69233d9/process-cases-2.stdout.log) |
| native-fixture-build | `C:\Users\Axel_desktop\.t3\projects\clockify\.dotnet\dotnet.exe` with arguments in commands.json | 0 | Expected 0; timeout=false. [stdout](runs/469896ed21aa40dfa9a20e4cb69233d9/native-fixture-build.stdout.log) |
| apphost-invalid-private | `C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-3063fea9\artifacts\KairosCapture-toolbar-r3-fix1-staging\KairosCapture.exe` with arguments in commands.json | 2 | Expected 2; timeout=false. [stdout](runs/469896ed21aa40dfa9a20e4cb69233d9/apphost-invalid-private.stdout.log) |
| apphost-parent-timeout | `C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-3063fea9\artifacts\KairosCapture-toolbar-r3-fix1-staging\KairosCapture.exe` with arguments in commands.json | 2 | Expected 2; timeout=false. [stdout](runs/469896ed21aa40dfa9a20e4cb69233d9/apphost-parent-timeout.stdout.log) |

All 11 suites passed in [self-test.json](runs/469896ed21aa40dfa9a20e4cb69233d9/self-test/self-test.json).

| Suite | Result | Errors |
|---|---|---:|
| capture | passed | 0 |
| editor | passed | 0 |
| overlay | passed | 0 |
| toolbar-probe | passed | 0 |
| openai | passed | 0 |
| shell | passed | 0 |
| settings | passed | 0 |
| hotkey | passed | 0 |
| ocr-result | passed | 0 |
| tray | passed | 0 |
| restart | passed | 0 |

Native process run 1 passed all four cases in [checks.json](runs/469896ed21aa40dfa9a20e4cb69233d9/process-cases/run-edca4eeadeac45f4a2928f7953a9872b/checks.json).

Native process run 2 passed all four cases in [checks.json](runs/469896ed21aa40dfa9a20e4cb69233d9/process-cases/run-6c4c8f689bd84f2d9a0f17420c5f67d6/checks.json).

Both runs used the same process-cases parent directory. Cases cover wait-for-exit, already-exited, creation-changed and timeout.

Eight index-free patch checks and reconstructions exited 0 in [patch-manifest.json](patch-manifest.json). Seven raw applied hashes differ only by line endings. Both reconstructed source trees match the final source after CRLF normalization.

The identity script exited 0. [closure-check.json](closure-check.json) confirms the protected state, current source, unchanged Parent/predecessor source and zero own test processes.
