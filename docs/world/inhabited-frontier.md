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
