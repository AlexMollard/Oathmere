# Interactive woodland qualification

This pass populates the authored frontier with coordinated woodland, stone
outcrops, wetland plants and the engine's streamed grass. Every visible prop
requires an interaction or Examine identity. Every standing tree inside the
playable world participates in authoritative gathering, depletion and regrowth.

## Source checks

- The catalog contains 706 resources: the original 23 nodes plus 683 promoted
  village and woodland trees. The original node identities and behavior remain.
- Independent navigation checks find a walking approach to every resource.
  Large oaks use a validated final path segment where their interaction annulus
  falls between navigation grid points; gathering reach and clearance stay fixed.
- All five isolated server CTest suites passed, including shared harvesting,
  regrowth, additive save migration, snapshot size and data locking.
- The full game source checks passed: 114 Python tests and the C# client suites,
  including 31 harvest-visual checks for authored trees and the original willow
  and copper prefab mesh children.
- The final engine Debug gauntlet passed 1,754 native test cases and both GPU
  validation smokes. Managed SDK checks passed 175 tests. Qualification harness
  checks passed 71 cases.
- The texture audit passed with 52 canonical images and retained source records.

## Runtime evidence

The current local candidate is Web job `3fbb1a7a-ffc3-48eb-a05b-1fafd46c378e`
with a matching Release Vulkan export. Verification records the frozen sources,
native runtime/assembly/PAK hashes and every Web manifest entry. Qualification
recorded the engine source overlay before committing; its old base revision alone
does not identify this build. The Web manifest SHA-256 is
`9f11afacf1bee876e15255487f8df9cc2c4359760d03390e0f1e90d4c91b06a8`.
The engine changes are now committed and pushed as
`a3d33b9f95077cde93898727dbf4e3a898860b55`, and the game pins that clean revision.
The previously qualified game and engine runtime sources are unchanged by this
Git integration; the retained package manifests describe their original build.

Two connected browser clients completed ordinary harvesting of oak 5039 and
woodland tree 16658. Each tree awarded exactly three logs and 30 woodcutting XP
to the gatherer; the observer's economy and private progress remained unchanged.
Both clients observed depletion, grounded stumps and natural regrowth. Manual
disconnection retained the depleted visual. Failed helper routes remain recorded:
one observer target was inside a neighboring oak, and a later atlas selection
resolved to a named place rather than the helper's requested coordinate.

Original willow and copper prefab depletion and natural regrowth also passed in
actual browser captures. Native ordinary travel completed five routes with exact
economy/private-state retention and foreground canopy restoration.

The original dense browser baseline measured a 48.62 ms median rendered interval.
Material binding reuse and cached script/UI updates reduced it to about 13.9 ms.
The remaining tail was traced to full frame extraction when all three GPU slots
were occupied. Early admission and Skills-panel invalidation then passed the
unchanged thresholds in six-second village, thirty-second village and thirty-second
forest movement windows: median about 7.0 ms, p95 20.84 ms, p99 20.90 ms, maximum
34.73 ms, no intervals over 100 ms. World density and the three-frame bound remain.

The final shipped Vulkan package completed three clean startup/shutdown cycles,
each with zero runtime errors, exit code zero and unchanged package hashes.
It also passed its thirty-second native producer-cadence gate after seven seconds of
warmup: across eleven rolling 600-frame windows, the worst median was 13.47 ms,
p95 19.54 ms, p99 21.51 ms and maximum 24.13 ms. Its clean exit preserved every
package hash. This does not establish visible display cadence.
Native world captures enabled validation; two installed-loader general
warnings concerned duplicate AMD and older OBS layers. The controlled gauntlet's
editor/runtime smokes reported zero validation findings.

Actual exposed bank plants, lilies and stone, signs, well roof, stall awning,
house overhang and interior furniture returned named Examine actions. NPC, item
and Sky actions and compact Skills guides passed. Three owned QA host restarts
preserved character state, retained depleted resources and replayed no commands;
frozen-page recovery and manual-disconnect behavior passed.

## Appearance isolation

The market awning previously obscured the close Appearance preview. The camera
now renders the selected character hierarchy while retaining the sky. Normal
world visibility and simulation continue; the previous camera root is restored
when the preview exits. Both renderers use the same managed Camera API.

Hardware WebGPU passed the exact market location at 1280 and 640 widths:
unobstructed full-body preview, hidden axe, Cancel restoration, acknowledged
Apply and recovery after an owned QA server restart. Exclusive preview windows
of six and thirty seconds measured a median near 6.95 ms, p95 at most 7.03 ms,
p99 at most 7.09 ms and maximum 41.69 ms, with no interval over 100 ms.
The final world benchmark also passed the unchanged village and forest gates.

Native Vulkan captures also show the unobstructed character at both actual
window sizes. The capture-assisted sequence briefly lost the connection and
automatically recovered the same character and economy; that interruption
remains recorded. The control endpoint runs handlers on the game thread, and
texture capture can wait eight seconds for its future. One measured capture took
8.52 seconds while simulation advanced only 0.53 seconds, starving network
service. This evidence does not establish a resize or Appearance pacing fault.
A separate native Apply check without intervening GPU capture passed: exactly
one command, an advancing server tick, unchanged profile and economy, and no
additional retry. The preview reopened and Stop/OnDetach followed by editor
shutdown completed cleanly.

Local evidence is retained under `logs/oathmere/2026-11-29/appearance-isolation/`:
the source freeze and verified package hashes, `browser-market`,
`browser-world-performance`, `native-functional` and `native-apply-no-capture`.
Final shipped timing and closure are recorded in `native-fluidity` and
`native-lifecycle`.
The earlier failed native helper reports are retained alongside the passing
continuation. Engine evidence is
`logs/qualification/2026-11-29-appearance-root-full.json`.

## Host boundaries

Qualification uses a separate owned world on UDP 27057, gateway 8790 and HTTP
18992. Its existing data was backed up before the new server was started.
The protected main save remains stopped and untouched pending recovery approval.
The separate manual playtest world uses UDP 27056. No main-save restore, public
deployment is part of this pass. Repository integration is authorized separately:
push the engine to master first, then update the game pin and push the game.
