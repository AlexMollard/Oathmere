# Backpack interaction and slot UX

Builder defaults under the user's standing direct-build/no-questions instruction.
Improve the existing RuneScape-inspired UI rather than adding another overlay.

## Authoritative placement

The server owns28 backpack slots as `std::array<std::string,28> bagSlots` on Profile.
Empty string is an empty slot; known IDs represent physical items; coins occupy
one slot and display aggregate count. Keep existing aggregate inventory/equipment
as the economic truth. Add optional private top-level snapshot `bagSlots` (28 known
strings/empties); never expose it on player objects. Old snapshots may omit it.

Save optional `bagSlots` array (same shape). Absent old fields migrate from existing
inventory; present fields must exactly represent min(28,physical item count), no
unknown IDs or item counts exceeding inventory (coins at most1). For normal <=28
profiles every inventory unit is represented. Load atomically. Preserve existing
profiles/XP/items/equipment/story. Existing overfull legacy saves retain overflow
pages derived from unrepresented inventory; never discard their items. Reordering
is limited to the first28 slots and overflow pages clearly disable dragging.

Reconcile placements after inventory changes: retain remaining items in their
positions, leave holes after consumption, fill empty slots for new receipts, retain
coin stack position while count changes. Slot arrays must reflect changes before
snapshot/save and slot-addressed commands, including recipes, quest, pending coins,
gathering, kills, death/restart. Do not allocate unbounded per-unit arrays.

New exact command `{v:1,type:"reorder",seq,from,to}` with integer indices0..27,
distinct endpoints and occupied source. Swap contents including empty target.
Validate sequence/fields/bounds; economic counts/equipment/XP/health/active world
action remain unchanged. No client ownership grant and no prediction of economic
state. Reorder does not cancel ongoing gather/combat/work.

Existing equip/drop/eat/use commands may add optional `slot` index0..27 matching
the requested item at command acceptance. Unequip retains its legacy
`slot:"weapon"` form and alternatively accepts numeric `slot:0..27` indicating an
empty backpack destination; this is an alternate value, not an extra key. Existing
item commands without numeric hints remain compatible. Reject invalid
hints atomically. Successful consumption removes the indicated copy rather than
a different identical item. Swapping equipped weapon returns previous weapon to
the source slot where possible. Queued food remembers its optional hint; if the
bag is rearranged before consumption, still recheck ownership and safely find the
food rather than consume a different item. Drop whole coin stack clears its slot;
dropping one coin retains it. Equip and use gates remain authoritative.

## Shared client UX

Keep4x7 slots and Bag/Skills tabs. Render and hit-test authoritative slots including
holes, with aggregate-derived coin counts. Fallback to previous sorted view only
for old snapshots. Browser/native use identical C#. Snapshot validation bounds
bagSlots and rejects it on remote/own player objects (private root only).

Mouse press over an occupied slot starts a potential gesture; movement >=6 UI
pixels starts dragging. A click's default equip/eat/use fires only on release over
the original slot. Holding and releasing without moving cannot auto-repeat.
Drag shows a reusable icon/count ghost, dimmed source and highlighted valid target.
Releasing over another first-page slot sends reorder once. Drag weapon onto the
equipped-weapon area sends equip with source slot. Drag equipped weapon back onto
an empty first-page slot sends unequip with destination slot. Invalid/outside drops
cancel without dropping an item or moving the player. Use existing explicit drop
menu actions for destruction; no drag-to-ground automatic drop.

Escape, right-click, tab switch, resize, disconnect, or authoritative source-item
change cancels gesture and removes ghost/highlights. Both press and release are
consumed so no world intent leaks. UI must poll held/released state, not infer a
release from missing press. Skills hidden bag hit targets stay disabled. Dragging
items never activates their click action. Context menus retain Use/Drop/Examine.

Improve hover affordance: highlight occupied hovered slot, show an action hint,
delay full examine tooltip by~0.3s, suppress tooltip while dragging/menu open and
position it away from the slot. Preserve compact layout and readable counts.
All ghost/target widgets are owned/reused, cleaned on shutdown, no per-frame texture
assignment/entity allocation. Keep action errors and level notices independent.

Expose native observations: BagSlotItems (28 IDs separated by|, including holes),
InventoryDragging,DragSourceSlot,DragTargetSlot,DragItem,DragFromEquipment;
retain BackpackItems/slot geometry and existing fields. No browser production bridge.

## Acceptance and delivery

Server tests: swap/move/holes/coins/duplicates, stale/invalid/malformed commands,
stable receive/remove placements, hinted equip/food/drop, gates and queued-food
rearrange, independent XP, restart/migration/corrupt-save atomicity, privacy and
legacy overflow. Client tests: threshold click-vs-drag, cancellation, occupied/empty
targets, equipment gestures, hidden/resize/disconnect and actual dispatch.

Runtime native+hardware WebGPU: fresh ordinary-input characters, swap starter tools,
move into empty slot, outside cancel and no world intents/XP/item changes, equip and
unequip by dragging, click on release, context actions, reconnect/reload persistence,
cross-renderer presence/privacy and compact UI. One earned log verifies receipt
fills holes without re-sorting. No direct state injection. Verify server restart.
Publish isolated candidates, compare source/artifact hashes, latest-data-safe live
handoff and three clean Windows package lifecycle runs. Keep previous dirty changes,
engine pin, browser origin/storage and private saves. No git mutation or new engine
work unless a verified generic SDK blocker requires it.
