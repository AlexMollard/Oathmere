# Castle Kit masonry sources

The four selected GLB files in `source/` are unmodified originals from
[Castle Kit 2.0 by Kenney](https://kenney.nl/assets/castle-kit), licensed
Creative Commons Zero. The original notice is `License.txt` and the exact
source hashes are in `provenance.json`.

The reviewed official archive is 2,232,589 bytes, SHA256
`921f3f73927bb23106cae34bc21d5ab4b033a9fc120475e96f714a406e3169df`.
Only the selected sources are retained; generation needs no network access.

`tools/world_landmarks.py` derives the Greywatch beacon and paired Warden wards.
It preserves nondegenerate source triangles and winding, bakes node transforms
and metric scale, and recomputes flat face normals. Two exact zero-area faces
in the original crown and pillar are omitted. No visible surface is removed.

The original colour-palette atlas is replaced with the game's existing CC0
Poly Haven `medieval_blocks_03` material. Dominant-face planar UV projection
repeats every two metres, matching the authored village masonry. The original
geometry remains identifiable; the material adaptation prevents a separate
bright castle palette from entering the frontier world.

Regenerate through `python tools/generate_art.py --world-only`. This maintains
the fixed examine identities, authoritative footprints, Atlas entries and
shared native/Web scene instances. Greywatch's solid foundation is sunk to
the lowest actual terrain corner without flattening the hill. It has no ground
door or implied house interior. Both Warden wards remain outside the clear
9.5-metre encounter area.
