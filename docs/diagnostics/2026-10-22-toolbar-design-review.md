**Recommend B as the base, with the bounded corrections below.** Its single summary line and smaller integration match the requested outcome. A contributes stronger capture-validity and lifecycle rules, but its checkpoint files and 128 KiB schema should not become the storage design.

Neither candidate used my model, **gpt-6-astra**. A used Sol; B used Opus. This is a design review, not implementation verification.

| Criterion, 1–5 | A | B | Assessment |
|---|---:|---:|---|
| Compact, independently retained line/session | 2 | 4 | A deliberately substitutes per-session checkpoint files. B supplies the requested line, but monitor/DPI coverage and last-Ready preservation need strengthening. |
| Discriminative screen evidence, dimming, ambiguity, native failures | 4 | 2 | A specifies measured geometry, CAPTUREBLT, independent capture controls, and explicit uncertainty. B’s capture omits CAPTUREBLT and its native gates leave failure-status handling underspecified. |
| Bounded UI/async lifecycle, staleness, closing | 4 | 2 | A addresses deadlines, stuck native calls, and stale references. B lacks frame/capture deadlines, uses incomplete revision validity, and adds synchronous terminal logging. |
| Small, maintainable integration and observation reuse | 2 | 4 | B has the better starting shape. A adds storage machinery and trace-envelope changes disproportionate to this request. Both can reuse more existing observations. |
| Deterministic tests and safe real-screen verification | 4 | 1 | A describes a safe rehosted fixture. B shows the activating product overlay and attempts foreground restoration, violating the required absence of user-instance side effects. |

These scores assess the designs as written. They are not a vote to combine both architectures. B’s weaknesses are concentrated changes that fit its smaller structure.

The relevant designs are [A](/C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-34f1372a/docs/diagnostics/2026-10-22-toolbar-design.md) and [B](/C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-7da875c7/docs/diagnostics/2026-10-22-toolbar-design.md).

**Necessary grafts and corrections**

1. **Keep B’s line/session contract; borrow A’s preservation semantics.** Maintain the latest Ready observation through the existing snapshot path, rather than sampling it only at probe dispatch and immediately before closing. Otherwise Ready → dragging → close can lose the useful state. Include identity, start/end time, terminal state, completion/end reason, last-Ready visibility, calculated/measured bounds, actual size, effective opacity, and clearly named frame counts. Preserve monitor/DPI observations independently of probe success, including never-Ready sessions. Distinguish pre-close state from terminal state. Label composition callbacks and chrome render submissions accurately; neither proves presented toolbar frames.

2. **Use A’s measured geometry and narrow reference validity checks.** Reuse `ElementObservation.MeasuredScreen`, `MapToScreen`, and existing monitor/native statuses. B’s `_bounds + ToolbarBounds` assumes the placement being investigated is correct. Check geometry and relevant template appearance again before accepting a result. Source inspection shows size, visibility, and layout handlers record observations without necessarily advancing `_visualRevision`; revision equality alone is insufficient. Keep one owner for this validity decision. Do not introduce a second general observation framework.

3. **Correct capture and native validity.** Use direct native `BitBlt(SRCCOPY | CAPTUREBLT)`. The retained [baseline evidence](/C:/Users/Axel_desktop/.t3/worktrees/kapture/t3-7f234c8e/docs/diagnostics/2026-10-22-toolbar-baseline/README.md) reports that SourceCopy-only missed toolbar/handles and direct CAPTUREBLT captured the expected pixels without changing foreground. B’s “no CAPTUREBLT, so no cursor” rationale must be rejected. Borrow A’s lightweight before/after native observations and explicit status handling. A failed cloaking query must not become “uncloaked” through a zero default. Record native visibility, cloaking, topmost, foreground, and relevant geometry independently.

4. **Keep two hypotheses, but add small independent capture controls.** Retain B’s present-versus-dimmed-absent comparison and explicit ambiguous/unknown outcomes. Borrow A’s positive frame-handle checks for a Missing verdict, using a small bounded set when available. A successful capture call plus absent-looking pixels is insufficient. Missing controls, uncertain occlusion, stale references, or unsupported color behavior yield `Unknown`. Do not require exhaustive compositor proof or import A’s entire patch-selection architecture. Foreground ownership and topmost state are observations, not visibility proof.

5. **Borrow A’s bounded lifecycle, without its checkpoint writer.** Add deadlines for waiting on frames and accepting capture results, one process-wide native capture slot, and at most one latest queued request. A timed-out native call must continue holding the slot until it returns. Closing detaches callbacks and prevents late publication without awaiting capture. Queue the immutable terminal line for bounded asynchronous writing. Reusing the writer synchronously would add its [100 ms mutex wait plus disk I/O](/C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/App.OverlayDiagnostics.cs:43) to the UI path. Preserve write-failure/suppression outcomes; “exactly once” must not imply guaranteed persistence after process or disk failure.

6. **Replace B’s live runner with the proven safe host.** Reuse the baseline’s separate, nonactivating, click-through host containing the real visual tree. Never show `RegionOverlay`, whose `OnContentRendered` calls `Activate()` and `Focus()`. Remove foreground restoration and “keep hands off” requirements. Exercise production capture/classification against present, deliberately absent, ambiguous, and occluded fixture states, with foreground and process identity checks. Keep outputs and documentation under `tests` or `docs/diagnostics`. Reject B’s `docs/kairos` edit.

**Experiments and verification still required**

- **Reference fidelity and classifier thresholds.** The baseline establishes reachable screen pixels, not correctness of either proposed classifier. Test real toolbar pixels against independently constructed expectations, including dimming-only differences, uniform backgrounds, partial toolbar evidence, black/invalid captures, and missing handle controls. Do not widen tolerances merely to obtain a pass.
- **Safe-host native gates.** Verify the same validity checks on the click-through fixture. In particular, test B’s hit-test-based occlusion assumption rather than assuming nine sample points establish visible coverage.
- **Actual UI cost.** Measure cold and warm reference construction and close latency. B’s offline `<50 ms` assertion does not establish “no noticeable delay.” Reduce bounded reference work or return `Unknown` when necessary.
- **Staleness and shutdown.** Deterministically cover layout/appearance changes without revision changes, duplicate frame timestamps, no frames, stuck capture, dispatcher shutdown, close during capture, and late completion.
- **Independent verification.** A fresh verifier must run the final code, existing suites, retention tests, and safe screen fixture. The reported nine-suite baseline pass is a starting point, not validation of the additions. Unavailable mixed-DPI/HDR scenarios remain explicitly unverified.

Keep the historical root cause **OPEN**. The available snapshot covers only **16:51:10–16:51:34** and cannot prove the cause of the earlier incident.

Laziness Protocol shaped the choice of B and rejection of checkpoint storage. Prove It Works shaped the requirement to rerun the actual final capture/classifier safely.

Dispatch ledger. Cross-judge ran in-thread on gpt-6-astra. No files changed and no delegation performed.
