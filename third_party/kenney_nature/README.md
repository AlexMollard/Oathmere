# Kenney Nature Kit foliage

Source: https://kenney.nl/assets/nature-kit

Author: Kenney. License: CC0; the original license accompanies the source models.
Only `grass_leafs`, `plant_bushSmall` and `grass` are used. Their angular, opaque
geometry fits the existing low-poly world. Runtime materials use muted greens,
zero metallic and high roughness; original geometry is retained.

The original exporter attaches an unused wrapper to the active scene root. The
importer removes that unused parent link so the engine's glTF parser accepts the
scene. Active transforms, hierarchy and mesh/index bytes remain unchanged.

Downloaded archive: `kenney_nature-kit.zip`, 10,537,521 bytes.
SHA-256: `fa7974a0d342bfe63c38664ba9f8ec1a4aab8ea25f099bdc56870e33588c4d9d`.

Reproduce the checked-in runtime import from the repository root:

```powershell
python tools/import_kenney_nature.py --staging third_party/kenney_nature/source --output game
```

The importer checks source hashes and license before writing and records each
source/runtime hash in `game/assets/vendor/kenney_nature/import-manifest.json`.
