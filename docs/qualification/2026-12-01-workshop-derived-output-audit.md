# Workshop published model provenance

The derived-output audit passes. The post-publish difference is explained by
valid model cooking, with no authored-input drift. This receipt does not claim
rendered acceptance.

The original 759-entry frozen snapshot remains unchanged at SHA256
`f437fdb55b8a3d26d54e5b17e968734e1cd980a4e968a568a853d7297fbef9d6`.
All 759 original canonical files still match that snapshot. Its inventory mixed
authored inputs with 329 model caches/materials. Using the existing
`aot-game-candidate.py` policy—exclude `.mesh`, `.animdb` and
`assets/models/materials/`—all 430 protected inputs match the staged candidate.
The other frozen entries comprise 327 unchanged derived files and exactly two
rebuilt caches. The publisher added exactly 20 derived files: four cutaway
caches, 15 materials and one generated texture-properties file.

## Verified cooking contract

The actual engine source in `tools/assetpack/BakeOutputs.cpp` fingerprints the
glTF, external buffers/images and optional authored material overrides using
XXH3. Its receipt signature is
`AE-MODEL-BAKE-2:10:4:1:4:1:2:default`; it also fingerprints every generated
output. `MeshHeaderDisk` version 4 contains geometry/counts/bounds rather than a
source hash, so inspecting the mesh header alone cannot establish provenance.

For each of the six changed/new models, the audit copied only the exact frozen
receipt inputs into a fresh scratch project, checked absent override candidates,
and invoked the current CPU-only `AssetPacker bake <model> <project-root>`.
Fresh input/output content receipts match the published receipts, disregarding
only the output ownership bit that legitimately differs for a fresh directory.
All 33 generated outputs—six meshes and 27 materials—byte-match the staged files.
A second explicit bake reproduces all bytes. The 15 newly added materials are
included in this comparison.

The additional
`assets/vendor/quaternius_nature/textures/properties.toml` was independently
reproduced with `AssetPacker import-materials` from the frozen texture inputs.
Its SHA256 is
`b28f4f27de25f05f07c46c6e1b5f289930d5b71b0546dc3725e478cc92e79648`.
It is generated output, not an unrecorded authored override.

## Cooked meshes

Paths below are relative to `game/assets/models`.

| Mesh | Published/fresh SHA256 |
| --- | --- |
| VillageFurnace.mesh | `c92fcb6d9170b29d1bcaa857522cb7b3509fe8cd570baa5531a2bd58fb220ed7` |
| WillowmereHouse303Structure.mesh | `38e2c307a5a059f38df20c155b0f21b20ede481d15d188f3fdae96f6976848bf` |
| WillowmereHouse303Cutaway_West.mesh | `c66dfb4da2147f489fd28ed7e6ec3a27ffa0bdce547b226544765640e52453e7` |
| WillowmereHouse303Cutaway_East.mesh | `8fd239d0a2e7f984393892acce54d2aff70bccfc40282fbc75c3fd6e5e235c6b` |
| WillowmereHouse303Cutaway_North.mesh | `865d98043387bb3ea07a0ca1922dfedb801a843752e40a249483175645cb8580` |
| WillowmereHouse303Cutaway_South.mesh | `4e6127149dd53f3e52b5edb2a13abeca79e9891add0a09703b337b568ef2b0cb` |

The frozen furnace cache was `11539f46…9152`; the frozen Structure cache was
`e9163a9e…e691`. Those two stale generated files remain untouched in canonical;
only the staged publisher outputs contain the source-correct replacements.

## Package closure

The audit validates the actual v2 PAK index bounds and independently decompresses
the 33 relevant native and Web entries using the installed local zstd decoder.
Every decoded payload byte-matches the fresh cook, and its XXH3 index value
matches the fresh content receipt. The decoder/library, AssetPacker executable
and inspected contract-source hashes are recorded in the JSON receipt.

- Native `data/project.pak`: SHA256
  `84eea72ec51228f2bce4d5f72b32e0e6767e50fd2ffc6003813af6855e41b982`.
- Web `game.pak`: SHA256
  `8d44722908153a33506d65b8e8d20eb5e9d348952dd36faa982743772fd1a862`.
- Complete published-directory hash inventories contain 215 native and 49 Web
  files. All 47 entries listed by the Web manifest match size and SHA256; the
  gameplay-input hashes match the frozen scripts. Its cooked mesh list includes
  all six models.
- The Web ZIP contains exactly the 48 non-ZIP published files, each byte-matching
  the corresponding directory file. ZIP SHA256:
  `095b4bb3553e3a1cb8d7c2918cfcb34dccd60b83fabd2924e6c734d60afe73a4`.

Machine-readable evidence is
`logs/workshop-derived-output-audit-20261201.json`, SHA256
`a2e23c0c21d10bf307ff360949825bbd16710d9bc008d7ed548bc34f34635142`.
It includes per-model frozen glTF/buffer/image SHA256 values, absent overrides,
all generated material hashes, commands and full package inventories. The
ignored implementation is `.temp/audit-workshop-derived.py`; final scratch
cooks are under `.temp/workshop-independent-cook-audit-final-20261201/`.

No canonical files, staged inputs or frozen manifests were changed. No app, GPU,
host, candidate replacement or cache promotion was needed. The original frozen
inventory should remain historical evidence; the strict protected-input check
and this explicit derived-output receipt supply the post-publish interpretation.
