# Curated KayKit import

The character, tool, village and nature models in `game/assets/vendor/kaykit/`
are **Kay Lousberg's KayKit assets**, used under CC0. They are imported assets,
not original Oathmere modelling or animation. Original source geometry, animation
files and creator license notices remain in the small repository
`third_party/kaykit/source/` subset, outside the packable `game/assets/` tree.
Runtime assets retain `CREDITS.txt`, `provenance.json` and original license notices
under `vendor/kaykit/licenses/` for distribution.

## Sources and identity

| Pack | Official source | Pinned identity |
| --- | --- | --- |
| Adventurers 1.0 | https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0 | commit `672074b73ba276876a19e8816ecdc5241817ab47` |
| Medieval Hexagon 1.0 | https://github.com/KayKit-Game-Assets/KayKit-Medieval-Hexagon-Pack-1.0 | commit `84fa4e91af6a88989be7c99e0891cede11f2ca38` |
| Character Animations 1.1 FREE | https://kaylousberg.itch.io/kaykit-character-animations | upload `15799903`; archive SHA256 `65882f31f905ad2e953819648a59287cdeab8f623908d5ef701971d3758be20f` |
| RPG Tools Bits 1.0 FREE | https://kaylousberg.itch.io/rpg-tools-bits | upload `15653196`; archive SHA256 `a17c2a54df93d525e90d960baf3c68638defb4f424e204ceead6ea1f89e9c7dd` |

Each selected original file has its download URL, byte size and SHA256 in
`third_party/kaykit/source/source-manifest.json`. Creator notices are
`third_party/kaykit/source/*/License.txt` and copied unchanged into the runtime credits.
The reviewed GitHub downloads additionally matched the API's Git blob SHA.
No paid or EXTRA/SOURCE-tier content is included. The public CC0 dedication is
https://creativecommons.org/publicdomain/zero/1.0/ .

## Reproduce offline

From the repository root:

```powershell
rtk python tools/import_kaykit.py --staging third_party/kaykit/source --output game
rtk python tools/tests/test_import_kaykit.py
```

`--output` is a project directory, so temporary destinations can be used without
changing the game. `--staging` can also accept the reviewed `.temp/online-assets`
layout for initial import. The script never downloads, edits the world definition,
places scene objects or changes player data. Source hashes are checked before any
derived output is emitted. Outputs and their hashes are recorded in
`vendor/kaykit/import-manifest.json`; engine-generated bake caches are excluded.

## Character adaptation

Traveller uses the original Rogue; Guide uses Rogue_Hooded. Six skinned body
pieces and the original cape become one body primitive, retaining the original
UVs, normals, skin weights and 41-joint skeleton. The cape is rigidly weighted to
its original parent joint. Original attached knives and crossbows are omitted.
The original RPG Tools axe/pickaxe/hammer and Adventurers sword are rigidly bound to
`handslot.r`; their source geometry is only transformed to the grip and scaled.

Each prefab retains `Model`, `ToolAxe`, `ToolPickaxe`, `ToolSword` at primitive
indices 0–3 and adds `ToolHammer` at index 4. All five have their own animator over
the same model/skeleton. The hammer source is taken unchanged from the pinned
RPG Tools Bits FREE archive, with individual hashes in the source manifest.
Only the selected tool should be visible. Materials explicitly use the original
1024x1024 RGBA palette atlases; they do not enable vertex colour. glTF buffer/image
URIs remain portable relative paths; prefab assets use `project://assets/...`.

| Canonical clip | Original clip | Original source |
| --- | --- | --- |
| Idle | Idle | Adventurers |
| Walk | Walking_A | Adventurers |
| Run | Running_A | Adventurers |
| Chop | Chopping | Character Animations 1.1 |
| Mine | Pickaxing | Character Animations 1.1 |
| Attack | 1H_Melee_Attack_Chop | Adventurers |
| Hit | Hit_A | Adventurers |
| Work | Working_A | Character Animations 1.1 |
| Hammer | Hammering | Character Animations 1.1 |
| Death | Death_A | Adventurers |

No hand-authored keyframes are substituted. Tool animation channels are mapped
by matching bone names; shared rest TRS agree within `3.58e-6` after quaternion
sign equivalence. Rotation keys are normalized. Root/hips lateral translations
are fixed to the clip's first key while retaining vertical bob, preventing the
animated mesh from adding movement to the authoritative entity position.

Traveller's source body is 2.187004867 units tall and prefab scale is 0.823043436.
Guide's source body is 2.251267019 units tall and scale is 0.799549758. Both are
1.8 metres tall in bind pose; a small vertical offset grounds their feet. These
scales replace the previous hand-built model's 0.01 conversion.

## Proposed placement, not applied

All current building collision plots remain unchanged. The following are bounded
starting transforms for root's visual placement pass. Use the imported bounds
from `import-manifest.json`, rotate the bounds centre into the requested facing,
then subtract it from the plot centre. Ground using `-minY * scale`. Door direction
still needs visual acceptance; do not change navigation to match a guessed door.

| Existing plot | Suggested model | Uniform scale | Rotation | Rotated footprint, metres |
| --- | --- | --- | --- | --- |
| Copper Kettle, centre (-12,-3), 6x6 | building_tavern_green | 3.7 | 90 degrees | 4.93 x 4.34 |
| Willow Cottage, centre (0,13), 6x6 | building_home_A_green | 5.4 | 180 degrees | 4.28 x 4.61 |
| Village Store, centre (12,-3), 6x6 | building_home_B_green | 4.3 | -90 degrees | 4.72 x 3.76 |

The selected green/neutral family also supplies blacksmith, market, well,
lumbermill, trees/stump, rocks, water plants, barrel, sack, lumber and wheelbarrow.
Runtime models use unique `KayKitTravellerAnimated.gltf` and
`KayKitGuideAnimated.gltf` filenames so generated animation/skeleton package keys
cannot collide with the retained historical handmade models. Prefab/root aliases
remain `TravellerAnimated` and `GuideAnimated`. Every derived material name is
namespaced by its runtime model stem, including environment models. Static geometry,
texture paths and UVs are preserved; only material names change in `environment/`.
Original sources are never renamed or rewritten. These assets use a colour
atlas rather than detailed normal/roughness maps; coherent lighting and atmosphere
must provide depth. Do not describe palette textures as photorealistic materials.
