# Design comparison rubric and binding scope

Score each candidate 0 to 5 on each criterion.

1. The Check action returns through the configured chord when needed. Default is LeftAlt+Tab. Empty disables. Copy and Pin preserve their behavior. No new custom application-command mode is authorized.
2. Correct external source identification excludes hidden Kairos, and already reached source suppresses a second switch. The binding user example applies to the return action, regardless of chord. Neither Ctrl+V output semantics nor return-then-command modes are required.
3. Ordering ensures copy success, overlay closed and Kairos no longer foreground before any injection. Check must not retain an eager SetForegroundWindow restore that replaces the user's selected return mechanism. Pin keeps its own existing call.
4. Balanced sender handles every partial count and thrown failure without replaying downs. Preheld user keys do not get released. Native limitations remain explicit.
5. Small ownership boundary, minimal UI and parser. No permanent global focus-history observer unless the recorded lifecycle evidence makes it necessary. The recorded MainWindow case has external A both before ShowDialog and immediately after close.
6. Verification and operations respect USER-SAFETY.md. Safe suites exclude native Z-order changes. Native tests and deployment have immediate idle gates and truthful pending states.

The reviewer must call out shared assumptions in both candidates. Both extend the setting into custom commands and both propose native restoration before the configured chord. These are candidate interpretations, not accepted scope. Prefer a simpler synthesis based on capture-local external source observations, removing Check's legacy restoration, allowing Windows close effects to settle, and sending one configured chord only if source is not already reached and a stable external foreground is observed. If Kairos remains foreground, skip/timeout with a diagnostic rather than inject into it. Unknown source cannot justify guessing a Z-order target. No new user permission is needed for this scope correction.

The user's revised constraints expressly allow native tests to remain pending when idle is unavailable and deployment to be handed back as one shell command. This is not permission to claim native behavior verified.
