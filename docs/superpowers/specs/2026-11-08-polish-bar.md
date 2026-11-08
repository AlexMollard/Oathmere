# Oathmere vertical-slice polish bar

The user asked for an autonomous polish loop, coherent online assets, a retro
look with richer atmosphere, and fluid graphics/UI/gameplay. No further design
questions are required. This is the acceptance bar for the loop, not a claim
that every item has already passed.

## Graphics and art

- Use one coherent licensed asset family for characters, real animation and
  available environment props. Preserve provenance, pinned sources and licenses.
- Keep low-poly silhouettes and crisp palette textures. Warm village light,
  cooler atmospheric depth, contact shadows and restrained water highlights
  must create an intentional scene rather than a flat exposure adjustment.
- Review village, waterside and forge/mire hero frames on both Vulkan/WebGPU:
  no missing materials, T-poses, detached tools, z-fighting, floating feet,
  obvious asset-scale clashes or labels obscuring the scene.
- Composition, palette, depth and character/action readability each need a
  satisfactory concrete screenshot review. Fix identified visual defects and
  recapture the affected views. Technical passes alone do not satisfy this gate.

## UI and UX

- Bag, skill icon grid, level guides, Journal, activity/progress, run energy,
  menus, tooltips and map are readable at browser 1440×1000, 900×800, 640×600.
- Primary text targets 11+ pixels at desktop and 10+ compact; small secondary
  legends may use 9. No clipped glyphs, overlapping hit targets or corner leaks.
- Real clicks, hold/drag/release, world drops/pickups, equipment and menu actions
  dispatch once. Escape/right-click/HUD/off-canvas cancellation does not act.
- K/J/M stay captured by nickname editing. Hidden panels do not issue commands.
  The map closes predictably and requests ordinary server pathfinding.

## Gameplay and motion

- Complete a fresh earned starter-adventure loop on each renderer: gather,
  repair, smelt, forge, prepare/eat food, fight the Warden, return for rewards
  and finish one repeatable order. No direct inventory/XP/progression seeding.
- Work shows approach and actual server progress, clear input/output feedback
  and earned receipts. Running, energy and collision remain server-owned.
- Imported idle/walk/run/chop/mine/attack/hit/work/hammer clips visibly advance
  with appropriate tools and transitions. Movement does not double-translate.
- Camera orbit/zoom and following remain smooth, with immediate click feedback.

## Fluidity

- At 1280×720 on the recorded local hardware, after at least 6 seconds warmup,
  aim for 60 FPS: median rendered-frame cadence ≤18.5 ms, p95 ≤25 ms,
  p99 ≤50 ms and no repeated >100 ms hitches in the sampled gameplay windows.
- Measure Bag, Skills and camera movement in hardware WebGPU. Measure native
  steady-clock render-production windows and capture presentation telemetry
  when available. Hidden/occluded native timing is labelled as production
  evidence and never presented as proof of visible display FPS.
- Keep before/after data. Optimise measured failures rather than adding caches
  or reducing visual quality without evidence.

## Recovery and delivery

- Three real server/gateway outages automatically restore the same earned
  browser and native profiles with no gameplay-intent replay.
- A 75-second browser lifecycle freeze/resume returns to healthy gameplay.
  Explicit Disconnect remains disconnected for 25 seconds.
- Source suites, packaged Windows lifecycle and runtime diagnostics pass.
  Latest live profiles and ground stacks survive backed-up delivery.
- No new automatic CI, git hooks, commits, pushes or silent submodule pin updates.

## Iterations

1. Game feel/UI/network: delivered and qualified; evidence in
   `docs/qualification/2026-11-08-game-feel-and-network.md`. This establishes a
   functional baseline, not the final graphics acceptance.
2. Online assets, real run/work motion and atmospheric presentation: qualified and
   delivered. Visual review, earned adventures, scoped UI/recovery checks, warmed
   pacing and lifecycle gates pass. Exact artifact coverage and native timing
   limits are recorded in
   [the final qualification](../../qualification/2026-11-08-retro-presentation-and-fluidity.md).
