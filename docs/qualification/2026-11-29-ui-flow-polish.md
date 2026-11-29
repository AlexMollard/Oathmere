# UI and interaction flow polish

Date: 29 November 2026. Baseline: Oathmere `1f1da00`; engine pin remains
`a9ee14230c6caf30556c8337f09e5bae92c647b1`. This pass changes shared C# UI and
presentation only. Server rules, persistence and protocol remain unchanged.

## Player-facing changes

- World/Connection opens a dedicated session drawer. Nickname and connection
  administration no longer occupy the healthy gameplay footer. Stop appears when
  a server action is active. Editing captures gameplay shortcuts.
- Dialogue separates its speaker from message text and uses the engine's text
  wrapping. The footer also presents item and recipe hints.
- Low health changes the health heading/bar and activity cue. The hint suggests
  eating bread only when bread is held; otherwise it points to the bakery.
- Gear sits beside the backpack. Context menus dismiss before Gear; Appearance
  and Supplies return to Gear; switching sidebar tabs closes auxiliary Gear.
  Hovering Gear no longer swallows sidebar keyboard shortcuts.
- Skills show current/attained/locked level states. Selecting a trained skill
  opens its current level page; the wheel and arrows browse all 20 levels.
- Station context actions preview requirements and owned/required materials.
  Shop buttons explain distance, cost and capacity. Exact payment can remove the
  coin stack to free a slot, matching the server's post-payment capacity check.
- Expanded map input takes precedence over Gear. Its Close button works at compact
  sizes, opening cancels camera dragging, and modal overlays hide world labels and
  item tooltips. Landmark inspection appears in the map heading itself.

## Verification

The source suite passed: five CTest suites, 70 Python tests, client pure checks,
actual inventory/wardrobe/HUD/recovery dispatch, 457 animation assertions and
448,571 actual-manifest avatar assertions.

Regression tests reproduced failures before fixing context/Gear Escape ordering,
Gear swallowing Skills input, expanded map/Gear precedence, and shop affordability,
capacity and exact-payment behavior. A read-only review found the exact-payment
edge case and missing map camera-drag cancellation; both fixes were confirmed.

Native Vulkan Editor play-mode ordinary input passed ten recorded UI scenes and
their assertions: drawer/text capture, Gear/context dismissal, appearance preview
and Cancel, skill paging/Escape, map Close/Escape with held middle mouse,
inventory drag cancellation, manual disconnect and exact-profile reconnect.
These observations use the same frozen sources as the published clients; they
are not a claim that shipped native runtimes expose an editor control endpoint.

Hardware WebGPU passed 35 recorded observations at actual **1280×720** and
**640×360** canvases. Local navigation/inspection sent no gameplay commands;
manual reconnect preserved the complete profile. Nickname editing was exercised
with real delayed typing and restored before reconnect. There were no page or
console errors, and all owned browsers closed afterward.

The first browser map-close check miscounted ordinary HUD panels sharing the map
background color. Its failed report was retained. A rerun scoped the pixel
comparison to a strip of unobstructed world: map fill fell from 172,999 to zero
pixels at normal size and 24,309 to one at compact size. Screenshots confirmed
that Close collapsed the map without opening Gear. This was a QA measurement
correction, not a relaxed product requirement.

Both final publish pipelines passed. Native uses the rebuilt **Release** publisher
and adjacent runtime, including pinned .NET 10.0.11 and managed dependency notices.
Web publish ID: `ddd9ccb1-75aa-48fb-8e59-d56cffff7b2c`, including preflight,
compilation/import audit and relocated/iframe checks. The source freeze matched
all **210** game source/asset files after validating Editor-only settings
normalization. The authored assets/pak remain unchanged; the managed Web module
changed as expected for the new UI.

Final Release pacing passed the unchanged limits while joined to an isolated
dedicated server: 13 rolling windows of 600 frames, worst median/p95/p99 8.33 ms
and maximum 8.36 ms. The server delivered 774 snapshots and both processes exited
cleanly. This is hidden producer cadence, not proof of visible-display FPS.
Three additional shipped-package startups reached Willowmere, exited zero with
clean shutdown and no runtime errors, and left package contents unchanged.

Local evidence (ignored): `logs/oathmere/2026-11-29/ui-flow/`, including
`source-tests.json`, `source-freeze.json`, `native-publish.json`, `native/`,
`native-release-fluidity/`, `lifecycle/`, `browser-final/` and the passing
`browser-final-rerun/ui-flow-browser.json`.
Native captures and browser screenshots were inspected for layout and flow.

## Delivery boundary

These changes are local and have not been committed or pushed: the current
request asks for UI/UX work. The live host and its damaged save remain untouched.
Recovery still requires the previously requested explicit approval; see the
[host recovery record](2026-11-29-final-facing-and-host-update.md).
Qualification does not establish Internet/MMO capacity or complete platform parity.
