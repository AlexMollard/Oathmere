# Grounded Willowmere and modular characters

The user rejected the toy-like proportions, inconsistent scale and generic bright
fantasy presentation. They want a grittier, semi-dark RuneScape-inspired world,
real armor equipment and character customization. Existing authorization is to
choose sensible defaults and build directly without further questions. These are
implementation defaults, not additional user-approved design specifics.

## Result

Use normal adult proportions, a consistent metre-based world, restrained worn
materials, muddy greens and browns, cold ambient shadows and localized warm fire.
Keep interactable silhouettes and paths readable. Darkness alone is not the style.
Retain Willowmere, its mere, landmarks, authoritative dedicated world and existing
progress. The same game and appearance/equipment must work in Vulkan and WebGPU.

Actors stand about 1.75m. Doors are about 2.1m high; anvil work faces .95–1m and
the furnace about 1.6m. Building and scenery collision areas must be explained by
visible geometry. Restore missing visible props at their existing IDs/positions;
avoid changing saved player coordinates. Narrow excessive terrain feathering.

## Modular avatar

Curate the actual CC0 Standard downloads of Quaternius Base Characters, Modular
Character Outfits Fantasy and Universal Animation Library. Free outfits provide
normal-proportioned adult Peasant/Ranger parts for both body types; only use files
whose included licenses were inspected. Use an extracted overlapping head/collar
from the free base, separate hair/brows/beard and independent body/legs/feet/hood.
Keep existing KayKit tool/skill motion sources only where needed and compatible.

Bake all parts onto one reviewed 65-joint canonical rig. Rest-aware retargeting is
required: matching joint names do not prove matching bind poses. Preserve normals,
UVs and skin weights; lock planar root motion. Tool grips use hand_r. Give outputs
unique package names and preserve sources, source hashes, creator licenses and an
offline reproducible importer outside the packable asset tree. Do not merge armor
and clothing into a permanently fixed character body. Budget geometry/textures and
verify seams, grips, all action clips and actual measured pacing.

## Rules and ownership

Server-owned appearance has bounded bodyType(0..1), hair(0..5), skin(0..3),
hairColor(0..3), clothing(0..1), beard(bool), with safe defaults for old profiles.
Appearance is public visual information in each player snapshot; credentials,
inventory and private progress stay private. A validated appearance command is
atomic. The appearance panel previews locally; Apply saves via server, Cancel
restores the authoritative appearance. Reconnect/reload/restart preserve it.

Armor uses head/body/legs/feet alongside the existing weapon slot. Initial items
are ranger_hood/body/legs/boots, rendered with the reviewed Ranger parts; base
Peasant clothing fills empty slots and hair hides under a hood. A small Elowen
supply shop sells them for earned coins (8/14/10/6); no free migrated armor and no
new crafting material economy. Each provides modest defense(1/2/1/1), with a
minimum incoming hit of one. Existing unarmored combat balance remains unchanged.
Purchases require proximity, valid stock, funds and capacity; all exchanges,
equipment swaps, source-slot hints and bag reconciliation remain server-owned.

Gear panel shows five actual equipment slots; drag/click equip and unequip use
the same deliberate gesture rules as inventory. Appearance and shop are bounded,
closable panels with no hidden hit targets or accidental world commands. Public
equipment snapshots make other players' armor visible. Existing weapon packets,
legacy saves and gameplay qualifiers remain compatible.

## Acceptance

- Measured adult/door/station dimensions; no invisible blocking props or obvious
  mismatches between building mass and collision footprint.
- Visibly grittier native/browser hero views: weathered coherent materials,
  grounded proportions, readable midtones and localized fire, no toy barrel roof.
- Real modular changes for head/body/legs/feet and body/hair/color choices, no skin
  seams or exposed underwear through outfits, no permanently fused armor mesh.
- Atomic and bounded server commands; old-save defaults, private-state isolation,
  exact economy and equipment/appearance persistence, including remote visuals.
- Native and hardware WebGPU earned buy/equip/customize/reconnect journeys plus
  starter adventure regression; small-screen panel/drag/input checks.
- Re-run warmed pacing and packaged lifecycle; preserve latest live saves before
  installation. Do not claim current old visual qualification covers this work.
- Engine fixes publish first, then pin the clean engine commit; push qualified
  Oathmere to master when these corrections are integrated. CI stays manual-only.
