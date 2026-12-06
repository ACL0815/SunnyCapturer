# Opus counter-review R1

claudeAgent/claude-opus-5-5, effort high, fastMode false. Read-only review. No GUI, test, input or deployment execution.

## Findings

1. Warning. CheckReturnSession observes foreground synchronously immediately after SendInput. This observes submission rather than the processed destination. Use a bounded cancellable post-send settle/observation, never resend, and distinguish delivery from confirmed destination in diagnostics.
2. Warning. Native fixture's immediate foreground assertion races asynchronous input processing. Independently confirms Astra finding 3. Keep fixtures/monitor alive during bounded destination observation.
3. Warning. No check exercises CaptureService's actual wiring. The native fixture uses non-modal ownerless overlay.Show and calls session directly; safe completion test also bypasses CaptureEditedAsync. Add a narrow internal capture dependency boundary for synthetic screenshot, copy sink and return desktop, plus an offscreen show override for safe tests. Native fixture must use real modal capture with owner. Verify snapshot/hide/freeze/close/return ordering, capture guard and Pin separation.
4. Warning. First Unknown foreground sample immediately stops instead of using the bounded handoff observation budget. Treat transient unknown like Kairos, wait without sending, stop on timeout. Never send to desktop, shell or unknown. Record this policy.
5. Warning. Bare Delete, Enter, Backspace, letters or digits parse despite being a RETURN combination emitted to a different external window. Require at least one modifier, preserve side mapping, add rejection tests. The user's requested unit is a combination, not bare typing.
6. Warning. Invalid persisted string/null is rewritten to intentional empty on an unrelated save. Preserve invalid raw value while disabling execution and show its diagnostic inline when settings opens. Invalid future key names must not be silently erased.
7. Nit with user-state impact. Normal safe test invocation can append invalid-setting logs to the user's real application.log unless its caller redirects logs. Isolate diagnostics logs within the explicit test output directory in the entry itself, covering all normal test aliases. Fixture should likewise isolate logs.
8. Nit. CheckRealCompletion blocks on GetAwaiter().GetResult on STA because fakes happen to be synchronous. Use the existing dispatcher await helper.
9. Nit. Unapplied hotkey text persists when settings is hidden/shown and looks active. Reset field to persisted setting and diagnostic when settings becomes visible.

## Trail review

decisions.tsv had only baseline, safety and design decisions. It omitted integration, comment deletion, review dispatch, blocked deployment checks and the explicit native deferral. Worktree safe-test receipts are not independent main-checkout verification. Native fixture safe mode only wrote a pending receipt. Actual native return, Pin and deployment remain unproved. Full SendInput count is not a destination guarantee. Deployment is not approved by this product review.

## Runner triage

Accept findings 1 through 6. Findings 2 and the shared resource issue are deduplicated across reviewers. Accept the three small nits in the same final fix pass because they preserve user-state isolation and honest settings display without adding a product mode. Add source-level safe tests for the new seam and delayed destination handling. Do not add retrying chords, focus forcing, shell/desktop recipients, global foreground tracking or new UI workflows. Fixround budget is 1 of at most 3 when this combined correction is executed.

The post-send and pre-send observation share one bounded monotonic budget, including cancellable dispatcher settle. A deadline is an engineering limit, not measured proof. A full accepted sequence may remain SubmittedUnconfirmed if source never appears. AlreadyReturned is evidence only when the source is actually observed. Unknown and Kairos may settle within budget but are never input recipients.
