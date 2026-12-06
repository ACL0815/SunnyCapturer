# Astra review R2

codex/gpt-6-astra, high, default. Fresh read-only review of fixround1 and first operational adapter review. No product fixdiff findings were raised. Two deployment findings are accepted.

1. Warning. Deploy validateBinding accepts the same schema as preparation receipts and requires only three source hashes. A preparation candidate could authorize a stale binary after another product source changes. Require a final independent verifier receipt, its matrix reference, and a complete build-input inventory. Compare the exact inventory including added or removed inputs, XAML, source, resources and project configuration.
2. Warning. The transaction holds binding A but later validations reread and accept binding B without requiring equality. A could be staged and launched after B is independently validated. Freeze the initial manifest bytes/hash and reject changes before elective stop/start. Ready, stage and installed manifests must match that same binding. Mandatory consistency recovery must still run on interruption.

Runner will apply these small operational fixes together after the remaining R2 reviewers return. They consume the combined second review fix round. Product source remains frozen pending review completion and fresh independent verification.
