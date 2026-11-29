# Complete interface design pass

Local qualification passed. This pass includes the authored countryside
composition and retains the shared C# game on Windows Vulkan and browser WebGPU.

## Interface changes

- Shared dark stone and timber surfaces, muted brass frames, ivory text and
  visible focus/hover/primary-action states replace the flat olive boxes.
- Licensed Cinzel headings accompany readable Roboto body text. Font source and
  OFL notice are in `game/assets/fonts/`; both backends load the same baked curves.
- A 272-pixel desktop sidebar and 48-pixel inventory cells give items more room.
  Responsive layouts share one source of truth for drawing and hit targets.
- Skills have readable icon/level/progress cards, an explicit next benefit and
  access to every level. Journal separates title, objective, reward and Track.
  Paging and journal views hide the bag-only footer.
- Gear, appearance and supplies use larger rows, clearer prices and actions.
  Appearance has an isolated canvas and a large front-facing live character;
  Cancel restores the original appearance, HUD and gameplay camera settings.
- Padded context menus distinguish primary, Drop and Cancel actions. Tooltips
  size to their contents and clamp to the screen.
- Atlas text and controls are larger; compact layouts use the full map width
  with a short bottom instruction/selection line. Pan/zoom remains clipped.
- Idle movement collapses to a small Run/energy control. Work and combat expand
  into actionable feedback, progress and receipts, with low health taking priority.
- Connection has a labelled name field, concise status and state-appropriate
  actions. Long offline messages remain in the connection panel.

## Verification

The combined source suite passes five server CTest suites, all 78 Python tests,
client layout/protocol checks, real input dispatch, HUD skin checks and connection
recovery checks. Animation and avatar adapters retain their existing coverage.

Native review captured every surface, then repeated the visual regressions.
Preview/navigation actions issue no world commands. All 20 skill levels remain
reachable; manual reconnect preserves the complete profile and economy. The
front portrait is unobstructed, and Cancel restores camera yaw, pitch and distance.

The fresh Web export `eac67344-8330-4066-8d7e-9be2c5151879` passes compilation,
import audit, relocated ZIP and iframe verification. The final source freeze
matches 443 canonical files plus native runtime, Web manifest/pak/managed payload
and external engine hashes.

The shared engine API `Ui.SetCanvasSortBias` orders the existing canvases explicitly:
HUD 0, tooltip 10 and appearance 20. Native reflection and six focused captures
verify activity, order, tooltip readability and exact camera restoration. Generic
component setters are absent from the Web link surface; the replaced call was
removed and the final Web package linked successfully. Undefined-symbol checks
remain enabled.

The full engine Debug gauntlet passes guards, build, 1745 engine cases and all
registered parity/generator/managed suites. Validation-layer Editor and GameRuntime
readiness and graceful shutdown pass. Report:
`AetherCore/logs/2026-11-29-ui-canvas-gauntlet.json`.

The shipped Release Vulkan package joined a separate dedicated world at 1280x720
for a seven-second warmup and 30-second measurement. Across twelve rolling
600-frame windows, the worst median/p95/p99/max were 8.33/13.92/18.18/43.98 ms.
The server observed one player and 762 snapshots. These measure hidden producer
cadence, not displayed FPS. Three additional package startup/shutdown cycles pass
readiness, clean exits, zero runtime errors and unchanged package hashes.
See `native-performance/joined-native-fluidity.json` and
`native-lifecycle/package-lifecycle.json` under the evidence directory.

Hardware AMD RDNA 4 WebGPU ran every interface at actual canvas sizes 1280x720
and 640x360: 91 captures cover all four skills through level 20, journal tracking,
atlas pan/zoom, bag/context/Examine/tooltips, gear, supplies, all six appearance
choices and Cancel, and connection name/edit/disconnect/reconnect. No JavaScript
errors, gameplay commands or profile/economy changes occurred during these UI
flows. Tooltip layering, compact health and feedback spacing pass visual review.

That full run found cropped compact bag/coin footer glyphs. The final package
adds four pixels to the compact footer and uses a 16-pixel text rectangle with
10-pixel type. Eight fresh hardware browser captures verify both resolutions,
readable bag/coin counts, footer suppression in Skills/Journal and restoration
when returning to Bag. Served manifest, pak and managed-WASM hashes match the
final source freeze. The owned browser closed cleanly.

Browser evidence is under `logs/oathmere/ui-design/browser-overlays-final/`
(complete 91-capture run on the preceding package) and
`logs/oathmere/ui-design/browser-footer-final/` (final-package regression).
Both contain `ui-redesign-browser.json` with adapter, actual resolution, served
identity, errors, profile checks and captures. Browser frame timing was not
measured in this visual pass. Native compact resizing was unavailable through
the control API; compact runtime evidence comes from the actual browser canvas.

Evidence: `logs/oathmere/2026-11-29/ui-design/`. Earlier failed visual checks and
their screenshots are retained alongside corrected reruns. These packages replace
the earlier atlas-only working candidates; this report and its source freeze are
the current qualification identity.

The QA preview uses separate data on ports 27057/8790/18992. The main damaged save
remains untouched. Following qualification, the user authorized commits as work
finishes. Engine commits `a371155b` and `75e4e7e7` preserve the qualified source
content; the game now pins `75e4e7e7fc58a41d153adf2e0cec940b2e416446` locally.
The source-freeze report retains the original qualification base and content
hashes. Neither repository has been pushed, and no live deployment occurred.
