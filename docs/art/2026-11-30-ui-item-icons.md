# Reviewed Ranger inventory icons

> Superseded. `tools/item_icons.py` now sculpts and lights every item icon the same
> way, and the reviewed files and tools described below have been removed.

The four `ranger_*.png` item icons use the actual textured Quaternius Ranger
pieces from `game/assets/vendor/quaternius/OathmereAdultModular.gltf`. Their
CC0 notice is `game/assets/vendor/quaternius/licenses/outfits-License_Standard.txt`.
The body icon includes the original torso, belts and pauldron; no body skin,
new equipment, gameplay model or item definition is introduced.

`tools/render_item_icons.py` renders the pieces with Blender 5.3 Cycles on CPU,
one orthographic camera and three soft studio lights. It preserves their source
UVs, textures and geometry. Transparent 512px renders are filtered in premultiplied
alpha to 256px PNGs, leaving safe transparent margins. The reviewed derivatives
and hashes live in `tools/art/ui-item-icons/`; its provenance records exact model,
binary, texture, license and renderer-source identities.

Ordinary modular-character imports copy these reviewed files through
`tools/ui_item_icons.py`, validating hashes first. They need no Blender install
and do not rerender lighting nondeterministically. To propose replacement art,
render to an ignored staging folder, review it at 40px on the slate background,
then update the reviewed PNGs and provenance together.

Keep the offline Blender module directory scoped to the renderer command. Its
Pillow version can differ from the ordinary importer environment; do not inherit
that module path when regenerating the avatar's source textures. The source-only
import manifest excludes publisher-generated `.mesh`, `.skel`, `.animset` and
`.material` cache files without deleting or changing them.

Bread, copper bar, the three progression swords and the six existing painted
icons retain their prior bytes. Nine candidate renders were compared; the four
armor pieces improved clarity and volume, while the existing food and weapon
illustrations remained more readable. Those rejected experiments remain only in
ignored qualification scratch.
