# Current toolbar diagnostics handoff

Review-fix round 1 is documented in [the current handoff](../2026-10-22-toolbar-review-fix-r1/HANDOFF.md). Its [final manifest](../2026-10-22-toolbar-review-fix-r1/final-manifest.json) records the final files, hashes, Release build, all ten self-tests, safe native outcomes and timing limits. Finding A remains open because control-site discovery still dominates dispatcher callbacks. The repeat-failure stop rule applies. No independent verification or commit is claimed.

Run both scripts from the integrated repository root. They derive their own checkout and isolate all outputs beneath docs/diagnostics.

~~~powershell
& .\docs\diagnostics\2026-10-22-toolbar-implementation\run-verification.ps1
& .\docs\diagnostics\2026-10-22-toolbar-implementation\run-screen-fixture.ps1
~~~

Supply -DotnetPath when the existing .tools/dotnet-sdk-path.txt marker and PATH cannot resolve a global.json-compatible SDK. Both scripts accept -OutputDirectory. Use the same value for both steps. The fixture consumes the isolated Release DLL from the first step. ExpectedHead is optional on the first script. The actual HEAD and SDK are always recorded. A later local commit needs no script edit.

The old pre-fix source, binaries and measurements remain in C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-ee715f40\docs\diagnostics\2026-10-22-toolbar-implementation. Historical evidence files retain their original paths. Current commands use the integrated checkout.

The safe host proves the static split builder, capture, classifier, real Rendering adapter attachment and rejection of an unsupported unshown-product mapping. Successful real RegionOverlay HWND mapping and activation remain unverified, as do mixed-DPI transitions, HDR, other compositor hardware and the original incident. A synthetic large Scene in a small viewport is a component measurement.

The historical incident remains OPEN. Independent verbose/session retention remains 8 MiB/1 MiB per segment. Parent integration, comment audit, both-family fix-diff reviews, a fresh independent Sol-xhigh verifier and disk matrix remain required before a local commit. No commit, push or PR was created.
