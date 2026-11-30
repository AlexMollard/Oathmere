# Warden arena wall relocation: source qualification

Status: source generation, geometry/collision isolation and local asset validation
passed. Actual Vulkan/WebGPU sightline acceptance belongs to root's new candidate
and remains pending in this report. The earlier mechanics candidate1305 is
immutable and was not regenerated or modified.

## Confirmed problem and accepted correction

The diagonal gray masonry in
`logs/combat-warden-webgpu-dpr2/webgpu-warden-{windup,dodged-impact,recovery-contact,defeated}.jpg`
is Village Boundary wall5035, not part of the Mire Warden. Actual Village POSITION
buffers identify its X29..34/Zapproximately-25 slab. At default yaw225 it chiefly
forms a similar-colored backdrop behind the Warden, merging its silhouette.
**Foreground depth occlusion was not proven.** Warning ring/text and the mechanical
fight remain distinguishable from this body-readability limitation.

The final authored BOUNDARY_WALLS segment in `tools/village_relief.py` now runs
from(29,-31) to(34,-31), retaining its position in the list and existing ID5035.
The old flattened footing remains in the existing RIGID_FOUNDATIONS primitive:
X27.95..35.05/Z-26.05..-23.95. It preserves the old1.05m masonry apron without
raising nearby authored shoulders by approximately3.2cm.

New blocking bounds are X28.5..34.5/Z-31.5..-30.5. The Warden remains at31.5,-26.5,
four metres from the new collision rectangle. The recorded dodge endpoint remains
2.75m clear, and the recorded windup centre4.63m clear. Navigation bounds remain
X/Z±120; the old isolated interior wall already had open ends. This relocation
does not create an outside-world exit or move an actor, resource, building or quest.

## Bounded generation and exact change evidence

The existing generator was run twice with ASSETS/SCENES redirected to ignored
scratch, seeded with canonical vendor dependencies. The full266-file inventory
was byte-identical between runs. Initial empty scratch omitted vendor-dependent
scene decoration; that preflight was rejected and retained separately. No scene
from that incomplete input set was promoted.

Only four generated files differ and were promoted:

| File | Final SHA256 |
| --- | --- |
| game/assets/models/Village.gltf | `050bdc57307c0760ad4220ac81218684df17d21143446ccf198fcaa4e3bec4ed` |
| game/assets/models/Village.bin | `4019e05126fe113a2c29fb57544b810f8ad458d205d40a3042b6dcd7d1117cfe` |
| game/assets/models/GrassExclusions.bin | `792a0eb56bc0f23fe743f36cf37054a675d70ae34f981549ab48297838db8aa7` |
| game/assets/world/world.json | `352d804c014792c54eb307aad988a95c86d8d4dfe6daf125a6c86f27a6fdc14c` |

- Exactly1,188 Village wall vertex rows translate by(0,0,-6). Normals/colors and
  mesh layout/materials remain unchanged; world-space UVs follow the translation.
  The other548,481 Village vertex rows are byte-identical.
- GrassExclusions.bin changes exactly six vertex rows for this wall's clearance
  quad: X28.2..34.8/Z-25.8..-24.2 becomes Z-31.8..-30.2. Their world-UV V changes
  by-1.5 at the existing four-metre texture scale. All other bytes, including
  indices, remain identical. GrassExclusions.gltf is unchanged.
- World JSON changes only record5035's z/minZ/maxZ. All other1888 scenery records,
  every ID, actor position, resource/quest field and complete serialized terrain
  payload compare equal. Scene, prefabs, icons, textures and unrelated generated
  model outputs remain byte-identical.
- All751 source hashes in immutable candidate1305 still matched its recorded
  manifest after promotion. Root subsequently staged a separate candidate1428.

Machine receipts: `logs/warden-wall-regeneration.json` and
`logs/warden-wall-validation.json`. Scratch and exact local helper remain at
`.temp/warden-wall-regeneration-seeded-20261201/` and
`.temp/regenerate_warden_wall.py`. Actual commands were:

```text
rtk proxy py -3.13 .temp/regenerate_warden_wall.py
rtk proxy py -3.13 .temp/regenerate_warden_wall.py --audit
rtk proxy py -3.13 .temp/regenerate_warden_wall.py --promote
```

The helper wraps the existing `generate_world()` contract, compares deterministic
outputs and the exact allowed world/geometry differences, and refuses promotion
if canonical inputs changed since preflight. It adds no runtime or permanent CLI.

Generation input hashes are retained in the receipt. Village relief:
`e2d2d0839337e7d13034c6df07563b68f8e9bc94c2bba142de97a97c140fa215`;
ground grass: `a5f1669849f9b7586364fb7799bdf56553d5c326ad29c181f76f626e37918b88`;
presentation scene: `865cc989d79743e285ff76659916bd036520e83198fecca3eb98a4d757ae9ed0`.
The generator hash recorded at generation is
`ca9861431432ff7d53ce7dac8b4d56ef47bfb52356c097ff6296eab9f9b3accd`.
Only validator routines changed afterward; generated assets stayed frozen.

## Required validator repair

The old local validator rejected existing shipped Warden/Sigil and imported LOD
layouts before it could qualify this asset pass. Root authorized bounded repairs
without regenerating or renaming those assets:

- Float MAT4 inverse binds, ushort VEC4 JOINTS, float SCALAR animation times and
  ushort SCALAR triangle indices use their actual component widths. Bounds check
  the complete strided element span. Min/max dimensions match the accessor shape;
  finite checks cover all components, and explicit primitive indices retain their
  POSITION-count limit. Unit normals are identified by the actual NORMAL semantic.
- UV-less untextured Sigil geometry is accepted; textured materials still require
  UVs, and present UV counts/types remain checked.
- Original Mesh-generator outputs retain model-prefixed material names. Imported/
  custom outputs retain meaningful names; global material collision rejection stays.
- Omitted sampler wrapS/wrapT use REPEAT10497. Explicit nonrepeat modes remain
  rejected by the authored tiling policy.

Contracts were checked against local AetherCore cgltf.h:
`cgltf_num_components`, `cgltf_component_size`, `cgltf_calc_size`, accessor span
validation and sampler REPEAT initialization at lines4495-4496. MeshProcessor uses
16-float inverse bind reads, unsigned joint reads, float scalar animation times
and optional UV reads. No engine/importer/runtime source was edited.

Final validator source hash:
`02396e4a2f267b3b644e7dda314857da89bc20dc852580938df6ba8ecbd755f7`.
Accessor regression hash:
`66cc93b93fb156dc35cef4ed9aebb33610a4b330b3617b6b3ec0497d1bd6f70a`.

## Verification

RED preceded the relocation: authored wall position, canonical collision and
actual masonry projection checks failed at the old location. Six arena checks now
pass, covering full unrelated scenery identity, terrain preservation, actual
exported slab removal/replacement and projection clearance against the actual
Warden POSITION extents at recorded default-orbit approach/dodge foci.

Each missing validator capability had a real-asset RED regression before its
repair. Positive cases use shipped Warden matrices/joints/animation accessors,
Sigil indices/untextured material and imported LOD names/sampler. Negative cases
reject truncated views, negative offsets, undersized strides, nonfinite matrices,
wrong scalar-bound shapes, index65535 outside the POSITION range, missing required
UVs, mismatched UV counts, original material prefix loss, blank/duplicate names
and explicit clamp/mirrored-repeat modes.

```text
rtk proxy py -3.13 -m unittest tools.tests.test_art_accessor_validation tools.tests.test_warden_arena
13 tests passed in0.502s

rtk proxy py -3.13 tools/generate_art.py --validate --report logs/warden-wall-validation.json
41 models,25 prefabs,228 material primitives,463599 triangles: passed
```

The broader terrain/world/shore run initially passed22/23 tests and exposed an old
flat-world assertion, despite the relocation's unchanged serialized terrain.
Root authorized replacing it with independent z-major serialized lattice lookup
for every playable grass vertex and a nonzero interior-relief check. Distant
landscape extent/height and geometry budget checks remain. Its1e-5m tolerance
covers float32 export rounding of metre-scale heights. The corrected target test
passed in9.436s; the other22 checks had already passed. Root owns the final complete
local-entrypoint rerun and actual renderer review. No GPU app, host, Git mutation
or publication was run by this worker.
