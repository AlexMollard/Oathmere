# Backpack controls

The backpack has28 persistent slots. Empty spaces stay empty when you use an item;
new items fill the first available space. Coins, arrows, shafts and arrowheads stack. Positions are saved
with your character on the dedicated server and restored across both clients.

- Close the backpack with its cross, the bag button or B, and open it the same way.
  The game remembers the choice on this device. Gear and the shop still bring it up.
- Click and release an item to equip, eat or select Use.
- Hold and move at least6 pixels to drag. A floating icon follows the pointer,
  the source dims and a valid destination highlights.
- Drag onto another backpack slot to swap; an empty slot moves the item there.
- Drag a weapon onto the equipped-weapon area to wield it. The server still checks
  ownership and Combat requirements. A previous weapon returns to the source slot.
- Drag equipped gear into an empty slot to remove it.
- Drag a backpack item over the game world and release to drop it at your
  character's feet. This drops one physical item, or the whole stack.
  The floating icon says Drop before release. The server validates the source
  slot and owns the resulting shared ground item; click it to pick it up again. A world holds 256 dropped piles;
  after that the oldest one makes room for each new drop.
- Release over an invalid HUD area or outside the canvas, press Escape, or right-click to cancel.
  Switching tabs, resizing, disconnecting or a changed source also cancels safely.
- Use an item on another one to craft from the bag, such as a knife on logs or a tinderbox on logs.
- Right-click for Craft, Use, Drop and Examine. Equipped gear must first return to the
  backpack before it can be dropped.

Short clicks act on release, so dragging cannot accidentally eat food or equip an
item. A held click does not repeat. Full examine tooltips appear after a brief hover
and stay away from the slot. Skills retains its own tab and K respects text editing.

Rearranging changes placement only. The server owns quantities, equipment, XP and
requirements. It also rechecks slot hints against current inventory and rejects a
stale action without consuming another item. Gathering and combat can continue
while arranging the backpack. Legacy overfull characters retain overflow pages;
dragging is available on the primary28 slots.
