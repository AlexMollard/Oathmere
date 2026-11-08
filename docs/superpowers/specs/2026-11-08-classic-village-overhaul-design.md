# Classic village presentation and feel

User request: make Oathmere feel less janky and closer to Old School RuneScape,
replace the player models, add a proper skybox, and redesign the map layout.
The user has already chosen sensible defaults and direct implementation without
further design questions. Use original assets and an inspired visual language.

## Direction

Make Willowmere a readable small settlement rather than a floating square demo:
a central well/market green, tavern/store/cottages facing useful lanes, a willow
mere with a bank path, a quarry spur and a separate meadow combat clearing. Frame
arrival and exits with natural boundaries. Extend non-playable landscape beyond
the authored walking area; the camera must not expose bare mesh edges in normal
play. Use the existing portable sky/cloud/fog facilities, a blue daylight horizon
and distant landscape. Do not substitute another flat dark clear colour.

Use restrained earth/olive greens, warm plaster/timber and muted roof colours.
Reduce noisy material repetition. Preserve smooth terrain transitions and the
building overlap/join regressions. Willows remain immediately near water.

Replace the thin mannequin-like traveller/guide with readable, original faceted
humans: balanced shoulder/torso/leg proportions, shaped face/hair, proper hands
and footwear, tunic/belt details. Keep the validated compatible rig and clip
names/tool-child contract; improve poses where needed. No stock robot geometry.

The camera should frame characters and interactions at a useful scale: initial
yaw around45 degrees, pitch around42, distance around18, FOV around45. Tune the
final values from actual play. Smooth zoom/orbit targets and avoid double-lagged
following. Respect menu/HUD keyboard capture and gesture click suppression.

Use stable snapshot interpolation and authoritative movement intent for visual
locomotion/facing, avoiding speed/pose pulses from chasing the latest packet.
Keep movement, inventory, damage and gathering server-owned. Root will improve
grid routing/corner behavior if source inspection confirms the current four-way
routes cause needless turns. Improve destination/action feedback and reduce HUD
clutter; retain real inventory/context-menu functionality and responsive layout.

## Compatibility and ownership

- Same shared C# client on native Vulkan and browser WebGPU.
- Preserve profile credentials, item IDs, resource IDs1–5, NPC101, enemy201,
  building IDs301–303 and existing browser storage ID/origin.
- Canonical world.json drives art, navigation and interaction positions. All
  authored destinations must remain reachable; saved positions that become blocked
  must be repaired by the authoritative server without changing progress.
- Keep demand-sized animation buffers and bounded lifetime/resource behavior.
- Work in the existing master checkout without git mutations: this new request
  authorizes implementation, not another commit/push. No hooks or automatic CI.
- Keep the live baseline world/data safe while staging candidate content. Qualify
  candidate content consistently before the final owned host handoff.

## Acceptance

Watch actual close-range play and camera movement on both renderers; no jittering
walk/idle transitions, unreadable tiny avatar, floating map edge or missing sky.
Validate skin/weights, character silhouette and held tools through the six clips.
Check connected destinations, obstacle corners, shoreline positions, scenery
collision consistency and profile relocation. Run gameplay, menus, camera,
multiplayer, reconnect/reload and graceful lifecycle checks. Capture before/after
views and a concise evidence record with honest remaining limitations.
