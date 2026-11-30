# Oathmere texture audit and frontier palette

The material direction is a wet frontier: pine and olive greenery, umber earth and
timber, weathered cool stone, smoked roofs and warm brass. Broad shapes remain
readable from the orbit camera. Texture detail supports those shapes.

## Complete inventory

`tools/audit_textures.py` inventories every canonical PNG/JPG, its dimensions,
colour/data role, references, SHA256 and encoded/decoded byte estimates. It scans
glTF material roles, scene/prefab materials, item icons, avatar manifests and
static UI texture references. A reference is not proof of runtime residency.

| Family | Images | Theme treatment |
| --- | ---: | --- |
| Poly Haven world surfaces | 7 | Shared material tints and metre-based repeats; grass and roof join the existing weathering set |
| KayKit environment atlas | 1 | Pine foliage and umber worksite-prop material tints; original atlas and UVs preserved |
| Quaternius character maps | 22 | Preserve skin/hair neutral maps, clothing colourways and nine normal maps; existing muted clothing tint retains customisation |
| KayKit reference character atlases | 4 | Retain original licensed reference assets and their established palette |
| Item icons | 15 | Preserve transparent silhouettes, warm bronze/food and distinct steel/warden progression colours |
| Legacy stone/timber reference surfaces | 2 | Retain because reference models still use them |
| Atlas routes | 1 | Retain authored route colours, clipping and map semantics |

The final inventory has 52 images and no missing or escaping static image
references. Three unreferenced legacy grass/earth/roof bitmaps were removed.
The final JSON inventory is `texture-inventory.json` beside this document.

The images occupy 18,497,989 encoded bytes. Uncompressed RGBA8 estimates are
125,439,760 bytes for level zero and 167,228,836 bytes including a full mip chain.
These are audit estimates, not measured GPU allocations or renderer residency.
Item source icons retain their existing mixed resolutions; this pass preserves
their authored silhouettes rather than recolouring normal/data maps or icons.

## Material changes

- Grass now has broad painterly green surface variation with an unchanged smooth
  vertex-colour field. The first photographic grass candidate looked too brown
  and speckled in-game and was replaced after visual review.
- Grass and distant land share a four-metre repeat; paving/earth and roofs repeat
  at two metres, timber at 1.8 metres and plaster at 1.5 metres. World-space UVs
  avoid stretching detail with building scale.
- Roof diffuse is an untouched licensed Poly Haven original with a cool smoked
  tint. Stone/plaster and timber get coordinated cool/warm tints. Copper receives
  a warmer identifying colour while retaining the same geometry and interaction.
- Foliage and imported work props receive separate shared palette tints. Their
  atlas cells, source geometry and collision remain unchanged.
- UI windows retain subdued plaster grain; buttons use quiet solid material
  surfaces so labels and focus/pressed states dominate.
- Sky and water remain procedural/vertex-coloured materials rather than image
  textures. This pass preserves their cool atmosphere and readable shore edges.

All original source JPGs, API responses and the CC0 licence remain under
`third_party/polyhaven/`. The grass derivative is hash-pinned with its exact edit
prompt and source in `third_party/polyhaven/derived/README.md`. It was edited with
the built-in imagegen tool; the normal maps were not edited. The importer copies
the reviewed derivative deterministically and requires no generation service.

## Reproduction

```powershell
python tools/import_world_textures.py
python tools/generate_art.py --check-deterministic
python tools/audit_textures.py --output docs/art/texture-inventory.json
python tools/build.py test --server-build out/server-win
```

Qualification evidence and final package identity are recorded in
`../qualification/2026-11-29-texture-theme.md`.

## November 30 landmark texture closure

Greywatch's unroofed watch-beacon and the two Warden ward pillars reuse the
existing weathered masonry texture and established stone tints. Their geometry
comes from four hash-pinned CC0 Kenney Castle Kit 2.0 sources; the original
notices and derivative explanation are in `third_party/kenney_castle/` and
the shipped `assets/vendor/kenney_castle/` credits and import manifest.

The castle palette atlas is deliberately not imported. Source UVs are replaced
by two-metre planar projection, so masonry keeps the village's physical texel
scale. No new bitmap or normal map is added, and character customization maps,
terrain texture sources and the warm/cool lighting balance are unchanged.
The texture inventory is regenerated after landmark generation; this is a
static reference/provenance closure, with runtime visual review recorded in
the current gameplay qualification evidence.
