# Willowmere metric scale and room contract

One world unit is one metre. Runtime adult avatars are approximately 1.75m tall.
These measurements describe the authored geometry after the grounded-world pass;
they are not a substitute for native Vulkan and hardware WebGPU qualification.

| Family | Physical dimensions / policy | Decision |
|---|---|---|
| Houses 301/302/303 | Original 6x6m plots; .24m perimeter walls; 5.52x5.52m inner floor | Hollow rooms on the same map |
| Doorways | 1.4m clear width, 2.1m clear height | Door leaf folded against outside wall; clear passage |
| Wall height | Inn2.55m, cottage2.45m, forge2.60m | Roof and gables hide independently |
| Roofs | About6.5x6.6m including eaves; 1.47m tall | Overhang is overhead, outside the wall collision |
| Chairs / stool | .45x.45m chairs; seat .47m; stool .4x.4m | Normal adult seating |
| Inn table | 1.0x.8m; top .76m | Two chairs; clear central circulation |
| Cottage bed | 1.1x2.0m; mattress .57m; head/foot .85m | Adult bed, not a miniature prop |
| Cupboard | .9x.6m; 1.78m high | Fits below cottage wall top |
| Writing table | .8x.7m; top .76m | Stool beside it |
| Forge tool table | 1.4x.7m; top .76m | Clear of doorway and work stations |
| Forge lumber rack | 1.2x.5m; 1.7m high | Against north room wall |
| Bakery counter | 2.0m wide, 1.175m including projecting sign; counter .95m, shelf1.8m | Indoor counter replaces outdoor canopy |
| Furnace | 1.825x1.19m including side stock; 1.60m tall | Shortened flue, preserved open hearth |
| Anvil and bench | 2.265x.75m; anvil face .96m; bench .885m | Hammer reaches1.248m; this is not anvil working height |
| Contract board | 1.56x.555m; 1.88m tall | Human reading height |
| Trail signs | .85m board width; roughly1.4m tall | Keep; neither building nor giant billboard |
| Door lanterns | .25m wide frame; glass .18x.25m at1.85m | Physical warm sources; points align to rotated houses |
| Barrels | .71m diameter, .79m high | Restored at existing legacy IDs/coordinates |
| Crates | .65m or .72m boxes, with thin trim | Keep human handling scale |
| Dry stone walls | .85m high, about1m wide low rubble base | Base explains existing1m navigation footprint |
| Well | 2.4m roof span, 2.8m high, rim about .76m | Keep as an adult-scale landmark |
| Market stall | 2m counter width, canopy2.35m, counter .78m | Keep exterior stall dimensions |
| Ore resources | .923x.764m, .85m high; maximum ground radius .496m | Reduced to match authoritative .5m obstacle |
| Quarry boulders | About2–3.4m wide and1.35–2.2m tall across authored variations | Deliberately larger than ore chunks; existing reserved radii |
| Bank stones | About .9x.72m, .51m high | Small shore rocks, not huge boulders |
| Meadow clumps / flowers | Approximately .5m wide, .25m high | Low ground dressing with no new obstacles |
| Village oaks | 4.95–6.44m tall across variations | Root/stone beds explain1.3–1.69m obstacle radii |
| Resource willows | About3.78x3.87m canopy,5.52m total extent; canopy top5.50m | Taller crown; roots unchanged horizontally |
| Distant woodland | Imported trees5.46–7.18m high; procedural trees around6m | Landscape context outside walkable map |
| Reeds | Approximately .8–1m high | Damp shore plants |
| Imported water plants | .46m high; lily pads about .52m diameter | Local aquatic dressing only |
| Mere | Authoritative12x12m obstacle with an inward irregular shore | Water remains nonwalkable; no hidden resized pond |
| Ruined jetty | 1.45x1.41m planks; deck top .19m; posts .55m | Decorative remains; no bridge/fishing access |
| Meadow Slime | 1.410x1.132m, .805m tall | Intentional knee-high nonhuman hazard |
| Mire Warden | 1.369x.592m, 1.761m tall | Broad stone/reed creature; not a human avatar |
| Loaves / produce | Bread roughly .30m long, .15m high; small market produce .25m | Physical hand-sized goods |
| Click marker | 1.18m diameter ring, y=.035m; pulses at85–100% | Symbolic navigation feedback, not a physical disc |
| Loose-item icons | 20px screen-space icon at y=.35m; label y=.7m | Symbolic pickup affordance; does not imply metre-wide bread/sword |
| Item UI icons | 64px or128px source tiles in UI | No physical-world scale |

No fences or separate ruins are spawned by the current village generator. The
low boundary walls and ruined jetty above are the existing equivalents. Legacy
Traveller/Guide reference models are not runtime adult avatars; the modular asset
importer owns the live1.75m actors and attached weapons/tools.

## Room and navigation ownership

`tools/house_interiors.py` owns the independent room shells, furnishings and exact
13 furniture obstacle records7001–7013. Those records match world.json verbatim.
Station IDs stay601–604: furnace601(13,-4.5), anvil602(10.8,-4.5), bakery603(-12,-4),
contracts604(.5,-5.5). Mara102 stands at(-12,-1.3); the original guide stays outside.

The scene contains native `[[prefab_instances]]` named `House_301`, `House_302`,
`House_303`, using `WillowmereHouse301/302/303` at the original plot centres. Each
prefab root has that same `House_*` name. Child names start `Structure_` or
`Roof_`; the latter include both gables and both roof slopes. Hide only `Roof_`
children while inside. Floors, walls and furniture remain visible and no map or
scene transition occurs. Material batching does not merge different houses.

Visual floor tops sit at y=.04m, clearing the unchanged terrain substrate at0,
earth overlay at.012 and paving at.024, including doorway shoulders. Authoritative
movement remains on the original y=0 plane; this small visual separation avoids
coplanar green striping without changing player positions or collision.
The client raises rendered travellers and residents by the same .04m inside a
house, so their soles meet the floor. Saved/server coordinates remain unchanged.

## Reach and camera interpretation

The server's1.6m centre-to-centre action reach is a gameplay allowance. It is not a
human arm measurement. The animation/tool pipeline should keep a hand-held sword
around .8–1.0m, an axe .65–.85m and a pickaxe .85–1.05m, with contact near .7–1.1m
from the body and a .45–.70m shoulder-to-grip reach. A single tool should not be
globally enlarged to bridge every possible1.6m action distance.

Current perspective camera defaults are45degrees vertical FOV,42degree pitch and
18m distance, bounded10–40m. Keep45degrees to avoid distorting scale. A16–18m
default and optional8m close inspection are reasonable rendering-review choices;
camera/labels are owned by the client integration and were not edited here.

## Checks

`tools/tests/test_metric_world.py` bounds every physical prop family in independent
adult-scale bands and checks the fixed resource footprint, canopy, work faces,
water/jetty and imported foliage. `test_house_interiors.py` checks clear doorways in
all four facings, an open centre, floor/lintel retention and independent roof
exports. `test_world.py` checks same-map prefab placement and content reachability
on a .5m sample grid with .22m body clearance, including indoor stations and Mara.
Native server tests separately prove authoritative segment/path behavior.

Textures use seven reviewed CC0 Poly Haven source materials. Original JPGs, API
metadata, license and SHA manifest are in third_party/polyhaven outside packable
game/. Offline reproduction is tools/import_world_textures.py. Runtime textures
include five 512px desaturated weathering surfaces, an unmodified 1k roof diffuse,
and a hash-pinned painterly grass derivative. Shared material tints and physical
UV repeat distances tie them together; moss is confined to the damp shore.
See [texture audit and theme](art/2026-11-29-texture-theme.md) for every family,
provenance, budgets and reproduction commands.
