# Check RETURN deployment fix round 2

Operational corrections A through F are implemented in one combined fix round. This worker did not run `--deploy`, stop or start Kairos, change its settings, show a window, or send input. Final independent product verification, the final release binding, native acceptance, and actual deployment remain pending.

```cmd
node C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-check-return-hotkey\deployment\Deploy-CheckReturn.cjs --deploy --manifest C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\check-return-deployment-prep\verified-release.json
```

The command is executable once the independent verifier supplies the final receipt. No preparation candidate authorizes deployment. A missing manifest yields Pending. See [README.md](README.md) for the runtime contract and [Binding-Reference.md](Binding-Reference.md) for verifier fields.

| Finding | Correction | Evidence |
| --- | --- | --- |
| Candidate and three-source receipt could authorize stale code. | Final independent PASS receipt, existing matrix path and hash, complete exact product and build-config inventory. | Candidate, incomplete inventory, added, deleted, and changed input rejection cases. |
| Binding A could be installed after revalidation accepted B. | Freeze the original bytes and hash before the host. Later checks require the same hash and frozen files. | Manifest swaps before and after stage, backup, stop, park, install, and start. |
| A launched child could retain host pipes. | Native CreateProcessW disables inheritance. Outer host uses files and a non-killing deadline. | Owned child stays alive after file and captured-pipe launchers return. Deadline releases caller without kill. |
| Helper runtime and diagnostic environment leaked into startup. | Remove DOTNET_ROOT, all DOTNET_ names, and diagnostic-log override. Preserve ordinary environment. | Actual owned launch observes clean environment and ordinary Unicode sentinel. |
| Input after confirmed stop could strand Kairos. | Finish consistency without an input gate and attempt exactly one restart of complete old or verified new standard files. | Post-stop input, filesystem interruption, corrupt new install, corrupt parked reserve, full-backup recovery, and no-complete-reserve refusal. |
| Uncertain stop and missing manifest evidence was misleading. | Query Effects once after uncertain stop. Record confirmed or unknown state. Treat unavailable manifest as Pending. | Mock pipe recovery after lost acknowledgement, unknown and unavailable Effects cases, and missing-manifest CLI check. |

The original acceptance bug was reproduced against the retained before snapshot. Its output was `actualCandidateAccepted=true` for a preparation candidate with unbound XAML and no independent receipt. The corrected binding suite rejects that document. [Reproduce.cjs](../fix-r2-deployment/Reproduce.cjs) reruns the safe baseline trigger.

The latest integrated suite passes 69 transaction scenarios, 22 C# mock scenarios, 22 transport assertions, 35 binding scenarios, and 3 owned-launch scenarios. These are scenario counts, not counts of every assertion within them. Their [result.json](../../../../artifacts/check-return-deployment-prep/verification/live-2026-10-29T17-29-51-643Z-55272/result.json) and command receipts contain the exact execution evidence. The consolidated final verification receipt is [verification.json](../fix-r2-deployment/verification.json). Its command file records exact arguments, exits, and output paths.

The owned launch tests assert actual process liveness after the launcher returns. Standard handles resolve to character devices, not the outer host files or pipes. The clean launch tests remove helper runtime and diagnostic variables and preserve an ordinary Unicode value. The deadline fixture deliberately uses a helper environment because it tests host timeout survival, not the sanitized user-launch boundary. Every owned fixture acknowledges exit, and process liveness checks confirm cleanup.

The C# helper compiles with warnings treated as errors. Offline preparation compiles current retained copies of the settings contract and passes five missing, null, empty, valid, and invalid hotkey cases without changing fake preferences. It reports framework-dependent single-file packaging. These tests do not substitute for fresh independent verification of the final product binary.

The canonical Node engine owns the transaction. The retained C# host owns exact identity and at-most-once effects. The duplicated PowerShell engine is removed so it cannot retain the obsolete stopped-on-input behavior. Legacy verification entry points forward to the synthetic Node suite. Historical report generators cannot overwrite this handoff with earlier claims.

The [FIXDIFF](../fix-r2-deployment/FIXDIFF.patch), [file-hashes.json](../fix-r2-deployment/file-hashes.json), [before-manifest.json](../fix-r2-deployment/before-manifest.json), and retained before files make this operational diff reviewable without Git mutation. Product source and product tests were read only. Native user-input tests remain pending an idle window and user acceptance. No commits, pushes, PRs, stash changes, .gitignore changes, GUI operations, or live adapter process effects occurred.

Model the Domain shaped the immutable binding and confirmed-stopped recovery state. Prove It Works required the actual pipe host and native owned-process launch rather than source inspection alone. The [design record](../fix-r2-deployment/Design.md) records the in-thread alternatives and throughput checkpoint.

Dispatch ledger. Implementation, design, and verification ran in-thread under the explicit no-delegates instruction. This is worker verification, not an independent final product verdict.
