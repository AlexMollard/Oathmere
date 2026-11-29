# Authored countryside, terrain and world atlas

Local qualification passes for the scope below. Windows Vulkan is the primary
target; browser WebGPU support is retained. This is a local candidate qualification,
not a live deployment or a general large-player-count certification.

The playable world expands from 80 by 80 metres to 240 by 240 metres. Willowmere
keeps its original coordinates, resource identities, houses, interiors and quest.
Nine named regions contain 23 gathering nodes, five water bodies and 51 authored
oak/stone placements using the existing licensed KayKit set. The layout, terrain
controls, routes, groves and landmarks have fixed authored coordinates; they are
not runtime procedural content or random scatter.

The terrain exporter writes a shared 241 by 241 vertex lattice. The renderer,
actor grounding and click picking use the same triangle surface. The original
village remains flat; outer hills reach approximately 15 metres. Actual terrain
triangle grades stay below 0.6. Water remains level with broad graded banks.

The atlas adds aspect-correct zoom, pan, local minimap following, destination
previews and explicit Travel. Named regions use safe authored approach points;
station labels use walkable approaches. Journal tracking previews the next useful
step without sending a movement command. Gameplay progression remains authoritative.

## Verified so far

- Five CTest suites pass, including cached navigation, independent collision-bin
  comparisons and transactional resource-revision migration/corruption checks.
- All 74 Python tests pass; client, dispatch, recovery and skin suites pass;
  animation adapter passes 457 assertions and avatar adapter passes 448571.
- Two consecutive world exports produce identical bytes.
- Optimized real server benchmark accepts all 23 resources, four stations, the
  resident, 48 landmarks and four distant corners. Cold 64-command burst is
  35.27 ms; maximum warm burst is 31.52 ms; slowest command is 2.76 ms.
- Fresh shipped Release Vulkan package at 1280 by 720 joins an isolated world.
  Final hidden producer cadence: median 8.33 ms, p95 14.22 ms, p99 20.43 ms,
  maximum 32.60 ms, across 13 rolling windows of 600 frames.
  This is producer timing, not an onscreen presentation claim.
- Native ordinary atlas controls and Journal tracking send no gameplay intents.
  Explicit Travel reaches Slate Hills (80,-80); rendered player height differs
  from the canonical terrain triangle by less than 0.000001 metres.
- Native uphill click picking reaches a second point 0.379 metres higher, then
  a second explicit atlas journey reaches Eastmere Quarry. Twelve grounding
  samples agree with the canonical surface within 0.000001 metres.
- The final Release package completes three clean startup/shutdown cycles with
  zero logged errors and unchanged package hashes.
- A private copy of the 156-profile backup loads under the expanded server with
  existing profile fields and ground items preserved. Source backup and damaged
  main-save hashes remain unchanged.
- Focused engine checks pass eight test cases and 330 assertions: lossless runtime
  vertex reuse, legacy geometry aliases, actual retained capacity, bounded decode
  admission, resource availability, and raw/compressed assets larger than 64 MiB.
- Hardware WebGPU startup on the QA host renders the expanded scene on AMD RDNA4
  with matching package hashes and zero runtime/console errors. The first export
  verifier was rejected by the QA gateway origin allowlist (18993 versus 18992);
  the isolated QA allowlist now explicitly includes both verifier and game origins.
- Final Web export `6a47d81f-f597-4d0f-b2b7-ed2ce13b6a19` passes preflight,
  compilation/import audit, relocated ZIP and iframe startup with no diagnostics.
- Final ordinary-input hardware WebGPU checks pass at actual 1280 by 720 and
  640 by 360 canvases. Atlas controls send zero commands; exactly two explicit
  Travel commands reach Slate Hills (80,-80; surface 14.49318 m) and Eastmere
  Quarry (80,0; surface 9.798938 m). Both arrive idle without per-step commands;
  authoritative economy is unchanged, and no page/console errors occur.
  Evidence: `logs/oathmere/2026-11-29/world/atlas-final/world-atlas-browser.json`
  and 26 captured steps alongside it. Browser Y is inferred from canonical
  terrain plus visuals; native checks directly inspect rendered actor Y.
- Final native atlas detail labels, Rookwood text, descriptions and Journal
  footer pass visual review with zero intents and the profile preserved.
- Source freeze matches 436 canonical game/server/tool/test/license files,
  qualified native Release runtime and Web manifest/pak/gameplay assembly hashes.
  The external engine changes are hashed separately; the submodule pin remains
  unchanged until an authorized engine commit exists.

## Engine changes

Runtime vertex reuse retains all attribute seams, triangle order, material
ownership and legacy geometry identities. Cooked mesh identity/version is unchanged.
CPU decode reservations account for binary geometry, metadata and temporary
workspace separately; only measured retained capacity transfers into residency.
Browser mesh uploads use the configured shared GPU budget instead of a hard-coded
64 MiB cap. Pending resource retirement defers admission rather than falsely
classifying a temporary shortage as impossible. Large pak reads require an explicit
successful reservation; unreserved reads keep the bounded fallback.

## Final engine gauntlet

The full Debug gauntlet passes guard, build, unit, editor and runtime phases.
All 1744 executed native test cases and 244275 assertions pass (eight explicitly
skipped cases). Both GPU smokes have zero validation findings. See engine
`logs/2026-11-29-world-atlas-gauntlet.json`.

The first run found the old packed
mesh fixture used three identical zero vertices, now correctly merged by runtime
vertex reuse; the fixture now contains distinct positions. The Codex process
environment omits the standard Windows OS variable, so the retry supplies
`OS=Windows_NT` for the qualification harness's Windows executable comparison.

No outstanding check remains in this local scope. Linux was not rerun in this pass;
internet hosting, live-save recovery and large-player load certification remain
separate work.

Logs: `logs/oathmere/2026-11-29/world-atlas/`. The QA host uses separate data on
ports 27057/8790/18992. The damaged main save remains untouched; recovery has not
been approved. No commit or push is included in this request.
