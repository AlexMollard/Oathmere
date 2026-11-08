# Village interiors

The Copper Kettle, Willow Cottage and village forge occupy their original bounds
on the continuous Willowmere map. Walk through an open doorway to enter; entering
does not load another scene or move the traveller to another coordinate space.
Saving or reconnecting while inside preserves the same position.

Buildings marked `enterable` use perimeter walls with a centred 1.4 metre opening
on their configured facing: north is +Z, east +X, south -Z and west -X. Walls are
.24 metres thick. The server retains the traveller's .22 metre collision
clearance and uses half-metre search cells in worlds containing interiors, so
doorway routes do not depend on one-metre cells intersecting the jambs. Older
world definitions without `enterable` keep their solid building collision.

Tables, chairs, hearth, counter, bed, cupboard and forge furniture have explicit
obstacles matching their visible footprints. The existing bakery station is
inside the inn at (-12, -4); the furnace and anvil are inside the forge at
(13, -4.5) and (10.8, -4.5). Station IDs, recipes, costs and rewards are unchanged.
Elowen and her ranger supply shop remain outside.

Mara, the innkeeper, stands inside the Copper Kettle at (-12, -1.3). Talking to her
uses authoritative movement and the ordinary 1.6 metre interaction reach. Her
dialogue grants no items, coins, experience or quest progression.
