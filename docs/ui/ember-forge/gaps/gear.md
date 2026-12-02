# Gap audit: Gear with stats (RsGear)

Game owners: `OathmereClient.cs` (OklClient), `OathmereAvatars.cs` (OavAvatars), `OathmereWardrobe.cs` (OW), `OathmereInventory.cs` (OI), `OathmereInventoryGestures.cs` (OIG), `AvatarRules.cs`, `OathmereClientSkills.cs`; server `Combat.cpp` (CC), `World.cpp`.

## Part A. Element table

| Element | Mockup detail | Category | Notes |
|---|---|---|---|
| Panel + title | "GEAR", close "(G)" | Backed (panel) | Game title is "WORN GEAR" (OW:57); toggled by the Gear tab (OW:168). No `G` key. |
| HIT tile | weapon damage + min(9, Combat/2); delta preview | Backed (inputs) | Server formula CC:61: `attackDamage (unarmed 2) + min(9, combatLevel/2)`. Client has weapon `Damage` (OI:72) and `CombatLevel` (Skills.cs:163) but **no hit function**; cap 9 lives only in CC:61 (world.json has `combatBonusEveryLevels:2`, no cap). Port must duplicate the formula or the server must send it. |
| DEFENSE tile | sum of worn defense (5) | Backed | Server sums all worn `defense` (CC:101); client has `Defense` (OI:74) and `EquipmentAt` (OW:128). |
| HEALTH tile | max health 100 | Backed | `MaxHealth` from snapshot (OklClient.cs:496); server hardcodes `maxHp:100` (World.cpp:1541). |
| COMBAT tile | combat level | Backed | `CombatLevel` Skills.cs:163 (same value shown in the HUD questText, OklClient.cs:794). |
| Tile hover titles | explain formulas | Presentational | Text must stay true to CC:61, CC:102 ("at least 1"). |
| WHEN HIT table | Slime 8 -> 3, Warden 12 -> 7 (base minus armour, min 1) | **Missing** | Rule is real (CC:102) but base damages are hardcoded in server only (slime 8 / warden 12 CC:164, Warden slam 18 CC:137); not in world.json nor the snapshot. Needs data in `world.json` enemies or constants in client. Slam (18, ignores nothing: also reduced by defense) is omitted from mockup. |
| TRY FROM BACKPACK strip | up to 3 weapons from bag; hover = compare, click = wield | Backed (action) / Presentational (strip) | Candidate list derivable from bag (`IsWeapon` IUL:39). Wield = `equip` with slot hint (OIG:112, server World.cpp:1135-1153). |
| Locked weapon + padlock + hint "needs Combat N" | | Backed (rule) | `RequiredCombatLevel` OI:75; server rejects below level (World.cpp:1144). Client does **not** pre-check today, so the "locked" visual and "needs Combat N" text are new client logic. |
| Hover compare delta | HIT value, +/- diff, red/teal | Presentational | Pure derived from formula. |
| Paper doll slots | Head, Weapon, Body, **Off-hand**, Legs, Feet | Backed (5) / **Missing** (Off-hand) | Only 5 slots exist: `AvatarRules.Slots` AvatarRules.cs:10, server `equipment` max 5 (AvatarRules.ReadEquipment:56, Persistence). No off-hand item type, slot or rule. Cut or add a system. |
| Slot icons / empty dashed | | Backed | OW:136-137. |
| Slot labels under cells | | Presentational | Game rows show "Slot / Item name or Not equipped" (OW:138). |
| Weapon tooltip | name, "WIELDED . HIT n", description, Next weapon + Combat req | Backed (parts) | Description/name OI:72. Game tooltip shows "Damage N" (base weapon damage, OI:65), **not total HIT**: numbers will disagree at Combat >= 2. "Next" derives from the sword list; mockup hardcodes `SWORDS` order and ignores axe/pickaxe (also weapons, IUL:39). |
| OUTFIT "Ranger set . 4 of 4 pieces" | | **Missing** | No set concept; derivable only by `ranger_` id prefix. No set bonus exists. |
| "Appearance..." button | opens appearance | Backed | OW:131, 202 (needs `CanPreviewAppearance`, shows "Waiting for player"/"Reconnect to edit" label OW:127). |

## Part B. Game UI not in the mockup

- **"Elowen's supplies" button** in Gear (OW:59, 131, 203): the only in-game entry besides talking to Elowen. Mockup Gear has no way to open the shop.
- **Drag a worn piece to an empty backpack slot to unequip** and drag a bag item onto its slot to equip (OIG:79-89, 131).
- **Right-click worn slot -> Unequip menu** (OW:206) and left-click on worn piece (starts gesture, click = unequip, OIG:92, 110).
- **Gear hover tooltip** with slot highlight (OI:231; slot-under-pointer OW:114-118).
- Weapon socket in the backpack panel (OI:158) stays when Gear closed.
- Compact-HUD behaviour (Gear + backpack together, OI:15).
- Equip rejection toast (server message "Requires Combat level N to wield.").

## Part C. Behaviour differences

- Mockup hover on a weapon previews; click wields and swaps old weapon into the same bag slot (server does the same at World.cpp:1153 only when a slot hint is sent).
- Mockup applies equip instantly (local state); real equip is a packet and the snapshot returns the authoritative equipment. Preview strip must handle latency and rejection.
- Locked weapons: mockup click only re-hovers; game today would send `equip` and receive a server rejection.
- `G` key and the "WIELDED" label are new. Appearance preview hides HUD canvas (OW:125); the port must keep that mode.
- Esc: Gear -> closes (OW:173); Supplies/Appearance Esc returns to Gear (OW:171-172).

## Part D. Does the client receive what stats need?

| Datum | Received? | Source |
|---|---|---|
| Combat level | Yes (derived from `skills.combat` XP) | Skills.cs:157-163, SkillUiLogic.Level |
| Own equipment (5 slots) | Yes | `players[].equipment` OavAvatars.cs:26 |
| Current / max health | Yes | OklClient.cs:496 |
| Item damage, defense, required level, slot | Yes | world.json via OI:72-75 |
| Hit formula, 9 cap, unarmed 2 | No (server constants CC:61) | duplicate or ship in world.json |
| Enemy base damage (8, 12, slam 18) | No | CC:137, 164 |
| Defense sum | Derivable | CC:101 |

## Part E. Sample-data warnings

- `COMBAT = 1`, `HEALTH = 100`, ARMOUR 5 (1+2+1+1): valid for a fresh ranger. Weapon stats match world.json (axe 4, pickaxe 3, bronze 6, copper 10, tempered 14/req 2, warden 18/req 5).
- Cross-screen contradiction: Skills mockup shows Combat level ~19 and Smithing 12; Gear mockup uses Combat 1 with tempered locked. Pick one persona.
- Warden blade is shown as the "next" tier but gets no recipe note; real obtain path is Smithing 5 forge (world.json recipes).
- "Meadow slime" and "Mire Warden" names ok (world.json `Meadow Slime`, `Mire Warden`); casing differs on slime.
- Bronze axe/pickaxe (weapons) are absent from the Try strip sample although in the game's weapon set.

## Counts

Backed 11, Presentational 5, Missing 3 (WHEN HIT damage data, Off-hand, Outfit set).

## Top risks

1. HIT and WHEN HIT need combat constants the client never receives; duplicating CC:61/102/137/164 will silently drift from the server.
2. Off-hand and set-bonus UI imply systems that do not exist.
3. Dropping drag-to-equip/unequip, right-click Unequip and the Supplies/Appearance entry points when swapping to the mockup layout.
