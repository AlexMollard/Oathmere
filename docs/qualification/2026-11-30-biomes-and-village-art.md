# Biomes and village art qualification

This is source and asset qualification. Joined Vulkan/WebGPU visual acceptance is
pending; the open older game package and hosted world have not been replaced.
No player saves were restored or modified.

The subsequent [lit woodland wind pass](2026-11-30-lit-woodland-wind.md) records
updated cooked wind weights and its own target-package evidence. The package
hashes below remain the earlier art-only baseline.

## Changes under qualification

- Shared climate guidance from latitude, absolute elevation, moisture, coast and
  rain shadow; authored local habitats and causal fantasy overlays. The current
  valley remains temperate. Wetland growth requires a real nearby water body and
  a reachable local water table.
- Actual terrain tint, grass density/dryness and woodland family selection consume
  that guidance. The rendered triangle lattice remains the only height authority.
- Original resource identities, routes, water, building footprints and collision
  dimensions remain fixed. Houses, door aprons and working stations retain level
  pads while the village gains shallow authored relief.
- Distinct inn, cottage and forge roof silhouettes preserve the existing removable
  roof hierarchy and continuous interiors.
- Four reviewed CC0 tree families, three distance levels and explicit cut stumps.
  Bark and leaf materials retain their textures, normal maps and vertex shading;
  only leaves enable foliage lighting. Server snapshots control depletion/regrowth.
- The earlier avatar grip correction is already on master as `da2ad97`. Tools use
  the actual curled palm; missing gathering finger channels inherit the authored
  idle grip. Existing nonfinger animation channels remain unchanged.

![Authored biome plan; source data rather than gameplay](../images/oathmere-biome-plan.png)

## Retained checks

Run commands from the Oathmere repository root. Canonical avatar reproduction uses
Python 3.13.3, numpy 2.3.5 and Pillow 12.3.0. Other Python math builds can change the
last floating-point bit in the exact reproduction manifest.

| Check | Evidence | Result |
| --- | --- | --- |
| Avatar importer, skin/contact/grip and exact reproduction | `logs/avatar-grip-current-python313.log` | 13 passed |
| Combined biome, surface, terrain, grass, relief, building, scale and import checks | `logs/world-art-combined-source-tests.log` | 81 passed |
| Tree picking, presentation, LOD bands and leaf-lighting roles | `logs/oathmere/2026-11-30/woodland-scene-review-green.log` | 15 passed |
| Authoritative stump/three-level lifecycle integration | `logs/world-art-harvest-lifecycle.log` | 53 checks passed |
| Actual game C# Release build | `logs/world-art-game-release.log` | Zero warnings/errors |
| Authoritative world and inventory tests against regenerated data | `logs/world-art-server-world-tests.log` | Both test executables passed |
| Texture inventory and source references | `logs/world-art-texture-audit.json` | Passed; 59 images, no missing references |
| Resource/prop identities and immutable world records against `da2ad97` | `logs/world-art-identity-audit.json` | Passed; 706 resources, 698 trees, 1,889 scenery records |
| First full generation, including biome metadata | `logs/world-art-canonical-generation.log` | Two runs byte-identical |
| Final leaf-material generation | `logs/world-art-final-generation.log` | Two runs byte-identical |
| Conservative tree reduction, topology and shading | `logs/nature-solid-source-tests.log` | 9 passed; eight derivatives byte-identical on rerun |
| Changed-model baking | `logs/world-art-final-bakes.log` | All 18 models baked |
| Final desktop/WebGPU asset packages | `logs/world-art-desktop-pack.log`, `logs/world-art-webgpu-pack.log` | Both passed |
| Actual binary package index/changed-asset closure | `logs/world-art-pack-audit.json` | All 27 required assets present in both targets |
| Final canonical scene reproduction | `logs/world-art-final-scene-reproduction.log` | Passed |

The asset-only packages are `.temp/world-art-packages/desktop.pak` (165,077,565
bytes, SHA-256 `773e130a203852d680abd31efec3ecd2ab27458928fd51213a9d2f1ab8f8afb9`)
and `webgpu.pak` (237,480,819 bytes, SHA-256
`156aacc7010856ffdb94a5f24c66790ae5c38804076b4acc310f94b2f7f8afa1`).
They are asset pipeline checks, not newly published executable/WASM builds.

Engine review also found native leaf half-Lambert lighting absent from the WebGPU
PBR path. The correction passes 31 engine shader-tooling tests, including actual
Slang-to-WGSL compilation and scalar equation checks. These asset packages do not
establish rendered lighting parity or include a new engine pin; the correction
is still local to the engine checkout.

The identity audit compares original resources, residents, guide, creatures,
spawn, water, paths, buildings, stations and authored dressing with the committed
baseline. Promoted tree picking bounds/names and intentional scenery ground Y may
change; IDs, XZ locations, collision footprints and resource timing do not.

## Remaining rendered acceptance

Join the same isolated authoritative world from Vulkan and WebGPU. Check the new
avatar grips while idle, gathering and fighting; the real orbit and indoor roof
handoff; hill grounding and station approaches; leaf lighting/cutout shadows;
tree distance transitions; and chop/deplete/regrow/rejoin with the real stumps.
Offline Blender previews and the source map above do not satisfy these checks.

Desktop input was stopped with Escape. No resumed desktop control is assumed in
this source pass. The damaged protected live save remains untouched.
