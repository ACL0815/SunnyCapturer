# Deployment fix round 2

The release binding is an immutable value containing the original JSON bytes, SHA-256, final independent PASS receipt, matrix path and hash, complete release manifest, and exact product build-input inventory. Preparation produces a different candidate schema. It cannot produce authorization.

The transaction owns three process states, running, confirmed stopped, and unknown. All idle, overlay, source, ready, and binding checks run before stop. The stop RPC is attempted once. An uncertain acknowledgement causes one read-only Effects query. Only a confirmed stopped identity permits mandatory recovery and one restart. An unknown stop status never permits a start.

After confirmed stop, the transaction installs the frozen verified release or restores the complete old installation. It validates the standard directory against the frozen old or new manifest immediately before the single restart. Input does not gate this mandatory recovery. Settings and exact retained-handle checks remain enforced. A changed verifier file cannot authorize another release during this attempt.

The existing Node engine owns directory consistency. The C# host owns the retained handle and the at-most-once stop and start effects. Native CreateProcessW with handle inheritance disabled owns the user launch. The launch environment removes DOTNET_ROOT, all DOTNET_ names, and KAIROS_DIAGNOSTIC_LOG_DIRECTORY. Ordinary variables survive.

Two designs were considered in-thread under the no-delegates instruction. Revalidating and accepting a new binding at every phase repeats the A/B release bug. Freezing the original bytes and comparing all later validations against them makes one release authoritative. The latter is selected. A second possible recovery design gates every phase on input. It can strand the stopped application. The selected design gates only elective work before stop and performs one bounded recovery afterward.

The throughput checkpoint is to finish the binding, transaction, and launch corrections as one bounded round, run synthetic fixtures through the real pipe and native launch helper, then record exact commands, exits, hashes, and FIXDIFF. No product launch, settings write, deployment, GUI, native input test, commit, or delegation is permitted. Independent final product verification stays with the runner.
