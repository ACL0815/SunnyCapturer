# Mandatory user safety constraint

The user is actively working at this computer. This instruction overrides earlier fixture plans and applies to every worker.

Never show or activate a window, alter foreground or Z-order, open a fullscreen overlay, or send real global keyboard or mouse input while the user is active. No real SendInput in normal self-checks. Builds, headless/offscreen tests and injected senders or mocks are allowed.

Native two-window foreground tests require GetLastInputInfo to report at least 600 seconds of inactivity immediately before the test starts. Do not wait or poll for an idle window. If unavailable, record pending (idle window) and pending user acceptance. During an allowed native run, abort immediately when new user input appears, release any injected keys and restore the prior foreground. Design monitoring to distinguish owned injected input from real user input. Do not run unsafe baseline scripts from before this constraint.

Deployment to artifacts/KairosCapture-win-x64 requires no open overlay and at least 120 seconds of inactivity, checked immediately beforehand. Otherwise prepare the complete release and return one shell command the user can execute. No waiting or polling for inactivity. Make the script safe if inactivity ends during the check/copy interval.

The running user instance is protected. Current observed successor is PID 59996 at artifacts/KairosCapture-win-x64/KairosCapture.exe. Do not invoke capture in it, modify its settings in tests, or stop it outside the deployment gate. Tests use in-memory settings, synthetic images and injected clipboard sinks. Fixture processes must bypass normal single-instance startup.

Write only inside src/**, tests/**, docs/diagnostics/** or artifacts/**. Do not alter stash, .gitignore, push, create PRs, or make a commit. The runner may commit on dev only after a passing fresh independent verifier. Native test deferral is expressly authorized and must remain visible in the matrix.
