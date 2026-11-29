# Inhabited frontier qualification

The map now connects its people and places through the aftermath of a winter
sluice flood. Seven new continuous houses, fourteen additional residents, their
work routines, three local stories and environmental clues share the existing
240 m landscape. See [the inhabited frontier](../world/inhabited-frontier.md).

## Sources and boundaries

Oathmere owns these changes. AetherCore is unchanged at
`75e4e7e7fc58a41d153adf2e0cec940b2e416446`; the game submodule pins that exact
local commit. Native Vulkan and WebGPU use the same gameplay and world files.
Commits `0846279`, `e1f9118`, `90330f4` and `d0ea86a` record the server framework,
moving-resident exchanges, populated world/client and room visibility work.
No push, main-world recovery or live deployment is included.

Residents 103–116 join Mara, with bounded server routines and shared positions.
Homes 310–316 have matched geometry/collision, graded foundations and paths.
The world has 10 houses, 15 residents, 23 resource nodes, 122 dressing records,
6 clues and 64005 shared terrain samples. Existing resource identities remain.
Existing licensed KayKit props and the established material palette are reused.
The refreshed 52-image audit has no missing or escaping static references.

Local stories require explicit acceptance and stable expected step IDs. The
server derives the recipient, approaches a moving resident and revalidates at
arrival before an atomic exchange. Rewards pay once. Accepted replacement
intents, Stop and disconnect cancel pending exchanges. Private story state and
conversation receipts remain at snapshot root. Version 2 saves migrate version
1 transactionally without replacing the old profile fields or ground items.

## Mechanical checks

- Five server CTest suites pass, including moving-target pursuit, read-time
  departure, interruption, invalid-path sequence reuse, expected-step replay,
  failed reward rollback, v1/v2 persistence and maximum-density packet bounds.
- The full game driver passes 89 Python tests, client rules/input/HUD/recovery,
  457 animation adapter assertions and 448571 avatar adapter assertions.
- After the final room arrangement, 15 affected world/interior/path checks and
  all five server suites pass again. New checks require visible furniture mesh
  inside each matching footprint, nonoverlap and a clear central doorway aisle.
- Actual client dispatch checks exercise dismissed acknowledgements, session
  revision reset, private story commands, six modal priorities, live NPC tracking
  and hidden journal paging controls beneath the atlas.
- Two final art generations match byte for byte: 33 models, 23 prefabs,
  212 material primitives and 325991 triangles. Original real-triangle slope
  limits stay intact. A dense 0.5 m analytic scan peaks at 0.539 below 0.6;
  foundation cores remain flat and original village/water heights remain zero.

## Ordinary renderer play

Vulkan play verifies Mara's offer/About/acceptance, Oren's next step, local
journal tracking, shared walking/working residents and continuous King's Rest
entry. Wren can leave while dialogue is read; the queued story action follows
her and acknowledges at real proximity. A final owned native session resumes
both saved story states, enters Rookwood Lodge, inspects normal/raised/rotated
camera views, restores the roof on exit and preserves economic/character state.
Its ten final captures pass; the Editor closes cleanly.

Hardware AMD WebGPU ordinary play completes **An Empty Hearth** with profile
1008's previously earned money: buy two loaves, hear Oren, feed the cart team,
return to Mara and receive exactly 10 coins plus 25 Woodcutting XP. Coins move
6 → 16 and XP 100 → 125 at completion. Reconnect retains completion, and a later
conversation cannot repeat the reward. Nineteen final captures include readable
640×360 conversation/About controls, modal world/camera/skill input consumption
and journal tracking without floating paging controls. Browser closes cleanly.

Earlier failed harness routes are retained: atlas labels can select named places
instead of exact test coordinates, moving NPC projection can become stale, and
indoor feet must be compared with the 0.04 m floor offset. Corrected ordinary
world routes and the final native session pass. Visual review also corrected
the genuinely occluded bed placement and the atlas journal-control regression.

## Package identity

The final network run preserves the complete profile and completed local story
through three owned QA host restarts, a 75-second frozen browser page and a
25-second manual-disconnect quiet period followed by explicit reconnect. All
five recovery checkpoints retain private story progress; no gameplay command is
sent or replayed. No page or console errors occur and the browser closes.

With competing render clients closed, the shipped Release Vulkan package joins
an isolated dedicated world for a seven-second warmup and 30-second measurement
at 1280×720. Across 13 rolling 600-frame windows, worst median/p95/p99/max are
8.33/8.34/8.42/9.35 ms. One player and 769 snapshots are observed. These measure
hidden producer cadence, not displayed FPS or MMO capacity.

Three owned shipped-package startups reach the scene and close gracefully with
zero runtime errors, clean GPU teardown and unchanged package hashes. Reports
are `browser-network/inhabited-network-browser.json`,
`native-performance/joined-native-fluidity.json` and
`lifecycle/package-lifecycle.json` under the evidence directory.

Final Web export `0976a47b-e19d-48bf-8cb1-d890aeb3e962` passes compilation/import
audit and relocated ZIP/iframe checks. The final native package comes from the
Release publisher. Source freeze matches 492 source files, exact staged/canonical
image inventories, the engine pin and native/Web pak/managed payload hashes.
Served browser manifest, pak and managed WASM hashes match the candidate.

Evidence is under `logs/oathmere/2026-11-29/inhabited-world/`, including
`source-checks-final.log`, `final-room-checks.log`, `final-ui-dispatch.log`,
`final-server-checks.log`, `art-validation.json`, `native-final/`,
`browser-continuation/` and `source-freeze.json`. Private exports and logs stay
ignored. The localhost QA host uses separate data at 18992 / 8790 / 27057; the
damaged main save remains untouched.
