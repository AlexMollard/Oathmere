# Willowmere classic-village layout

Pog Champ, this is the original procedural world-art contract for the classic
village overhaul. It uses broad olive/earth colours and faceted forms inspired by
early online RPG readability; it contains no copied RuneScape artwork.

## Canonical map

`game/assets/world/world.json` is the source of walking bounds, actor/resource
positions, building footprints/facing, water, paths, landmarks and scenery.
Coordinates are metres; +Z is north. Playable land is flat at y=0 inside an
80×80 m area, X/Z −40..40. Non-playable landscape continues to X/Z ±512 m.

| Use | Position / footprint |
|---|---|
| Arrival / spawn | (0.5, −9.5); southern road and short gate walls |
| Market green | roughly X −6..7, Z −5..6; well (−2.5, 0.5), open stall (4, 0.5) |
| Guide 101 | (2.5, 1.5) |
| Tavern 301 | X −15..−9, Z −6..0; door faces east toward the green |
| Store 303 | X 9..15, Z −6..0; door faces west toward the green |
| Cottage 302 | X −3..3, Z 10..16; door faces south along the cottage walk |
| Willow Mere 401 | X −25..−13, Z 10..22; connected bank-walk loop |
| Willows 1 / 2 / 3 | (−23.5, 9.5), (−18.5, 9.5), (−12.5, 17.5) |
| Copper 4 / 5 | (23.5, 14.5), (27.5, 18.5), in the northeast quarry |
| Slime 201 | (24.5, −16.5), in a separate southeast meadow |

Resource/NPC/enemy/building/item IDs, resource capacities, respawn times and item
definitions are retained. Saved-position repair and navigation belong to the
authoritative server; art generation never edits profiles or progress.

The JSON adds 22 `paths` records with `name`, `surface` (`earth` or `stone`),
`minX`, `minZ`, `maxX`, `maxZ`; six `landmarks` records carry `name`, `x`, `z`,
`radius`. Building `facing` is `north`, `east`, `south` or `west`. Existing
footprint fields retain their meanings. Real prop bodies have
`scenery.blocksMovement=true` and circle radius or rectangular bounds. Boundary
wall blocking rectangles are at least one metre thick for grid predictability.
Resource `collisionRadius` is 0.5 m. Small reeds/flowers and distant silhouettes
remain decorative. The server owns clearance expansion and route validation.

## Mesh and material contract

Opaque grass and two alpha-blended earth/stone overlays retain shared world-space
RGBA `COLOR_0`, continuous UVs, an opaque substrate and 12/24 mm layer separation.
Feathered overlays receive shadows but do not cast them. Grass tint variation is
lower frequency than the previous village. All current village and static
resource materials use explicit flat palette colours; the original grass, earth,
stone, timber and roof PNG bytes are retained but are not sampled by those
materials. Existing inventory PNGs remain unchanged. Roofs use fewer, broader
tile groups to avoid high-frequency colour repetition.

Buildings are authored in a local six-metre square and rotated by exact quarter
turns, including their doorways, labelled props and collision records. Stacked
foundation/plaster skins, non-coplanar timber ends and side-rail corner joins keep
the previous building z-fighting fixes. Analytical tests reject positive-area
overlap between differing materials and verify complete wall/rail coverage.

The far landscape is joined to the walking area, rather than presenting an
extruded square island. Its detailed grid extends to ±240 m, with a coarse apron
to ±512 m. Broad hills rise only outside the playable square. Forty forest
silhouettes beyond the walkable bounds and deliberate local groves frame the
settlement. No distant decorative silhouette is an interaction target.

The low-camera candidate capture exposed overlapping Gaussian hills forming an
opaque wall above the town. The hill field is now scaled to 32% of its original
elevation, including the rooted heights of the distant forest silhouettes.
Playable ground, scenery collision/IDs, local buildings/props and the daylight
palette/environment are unchanged. A regression casts three upper camera rays
from arrival focus (.5, .8, −9.5), yaw45 / pitch15 / distance18 / vertical FOV45
against the actual generated landscape and forest triangles to 1000 m. It failed
before the height fix; the centre-top ray and at least one adjacent ray are now
unobstructed. Root still verifies actual visible sky in the refreshed render.

WillowTree retains these explicit child names and indices:

| Child | Mesh index | Role |
|---|---:|---|
| `WillowTree wood` | 0 | Opaque trunk |
| `WillowTree woodlight` | 1 | Opaque branches |
| `WillowTree leaflight` | 2 | Canopy; explicit MeshRenderer |
| `WillowTree leaf` | 3 | Canopy; explicit MeshRenderer |
| `WillowTree leafdark` | 4 | Canopy; explicit MeshRenderer |

The client can hide named leaf children when they occlude the local traveller
without hiding the trunk. This generator does not edit the animated humans.

## Daylight atmosphere

The first scene entity remains `Oathmere Client` with script `OathmereClient`.
One reflected `SkyComponent` entity configures the existing portable sky path:
an authored blue gradient (`physical_sky=false`), with horizon (.55, .70, .81),
zenith (.18, .37, .65), cloud coverage .28 / speed .006, analytic height fog
density .003 / falloff .025 / max opacity .98 and blue daylight horizon colours.
The warm sun uses direction (−.45, .8, −.35), near-neutral colour (1, .98, .92)
and intensity 3.5. Ambient light is (.33, .35, .32), with a desaturated ground
hemisphere (.28, .34, .23) to avoid green colour cast. Volumetric fog is off.
There is no authored camera; the shared C# client owns it. Its SDK camera defaults
to a sky background and far clip 1000 m, sufficient for this background geometry.

The first candidate capture (`logs/oathmere/classic-overhaul/native-first.png`)
showed a dark olive cast and weak separation between grass, walls and paths.
The second art pass raises grass to a clearer green, walls to warm cream, roofs
to muted terracotta and stone to lighter neutral grey. Neutral fill is stronger,
the sun is brighter and nearby haze is one third as dense. This pass changes only
material colours and environment values: canonical world JSON and all three
Village/WillowTree/CopperRock geometry buffers remain byte-identical. Root owns
the fresh actual renderer captures; source tests do not verify final appearance.

After the rolling-hill fix exposed the sky, the physical-atmosphere candidate
still produced a dark slate horizon at this stylized daylight intensity. The
final scene uses the existing authored blue gradient instead, retaining the same
procedural clouds, haze and daylight. The gradient switch changes no geometry,
world data or material colours. The serialization regression requires gradient
mode; root verifies the actual final native/WebGPU sky appearance.

This uses the existing reflected fields in
`engine/AetherCore/src/app/scene/reflection/CoreComponents.reflect.cpp` and
`SkyComponent` in `src/engine/scene/LightComponents.hpp`. The gradient-sky,
cloud and fog bounded native/browser parity evidence is documented in
`engine/AetherCore/docs/architecture/webgpu-effect-parity.md`. This world does not
add an unsupported custom shader or a new renderer feature dependency.

## Generation and verification

Use `rtk proxy python tools/generate_art.py --world-only --check-deterministic` to
reconcile canonical scenery and regenerate Village/scene plus WillowTree and
CopperRock sources/prefabs. It does not write animated character assets/prefabs.
`--terrain-only` writes just Village.gltf/.bin and Willowmere.scene.toml, asserting
the generated scenery still agrees with canonical JSON. Full legacy generation
also writes the older static Traveller/Guide; use the scoped flag for world work.
Determinism compares source outputs and original PNGs, excluding baked caches and
the concurrently owned animated character outputs.

When staging a clean candidate, exclude ignored `*.mesh`, `*.mesh.json` and
generated `assets/models/materials/*.material` outputs as well as machine-local
`.aether` state. Copying old generated materials while dropping their ownership
receipts makes the baker correctly reject changed material bytes as a collision.
The present `game/assets/models/materials` folder contains no tracked assets or
authored TOML overrides; the glTF/scene/prefab sources define this world's new
materials. Root may clean those generated outputs in its isolated candidate,
without deleting the live game's source, caches or private data.

Source geometry budget:

| Geometry | Triangles |
|---|---:|
| Opaque playable grass | 50,048 |
| Earth overlay | 12,592 |
| Stone overlay | 1,315 |
| Far landscape surface | 7,488 |
| Entire Village, including props and silhouettes | 92,879 |

Village has 27 material primitives and a 12,345,648-byte source vertex buffer.
Tests enforce a 120,000-triangle ceiling. Existing seven root-level generated
models together contain 95,979 triangles and 54 primitives.

Eleven world/terrain tests pass. They exercise shared RGBA/UV boundaries, exact land
coverage and shoreline exclusion, feather alpha, rotated entrances, coplanar
building intersections, complete wall and side-rail joins, flat playable ground,
distant terrain extents and low-camera sky sightlines, connected destinations with collision metadata, portable
sky serialization, stable identities, bounded output writes, canopy visibility
contract and byte-identical regeneration. The art validator and whitespace checks
also pass. The four new world tests initially failed on the expected missing
layout/facing/landscape/sky behavior before implementation.

Local evidence is under `.temp/classic-world-generation.json`,
`.temp/classic-world-validation.json` and `.temp/classic-world-source-freeze.json`.
Root owns all baking, builds, candidate hosting, live native/WebGPU inspection,
camera/orbit screenshots and final profile-safe publication. These source tests
do not claim GPU appearance, runtime performance or final visual acceptance.
