# Backpack UX qualification — 2026-11-08

Status: passed locally on Windows Vulkan and hardware WebGPU. The upgraded world
is running at http://127.0.0.1:18991/. Source remains uncommitted over Oathmere
masterda838342; engine pin246c23f2 and its prior working changes are untouched.

## Behavior

Authoritative28-slot placement survives reconnects, reloads and server restart.
Dragging swaps slots, moves into holes, equips a weapon or removes equipment into
an empty slot. Click actions happen on release;6px distinguishes dragging. Ghost,
source dim, target highlight, action hints and delayed tooltips give feedback.
Outside/Escape/right-click/Skills/resize/disconnect/source-change cancel safely.
Dragging clears pending Use selection once it crosses the threshold.

Placement never changes aggregate economic state or XP. Optional slot hints prevent
consuming a different copy; queued-food hints follow reorders. Legacy saves gain
validated placement without losing items/progression; overfull saves keep overflow
pages. See [controls](../backpack-controls.md) and
[design](../superpowers/specs/2026-11-08-backpack-ux-design.md).

## Evidence

Ignored machine-local reports are in `logs/oathmere/backpack/`.

| Check | Evidence |
| --- | --- |
| Source suites | `source-tests.json` / `.log`: five CTest suites, pure client and held/released actual-dispatch checks,369 animation assertions,24 Python world/art tests; final SDK build0warnings/errors |
| Server contracts | `server/tests/BackpackChecks.hpp`: malformed/stale reorder, holes/coins/duplicates, optional hints, weapon gates, queued food rearranged over a log, active gather/work, receipt/quest/recipe/pending coins, atomic corrupt saves, privacy and INT_MAX legacy overflow |
| Client contracts | `client-tests/BackpackChecks.cs` and actual dispatch: threshold/click separation, no prediction, all cancellation paths, hidden/overflow guards, same-frame press+release, pending-Use drag/snapshot invalidation and private protocol |
| Native Vulkan | `native/native-gameplay.json`: fresh profile1001,8 recorded stages, actual held ghost, two reorders, cancellation without intents, click only after release, drag equip/swap/unequip, local Examine, one earned log filling slot0, exact reconnect |
| Hardware WebGPU | `browser/browser-gameplay.json`: AMD RDNA4, fresh profile1002,16 stages,580 snapshots, zero page/console errors, the same gestures/earned receipt and exact reload persistence; native peer visible and remote slots private |
| Compact UI | `browser-ui/browser-gameplay.json` and PNGs: actual1136×639,834×469,574×323 canvases, held ghost, Escape cancellation and tab switching without gameplay commands |
| Dedicated restart | `server-restart-persistence.json`: graceful stop/start and ordinary reconnect preserve exact28slots, all items/equipment, health, coins, XP/skills and identity |
| Live migration | `profile-safe-handoff.json`: all130 pre-upgrade profiles and2 ground stacks preserved with zero relocation; new slot counts validated against each original inventory, all previous fields unchanged |
| Delivered Windows | `native-package-lifecycle.json`:3 fresh package runs, bundled .NET, Vulkan validation, owned hidden-window WM_CLOSE, complete shutdown/exit0, no error/VUID/OOM diagnostics, all214 files unchanged |
| Source/artifact identity | `source-freeze.json`:83 game files match candidate and129 source hashes remain unchanged; installed exports match qualified artifacts |

Each earned runtime character finishes with one log at slot0, bronze sword at1,
pickaxe at10 and axe equipped; Woodcutting/aggregateXP10, other skills0. Those QA
profiles use a separate data directory and were never copied into live state.

Cross-domain review found no blockers. Tests reproduced and fixed two client edges:
same-frame press/release could leave a gesture pending, and dragging a selected Use
item could retain its old slot hint. The final packages and runtime checks include
both fixes. An earlier passing native run is retained under
`native-before-use-cancel-fix/` and initial Web build log under
`web-before-use-cancel-fix.log`; final evidence supersedes those artifacts.

Final publish jobs: native `7a3ab737-4178-41e7-a994-c124d02c1040`, Web
`df56e3c9-400c-4419-bd08-5b7057702fa6`. `final-summary.json` confirms eight passing
reports, unchanged source, live owned/ready host children, correct WASM MIME and
isolation headers, and closed qualification processes.

## Recovery and scope

The latest pre-upgrade private save and exports are retained at
`.temp/backpack-live-backup/`. Keep prior skills/adventure/classic backups too;
never restore stale QA/migration data over newer live progress. Origin, storage
keys and private save location remain unchanged. Existing tabs need a hard refresh.

These are targeted backpack/earned-receipt checks plus the full source suites;
the previously qualified full adventure/skills journeys were not repeated here.
No Linux, touch-device, clean-machine, MMO-capacity or global-renderer-parity claim.
No new engine code, commits, pushes, submodule-pin changes, hooks or automatic CI.
