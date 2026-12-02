# Gap audit: Skills (RsSkills)

Game owners: `OathmereClientSkills.cs` (OCS), `SkillUiLogic.cs` (SUL), `SkillPanelLayout.cs` (SPL); data `world.json` `progression`; server `Skills.hpp`, `Combat.cpp`.

## Part A. Element table

| Element | Mockup detail | Category | Notes |
|---|---|---|---|
| Side panel title/close | "SKILLS", close "(K)" | Backed | K toggles (OCS:140). Game title "SKILLS" (OCS:99). |
| Skill grid | 11 skills in 3 groups (Gathering 5, Artisan 4, Combat & support 2) | Backed (4) / **Missing** (7) | Game has exactly 4: woodcutting, mining, smithing, combat (SUL:13, `skillXp[4]` OCS:19, server `skills` snapshot). Fishing, Hunting, Farming, Cooking, Crafting, Alchemy, Agility do not exist anywhere. `ReadWorld` throws unless all 4 exist exactly (SUL:42). |
| Group headings | Gathering / Artisan / Combat & support | Presentational | Not in data. Groups would hold 2 / 1 / 1 skills. |
| Tile level number | per-skill level | Backed | `skillLogic.Level` OCS:110. |
| Tile XP bar | % to next | Backed | `Progress` SUL:45, bar OCS:84. |
| "Ready" diamond at >= 85% | | Presentational | Derived. |
| Footer Total level "/ maxTotal" | 11x100 | Backed (value) / Contradicts (max) | `TotalLevel` OCS:163; max would be 4x20 = 80. |
| Footer Combat level | | Backed | `CombatLevel` OCS:163. |
| Hero ring | level in ring, % ring, skill glyph | Backed (data) | Level + `Progress`. Glyph presentational. "of 100" aria text wrong. |
| Group tag on hero | GATHERING etc. | Presentational | |
| Total XP chip | | Backed | `skillXp[i]` (game prints "N XP / M XP", OCS:116). |
| XP-to-next chip | | Backed | `Thresholds[level]-xp` SUL:50. |
| "x N actions" estimate | remaining / best XP-per-action | Backed (data) / Not parsed | world.json has `xpPerUnit` (woodcutting 10, mining 15) and recipe `xp`, combat kill XP 30 (CC:78). `SkillUiLogic.ReadWorld` reads only `id`, `name`, `unlocks` (SUL:34-41), so `xpPerUnit`/`gatherPerks` are ignored today. Gather yield changes with level (perks), so estimate can be wrong. |
| Level bands | 10 bands of 10 with fill and unlock counts | Presentational / **Contradicts** | Cap is 20 (`maxLevel:20`, SUL:31, server recipe/item level <= 20 World.cpp:327, 75). Only 2 bands would exist. |
| Next-unlock spotlight | name, level, bar, "N XP" to go | Backed | Equivalent to `NextBenefit` (SPL:32-36, OCS:114) and Detail "Next:" (SUL:49). |
| View toggle Unlocks / How to train | | Backed (unlocks) / Partly (train) | See training row. |
| Type filters | All, Item, Ability, Recipe, Gear, Area with counts | **Missing** | Unlock data is `{level,label}` only (SUL:9, 39). Type would be new authored data or text heuristics. "Area" unlocks do not exist. |
| Unlock icon grid (8 cols) | tile per unlock with icon, level, lock | Backed (label+level) / **Missing** (icon, type) | No icon field. Mockup real icons hand-mapped. |
| Selected-unlock bar | name, type, "Unlocked / N XP" | Backed (partly) | Status derivable from level; "N XP to unlock" derivable from thresholds. |
| Training cards | action, inputs, XP, req level | Backed for Smithing | world.json `recipes` give inputs/xp/requiredLevel/stage (consumed by `StationRecipeUiLogic.Read`, OCS:34, and `specialtyRecipes` OCS:30-41). Gathering: tree/ore xp from `xpPerUnit` (unparsed). Combat: slime 30 XP (CC:78). Warden XP 100 is in journal text (AdventureUiLogic.cs:38). |

## Part B. Game UI not in the mockup

- **Guide pagination**: "Levels 1-N / 20" with `<` `>` buttons and mouse-wheel (OCS:117-124, 150-152) replaces band selector. Row count adapts to panel height (SPL:10).
- **State column** per level: Current / Unlocked / Locked with colour (OCS:121-122).
- **XP bar text**: "x XP / y XP" or "Mastered" (OCS:116); Detail string for tests (SUL:46-51).
- **Level-up notification**: "Level up! Woodcutting 2 / Faster chopping (+N unlocks)" (SUL:52-67, OCS:164) via `levelUpNotice`. Mockup has no toast.
- **Legacy XP** value (OCS:161).
- **Specialty recipe actions** with materials and "Locked: Smithing N / Village protector" hints in the station context menu (OCS:170-179).
- Compact layout of 38 px tiles (SPL:8).
- Click a tile selects and jumps the guide to the current level page (OCS:153).
- Unlock list for **Combat is 11 entries** in world.json (levels 1,2,4,5,6,8,10,12,14,16,18: "+N melee damage" abilities), mockup lists only three "Wield ..." gear unlocks, missing the damage-bonus abilities that Gear screen relies on.

## Part C. Behaviour differences

- Mockup: two panels at once (240 px list + 432 px detail). Game: one detail panel with 2x2 tiles above heading, XP bar, "Next:" line and level guide, replacing the backpack (`SetSkillsOpen`, OCS:127-133).
- Mockup tile click keeps band/filter state; game click re-pages to current level.
- Keys: K toggles (shared); no per-skill hotkey. Esc closes (OI:275).
- Tile double role: ribbon tab "Skills" (OCS:145).
- Mockup `view` / `band` / `filter` / `tile` state is all new UI state; no packet involved.

## Part D. Sample-data warnings

- **Levels past the cap**: XP 14000 (Woodcutting), 6000 (Mining 16), 9000 (Combat 19), 3100 (Smithing 12). World cap XP is 9500 at L20; Woodcutting 14000 is impossible. Curve itself `25*(L-1)*L` matches SUL:32 (thresholds 0,50,150,...,9500).
- **~130 synthetic unlocks per skill** ("Example item/ability unlock", pools of random icons) vs real 4/4/4/11 unlocks.
- **Label drift** vs world.json: "Cut willow logs" (real "Cut logs"), "Faster chopping again" (real "Expert chopping speed"), "Mine copper ore" ok, Smithing real L1 "Smelt copper and forge copper swords", L3 "Artisan orders after protecting Willowmere"; mockup L3 "Artisan orders" omits the Story gate. Combat L1 real "Bronze & copper weapons".
- **Training**: Warden card inputs "Bread x1" vs game requires bread >= 2 (AdventureUiLogic.cs:26,38). Artisan order omits stage-4 gate and 20 coin output. "Willow logs" vs `Logs`.
- Total XP/level persona conflicts with Gear screen (Combat 1).
- aria "Level n of 100" and `maxTotal` = 1100.

## Counts

Backed 11, Presentational 5, Missing/Contradicts 6 (7 skills, level cap 100, type filters, unlock icons, group data, band structure).

## Top risks

1. Level cap 100 and 11 skills conflict with hard validation (`maxLevel==20`, exactly 4 skills, server limits); porting as drawn requires a progression redesign, not a skin.
2. Unlock grid depends on type/icon data that does not exist; filtering would be fabricated.
3. Port would drop level-up toast, guide pagination, specialty-recipe hints and Combat's 11 real unlocks.
