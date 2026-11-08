# Willowmere: A Light in the Mire

The user wants better models and a complete designed and running game loop.
Their standing choice is sensible defaults and direct implementation, without
further questions. This design records the builder's choices.

## Playable arc

A new traveller helps Elowen restore the village, makes a better blade, prepares
food, defeats the Mire Warden and returns to become a village protector. After
the story, a repeatable supply contract spends gathered resources for coins and
XP. Gathering and fighting therefore feed equipment, healing and repeatable work.

1. **Repair the village**: retain the existing five-willow-log quest and its five
   coins/50 XP. `questComplete` remains that legacy flag. New `adventureStage` is
   0 before this quest and 1 afterward. Existing completed profiles start at 1.
2. **Prepare a blade**: mine four ore and gather two extra logs. Furnace601 consumes
   two ore + one log for one `copper_bar` (2-second action, 20 XP). Anvil602 consumes
   two bars for one `copper_sword` (2 seconds, 30 XP, weapon damage10). Elowen advances
   stage1 to2 when the player owns/equips a copper sword; she does not take it.
3. **Clear the mire**: baker603 sells one `bread` for two coins; eat bread from the
   inventory to heal25 up to100, with a one-second action cooldown. At full health
   it is not consumed. Existing meadow slime201 remains30HP/8damage/two coins/30XP.
   New Mire Warden202 at(31.5,-26.5) has80HP,12damage per second, respawns30seconds,
   drops15coins/100XP. Only the player landing the final hit gets kill credit.
   Warden requires adventureStage2 and copper sword equipped, checked on command
   and each attack tick. On its defeat stage2 becomes3. Death keeps belongings and
   progress, restores100HP at spawn, cancels action; the journal explains retrying.
4. **Return to Elowen**: stage3 becomes4, awards20coins/100XP exactly once. Journal
   explicitly says the story is complete and introduces supply contracts.
5. **Repeatable loop**: contract board604 consumes3logs+2ore for10coins/40XP after
   stage4. Each successful delivery increments persistent `contractsCompleted`.
   It is an explicit one-shot interaction; it never auto-repeats while standing.

All economic changes are server-owned, transactional and checked again at action
completion. Full backpack, malformed commands, duplicate sequence, concurrent
buyers/crafters, missing resources, healing at full health and reconnect must not
duplicate rewards or destroy ingredients. Coin overflow uses existing pending
reward semantics. Counts and progression are bounded and validated on save load.
Existing version1 saves load atomically with additive progression defaults.

## Wire and content contract

- Existing protocol v1 fields/commands remain. New `interact` command has exactly
  `{v:1,type:"interact",seq,target}` for stations601..604 and walks into normal
 1.6m reach. Station effects fire once after the action delay; stop/move cancels.
- New `eat` command has exactly `{v:1,type:"eat",seq,item:"bread"}`. It can be used
  in combat without cancelling attack, but shares `nextAction` to prevent spam.
  A valid click during cooldown queues at most one loaf for the next ready tick,
  before another attack. Recheck health/ownership before consuming; stop, move or
  disconnect cancels queued food. Repeated clicks never accumulate a food queue.
- Snapshot top-level additive private fields `adventureStage`(0..4),
  `contractsCompleted`(0..1000000); these describe only the receiving player.
  Existing `questComplete` stays compatible. Public enemies includes201 and202.
- World JSON adds `stations` entries `{id,kind,name,x,z,prefab,description}`:
 601 furnace(7.5,7.5) prefabVillageFurnace;602 anvil(10.5,7.5) VillageAnvil;
 603 baker(-7.5,-3.5) VillageBaker;604 contract(0.5,-5.5) ContractBoard.
 `warden` object `{id:202,name:"Mire Warden",x:31.5,z:-26.5,hp:80,respawnSeconds:30}`.
 Stations do not add navigation obstacles; they are small interaction fixtures.
- New item metadata uses existing schema: `copper_bar` value6 nonstackable,
  `copper_sword` value25 nonstackable weapon/attackDamage10,
  `bread` value2 nonstackable. Item icon filenames match IDs and use existing
  `project://assets/ui/items/` path. ToolSword is reused by copper sword until a
  compatible recolor visual is supplied; no new animation clip contract.

## Presentation and models

Add original recognizable furnace/chimney/fire coals, anvil/hammer/workbench,
baker's bread display and canopy, contract noticeboard, a visibly larger sinister
Mire Warden with stone/reed armor, and a more readable meadow slime. Use generated
repo-native low-poly geometry and existing palette; no downloaded/copied game art.
Generate reproducibly with finite normals/UVs and valid prefab mesh/material indices.
Preserve character rig/clips and existing polished village/assets.

The journal always shows the current objective, needed amounts, destination and
reward; completion remains visible. Right-click every station/enemy/item offers
appropriate primary action plus examine and walk-here. Food offers Eat. Hover and
left-click share the same action, without sending examine/menu-close move intents.
New content appears on the minimap and can be reached through existing paths.
Keep compact HUD usable and avoid covering backpack or input controls.

## Boundaries and acceptance

One C# client, Windows Vulkan and hardware browser WebGPU, same self-hosted server.
Keep existing monotonic movement, animation ordering, queue bounds and all prior
menu/privacy/graphics invariants. Do not change engine unless a verified generic
blocker appears. Preserve all current player profiles, ground items, coins, XP,
equipment, storage keys and host origin. Work in current master working tree as
previously requested; no commit/push/pin mutation is authorized in this message.

Prove a fresh profile traverses every stage by real game actions, with crafting,
eating, Warden kill, one-time turn-in and repeatable contract. Prove reconnect and
server save/load continuity, rejected exploits and both render targets. Publish
isolated candidates first, hand off live data only after qualification, retain
rollback backup and leave the playable local world running.
