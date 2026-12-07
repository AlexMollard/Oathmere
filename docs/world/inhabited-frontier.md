# The inhabited frontier

Willowmere is recovering from a winter sluice flood. Its damaged trade route ties
the countryside together: grain spoiled, carts stopped, and the pressure to keep
copper moving has made the quarry unsafe. Residents remember the same events
from different positions rather than giving unrelated introductions.

## Places and people

| Place | Life there | Connection |
|---|---|---|
| Willowmere | Mara, Ada, Iven and Tamsin feed, repair and count supplies | The village depends on the surrounding workers |
| Rookwood Lodge | Wren works between the lodge and willow stands | Timber supports transport and safe quarry work |
| King's Rest | Oren shelters a stranded cart team | Mara's missing delivery has people behind it |
| Briar Croft | Jory tends a kitchen garden; Bran works with charcoal | Food and fuel keep the village going |
| Eastmere Office / Copper Scar | Hedd coordinates work; Tovin recovers from an injury | Ore has a human cost when supports fail |
| Willowfen | Nessa repairs nets and records water marks | The river preserves evidence of the flood |
| Greywatch Wardens | Hale watches the road; Edda tends the memorial | The crossing's dead explain the stones |
| Blackmere | Sella cares for travellers; Fenn keeps the landing ready | A passenger ferry cannot replace loaded carts |

Seven new houses share the landscape with their furnished interiors. Footpaths,
stores, work props, a garden and six readable clues explain their placement.
The existing licensed KayKit props and game material palette are reused.

## Playing the local stories

Talk to a resident, read **About this place**, and choose **Offer help** to accept
a story. The journal pages between the main adventure and three local stories.
**Track next step** previews the current resident on the atlas; **Travel** starts
walking. Conversations and map previews do not accept or finish errands.

- **An Empty Hearth:** Mara → Oren → two purchased loaves → Mara.
- **A Safer Cutting:** Wren → Hedd → Tovin → fuel, splints and a copper fitting
  for Hedd → Wren.
- **Names in Stone:** Edda → Nessa → Bran → supplies for the memorial light.

Residents follow shared walking and work routines. If one moves away while a
player reads, a story action approaches them before exchanging supplies. Escape
or Goodbye cancels a pending approach. Required items, distance and the expected
step are checked by the server; rewards are paid once. Story progress persists
privately per character alongside the existing adventure and skills.

## Authoring

`tools/lived_world.py` owns the additions and their stable IDs. Compose through
`tools/expand_world.py`, then regenerate with `tools/generate_art.py --world-only
--check-deterministic`. House geometry and matching furniture footprints are
shared through `tools/house_interiors.py`; foundations use the same sampled
terrain as the clients. Keep paths, door aisles and routine stops clear.

Run `python tools/build.py test --server-build out/server-win`. The checks cover
idempotent composition, real terrain slopes, original identities, room/path
clearance, bounded routines, private state, save migration, interrupted pursuits
and atomic rewards. Actual renderer play remains part of qualification.

## Woodland, stone and understory

`tools/world_density.py` composes 26 authored countryside copses, four sheltered
village pockets and 12 stone outcrops. It adds 585 trees and 140 rocks, including
one broad anchor boulder per outcrop. Every patch shares one stencil, so copse
trees, outcrop rocks and copse understory are then nudged off it where clearance
allows, and rock and plant size and model vary per item. Tree identities never change,
since saves record them. Roads, door approaches, resident routine
connectors and resource work spaces remain clear. Tree trunks are blocking;
foliage is cosmetic. Original resource and resident identities are preserved.

Banks use low reeds beside water. Dry woodland uses coordinated, opaque Kenney
Nature Kit leaf clumps and shrubs; provenance and reproducible import instructions
live under `third_party/kenney_nature/`. The KayKit tree importer splits existing
leaf and trunk triangles without changing their geometry. Only foreground leaves
hide when they obscure the player; trunks and collision remain in place.

Ground cover uses AetherCore's built-in streamed grass on both renderers. The
non-rendered `GrassGrowth` source follows the exact terrain lattice; its vertex
channels control growth, height and dryness. `GrassExclusions` keeps blades off
roads, paving, water, homes, solid props and work stations. Short blades and
subtle wind support the world palette without covering navigation cues. Imported
upright grass tufts are replaced by this shared system.

Every world prop has an interaction or an Examine identity, including low plants,
shoreline foliage, furnished interiors and composite structures. Picking follows
the visible object's bounds independently of its movement collider. Terrain and
streamed grass share the ground Examine action.

All standing trees in the playable world use the dedicated server's gathering
system. The 706-resource catalog retains the original 23 gathering nodes and
adds 683 existing village and woodland trees. Newly promoted trees yield three
logs with the existing woodcutting rewards, then rest for 45 seconds. Their
grounded stumps and regrowth are shared by connected players. Existing saved
characters gain the new resource identities through the additive world revision;
inventory, equipment and private story progress retain their existing formats.

Every standing tree is cuttable. The original 23 gathering nodes retain their
identities and rules; 683 former scenery trees now share authoritative log and
woodcutting rewards, depletion and regrowth. A depleted tree leaves its grounded
stump, and both clients restore the canopy when the world server regrows it.
The expanded resource revision adds these trees to existing saves without
replacing character progress. Snapshot interest keeps the larger catalog bounded.

Rocks, plants, buildings, furniture and other dressing have Examine identities.
Tree picking follows separate trunk and canopy bounds, so view-hidden leaves
do not hide the usable trunk. Examine never consumes items or changes progress.
