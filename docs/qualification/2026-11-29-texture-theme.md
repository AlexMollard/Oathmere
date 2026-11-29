# Complete texture audit and frontier theme qualification

Local qualification passed. The game uses engine commit
`75e4e7e7fc58a41d153adf2e0cec940b2e416446` on local master; no engine source changed
during this texture pass. Both packages use the same game content.

## Changes and audit

All seven image families were audited: world surfaces, legacy reference surfaces,
KayKit environment/character atlases, modular character colour/data maps, item
icons and the world atlas. The final 52-image inventory reports no missing or
escaping static image references. It explicitly distinguishes static references
from runtime observations and estimated RGBA8 bytes from actual GPU residency.

Grass uses a reviewed, hash-pinned painterly edit of a licensed CC0 source, roofs
use an untouched CC0 diffuse, and shared tints coordinate stone, plaster, timber,
foliage and props. Copper gets a warmer tone. World-space repeats preserve scale;
existing feather alpha, terrain heights and server geometry are unchanged.
UI buttons use quiet solid surfaces. Character normal maps, appearance choices,
item silhouettes and atlas-route semantics are preserved. Three unreferenced
terrain bitmaps were removed from both sources and staged exports.

See [the audit and reproduction guide](../art/2026-11-29-texture-theme.md) and
`../art/texture-inventory.json`. Original hashes, API records and licences remain
under `third_party/polyhaven/`; derivative provenance includes the exact prompt.

## Source and runtime checks

- Two complete art generations produce identical bytes: 19 models, 16 prefabs,
  121 material primitives and 299599 triangles; IDs/water/banks/references pass.
- Offline importer tests verify original and derived hashes and reject a changed
  derivative before copying it. Four audit fixtures cover dimensions/budgets,
  colour versus normal roles, missing/outside references and source consumers.
- Native visual review covers village roofs/walls/timber, grass/earth/paving,
  willow banks and water, hills, work props, copper, character clothing and item
  context/UI. The first raw photographic grass candidate was rejected as too
  brown and speckled; the revised green derivative passes the same real camera
  review without obvious tile edges. Two final travel actions preserve economy
  and profile fields other than expected movement. The owned Editor closes cleanly.
- Final Release native publishing passes bake/pack/stage/scripts/package checks.
- Web export `0a0c920e-dc88-4f3b-bec0-25fdb1acdb9c` passes compilation/import audit
  and relocated ZIP/iframe verification. Source freeze matches 450 canonical
  files, exact canonical/staged texture inventories, engine commit and native/Web
  pak/runtime/managed payload hashes.

The complete source suite passes five server CTest suites, 83 Python tests,
client layout/protocol, actual input dispatch, HUD skins, automatic connection
recovery, 457 animation adapter assertions and 448571 avatar assertions. Offline
tests verify both original hashes and derivative integrity, including rejecting a
modified derivative before copying it. Final authored generation is deterministic
across two runs: 19 models, 16 prefabs, 121 primitives and 299599 triangles.

Hardware AMD RDNA 4 WebGPU passes 13 actual captures at 1280x720 and 640x360:
Eastmere, village, willow banks, quarry hills, a lower orbit, representative gear
icons, UI and front-facing character previews. Three ordinary Travel commands
reach their destinations; all economy/progression/inventory/equipment/appearance
fields remain unchanged. No JavaScript or browser console errors occur, and
served manifest/pak/managed hashes match the final candidate. Browser closed.
Report: `browser/ui-redesign-browser.json` under the evidence directory.

The shipped Release Vulkan package joins an isolated dedicated world for a
seven-second warmup and 30-second measurement at 1280x720. Across 13 rolling
600-frame windows, worst median/p95/p99/max are 8.33/8.35/16.93/40.64 ms. One
player and 767 snapshots are observed. This is hidden producer cadence, not
visible-display FPS. Report: `native-performance/joined-native-fluidity.json`.

Evidence: `logs/oathmere/2026-11-29/texture-theme/`, including rejected native
candidate captures and corrected `native-final/` captures. Lifecycle results are
recorded in `native-lifecycle/package-lifecycle.json`: three of three startups
reach readiness, exit cleanly with zero runtime errors, and leave package hashes
unchanged. The full source suite passes five server CTest suites, all 83 Python
tests and the client/layout, animation/avatar, input dispatch, skin and connection
recovery checks. Focused importer/audit checks also reject changed sources and
changed derivative bytes before copying the grass asset.

## Repository and host boundaries

Previously qualified engine memory and UI changes were committed as `a371155b`
and `75e4e7e7`. Game world/UI work and the matching engine pin were committed as
`63f48b0`; the reusable texture audit and plan were committed as `98b01df`.
The qualified texture theme is recorded by this report's commit after these gates.

The QA preview remains on localhost port 18992 with separate data and world/gateway
ports 27057/8790. The damaged main save remains untouched. No repository push,
main-world recovery or live deployment is included.
