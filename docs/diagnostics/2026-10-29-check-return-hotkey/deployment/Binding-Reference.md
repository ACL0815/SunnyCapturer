# Final release binding reference

`Release.Binding.cjs` owns the binding contract. [release-binding.schema.json](release-binding.schema.json) describes the final document. `Build-ReleaseCandidate.cjs` produces only candidate data for the independent verifier.

| Field | Final value |
| --- | --- |
| `schema` | `check-return-final-release/v2` |
| `preparationOnly` | `false` |
| `readyPath` | Absolute MAIN `artifacts/check-return-ready` directory. |
| `files` | Exact ordered output of `Deployment.Engine.cjs.manifest(readyPath)`. Includes directories and every file's path, byte count, and SHA-256. |
| `buildInputs` | Exact ordered output of `Release.Binding.cjs.buildInputs(repoRoot)` at final build verification. |
| `packaging` | `framework-dependent single-file EXE plus PDB`. |
| `verifierReceipt.kind` | `independent-final-verifier` |
| `verifierReceipt.status` | `PASS` |
| `verifierReceipt.verifier` | Nonempty identity of the independent final verifier. |
| `verifierReceipt.verifiedUtc` | Parseable verification timestamp. |
| `verifierReceipt.matrixPath` | Absolute path to the existing final verification matrix. |
| `verifierReceipt.matrixSha256` | SHA-256 of the exact matrix bytes. |

The independent verifier supplies the receipt after verifying the actual final build. A candidate's presence, passing deployment-helper tests, or manually copied fields do not establish independent verification. The local receipt is an explicit verifier attestation, not a cryptographic identity signature. The operator must retain the independently produced matrix and binding.

The automatic input policy includes every file beneath `src/KairosCapture`, including hidden and ignored files, except directory trees named `bin` or `obj`. It includes source, XAML, project files, resources, icons, and application manifests. It includes ancestor `global.json`, NuGet configuration, editor and analyzer configuration, MSBuild response files, `Directory.*` configuration, all ancestor `.props` and `.targets`, and ancestor `.config/dotnet-tools.json`. It also inventories NuGet user and machine configuration directories derived from APPDATA, USERPROFILE, ProgramData, and ProgramFiles(x86). Paths are relative to the repository. Global files can have parent path components. Deployment derives the inventory itself and compares exact entries rather than opening caller-supplied input paths.

The current product project uses the SDK and contains no explicit external source or resource imports. If the build later gains inputs outside this tree and its ancestor configuration, the input policy must expand before verification authorizes that build. SDK binaries, package cache contents, build environment, and command arguments remain the independent build verifier's responsibility. The candidate inventory is a source and configuration snapshot, not build provenance by itself.

Changes to file content, length, presence, or inventory ordering reject the binding. New files and removed files also reject it. Reparse inputs and unsupported filesystem entries reject the inventory. Empty source directories are not build inputs. Release directories are represented explicitly in the release manifest.

The initial JSON bytes produce one SHA-256. The worker must match the main command's hash. Every later file read must match the same hash before any schema, matrix, ready, or input validation can succeed. Whitespace-only manifest replacement also fails. The frozen value is recursively immutable. Stage and installed checks use its original file manifest, never a reread binding with a different hash.

A changed binding before stop refuses stop. A changed binding after confirmed stop records the interruption, completes filesystem recovery, and permits the one mandatory restart only from the complete frozen old or verified new installation. No later binding can authorize new files during recovery. A missing or malformed binding, missing matrix, or inaccessible input returns Pending.
