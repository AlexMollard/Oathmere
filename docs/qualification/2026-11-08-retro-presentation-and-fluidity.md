# Retro presentation and playable-slice qualification — 2026-11-08

The local Windows Vulkan and hardware WebGPU slice meets the acceptance bar in
[the polish specification](../superpowers/specs/2026-11-08-polish-bar.md).
This is a bounded game-content qualification, not global renderer parity or an
MMO capacity claim. Changes remain uncommitted; the engine pin is unchanged.

## Resulting presentation

Curated KayKit characters, real skeletal clips, held tools, village buildings and
props share a palette. A warm sun, cool ambient/depth, restrained local lights,
contact shadows and water highlights replace the flat baseline. The pond has an
irregular inward bank, stronger reeds, lilies and water plants. Existing walls
use joined stone courses. The initial camera and Home reset face the village.
Source identities, CC0 notices and offline reproduction are in
[the import reference](../kaykit-import.md); raw sources stay outside game/assets.

Initial renders exposed muted fog, a washed-out furnace, poor arrival framing and
an abrupt pond edge. Those views were recaptured after corrections. Independent
review also found remote anvil work choosing the generic Work pose and a Run
test accepting stationary movement; both have regression tests and a clean recheck.

## Gameplay, UI and recovery evidence

- Final native package: `e762392b-83c9-48d3-a5cb-05464939f98f`.
- Final Web package: `e685e67e-7b6a-45e7-aba5-da0c8d1239c2`.
- Source freeze: 145 game files and 267 total
  source files, including original vendor sources and runtime license notices.
- Five CTest groups, 41 Python asset/evidence tests, 457 animation adapter
  assertions, pure client/SDK and actual input-dispatch suites pass.
- Native final adventure passes 12 recorded steps, including real Chop/Mine/Work/
  Hammer clip indices 3/4/7/8 and advancing clocks, food during combat, Warden,
  reward, repeatable contract and exact reconnect. It continues the same character
  initially created fresh for the HUD route; all carried inventory/XP was earned.
- Fresh hardware WebGPU adventure completes the same earned story and contract.
  Stationary activity frame pairs are render evidence, not private clip metadata;
  manual arm/tool and hero-frame review is recorded separately.
- The component HUD/recovery run covers 27 native and 66 browser steps, three UI
  sizes (1440×1000, 900×800, 640×600), inventory drag/drop/pickup, maps, all-level
  skill guides, crafting receipts and Run energy. Run clock evidence also moves
  the real actor 0.624m. Three actual world/gateway outages restore the same
  native/browser profiles without replay; 75s freeze/resume and 25s explicit
  Disconnect suppression pass with no browser errors.
- That HUD/network component run used the preceding
  native `5cab218b-5253-4de0-9598-c789f6d70e81` and Web
  `88beb0e6-0eb1-47cc-8111-1ac2997546c9`. Subsequent production changes only add
  the fifth held-tool primitive and correct tool/remote-work presentation. The
  five-tool full adventures and hero/action review use native
  `b4df9087-bbb8-4f34-8df4-742d0582c217` and Web
  `3583b927-f503-400a-9611-cc7b5875f6a4`. A last one-line cosmetic change reduces
  world-label outline width from 2 to 0.75 pixels. Final e762/e685 packages repeat
  native/three-size browser hover review, both pacing measurements, publish
  checks and delivered Windows lifecycle. UI, economy and recovery protocol code
  did not change afterward; full adventure evidence is explicitly the preceding
  five-tool package rather than a claim of another complete story replay.
- One strict browser adventure attempt failed its mining-animation gate after a
  second player depleted the selected ore. The failed evidence remains under
  `browser-adventure-attempt-01-shared-ore`; the complete fresh serial rerun uses
  the same strict harness and genuine earning. No save/XP/resource seeding.

Evidence is local under `logs/oathmere/polish-loop/iteration-02/`: source-tests,
source-freeze, native/native-gameplay, browser/browser-gameplay,
native-adventure/native-gameplay, browser-adventure/browser-gameplay,
native-network-cycles, server-restart-persistence, animation-review,
review-resolution and visual-acceptance reports, plus the actual PNG frames.

## Warmed 1280×720 cadence

The target is median ≤18.5ms, p95 ≤25ms, p99 ≤50ms, without repeated >100ms
hitches. Measurements run with competing qualification clients closed.

| Window | Median ms | p95 ms | p99 ms |
| --- | ---: | ---: | ---: |
| WebGPU Bag idle | 6.94 | 6.96 | 13.83 |
| WebGPU Skills idle | 6.94 | 6.98 | 13.89 |
| WebGPU Camera orbit | 6.94 | 6.96 | 13.83 |
| Vulkan hidden producer, worst rolling window | 18.49 | 19.62 | 21.44 |

Web measurements observe actual RAF and rendered-frame-index changes after a
6.5s warmup. Native measurements use the shipped executable's unclamped
steady-clock producer windows after warmup. A hidden/occluded native window does
not prove visible display FPS; that limitation is retained in the report.
Before/after reference data remains in iteration-01. No speculative UI cache was
added to achieve the result.

## Safe local delivery

The exact qualified exports are installed at the existing self-hosted origin
`http://127.0.0.1:18991/`, gateway8789/nativeUDP27056. The browser game ID and resume
key are unchanged. The newest live save and old packages were backed up only
after the owned host stopped, under `.temp/polish2-live-backup`.

All 156 prior profiles and
7 ground stacks are preserved, with
0 profile relocations. Candidate QA data was never
copied live. Three delivered Windows lifecycle runs exit cleanly and leave the
bundle immutable. HTTP MIME/isolation, live process birth identities and source
hashes are verified by `final-summary.json`; all qualification processes close.

This pass does not rerun Linux GPU qualification, measure visible native display
cadence, exercise every renderer setting combination, or establish large-world
player capacity. The game continues to use a self-hosted dedicated authoritative
server. No git mutation, engine pin update, hook or automatic CI was performed.
