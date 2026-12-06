The supplied snapshot cannot establish the cause of the missing toolbar. It retains only **16:51:10.2677741 to 16:51:34.7830933 CEST**, covering captures **38 to 41**. The user-confirmed failure around 16:49 is outside this retained window. None of these four captures can receive a visual failure or success label from these logs alone.

I inspected only the two specified snapshot logs and relevant repository source/history. I changed no files, read no live logs, and did not interact with the running application.

The snapshot directory is [logs-snapshot-20261022-1649](C:/Users/Axel_desktop/AppData/Local/KairosCapture/logs-snapshot-20261022-1649). Its directory name does not establish the timestamps of its contents.

| Exact file name | Bytes | Lines | SHA-256 |
|---|---:|---:|---|
| `overlay-diagnostics.log.previous` | 8,374,794 | 10,551 | `17801d218354a0708447bfa1e58ce52f769975d5a42203e5ab0b321763dd290f` |
| `overlay-diagnostics.log` | 2,479,350 | 3,117 | `b8b336bc19b88e41f75cfd347c79c0a97ba02adda34ef7a03b8b00ab0dab4f7a` |

Hashes matched again after inspection. All 13,668 JSON lines parsed. The 304 retained event batches have contiguous parts, matching envelope metadata, and a terminal `Complete` row. Every retained row reports `writeFailures=0` and `lastWriteCode=0`. This verifies retained batch integrity, not completeness of earlier session history.

All rows identify the same process and build:

- `run=e0e21dbd-db73-4473-aac8-c8b874a763d6`.
- `process=64188`.
- `processStartUtc=2026-10-21T15:31:22.6098923Z`.
- `build=0e662fac-0880-4e6f-a064-1d9cb56e2fe8`.

The repository was on `dev` at `4a888a07fd5bd7ab8cbe9e8f0529ae6e39ea7750`. Relevant tracked source files had no differences from HEAD. The log's `build` is a module MVID, not a commit SHA, so the log itself does not prove that binary-to-commit mapping.

Timestamp interpretation is established by [RegionOverlay.Diagnostics.cs](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs:268). `Record()` obtains `DateTimeOffset.UtcNow` at line 280 and writes it as `utc` at line 291. The log values explicitly carry `+00:00`. Windows `TimeZoneInfo` conversion for `W. Europe Standard Time` on 2026-10-22 produces `+02:00`. Therefore, `14:51:10 UTC` means `16:51:10 CEST`. All times below are local CEST.

Every retained session is enumerated here. Capture 38 begins mid-session; captures 39, 40, and 41 include `Created` through `WindowClosed`.

| Capture | Retained local interval | Exact log evidence | Observed behavior | Visual outcome |
|---|---|---|---|---|
| 38 | 16:51:10.2677741 to 16:51:11.5994315 | `overlay-diagnostics.log.previous:1–3747`, seq 55–137 | Starts in `Dragging/New`; ends selection with `MouseUp`; reaches `Ready`; closes. Earlier start and capture acquisition are absent. | Unknown |
| 39 | 16:51:12.6181659 to 16:51:13.7622047 | `overlay-diagnostics.log.previous:3748–4541`, seq 1–18 | Remains `Empty`; no selection gesture, capture request, or `Ready` transition. | Unknown; no toolbar was expected |
| 40 | 16:51:27.3136721 to 16:51:30.1503779 | `overlay-diagnostics.log.previous:4542–10027`, seq 1–122 | One `New` gesture; capture request succeeds; ends with `MouseUp`; reaches `Ready`; closes. | Unknown |
| 41 | 16:51:33.0470006 to 16:51:34.7830933 | `overlay-diagnostics.log.previous:10028–10551`, seq 1–12, then `overlay-diagnostics.log:1–3117`, seq 13–81 | One `New` gesture; capture request succeeds; ends with `MouseUp`; reaches `Ready`; closes. | Unknown |

Capture 41 crosses the rotation boundary between complete events. `ContentRendered`, seq 12, finishes in `overlay-diagnostics.log.previous:10551`; `GestureBegan`, seq 13, starts at `overlay-diagnostics.log:1`.

The selection sessions share this exact event order:

`VisibilityChanged` twice, `GestureEnded`, `CaptureLost`, `Rendered`, `ToolbarMeasured`, `Closing`.

| Capture | First state reporting `Ready` | Gesture end | Capture loss | Ready chrome render | Toolbar measured | Closing |
|---|---|---|---|---|---|---|
| 38 | 16:51:10.6428812, `overlay-diagnostics.log.previous:3106` | 10.6487128, `:3196` | 10.6516022, `:3242` | 10.6537774, `:3288` | 10.6563732, `:3334` | 11.5303514, `:3380` |
| 40 | 16:51:29.0407205, `overlay-diagnostics.log.previous:9386` | 29.0487783, `:9476` | 29.0510532, `:9522` | 29.0552964, `:9568` | 29.0588585, `:9614` | 30.0865952, `:9660` |
| 41 | 16:51:33.9306296, `overlay-diagnostics.log:2476` | 33.9397583, `:2566` | 33.9415236, `:2612` | 33.9439641, `:2658` | 33.9485090, `:2704` | 34.6902255, `:2750` |

Within each row, shortened line references refer to that row's explicitly named log file.

All three gesture-end records say `end=MouseUp`, `gesture=None`, `active=true`, and `capture=true`. Their following capture-loss records say `source=Overlay`, `gesture=None`, `end=MouseUp`, and `capture=false`.

This ordering matches [RegionOverlay.cs](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/RegionOverlay.cs:503). `FinishFrameGesture()` clears `_gesture`, refreshes the region, and logs `GestureEnded` before calling `_releaseCapture()` at line 527. Thus, the retained `CaptureLost` events are consistent with deliberate release after completion. They do not demonstrate interrupted gestures.

No retained session reports `GestureCancelled`, `ReleasedMove`, `SecondPress`, `PointerUpIdle`, `CursorReadFailed`, `DpiChanged`, `PlacementFailed`, `OutputFailed`, or `SnapshotRequested`. No session reports an output operation. The closure trigger is not recorded.

All retained states from activation until closing have `active=true`. Deactivation occurs after the state has become `Closed`:

- Capture 38 at `overlay-diagnostics.log.previous:3656`.
- Capture 39 at `overlay-diagnostics.log.previous:4452`.
- Capture 40 at `overlay-diagnostics.log.previous:9936`.
- Capture 41 at `overlay-diagnostics.log:3026`.

Capture 40 has `ContentRendered data=0` at `overlay-diagnostics.log.previous:5021`, while captures 39 and 41 have `data=1`. Source lines 265–271 show that this field is the return value of `Activate()`. It is not a render-success flag. Capture 40 already reports `active=true`.

The following intervals use monotonic `ticks` with `frequency=10,000,000`. They measure event-record timestamps, not display latency.

| Capture | Gesture begin to end | End to capture loss | End to `Rendered` | End to `ToolbarMeasured` | First `Ready` to closing |
|---|---:|---:|---:|---:|---:|
| 38 | Start absent | 2.8893 ms | 5.0647 ms | 7.6604 ms | 887.4670 ms |
| 40 | 571.2346 ms | 2.2756 ms | 6.5186 ms | 10.0808 ms | 1045.8708 ms |
| 41 | 338.3725 ms | 1.7655 ms | 4.2061 ms | 8.7511 ms | 759.5936 ms |

Each selection session records exactly **one `Rendered` event while `Ready`**. These have current revisions and eight submitted handles:

- Capture 38 reports render 56, revision 59 at `overlay-diagnostics.log.previous:3288`.
- Capture 40 reports render 49, revision 51 at `overlay-diagnostics.log.previous:9568`.
- Capture 41 reports render 28, revision 31 at `overlay-diagnostics.log:2658`.

These are `FrameChrome.OnRender` invocations, not compositor-frame counts. Source lines 764–787 draw the selection frame and handles, then call `ObserveChromeRender()`. There is no periodic post-Ready sampling or presentation acknowledgement.

At those `Rendered` snapshots, all three toolbars still report `actualWidth=0`, `actualHeight=0`, and `arrangeValid=false`, despite `Visible=true` and desired size 1020 × 54. The subsequent `ToolbarMeasured` snapshots report valid arrangement and full size. This common transient is not evidence of a persistent missing toolbar.

| Capture | Selection in scene coordinates | Arranged toolbar in scene coordinates | Mapped screen rectangle | Placement and evidence |
|---|---|---|---|---|
| 38 | `(5199,175,1224,962)` | `(5199,1149,1020,54)` | `(1359,1149,1020,54)` | Below selection with 12 px gap. Selection at `overlay-diagnostics.log.previous:3196`; toolbar at `:3344`. |
| 40 | `(6122,315,1486,1018)` | `(6122,1345,1020,54)` | `(2282,1345,1020,54)` | Below selection with 12 px gap. Selection at `overlay-diagnostics.log.previous:9476`; toolbar at `:9624`. |
| 41 | `(4762,380,894,860)` | `(4762,1252,1020,54)` | `(922,1252,1020,54)` | Below selection with 12 px gap. Selection at `overlay-diagnostics.log:2566`; toolbar at `:2714`. |

At measurement and closing, all three toolbars have `Visible=true`, `isVisible=true`, `effectiveOpacity=1`, valid measure and arrangement, and matching calculated, observed, mapped-screen, and clipped rectangles. Closing evidence is at `overlay-diagnostics.log.previous:3390`, `overlay-diagnostics.log.previous:9670`, and `overlay-diagnostics.log:2760`.

All three toolbar rectangles fit entirely on the primary monitor and inside its work area. No retained selection exercises above-selection placement.

The environment is the same across the sessions:

- Native overlay and client-screen rectangle are `(-3840,0,7680,2160)`.
- Window DPI is 96. Window and scene scales are 1. Device and scene-to-client transforms are identity.
- Process and thread awareness are 2; `perMonitorV2=1`.
- Primary monitor is `(0,0,3840,1600)`, work area `(0,0,3840,1552)`, DPI 96.
- Secondary monitor is `(-3840,0,3840,2160)`, work area `(-3840,0,3840,2088)`, DPI 144.

Exact environment evidence is at `overlay-diagnostics.log.previous:3289–3290` and `:3331–3332`, `:4228–4229` and `:4269–4270`, `:9569–9570` and `:9611–9612`, plus `overlay-diagnostics.log:2659–2660` and `:2701–2702`.

This is a mixed-DPI desktop. It does not show a DPI transition or misplaced toolbar in the retained captures.

For the requested failure/success comparison, the defensible entries are:

| Observation | Available evidence | Permitted conclusion |
|---|---|---|
| Failure certainly around 16:49 | User report; outside both retained files | Confirmed user observation; session ID and internal state unavailable |
| Successes during 16:49–16:51 | User report; no per-session visual association supplied | Confirmed user observations; cannot label captures 38, 40, or 41 individually |
| Captures 38, 40, and 41 | Completed gestures, Ready chrome submissions, arranged toolbars | Internal state reached expected layout; actual toolbar pixels unknown |
| Capture 39 | Empty selection throughout | Toolbar absence would match the recorded state |
| Screenpipe terminated | User context; these logs contain no process-lifecycle evidence for Screenpipe | No causal or timing conclusion about Screenpipe |

The source establishes several hazards for interpreting these logs and adding the planned evidence. None is a proved cause of this incident.

1. **`Ready` and `Visible` precede layout completion.** `RefreshRegion()` sets visibility before placement finishes and before arrangement. Visibility callbacks can observe intermediate state. Source lines 549–564 and the zero-size Ready records above establish this.

2. **`measuredScreen` is calculated geometry.** `ReadElement()` transforms `RenderSize` using WPF transforms and native client origin. It reads no screen pixels. See `RegionOverlay.Diagnostics.cs:195–227` and `:254–261`. Its name must not be interpreted as optical confirmation.

3. **The render marker covers frame chrome only.** The toolbar is a separate later scene child at `RegionOverlay.cs:215–218`. Eight submitted handles do not confirm toolbar rendering or presentation.

4. **Some clipping failures are diagnostic limitations.** Toolbar clip depths 2–6 report `TransformFailure` with `clipToBounds=false` at `overlay-diagnostics.log.previous:3347–3351`, `:9627–9631`, and `overlay-diagnostics.log:2717–2721`. The ancestor loop calls `TransformToAncestor(_scene)` for ancestors above `_scene`, where that direction is invalid. These failures do not empty the recorded effective clip because those ancestors have neither enabled bounds clipping nor explicit clips. The toolbar child's rounded clip is only `BoundsOnly`.

5. **Placement checks the whole virtual rectangle.** `PositionToolbar()` uses `_bounds.Height` for below/above placement, not individual monitor bounds or work areas. See `RegionOverlay.cs:575–578`. The unequal monitor heights create a real geometry hazard for other selections, but every retained toolbar fits the primary work area.

6. **Logging performs synchronous work inside UI callbacks.** Snapshot collection, serialization, mutex acquisition with a 100 ms timeout, append, and flush are synchronous. See `RegionOverlay.Diagnostics.cs:156–169`, `:277–303`, and [App.OverlayDiagnostics.cs](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/App.OverlayDiagnostics.cs:23). Added observations must distinguish their own duration from the symptom. No logging-induced failure was measured here.

7. **Rotation preserves only one previous file.** `App.OverlayDiagnostics.cs:50–51` overwrites `.previous` when the 8 MiB threshold is crossed. HEAD commit `4a888a0` changed logging to whole-snapshot batches and raised the limit from 1 MiB to 8 MiB. Complete batches therefore coexist with missing earlier sessions.

For future pixel evidence, the source identifies the immutable baseline. [CaptureService.cs](C:/Users/Axel_desktop/.t3/projects/kapture/src/KairosCapture/Capture/CaptureService.cs:62) captures the desktop before constructing and showing the overlay. It freezes that bitmap at line 157. The overlay displays it at `RegionOverlay.cs:131–132`; toolbar glass uses a cropped copy at lines 583–589. An offscreen WPF render or that glass crop cannot substitute for post-Ready screen pixels. A screen-versus-baseline difference also needs to distinguish toolbar controls from the overlay's dimming, selection frame, and blur.

Useful read-only reproduction commands, run from the repository, are:

```powershell
$root = 'C:\Users\Axel_desktop\AppData\Local\KairosCapture\logs-snapshot-20261022-1649'
$files = @(
    (Join-Path $root 'overlay-diagnostics.log.previous'),
    (Join-Path $root 'overlay-diagnostics.log')
)
Get-FileHash -LiteralPath $files -Algorithm SHA256
rg -n '"part":0' $files
git rev-parse HEAD
git show 4a888a0 -- src/KairosCapture/App.OverlayDiagnostics.cs src/KairosCapture/Capture/RegionOverlay.Diagnostics.cs
```

Group JSON rows by `run`, `capture`, and `seq`. Validate `part=0..parts-1` and the final `Complete` row. Compute intervals as `1000 × (ticksB − ticksA) / frequency`.

I applied **Fix Root Causes** by withholding an unproved cause, **Prove It Works** by separating state records from screen evidence, and **Explain the Number** by reporting event intervals with their clock and measurement limits. This was in-thread research only, with no delegation.
