# Skills, XP and useful level unlocks

The user wants XP, skills and level-based unlocks. They previously chose sensible
defaults and direct building without further questions. The following scope and
balance are builder defaults for the current playable slice.

## Progression

Four persistent skills: `woodcutting`, `mining`, `smithing`, `combat`. Each begins
at level1 with0XP and caps at level20/9500XP. Cumulative threshold for level L is
`25 * (L-1) * L`: level2=50,3=150,4=300,5=500,10=2250,20=9500.
The shared world definition publishes the20 thresholds and skill/unlock metadata;
client display and server validation use those same values. No client command
can award XP, set a level or bypass an unlock.

Legacy aggregate `xp` remains intact and keeps increasing by existing rewards.
Old saves without skills retain all aggregate XP as `legacyXp`; all four skill XP
values start0 because historical activity attribution does not exist. This is a
one-time additive migration, not a reset of earlier coins/items/quests/XP. Fresh
profiles have legacyXp0. New quest/general delivery rewards still affect aggregate
XP; skill rewards are explicitly tied to activities below. Skill XP caps at9500,
independent of aggregate XP saturation. Levels are derived, never saved separately.

| Skill | Earned XP | Live unlocks |
| --- | --- | --- |
| Woodcutting |10 per log actually received | L2 chopping interval16 ticks instead20; L5 yield2 logs per charge; L10 interval12 ticks |
| Mining |15 per ore actually received | L2 interval16 instead20; L5 yield2 ore per charge; L10 interval12 ticks |
| Smithing |20/bar,30/copper sword,45/tempered sword,75/warden blade;80/artisan order | L2 tempered sword recipe; L3 artisan orders; L5 warden blade recipe |
| Combat |30/slime kill,100/Warden kill, final hitter only | L2 tempered sword wielding; L5 warden blade wielding; melee bonus `floor(level/2)` capped9 |

Gathering perks are server-calculated per action. Double yield requires space for
both nonstacking items; if it cannot fit, consume no charge and award no XP. XP
comes only after successful item/kill/recipe commit, never on equip, drop, rejected
work, replayed sequence or cancelled work. Fresh level1 starter gameplay remains
available; the original copper sword requires no new level and deals10 base damage.

## Content and wire contract

World JSON adds `progression`:
`{maxLevel:20,xpThresholds:[0,50,...,9500],combatBonusEveryLevels:2,skills:[...]}`.
Each skill entry has `{id,name,xpPerUnit,unlocks:[{level,label}],gatherPerks?:[...]}`.
Gather perks have `{level,intervalTicks,yield}` with(1,20,1),(2,16,1),(5,16,2),
(10,12,2). xpPerUnit10/15 for wood/mining,0 for smith/combat (recipe/kill awards).
Old minimal test definitions may omit progression and use the same built-in defaults.

New item catalog entries:
- `tempered_sword`: value40, weight1.4, nonstackable, weapon, baseDamage14,
  requiredCombatLevel2, icon `project://assets/ui/items/tempered_sword.png`.
- `warden_blade`: value100, weight1.6, nonstackable, weapon, baseDamage18,
  requiredCombatLevel5, icon `project://assets/ui/items/warden_blade.png`.
Existing items default requiredCombatLevel1. Both swords reuse ToolSword visually;
all tier IDs are recognized by inventory, equipment, drop/pickup and animation.
Warden combat admits copper/tempered/warden swords with valid current wield level
and the existing adventure gate; stronger weapons must not be rejected as non-copper.

World `recipes` adds three data-driven specialty work definitions:

| id | target | Smithing | Adventure | inputs | output | skill/aggregateXP | seconds |
| --- | --- | --- | --- | --- | --- | --- | --- |
| tempered_sword |602|2|0|2copper_bar+5coin|1tempered_sword|45|2|
| warden_blade |602|5|0|3copper_bar+20coin|1warden_blade|75|2|
| artisan_contract |604|3|4|2copper_bar+2log|20coin|80|1|

Recipe entry shape:
`{id,target,name,requiredSkill:"smithing",requiredLevel,requiredAdventureStage,
inputs:{item:count},output:{item,count},xp,seconds}`. Name is menu-facing concise
copy. Existing left-click station recipes/prices remain unchanged. New right-click
Anvil actions offer both specialty swords, including readable level requirements;
board offers Artisan order with Smithing3/protector requirement. Locked actions can
be inspected and produce clear server feedback without consuming anything.

New command exactly `{v:1,type:"work",seq,target,recipe}`. Known target/recipe pair
only, bounded identifier, existing pathfinding/reach/delayed one-shot work and
completion rechecks. Store the selected recipe in the session and clear it on
stop/move/disconnect or replacement work. Inputs/output/XP commit atomically, with
existing pending-coin overflow semantics for coin output.

Top-level private snapshot additions: `skills` object with exactly the four IDs
mapped to XP ints0..9500, and `legacyXp` int0..INT_MAX-100. Optional as a pair for
older snapshots; neither may appear on remote player objects. No level supplied by
clients is trusted. Profile saves add paired `skillXp` object and `legacyXp`; reject
partial/malformed/unknown-key/negative/out-of-range state atomically. legacyXp<=xp.
Do not require sum(skills)+legacyXp<=aggregateXP, since aggregate XP can saturate.

## UI and feedback

Use Bag/Skills tabs inside the existing right-side backpack panel, not a new panel
covering the world or journal. Health/equipment header remains. Skills view hides
item slots and their hit targets, shows four skill rows with level and progress
bar, and selected-skill XP, XP-to-next-level and current/next unlock details. Small
screens retain readable compact rows/details within the panel. At cap show Maxed
and a full bar. Skill selection, tabs and level-guide inspection never send world
commands. K toggles skills only when text input is not capturing the keyboard.

Display a brief separate level-up/unlock notification when accepted snapshot XP
crosses a threshold. Initial join/reconnect must not replay old level-up notices;
multiple-level jumps and level caps must remain correct. Keep authoritative error
feedback intact. Locked-item examination and station actions show requirements.

Expose public scalar observations for native qualification: each skill's Xp/Level,
TotalLevel,LegacyExperience,SkillsOpen,SelectedSkill,SkillsToggleX/Y,BagToggleX/Y.
Keep existing observations working. Browser qualification observes ordinary packets
and real rendered/input behavior; no production test bridge.

## Delivery and acceptance

One C# game serves Vulkan/WebGPU. No engine work unless a verified generic blocker
appears. Preserve all existing dirty working changes, original engine unrelated
edits, browser storage IDs, host origin and private player saves. No git mutation,
pin change, hooks or automatic CI. Current master working tree is authorized.

Prove threshold boundaries, max-level behavior, perk timing/yield, atomic failed
unlocks, replay/cancel, equipment/use gates, legacy/new save continuity, snapshot
privacy and UI input capture. Fresh runtime journeys should earn Woodcutting2,
Mining2,Smithing2/3 and Combat2, forge a tempered sword, reject early wielding,
then unlock/wield it and complete an artisan order. Show skills panels and level-up
feedback on both renderers, preserve progress through reconnect/server restart,
publish isolated candidates and perform a current-data-safe live handoff.
