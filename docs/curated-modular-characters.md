# Curated adult modular characters

The adult avatar uses Quaternius Regular Peasant/Ranger outfit geometry, an
extracted overlapping Base head/collar, independent eyes/brows/hair/beard, and
the existing KayKit tools. Original creator files are unchanged under
`third_party/quaternius/source`, outside the packable `game/assets` tree.

## Reviewed downloads and license

All four anonymous Standard downloads contain an inspected CC0 notice. No paid
Source/Pro files were downloaded. The public descriptions cover entire product
families: the actual free content is narrower.

| Official product | Free upload | Actual selected content |
| --- | --- | --- |
| https://quaternius.itch.io/universal-base-characters | 15861669 | Superhero male/female, six hair/beard styles and brows |
| https://quaternius.itch.io/modular-character-outfits-fantasy | 16289385 | Regular adult Peasant/Ranger male/female; two colorways each |
| https://quaternius.itch.io/universal-animation-library | 17958403 | Standard non-root-motion animation library |
| https://quaternius.itch.io/universal-animation-library-2 | 17958478 | Standard non-root-motion library; no clip is used now |

The full source identities, archive SHA256s, per-file SHA256s and sizes are in
`third_party/quaternius/source/source-manifest.json`. Original license notices
are copied into `game/assets/vendor/quaternius/licenses/`, including the existing
KayKit notices for the retained tools and skill clips. The existing KayKit source
manifest is verified before those sources are read.

## Offline reproduction

Python 3.11+, numpy and Pillow can run the importer. The checked-in outputs and
byte-for-byte reproduction test use Python 3.13.3, numpy 2.3.5 and Pillow 12.3.0;
other Python math builds can
produce different final floating-point rounding in the manifest. From the
repository root on Windows:

```powershell
rtk proxy py -3.13 tools/import_modular_characters.py
rtk proxy py -3.13 -m unittest tools.tests.test_import_modular_characters
```

The importer never accesses the network. `--staging` accepts the curated source
directory, or the ignored reviewed `.temp/modular-assets` download layout during
initial curation. `--output` accepts a project directory containing `assets/`.
Source hashes are checked before rendering. Two stale normal-map URI spellings
in the original base glTFs are resolved to their supplied corresponding files
without rewriting the originals.

## Rig and mesh adaptation

### Articulated hand grips

The tools use the Quaternius palm's actual curled-finger landmarks rather than
the KayKit mitten rig's wrist-to-slot transform. The shaft crosses the grip with
its head toward the index/thumb side. Missing finger channels in the KayKit Mine,
Work and Hammer clips inherit the authored UAL Idle grasp; existing finger
animation in the other clips is preserved.

![Offline source-pose comparison of old floating/open-hand tools above and corrected palm grips below](images/oathmere-grip-source-proof.png)

*Textured CPU source-pose preview, not an in-game screenshot. The canonical
importer and assets were regenerated together. Twenty importer tests pass,
including rigid tool contact through four tools, eight clips and four phases,
authored-finger preservation and exact offline reproduction. Actual Vulkan/WebGPU
qualification of this revision remains pending with the combined art pass.*

### Two-handed mining

The adult Mine clip now bakes a two-hand constraint into its six arm rotation
channels. The KayKit source keeps both mittens on the pickaxe, but directly
retargeting its chibi arm rotations left the adult support palm up to 10.58cm
off the shaft. The existing primary palm placement and sparse finger fallback
remain intact.

The support palm sits above the primary grip on the bare wooden haft. Separation
comes from actual male/female hand, glove and bracer surfaces across both outfits,
including clearance; finger landmark centers alone allowed the hands to overlap.
Both grips remain between the source model's actual butt and head. A closest
common reachable frame moves the primary grip at most 1.89cm, preserving its
authored orientation. Two-bone arm solutions retain bone lengths, authored elbow
poles and the closest wrist roll. Impossible or missing geometry fails explicitly.

Only Mine's six arm rotation samplers change, sampled at 120Hz with ordinary
LINEAR quaternion interpolation. The nine other clips, torso/finger channels,
all 52 mesh parts, source files, textures, licenses and four reviewed item icons
remain unchanged. No runtime IK layer or extra per-frame solver is added.

Quarter-key FK verification over 1,793 phases measures at most 1.18mm offhand
center error and 0.077 degrees of shaft-axis error. Both body types and all outfit
hand/glove surfaces have a separating plane at dense phases and between keys.
The loop endpoints coincide; the original clip's velocity cusp is retained.
Offline CPU before/after evidence is under
`logs/character-presentation-audit-20261130/`, separate from real renderer captures.

### Unarmed combat

`UnarmedAttack` appends the existing CC0 UAL1 `Punch_Cross` as clip 10, after the
ten established clips. It retains the source's authored fingers and anatomical
right-handed punch, with a one-second authored duration and locked planar root.
The current rig's right middle-knuckle forward maximum is at about 0.260 seconds.
Gameplay chooses and clocks this separately from the armed `Attack`; no held tool
belongs in the unarmed pose. The importer appends its channels after the complete
existing payload, preserving all previous clips, the qualified Mine constraint,
and all mesh/skin/material/texture data exactly.

`OathmereAdultModular.gltf` owns one canonical 65-joint Regular male Peasant rig.
Every part is rebound into that rig using weighted target bind transforms times
inverse source bind transforms; normals use the corresponding inverse transpose.
Existing UVs and four-influence skinning are retained. Where an export has a
second influence set, the strongest four are normalized for the engine vertex
format. Common bone names alone are not used as evidence of compatible rest pose.

The prefab scale brings the male head-to-boot bind height to exactly 1.75m. Both
body types use this common rig, retaining their different source geometry. The
head includes an overlapping collar below the shirt neckline; it is not the
strict head-only extraction which would leave an 18mm gap. Full superhero torsos
are not included.

Female Peasant arms have a single original material combining skin and garment.
The adapter splits the exposed forearm/hand triangles beyond the reviewed
three-quarter sleeve hem, transfers the nearest original female base UVs onto
those vertices and exposes a separate skin material. Connected-surface analysis
keeps the separate cuff buckles and straps in the garment material. Garment
triangles retain their original UVs and texture, so skin tint does not recolor
sleeves or fittings. The split is 4,196 skin and 2,652 garment triangles. This is a reviewed geometric
adaptation, not a generic whole-material color filter.

Textures are bounded to 512px. Skin/hair albedo is normalized to neutral luminance
while retaining source detail so independent material tint can apply four skin
and four hair choices. Clothing uses the two supplied source colorway textures.
Normal and occlusion maps remain in the runtime glTF materials. Appearance defaults
and exact palette/colorway paths are recorded in the runtime manifest.

## Runtime part contract

`game/assets/vendor/quaternius/import-manifest.json` is authoritative for each
part's unique name, primitive index, bodyType, slot, outfit, hair choice, colorRole,
albedo and default visibility. All children use the same model/skeleton and
independent animators. The adapter must apply visibility before rendering the
first actor frame; the prefab contains both bodies and all armor choices.

Legacy indices remain `Model=0` (male head), `ToolAxe=1`, `ToolPickaxe=2`,
`ToolSword=3`, `ToolHammer=4`. Female head is `FemaleHead`; eyes/brows are separate.
For each body prefix `Male`/`Female`, Peasant `Body`, `Arms`, `ArmsSkin` form the
body slot, while `Legs` and `Feet` fill their slots. Ranger adds `ArmsBracer`,
`BodyBelt1`, `BodyBelt2`, and `AccPauldron` (female plural `AccPauldrons`) to body.
Ranger head is `HeadHood`; boots are male `FeetBoots` and female `Feet`.
Each of these names includes its outfit prefix, e.g. `MaleRangerBody`.

`MaleHair1..5`/`FemaleHair1..5` are Buzzed, Parted, Buns, Long and Cropped
(the supplied BuzzedFemale variant rebound to the common rig). Hair0 is bald.
Beard uses `MaleBeard`/`FemaleBeard`, independently toggled. Hood hides scalp hair;
brows and beard can remain visible. Head/eyes and the selected Peasant/Ranger parts
are body-specific; never show both body types simultaneously. Root's appearance
adapter chooses the part sets and the manifest's skin/hair/clothing controls.

Tools are rigidly skinned to `hand_r`, using the Quaternius palm grip described
above and retaining the reviewed tool geometry/scales. No fictitious `handslot.r`
is added to the Quaternius rig.

## Motion sources

| Canonical clip | Original motion | Source |
| --- | --- | --- |
| Idle | Idle_Loop | UAL1 |
| Walk | Walk_Loop | UAL1 |
| Run | Jog_Fwd_Loop | UAL1 |
| Chop, Mine, Hammer, Fish | Original | `tools/work_motion.py` |
| Attack | Sword_Attack | UAL1 |
| Hit | Hit_Chest | UAL1 |
| Work | Working_A | KayKit Character Animations |
| Death | Death01 | UAL1 |

The four work swings are our own. Each is an arc for the tool, and the arms, torso
and planted legs are solved to it, so both hands stay on the haft and the cutting
edge leads the strike. Tools sit in the palm with the edge facing away from the elbow.

The rest are distinct source motions. The adapter samples at approximately 30Hz,
transfers anatomical world-space rotational deltas from each source rest pose,
recovers canonical local rotations, retains canonical bone lengths and transfers
scaled vertical root/pelvis displacement. Root/pelvis lateral translation is
locked. The sparse KayKit rig maps hips/spine/chest/head, arms/wrists and legs/feet
onto their anatomical target joints. Unmapped target spine/finger joints inherit
their canonical parent motion/rest orientation.

## Artifact budget and checks

The runtime contains 52 selectable primitives and about 12.4MB of model, animation,
512px textures, licenses and four icons. All variants are in the model package;
only the selected visible parts should render. Peasant source outfits are about
13k triangles, Ranger about 27k before head/hair. Ranger boots are the largest
single part at 9,172 triangles. Curated originals occupy about 153MB outside assets.

The four 64px RGBA armor icons under `game/assets/ui/items/ranger_*.png` are CPU
orthographic triangle renders of the real textured armor parts. No placeholder
symbols or hand-drawn replacement armor is used.

Tests check source corruption rejection, synthetic rest-aware binding/rotation,
actual inverse-bind identity, measured male height and collar overlap, actual FK
skin bounds, planar key locking, ten distinct hand trajectories, output hashes,
and byte-identical offline reproduction. They do not replace live Vulkan/WebGPU
seam, foot contact, hair/hood fit, two-hand tool grip and pacing qualification.
