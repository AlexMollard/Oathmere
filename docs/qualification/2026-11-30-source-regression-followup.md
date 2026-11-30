# Current-source regression reconciliation

The complete Python sweep retained in
`logs/recovery-arena-world-tests-stderr.log` ran157 tests and found four failures.
The server worker owns the real meadow interaction-bound gap and its world-only
correction. This report covers the other three stale expectations. No runtime
model, texture, PNG, scene, generator or world file changed in this slice.

## Density: keep the existing ceiling and count actual representations

The old test called2,950 globally enumerated min-distance-zero meshes
"simultaneously active". That count included663 explicitly invisible cut stumps.
It also ignored the actual exclusive three-band tree representation contract.

The updated test keeps the existing2,600 primitive ceiling. It verifies all663
trees have paired Trunk/Canopy roles in exactly0..32,32..64 and64..unbounded bands,
with identical positions/Euler/scales and min-inclusive/max-exclusive transitions.
These intervals match local engine `scene/Hierarchy.hpp::LodIncludesEntity`.
Thus the conservative visible dressing bound, even before frustum rejection, is
961 unbanded meshes +663 trees x2 roles =2,287. This is a scene-additions/dressing
budget, not a claim about complete engine-frame draw counts or GPU timing.

A separate local near-detail bound scans an eight-metre grid across the playable
map plus maximum camera offset. Enlarging32m by the grid half-diagonal encloses
every possible near disk, and ignoring height is conservative for3D distance.
The maximum is272 near-role primitives; even all961 unbanded meshes plus that
conservative local detail remain below the unchanged ceiling. No cap was raised.
Actual imported Quaternius model bounds are also included in the existing source
catalog check, rather than assuming every placement still uses a legacy KayKit name.

## Foliage: validate imported texture/alpha/tint semantics

The old no-albedo/constant-dark-green assertion preceded the approved imported
alpha foliage. The updated test still checks paired trunk/canopy geometry and
transforms, and retains trunk albedo/normal bindings. Across every imported LOD it
now verifies:

- Scene base color equals the actual source material factor; texture and normal
  paths resolve to the actual referenced glTF images.
- Only canopies select foliage; source alpha-mask/cutoff and double-sided flags,
  receive-shadows and roughness are retained.
- COLOR_0 is enabled when present, finite and range-checked after honoring the
  accessor's normalized unsigned8/16-bit semantics. Raw65535 is normalized white,
  not an invalid floating color. Original float colors retain their tiny creator
  white-roundoff tolerance; no runtime color was changed.
- Leaf PNG hashes match the curated derivation source manifest, retain transparent
  and opaque alpha, and preserve the actual visible palettes: pine(51,88,0),
  broadleaf(88,123,0), twisted-tree warm leaves(167,23,23).

This verifies the approved material contract; it is not new visual qualification
or a proposal to restyle the warm-leaf family as green.

## Icons: actual CPU reproduction before provenance refresh

The existing `tools/render_item_icons.py` renderer was run against current
canonical assets into `.temp/icon-provenance-reproduction-20261201/`, with the
existing offline Blender5.3.0 Cycles CPU and Pillow13 authoring environment. It
produced all four reviewed256px PNGs byte-identically. Renderer/tool identity,
all output hashes and all eleven preserved icons also matched the reviewed cache.
Only source glTF/bin hashes differed after the animation append/retarget work.

Actual command:

```text
rtk proxy py -3.13 -c "import sys,pathlib,runpy;sys.path.insert(0,str(pathlib.Path('.temp/art-preview-tools').resolve()));sys.path.insert(0,str(pathlib.Path('tools').resolve()));sys.argv=['tools/render_item_icons.py','--output','.temp/icon-provenance-reproduction-20261201'];runpy.run_path('tools/render_item_icons.py',run_name='__main__')"
```

CPU output is retained in
`logs/icon-provenance-reproduction-20261201.log`. This uses the authoring-only
preview environment, not the canonical avatar importer environment. No GPU or
application process was launched.

Only two fields in `tools/art/ui-item-icons/provenance.json` were updated from the
actual reproduced receipt:

| Source | Current SHA256 |
| --- | --- |
| OathmereAdultModular.bin | `74fa2fda477c0f18054b86f1bfe0463b24b709000fee16a8c48c3128659c5901` |
| OathmereAdultModular.gltf | `2a7bf5666d1c8d229f674f57b27f8752d02781eb3c7c5f0227072619899d680f` |

The complete reviewed provenance JSON now equals the newly derived receipt, and
every cache PNG still equals its canonical runtime PNG. No image was overwritten.

## Verification and frozen paths

```text
rtk proxy py -3.13 -m unittest tools.tests.test_world_density tools.tests.test_woodland_materials tools.tests.test_ui_item_icons
8 tests passed in22.272s
Density:961 unbanded +663 exclusive pairs =2287; local-near upper bound272
```

Existing Pillow getdata deprecation messages remain warnings, not failed checks.
Root owns the final complete sweep and matching runtime qualification. This work
did not run Git, hosts, publishing or GPU qualification.

| Changed file | SHA256 |
| --- | --- |
| tools/tests/test_world_density.py | `2e4775a959f27edf8e37026c73bb854a8a69db50115b36df3a47263b1a5d3759` |
| tools/tests/test_woodland_materials.py | `e501c6a95831ed4a85ab821713d26c263ba108bbac8d2a72e73074292d8350bc` |
| tools/art/ui-item-icons/provenance.json | `d4ec4f2284eb9d53dac01448c1f34b3c01a8c4404b0321f8910dea1c78f778ec` |

The unchanged icon renderer hash is
`1a75967cb1fb3297164a66d5c5e9ecdd8b0a86f295fb9a7e72035aad70bca790`.
