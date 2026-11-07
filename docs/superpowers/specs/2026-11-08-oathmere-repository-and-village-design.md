# Oathmere repository and Willowmere overhaul

User decisions: game/repository name Oathmere; Willowmere remains the starter
village. AetherCore is a Git submodule and reusable engine improvements belong
upstream. The village and graphics should move toward an original old-school
fantasy RPG style, with willows beside water and usable camera controls.
Prior authorization to choose sensible defaults and build directly still applies.

## Repository boundary

- Repository: private AlexMollard/Oathmere, local sibling of AetherCore.
- `game/`: engine project, scripts, scene, models, prefabs and shared world data.
- `server/`: independently built authoritative C++ simulation; no renderer.
- `tools/`, root Start/Stop scripts, `client-tests/`, `docs/`: game-owned tooling.
- `engine/AetherCore`: pinned submodule pointing at the upstream engine repository.
- Root CMake builds the game server. Engine CMake runs as its own top-level
  project, preserving its source-root assumptions and platform presets.
- Build tools default to the submodule, with explicit source/build overrides for
  engine developers. No machine-specific checkout paths in committed files.
- Keep the original source and running prototype until the new copy is verified.
  Do not move or delete player data. Preserve the existing profile storage ID and
  resume key during this rebranding, and copy a consistent server-data snapshot
  before handing over hosting.
- Creating the parent repository and its submodule is authorized. Existing engine
  fixes are uncommitted; engine commit/push requires a concrete reviewed approval
  under the engine AGENTS.md rule. Do not hide that with an unpublished gitlink.

## Village and style

Use original generated geometry and a restrained earthy palette: triangulated
grass/dirt tiles, stone and timber buildings with detailed roofs/windows/doors,
human-proportioned low-poly characters, angular rocks, and recognizable willows
with hanging foliage. Use square brown/bronze HUD panels and reduce always-on
world-label clutter. No copied RuneScape assets or interface branding.

Keep current building footprints and actor/resource IDs for continuity. Add a
pond named Willow Mere covering X [-7,3), Z [12,20). It is visible water and a
server-authoritative nonwalkable obstacle. Place gathering willows at:

- ID 1: (-5.5,11.5), south bank.
- ID 2: (-1.5,11.5), south bank.
- ID 3: (3.5,15.5), east bank.

Ore, guide, slime, bounds and spawn retain their current positions. Art and server
consume the same canonical `game/assets/world/world.json`. Add shore vegetation,
stones and a decorative jetty without introducing an unimplemented fishing system.
Loaded profiles that are no longer on walkable ground must return safely to spawn.

## Camera and interaction

Script-driven perspective orbit camera follows the local player. Builder defaults:
50-degree vertical FOV; yaw 35 degrees; downward pitch 55 degrees; distance 30;
distance clamp 12–40; pitch clamp 30–70 degrees. Middle mouse drag or arrow keys
rotate/tilt, wheel zooms, Home resets. Ignore keyboard rotation while typing and
prevent camera drags/HUD clicks from issuing gameplay intents.

Ground picking uses a perspective ray/ground-plane intersection, with finite and
parallel-ray guards. World target projection and HUD use actual render-target
pixels on both Vulkan and WebGPU. Restore prior camera/input state on detach.

## Added UI/item scope (user steering)

The user explicitly requests a complete UI overhaul with proper items/textures,
right-click interaction everywhere and inventory. Use the six canonical item
definitions in world.json (logs, copper ore, coins, bronze axe/pickaxe/sword).
Backpack capacity is 28 physical slots: resources and equipment are nonstackable,
coins stack. Show real icons, quantities, descriptions and equipment. Starter
tools are granted once per profile; keep older saved progress intact.

Equip/unequip/drop/pickup are server-authoritative sequenced commands. A dropped
item exists in shared bounded persistent ground-item state; clients cannot mint
it or pick it up remotely. Preserve recipient-only inventory/progression. Normal
capacity/range failures remain nonfatal gameplay feedback. No decorative placeholder
Trade/Bank/Craft actions are presented as working systems.

Right-click resources, NPC/enemy/player, buildings/water/props/ground and inventory
to open an appropriate bounded menu: real default actions, examine and cancel.
Use-item selection can combine logs with Elowen for the existing quest; other
unsupported combinations give harmless feedback. Menus stay on-screen, close on
outside click/Escape and consume the click. They must not move the player or
rotate the camera through an open menu. Original item icon/material bitmap assets
are generated with the built-in image tool and saved in the game workspace.

## Final acceptance

New repo/submodule metadata and build paths are reviewable. The separate server
and client tests pass from their new locations. Native and hardware browser builds
run the same game, show the redesigned village/pond/bank willows, and pass movement,
gathering, quest, inventory, combat, reconnect and camera checks. Water is never
walkable or client-authoritative. Hosting start/stop owns only its processes.
No automatic CI, hooks, paid resources or public hosting changes.
