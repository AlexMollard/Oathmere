# Final conversation facing and host qualification

Date: 29 November 2026. Engine pin: `a9ee14230c6caf30556c8337f09e5bae92c647b1`.

## Conversation facing

An ordinary single Talk could finish on the server before the client's smooth
turn finished. The actor then remained partly turned: the native reproduction
settled about 25.2 degrees away from Mara. Each actor now retains its conversation
target through idle so the existing smooth turn can finish. A successful new
command cancels the local target; movement and other actions take priority.
Observed remote Talk targets survive the following idle snapshot.

Native Editor play-mode single-Talk checks settled within 0.001 degrees for both
Mara and Elowen using the frozen game sources.
Browser approach and already-in-range Talk checks passed for Mara and the Guide.
Two browser routes initially stopped on blocked QA waypoints; navigation-valid
reruns completed the affected cases. These are segmented case results, not a
claim that the original entire routes passed. Native observation of a browser
player's approach Talk also settled within 0.001 degrees.

Remote Talk that starts and ends between public snapshots has no replicated
target or heading. Exact remote facing for that unobserved instant action remains
outside this change's claims.

## Builds and checks

- Initial Debug native publish: `7ecd727f-d540-4293-b200-2603e41829b9`.
- Final native package: a legitimate Release export from the rebuilt current
  `aether-project` and adjacent Release runtime. CLI report job ID is `gameplay`;
  its report SHA-256 is
  `31b1b2778d19471df2e301ce42f3712d57edbaa6ee90b5426e405bbceba664bb`.
- Web publish: `97bad29c-ec84-45da-92f2-d7b98d57f817`.
- Web preflight, compilation/import audit, relocated and iframe checks passed.
- Source freeze matched 209 game files and 424 source/art/provenance files.
- Five server CTest suites and 70 Python tests passed, along with client pure and
  actual inventory, wardrobe, HUD and recovery dispatch checks.
- Animation adapters passed 457 assertions; actual-manifest avatar adapters passed
  448,571 assertions. Conversation regression checks cover idle retention,
  cancellation, smooth completion, actor isolation and invalid targets.
- Three owned server restarts passed automatic recovery for browser and native
  clients, preserving profiles and positions without replaying commands.
- Browser freeze/resume after 75 seconds passed. Manual disconnect remained quiet
  for 25 seconds until reconnect was requested. No page or console errors remained.
- Fresh browser screenshot route passed 61 steps against the final Web artifact.

Local evidence is under `logs/oathmere/2026-11-29/` (ignored): source test and
freeze reports, `native-facing/`, `browser-facing-final/`, `browser-facing-guide/`,
`browser-facing-guide-local/`, `browser-network/`, `native-network-cycles.json`
and `browser-screenshots/`. Current README images are genuine captures from that
Web build. Qualification establishes local behavior, not Internet/MMO capacity.

Both Debug and final Release native packages separately completed three startups
to Willowmere and clean shutdowns with exit code zero and no runtime errors;
package contents remained unchanged.
Hardware WebGPU pacing passed at an observed 1280×720 canvas across backpack,
skills and camera-orbit windows: rendered median 6.945 ms, worst p95 7.01 ms,
p99 13.895 ms and maximum 20.89 ms, with no 100 ms stalls.

The first native hidden-producer pacing run did **not** meet its predeclared
median 18.5 ms / p95 25 ms limits: worst median 24.14 ms and p95 26.08 ms.
Its p99 was 29.07 ms and maximum 35.14 ms. The runtime joined the isolated
server (747 snapshots), exited cleanly and left its package unchanged. This
Debug package had Vulkan synchronization/best-practices validation enabled;
this was retained as a failure. A separate validation-off diagnostic also
missed the median limit (18.76 ms; p95 22.69 ms, p99 26.13 ms, maximum 38.21 ms).
It is not a replacement for the validation-on baseline. Both runs joined a private
server, closed cleanly and preserved package hashes. Hidden producer cadence does
not prove visible-display FPS. No threshold was relaxed to turn a failure into a pass.

The delivery correction was to export through the Release publisher and runtime,
rebuilt from the current engine pin. C# publishing already optimizes game scripts;
this changes native engine/runtime optimization. The supported runtime staging and
managed-notice scripts supplied pinned .NET 10.0.11 and exact dependency notices.
The publisher verified the complete package. The initial missing-runtime preflight
failure remains recorded; no binary was substituted into a Debug package.

The Release package passed the **same** producer limits at 1280×720: worst median
8.33 ms, p95 8.33 ms, p99 8.34 ms and maximum 8.41 ms over 13 rolling 600-frame
windows. It joined the private server (772 snapshots), exited zero and preserved
its package hashes. Vulkan validation remains covered by the Debug qualification;
these Release timing figures are not a like-for-like validation-on performance
comparison or a displayed-FPS claim. The final Web package and game sources did
not change during this native configuration correction.

Release evidence is under `native-release/`: publish report, preserved Debug
manifest, `fluidity/` and `lifecycle/`. The Release publish report is referenced
by path and hash because the CLI's `gameplay` ID is not globally unique.

## Live host recovery boundary

The stopped live host's `world.json` contained 179,980 zero bytes and could not
be parsed. Its original was preserved unchanged under
`.temp/recovery-2026-11-29/damaged-world.json`. The cause is not established.

The newest valid live backup found was from 8 November 2026 and contains 156
profiles. Loading a private copy with the current server preserved every original
profile field and ground stack. This validates that backup's compatibility; it
does not recover or establish the contents of any later progress.

Restoring that older backup requires the operator's explicit approval because
later progress could be lost. At this checkpoint no restore or live deployment
has been performed. QA worlds are separate and must never replace live data.
