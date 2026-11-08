# Classic village overhaul qualification

Qualified on 8 November 2026 on the local Windows machine. This is an original
Old School RuneScape-inspired presentation and movement pass. Both renderer
targets run the same C# game against one dedicated authoritative server.

## Delivered behavior

- Eight-direction server pathfinding at 2.6 metres/second, diagonal corner and
  continuous segment clearance, solid buildings, water, props and resource cores.
  Resource interaction approaches remain reachable. Persisted blocked positions
  relocate safely without changing progression or item identity.
- A bounded 32-snapshot, 150 ms presentation buffer driven by a relative monotonic
  Stopwatch. Movement, facing, follow camera and action presentation use real
  elapsed time rather than the engine's capped simulation delta. Exhausted
  snapshots stop at authority instead of predicting movement.
- Receive polling drains the existing bounded 64-message queue. This fixes the
  observed receive overflow after long capture frames without raising SDK caps.
- Skeletal animation runs after gameplay scripts on native and Web. Playback rate
  and newly started fades therefore apply in the current frame. Authored stride
  speed is compensated for the capped simulation delta, including hidden tools.
- Original faceted Traveller and elder Guide meshes, shaped faces, clothing, boots,
  hands and tools, retaining the 65-joint rig and six compatible animation clips.
  Idle/walk motion provenance remains documented separately.
- An 80 by 80 metre village with a legible square, inn, shop and cottage, connecting
  paths, waterside willows to the northwest, mining northeast and combat southeast.
  A broad low rolling backdrop keeps sky visible at the minimum camera pitch.
- Stable illustrated daylight, infinite gradient sky and procedural clouds,
  continuous feathered terrain edges, compact backpack and north-up minimap,
  smoothed orbit/zoom and selective canopy occlusion.

## Evidence

Machine-local reports are under `logs/oathmere/classic-overhaul/` unless noted.
They are ignored artifacts, not source-controlled fixtures.

| Check | Result and evidence |
| --- | --- |
| Engine Debug gauntlet | Pass: 1,735 native cases, 242,726 assertions; all four CTest suites; abstraction guard; Vulkan Editor/runtime validation and graceful shutdown. `../AetherCore/logs/oathmere-classic-overhaul/engine-gauntlet.json` |
| Current-frame animation regression | Pass: actual World with alternating frame durations, 80 assertions; native/Web source registration and reverse teardown guards pass. |
| Client and animation logic | Pass: motion, frame clock, input/layout, queue drain and animation adapter regressions; 367 animation assertions. |
| Art/world regressions | Pass: 18 deterministic character, terrain and layout tests, including sky sightline, collision and building seam checks. |
| Delivered server | Pass: all five CTest suites in `out/server-win`, including persistence, inventory, hosting, build tooling and data locking. |
| Native Vulkan gameplay | Pass: final 14-stage real-input route, gathering, guide quest, inventory/equipment, mining, combat/hit reaction, camera, blocked water and menu lifetimes. `native-delivered/native-gameplay.json` |
| Actual low frame rate | Pass: measured 4.999972 FPS, steady server movement, Walk/Idle transitions, advancing skeletal clocks and visible sky. `native-motion/report.json` |
| Native wheel input | Pass: OS wheel messages to the verified owned hidden GLFW window; distance changes without issuing movement. `native-wheel.json` |
| Browser WebGPU gameplay | Pass: Chrome 157 hardware AMD RDNA 4, 2,724 snapshots, simultaneous native peer, real input and full gameplay route. Zero console errors. Browser context menu cancelled; four building views, horizon, resize/menu lifetime and changing chop/mine frames captured. `browser-final/browser-gameplay.json` |
| Local crowd smoke | Pass: 63 probe clients plus native = 64 players; 65/65 animated characters ready, six clips, 14,934 snapshots over 12 seconds, clean departures. Six scratch slots total 1,081,344 device bytes. `crowd/report.json` |
| Windows package lifecycle | Pass: three fresh-state launches using bundled .NET and Vulkan validation, owned-window close, exit 0, shutdown marker, no error/VUID/allocation diagnostics, bundle unchanged. `native-package-lifecycle.json` |
| Live handoff | Pass: all 115 existing profiles and two ground stacks retained, four blocked player positions relocated; progressing world clock and delivered exports match qualified packages. `profile-safe-handoff.json` |
| Source identity | Pass: 57 canonical game files match the candidate; five engine files match original checkout and submodule working tree. Editor-normalized project settings were semantically equal and restored to canonical formatting. `source-freeze.json` |

## Build and ownership

Native publication job: `b96abe03-905f-4ba7-9df2-160232d43771`.
Web publication job: `caeb43e4-d318-4582-90b1-bb21f88b9b83`.
The Web publication passed import/shared-memory/source-closure audit and relocated
zip/iframe verification. Current exports are `game/Builds/Windows/Oathmere` and
`game/Builds/Web/Oathmere`.

These packages include uncommitted working changes over Oathmere `da838342` and
AetherCore `246c23f2`. The submodule HEAD remains `246c23f2` with the five engine
ordering/test changes mirrored locally. No commit or push is part of this pass.
Existing unrelated TestingProject edits in the developer engine checkout remain.

The live host retains `http://127.0.0.1:18991/`, WebSocket 8789 and native UDP 27056,
the original browser storage/resume keys and private `.temp/oathmere-host/data`.
Candidate qualification used separate private data; it was never copied into the
live world. The private pre-handoff save and old exports remain backed up under
`.temp/classic-overhaul-live-backup`. Qualification Editor/browser/candidate host
processes were closed; the delivered local host remains running.

## Scope

The crowd run is a bounded local smoke, not an Internet or MMO capacity claim.
Windows lifecycle used installed local hardware, not a clean machine. Linux was
not rerun for this pass. Native and Web game behavior is qualified; this does not
claim general engine rendering feature parity. A fade already in progress during
a sudden frame-rate change still uses its previously authored fade duration;
new fades and playback rates use the corrected current-frame ordering.

Editor preview deliberately does not load the project's graphics settings at boot;
the native qualification applied the same three authored daylight settings live.
Published runtimes load the baked project settings directly.
