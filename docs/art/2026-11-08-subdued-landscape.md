# Willowmere subdued landscape

The landscape now uses deeper natural greens, warmer brown lanes, muted stone and
plaster, and cool teal water. Broad analytic color fields add soil variation and
darken the damp willow bank without creating noisy repeating patterns. Buildings,
terracotta roofs, quarry stone and the lake retain distinct color families.

The lighting is soft afternoon daylight: sun intensity 2.15 (previously 3.5),
cool ambient RGB [0.24, 0.27, 0.26] (previously [0.33, 0.35, 0.32]) and a restrained
gray-blue horizon. Sky and environment ambient colors agree. Cloud coverage is
0.42 and distant fog density is 0.0025. Project exposure remains fixed at 0.55,
automatic exposure stays off and bloom stays zero. Shadows keep enough ambient
fill for paths and resource silhouettes to remain visible.

Water uses standard glTF COLOR_0 tint on its existing surface triangles, with the
matching scene material flag. The well shares this vertex layout. No shader or
engine changes are required; no additional reflection or postprocess is involved.

## Regeneration

`python tools/generate_art.py --terrain-only --check-deterministic` writes only
Village.gltf/.bin and Willowmere.scene.toml. `static_world_prefabs()` additionally
regenerates WillowTree and CopperRock models and prefabs with the same palette.
The existing full generator continues to include adventure/progression art.

For this visual revision only the landscape and static resource exports were
regenerated. Adventure models/icons, characters, animation clips, gameplay scripts
and world.json were preserved.

## Verification

All 20 tests under tools/tests pass. Three new terrain checks cover bounded palette
luminance and landmark contrast, nonuniform continuous lane colors and darker wet
banks, and colored water with balanced scene lighting. Existing terrain tests
continue to check exact land coverage, water exclusion, continuous color/UV
samples, feathered overlays, building face overlap and deterministic generation.

The shared art validator passes 12 models, 13 prefabs, 89 material primitives and
99,921 total triangles. Two successive terrain generations are byte-identical;
static resource exports also regenerate deterministically.

Before/after Village positions, normals and UV bytes have the same SHA-256:
`10be8d9c1866c34e50f325bbec2f7a496941fd05ead365799d1b11bd8450e4ec`.
All 92,879 Village triangles retain their original geometry and grouping. World
JSON bytes are unchanged, preserving navigation/collision, paths, landmarks,
resource positions and capacities, willow/water proximity and quest topology.

Native Vulkan and hardware WebGPU appearance must be qualified from screenshots
of the delivered candidate by the integrating task. Source palette and geometry
tests establish content contracts; they do not substitute for runtime rendering.
