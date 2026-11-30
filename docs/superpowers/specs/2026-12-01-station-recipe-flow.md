# Station recipe flow

## Purpose

A player who unlocks a better sword should find and make it through ordinary
station interaction. The current anvil click always starts the base copper sword;
tempered and Warden blades are available only in its right-click menu. This is a
discoverability problem, not a missing server recipe.

Alex authorized sensible defaults and direct implementation without further
design questions. This design preserves the approved slate, bronze and ivory UI
and the existing authoritative economy. It describes a subsequent gameplay pass;
it is not implemented or qualified by the workshop cutaway evidence.

## Existing contracts

- `OathmereClient.Pick` identifies stations, and ordinary world clicks dispatch
  `interact` in `OathmereClient.OnUpdate`.
- `OathmereInventory.OpenWorldMenu` adds the base action and
  `OathmereClientSkills.AddSpecialtyActions`. The latter lists specialty material
  counts and requirements from `world.json`.
- `SendWorkCommand` sends the selected specialty recipe identity. The server
  owns travel, requirements, inventory changes, duration and rewards.
- Base station transactions live in `server/World.cpp`; specialty definitions
  live in `game/assets/world/world.json`. A new panel must not create a third
  independent recipe definition.
- Existing activity feedback and Stop already represent authoritative work.

## Whole-model interaction target gap

The native workshop lower-wall qualification exposed a separate interaction
defect: the ray actually hit the anvil, but its context was `Village anvil` with
only `Walk here | Examine | Cancel`, without Forge. This was not a wall-picking
failure. The current `OathmereClient.Pick` tests a station's projected position
plus 0.7m against a 38-render-pixel circle. An edge of the visible model can fall
outside that circle. `OnUpdate` then sends a ground move on left click, while
`OpenWorldMenu` falls through to `PickSceneryVolume`, which returns only the
scenery name and Examine text rather than its station identity.

The authored anvil already has enough data: scenery 602 and station 602 share
identity at (10.8, -4.5); its pick half extents are (1.375, 0.375), base Y 0 and
height 1.2475. `ReadItemsAndScenery` preserves these bounds. Furnace attribution
also needs explicit handling: functional scenery/station 601 is at (13, -4.5)
with height 1.6, while physical collision scenery 7011 is at
(13.2025, -4.535) with height 2.2. They represent one furnace interaction, not
two competing workstations. Matching display names or approximate positions is
not a safe identity rule.

In the next implementation, resolve one nearest visible world hit for hover,
ordinary click and the context menu. Reuse `WorldInteractionMath.TryBounds`
with the existing authored extents, and bind same-ID station scenery to the
validated station catalog. Give a physical proxy such as 7011 an explicit,
validated interaction-target alias to 601; preserve its own collision identity
and full visible bounds. Do not merge arbitrary nearby props, infer targets from
names, or make the entire workshop building a station target. A station hit opens
the recipe view; its right-click actions use that same resolved identity.

Depth must remain part of selection. Preserve explicit visible player-label
priority and current tree/trunk/depletion/canopy rules. Compare station/resource
hits against nearer opaque props and the actual visible workshop wall bands from
`TryWorkshopWallPick`, including doorway/cutaway exclusions. A station box cannot
win through a nearer visible wall, tree or other prop. Ordinary noninteractive
scenery still owns Examine rather than borrowing a station action behind it.

The same source-level gap affects ore: `BindResourceVisual` already records
non-tree pick extents (defaults 0.9m half width/depth and 1.5m height), but `Pick`
uses only a projected point plus 0.5m and a 42-pixel circle for every non-tree
resource. `PickSceneryVolume` deliberately skips resource identities, so it does
not repair a missed ore edge. This is a verified code path, not yet a separate
rendered ore-edge failure. Include ore in the same nearest-hit resolution and
retain depleted-resource behavior rather than expanding screen circles.

The public SDK has `Physics.Raycast`, which reports physics-body entities; these
station prefabs contain mesh/material entities without physics bodies. It is
not an existing rendered-mesh picking service for this case. No engine API or
new collider system is needed for this authored-bounds correction.

## Resulting interaction

1. An ordinary click on a crafting station opens its recipe view. Opening the
   view never spends materials, starts work, or replaces an ongoing action.
2. The anvil shows copper, tempered and Warden swords in progression order. Its
   initial selection is the last recipe selected at that station this session,
   otherwise the base recipe. Unlocking a recipe does not silently change it.
3. Each recipe shows its item icon, name, level and story requirements. Selecting
   one shows output quantity, duration, XP and each ingredient as owned/required.
   Locked recipes remain inspectable with an explicit reason.
4. The primary action names the selected operation. Pressing it sends exactly
   one existing authoritative command. It follows the existing server approach
   behavior and never teleports or grants client-side results.
5. Once acknowledged, close the recipe view and retain the existing active-work
   card and Stop control. A rejected or changed-inventory action presents the
   server reason and keeps an easy route back to the selected recipe.
6. Escape or Close dismisses the view without issuing Stop. Map, chat, session
   menu and damage dismissal follow the established modal ownership rules;
   keystrokes typed in chat never activate crafting.
7. Right-click retains quick actions and Examine. The new ordinary path exposes
   the same recipes and requirements, not a separate economy.

The first implementation should cover the furnace and anvil. Bakery purchases
and contract exchanges keep their existing flows until their own interaction
design is verified. Do not present a shop purchase as a crafting recipe.

## Data and layout requirements

Resolve base recipe ownership before implementing the view: use one validated
world catalog consumed by server and client, or an existing authoritative public
catalog primitive discovered in source. Preserve current base and specialty
costs, durations, XP, skill/stage gates and repeat behavior exactly. Do not infer
server rules from description strings or duplicate transaction constants in UI.

Use the current measured-font panel and modal primitives. Normal layout may show
recipe list and detail side by side; compact layout uses selection followed by
detail with an explicit Back action. Both preserve a visible close action,
contained scrolling/paging, consistent icon sizes and non-overlapping footer.
At the supported tiny size, show one readable detail page at a time rather than
shrinking text or hiding requirements. Selection cannot make hidden buttons
clickable underneath the panel.

## Acceptance evidence

- Actual station-center and visible-edge clicks resolve the same station;
  right-click exposes its recipes and left-click opens the view with zero work
  commands. Cover anvil 602 and both furnace 601/7011 bounds at normal and high
  display density, plus a ray outside the visible model that stays ordinary
  ground/scenery input.
- Extracted production dispatch tests cover nearest wall/tree/prop occlusion,
  player-label priority, the workshop doorway and hidden upper-wall exclusion,
  proxy attribution without duplicate targets, and full/depleted ore edges.
- A fresh player can inspect every anvil recipe and understand why each is
  available or locked without using right-click.
- A Smithing 2 player can select and forge a tempered sword through ordinary
  controls; exactly two bars and five coins are spent and the existing output
  and 45 XP are awarded once. Smithing 5 Warden blade requirements remain three
  bars and twenty coins, with the existing 75 XP reward.
- Insufficient materials, a level/stage lock, inventory changing after selection,
  a full backpack and a disconnect cause no client-side grant or duplicate send.
- Selecting recipes, closing the view and opening Skills/Journal do not interrupt
  an unrelated authoritative activity. Starting a chosen recipe follows the
  existing action replacement rules.
- Server regressions compare transactions and repeat/cancellation behavior before
  and after catalog consolidation. UI tests execute actual dispatch, including
  release/activation edges and modal input ownership.
- Matching Vulkan and hardware WebGPU builds show actual normal, compact and
  supported tiny screenshots, with real material counts and a completed craft.
  At least one run starts with a newly unlocked specialty recipe.

No claim of complete RS3-quality presentation follows from this feature alone.
