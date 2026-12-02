# Gap audit: Crafting stations (RsCrafting)

Game owners: `game/scripts/OathmereStationRecipes.cs` (OSR), `StationRecipeUiLogic.cs` (SRU), `StationRecipeLayout.cs` (SRL), `SkillUiLogic.cs` (work packet), `OathmereActivityHud.cs` (OAH). Data: world.json `recipes` (5), `items`. Server: `server/World.cpp` `work`/`interact` handlers.
Line numbers are per file.

## Part A. Element table

| Element | Mockup detail | Category | Notes |
|---|---|---|---|
| Panel chrome | Framed window, 3 ornaments | Presentational | `FramedPanel` (OSR:30); layout max 680x360 (SRL:9). |
| Station title / tabs | "Furnace" and "Anvil" tabs, switchable | Missing (as tabs) | A station window opens only for targets 601 or 602 and shows only that station's recipes (OSR:42-44). Title is the station name (OSR:106). Switching tabs is not a thing: the server walks the character to the recipe's own station (`destination = m_stations.at(target)`, World.cpp work handler) and rejects a recipe sent to the wrong target. Tabs would make the player appear to craft remotely. |
| Smithing level badge | Icon + number | Backed | `StationRecipeLevel` (OSR:22), `SmithingLevel`. Not shown as a badge today; the level appears in the body line (SRU:47). |
| Close | X button | Backed | `recipeClose` + Esc (OSR:74). Closing also happens when any other panel toggles (OSR:75). |
| Recipe tiles | Icon grid, selected glow | Backed (data) | Row list from `visibleStationRecipes` (OSR:43). Game renders 1-3 text rows with a 28px icon and name/skill/level (OSR:109-119), scrollable (OSR:87). A tile grid is a new layout. |
| Tile: lock badge + "needs N" | Padlock + level, greyed icon | Backed | `recipe.Level` vs `StationRecipeLevel` (SRU:39). Greyed icon is new presentation. |
| Tile: "x max" craftable count | e.g. "x3" | Backed (derived) | `min(inventory[i] / inputs[i])` from `inventory` and `Inputs` (same data as the check at SRU:41). Not shown today. |
| Selected recipe: name | "Tempered sword" | Backed | Game shows recipe.Name = "Forge tempered sword" (OSR:122, world.json). Mockup uses the output item name; game also shows output item via `ItemName(recipe.Output)` (SRU:47). |
| Chip: +N XP | Smithing XP | Backed | `recipe.Xp` (SRU:47). |
| Chip: time | "2s" | Backed | `recipe.Seconds` (SRU:47). |
| Chip: N damage | attack damage | Backed (data) | `attackDamage` in world.json items; client `ItemInfo.Damage` (OathmereInventory.cs:29). Not shown in the station panel today. |
| Chip: "Wield: Combat N" | Combat requirement | Backed (data) | `RequiredCombatLevel` (OathmereInventory.cs:29,65). Not shown in the station panel today. |
| Input chips "xN / have M" | Per-ingredient need/have, red when short | Backed | `StationRecipeUiLogic.Lines` prints "Name owned / needed" (SRU:49). Need scales with quantity in the mockup (see Missing). |
| Arrow + output icon | Input -> output | Presentational | Output item and count exist (`OutputCount`, SRU:6). |
| Output count (x2 etc.) | Not shown | Backed (data) | `OutputCount` exists, all current recipes output 1 (artisan contract outputs 20 coins). |
| Quantity stepper (-, N, +, Max) | Craft N at once | Missing | Server crafts exactly one item per command: `work` packet carries only target and recipe id (SkillUiLogic.cs:70) and `interact` only a target. No count field, no batch, no queue. Needs a protocol change plus server-side loop and cancellation. |
| Action button "Forge xN" | Starts N crafts | Backed (for 1) | `Craft` sends one command (OSR:92). Label today: "Forge <Item>" / "Smelt <Item>" (OSR:127). |
| Blocked state banner | "Needs Smithing 5" / "Not enough materials" | Backed | `StationRecipeUiLogic.Blocked` (SRU:37-43): "Requires Smithing N", "Need more <item>", plus story stage rule. Wording differs. |
| WORKING queue header | Section for current job | Missing | No queue model. |
| Job row: icon, name, "done / total" | "Smelting copper bar 1 / 3" | Missing | No multi-item job. The server runs one timed action (`action` phase/progress, OAH:79-80). |
| Job progress bar | Per-item progress | Backed (elsewhere) | `ActionProgressTicks/ActionTotalTicks` drive the activity HUD bar (OAH:9,79,95), not the station panel. The panel closes when the craft is accepted (OSR:60). |
| Stop button | Cancels job | Backed (elsewhere) | `stopButton` sends `stop` (OathmereUiFlow.cs:45); shows while an action runs (OathmereUiFlow.cs:59). Not in the station panel. |
| Idle line "choose a recipe and press Forge" | Text | Presentational | |

## Part B. In the game today, NOT in the mockup (the port would drop these)

- **Back button + compact list/detail modes** for short screens (OSR:78,83,107; SRL:9,15-22).
- **Pager** "<" ">" with "n / m" for the detail body and the recipe list (OSR:85-86,129-132).
- **Pending state**: "Waiting for the world..." and "Waiting..." on the button; input locked until the server answers (OSR:77,93,127).
- **Server rejection text** shown in the body, e.g. "That ... rejected" (OSR:61).
- **Offline text**: "Not connected. Open Menu to reconnect." (OSR:93).
- **Story-stage requirement line** "Story stage n / Required m" and block reason "Requires village story stage N" (SRU:48, 40). All five current recipes need stage 0 except `artisan_contract` (stage 4), which uses station 604 and is not shown in this panel.
- **Per-station remembered selection** (OSR:15,47,81).
- **Auto-dismiss**: closes on damage, death, disconnect, other panels, or a Warden wind-up (OSR:65-70).
- **Mouse wheel** scroll of the list (OSR:87).
- **Ready line** "Ready to craft" (SRU:50).
- **Furnace/Anvil station discovery**: panel opens by interacting with the station in the world; only 601 and 602 (OSR:42).

## Part C. Behaviour and interaction differences

- **Craft is a walk + timed action**, not an instant queue: pressing Craft closes the panel when the server accepts (OSR:60), the character walks to the station, then works. The mockup keeps the window open and shows "WORKING 1/3". Either keep close-on-accept (and make the mockup's Working row a HUD concern) or redesign the protocol.
- **No quantity**: Smelt xN and Max are not possible. A client-side repeat loop would be non-authoritative orchestration of N commands; likely rejected by "protocol is one command per action".
- **Tab switching** implies remote crafting; see element table.
- **Blocked reasons** in game come from three checks in order: level, story stage, then first missing ingredient (SRU:37-43). The mockup shows two reasons.
- **Selecting a recipe** in game immediately switches to the detail view on compact HUD (OSR:81, `RecipeDetail=true`).

## Part D. Sample-data warnings

- Recipes, XP, times, inputs and levels in the mockup script match world.json exactly (copper_bar, copper_sword, tempered_sword Smithing 2, warden_blade Smithing 5; xp 20/30/45/75; 2 s). Damage 10/14/18 and wield Combat 2/5 match items. The mockup comment claims this and it holds.
- **Recipe names**: world.json names are "Smelt copper bar", "Forge copper sword" etc. The mockup shows "Copper bar", "Copper sword" (item names). Pick one deliberately.
- **Sample job** "Smelting copper bar 1/3" is shown while the Anvil tab is selected; at the real anvil you cannot be smelting.
- **Sample inventory** has 12 logs, 7 ore, 2 bars, 248 coins; with Smithing 2 "Tempered sword x1" is craftable, which is consistent.
- **Missing recipe**: world.json also has `artisan_contract` (Fulfil artisan order, Smithing 3, stage 4, station 604); it is correctly absent from the station panel but belongs to the contracts board.
- Wield requirement chip "Wield: Combat 2" is real, but the **client does not pre-check it today** (the server rejects equip, see gear audit); the chip would be informational only.

## Tally

23 rows: Backed 16 (6 are data-backed but not displayed in today's panel: damage, wield, x-max, output count, level badge, name format; 2 live in the activity HUD rather than this panel), Presentational 3, Missing 4 (station tabs, quantity stepper, working header, job row). Top risks: no quantity/queue in the protocol (stepper, Max, "1/3", Stop-in-panel all depend on it); tabs imply remote crafting; panel closes on craft accept, so the Working section would be empty in practice.
