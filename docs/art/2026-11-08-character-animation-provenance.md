# Oathmere skinned character provenance

This records the earlier generated reference avatars. Playable characters now use
the [curated KayKit import](../kaykit-import.md), including all action clips and
held tools. The commands below reproduce legacy fixtures and can overwrite the
current prefabs if directed at the live game assets.

## Original geometry and actions

`tools/generate_characters.py` authors the TravellerAnimated and GuideAnimated
geometry specifically for Oathmere. These are clothed low-poly humans: tunics,
trousers, boots, belt and buckle, collar, hair, face, backpack and belt pouch.
The guide has a green palette, grey hair/beard and a pendant. No stock Beta
robot mesh, image texture, downloaded model, or newly downloaded animation is
included. Flat normals and vertex colors carry the existing village style.

The classic-village overhaul replaces the first narrow tube-like silhouettes
with a 54 cm chest and a roughly 30 cm head silhouette (ears/hair included).
The original geometry now has shoulder caps and short sleeves, tapered forearms,
leather cuffs, mitten palms/thumbs, a faceted jaw/cheeks/brow/nose, a swept fringe,
folded collar, shirt fastenings, flared tunic hem, belt/buckle, shoulder straps,
tapered travel pack and shaped boots with thick soles. The silhouettes borrow
the broad, readable proportions of classic low-poly role-playing games; no
RuneScape character mesh, texture or other game asset was copied.

Chop, Mine, Attack and Hit are original authored skeletal clips. Each has ready,
anticipation, impact/recoil, recovery and ready keys. These clips are not Mixamo
downloads. Lower-body channels stay fixed at the first source idle pose during
these actions. The clips never move the gameplay actor or apply damage.
Chop/Mine/Attack now use original two-bone arm poses with explicit forward (+Z)
hand contacts, replacing Euler-only swings that put impact poses behind the
actor. Bone lengths, lower-body stance and first/last relaxed keys stay fixed;
the existing source Idle/Walk samples are unchanged by this pose revision.

## Existing rig and motion

The source is the existing AetherCore asset
`projects/HumanDemo/assets/models/Human/Human.gltf` and its `buffer.bin` and
`walk.bin`. Its 65-joint Mixamo-compatible skeleton and first skin's inverse bind
matrices are retained. The engine source file's SHA-256 is recorded in
`game/assets/models/characters/source/MixamoMotion.gltf` under `asset.extras`.

The original clips `mixamo.com` and `Walk` are retained as `Idle` and `Walk`.
Sample times and rotations are preserved, with quaternions normalized to remove
floating-point drift. Hips X/Z translation is fixed to the bind-pose X/Z for
both clips; Y height and bob are preserved. All other source channels are
preserved. `Idle` is the existing engine clip used as idle; its original asset
name alone does not identify a specific Adobe catalogue item or download date.

`source/MixamoMotion.gltf` and `source/MixamoMotion.bin` contain only the rig,
inverse binds and motion samples, excluding the stock geometry. These checked-in
files make a fresh Oathmere clone reproducible without an AetherCore sibling
checkout, Adobe login, network access or third-party Python packages.

Adobe references for future compatible motion acquisition:

- [Mixamo FAQ](https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html)
- [Mixamo animation workflow](https://helpx.adobe.com/creative-cloud/help/animate-characters-mixamo.html)

## Frozen asset/client contract

| Clip | Seconds | Origin |
| --- | ---: | --- |
| Idle | 16.633333206 | Existing `mixamo.com` samples, planar hips locked |
| Walk | 0.966666639 | Existing `Walk` samples, planar hips locked |
| Chop | 1.0 | Original skeletal keyframes |
| Mine | 1.1 | Original skeletal keyframes |
| Attack | 0.7 | Original skeletal keyframes |
| Hit | 0.5 | Original skeletal keyframes |

There is no Death clip or death event integration. Actors face +Z. Bind-pose
body height is 184 cm, rendered at 0.01 visual scale for approximately 1.84 m.
The root prefab entity remains scale one. Scene positions are world-space.

Both prefabs contain four children of their root, all at visual scale 0.01:

| Child | Flattened primitive index | Skinning |
| --- | ---: | --- |
| Model | 0 | Body joints; blended weights at garment/limb joins |
| ToolAxe | 1 | 100% RightHand |
| ToolPickaxe | 2 | 100% RightHand |
| ToolSword | 3 | 100% RightHand |

Each child has `[entities.skinned]` and the same complete clip collection.
The client must hide tool children immediately when spawning and keep all
four animation controllers synchronized even when tools are hidden. Prefabs
use no unsupported serialized visibility field. Tools need no bone-socket API.
The material names are globally distinct per model and use white factors to
preserve the authored vertex-color palette.
Every body/tool prefab material explicitly enables `vertex_color = true`.

Current geometry budget (unindexed flat-shaded triangle vertices):

| Model | Body triangles | Axe / Pickaxe / Sword triangles | Body vertices | glTF + binary |
| --- | ---: | --- | ---: | ---: |
| TravellerAnimated | 1,522 | 32 / 36 / 38 | 4,566 | 2,086,633 bytes |
| GuideAnimated | 1,570 | 32 / 36 / 38 | 4,710 | 2,096,411 bytes |

Both models retain one body primitive and three tool primitives. No new image
textures, materials, rig joints or runtime allocations per entity are introduced.

The parent publication task must publish mesh/animation dependencies and the
runtime feature/capability configuration. This generator owns no project settings.

## Reproduce and replace

From the Oathmere root, with Python 3.11 or newer:

```powershell
rtk python tools/generate_characters.py --prefabs game/assets/prefabs
rtk python -m unittest tools.test_generate_characters -v
```

`--source <gltf>` explicitly selects a minimal compatible source, and
`--output <directory>` can generate into an isolated verification directory.
`--prefabs` is optional so asset tests never modify checked-in prefabs.

To deliberately replace the inherited motion with a vetted compatible engine
asset, use `--import-source <Human.gltf>`. It extracts only the rig, inverse binds
and motion into the checked-in source directory before generation. The input must
use this same 65-joint hierarchy, contain idle then walk clips, and retain node
names. New authenticated Adobe motions require deliberate compatible-rig import
and provenance updates; arbitrary FBX files cannot be passed to this tool.
Review all source changes and rerun asset and runtime qualification after any
replacement. The character generator does not change the village generator's
assets or the existing Traveller/Guide prefabs.

Tests validate reproducibility, complete local buffer references, original palette
variation, joint ranges, finite normalized weights/normals/quaternions, inverse
bind correctness, root lock, clip changes, source sample fidelity, primitive/prefab
indices and hand-driven deformed tool movement. Action foot joint transforms
remain identical across keyframes. Runtime Vulkan/WebGPU appearance and animation
transitions are separately qualified by the parent integration task.
Additional overhaul regressions check readable head/chest proportions, forward
action contacts and loop seams, a bounded body triangle budget, and outward
winding of every closed held-tool solid (including mirrored pickaxe tips).
