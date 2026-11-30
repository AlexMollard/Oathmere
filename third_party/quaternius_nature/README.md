# Curated woodland sources

These four trees come from Quaternius' free **Stylized Nature MegaKit Standard**:
[creator page](https://quaternius.com/packs/stylizednaturemegakit.html),
[original download](https://quaternius.itch.io/stylized-nature-megakit).
The original CC0 notice is preserved in `source/License_Standard.txt`.

`source/glTF/` preserves the selected original glTF, buffers and texture bytes.
`derived/` contains two reduced geometry levels for each tree. The original
archive is deliberately excluded; its identity and every curated file's SHA-256
are recorded in `source-manifest.json`.

| Runtime family | Original | Use |
| --- | --- | --- |
| WoodlandTreeA | Pine_1 | Exposed pine and heath |
| WoodlandTreeB | Pine_5 | Second pine silhouette |
| WoodlandTreeC | CommonTree_2 | Temperate broadleaf woodland |
| WoodlandTreeD | TwistedTree_1 | The locally corrupted Warden clearing |

Rebuild reduced sources with `tools/derive_woodland_lods.py` using the optional
Blender Python module version recorded in the manifest. Each material surface is
simplified independently so the trunk cannot disappear when reducing the crown.
The checked derivation produced identical glTF and buffer bytes on two runs.

Import with `python tools/import_quaternius_nature.py`. This validates source and
license hashes before writing, separates trunk and canopy, preserves texture and
vertex-color semantics, and fits all three levels to the previous tree's metric
bounds. The runtime needs no Blender installation. Runtime provenance and bounds
are emitted alongside the imported models.
