# Gap audit: Journal and Quests (RsJournal, RsQuests)

Game owners: `OathmereJourney.cs` (OJ), `OathmereClientAdventure.cs` (OCA), `AdventureUiLogic.cs` (AUL), `StoryPanelLayout.cs` (SPL), `OathmereStories.cs` (OSt), `LocalStoryRules.cs`, `OathmereClientSkills.cs` (OCS); server `World.cpp` stories (~399-540).
Note: RsQuests is a 980x640 centered modal; RsJournal is a docked 432 detail + 240 list pair. They disagree with each other (see Part C).

## Part A. Element table

| Element | Mockup detail | Category | Notes |
|---|---|---|---|
| Panel title / close | "JOURNAL", close "(J)"; quest log "Press J to close" | Backed | J toggles (OCS:141); title text `JOURNAL` (OCS:99). Game panel is docked (layout.Detail), not a centered modal. |
| Entry list | Active entries, 4 rows with icon + pips + tracked eye | Backed (stories) / **Missing** (contracts) | Real entities: main story + 3 local stories (world.json `localStories`: empty_hearth, safe_cutting, names_in_stone). Game selects through a Prev/Next selector "Main story / Local story n / m" (OJ:62-66, 109). |
| Filter tabs | Active / Locked / Completed with counts | **Missing** | States exist (`""` not started, step id, `complete`, StoryState OSt:30) but no filter UI; game cycles all with arrows. |
| "Locked" Artisan orders row | | Backed (concept) | Recipe `artisan_contract` needs Smithing 3 AND adventure stage 4 (world.json). Not a journal entry today. |
| "Supply contract" / "Village supply order" rows with pips 0/1, 1/3 | | **Missing** | Contract board (station 604) is a repeatable delivery with no per-contract progress; only `ContractsCompleted` count exists (OCA:9, 78). |
| Footer: stories complete "0 / 1" | | Backed (count) / Contradicts | Game has `LocalStoriesCompleted` and 3 local stories plus main; "/ 1" is wrong. |
| Footer: contracts fulfilled | | Backed | `ContractsCompleted` OCA:78, shown in stage-4 text AUL:40. |
| Detail header: MAIN STORY / VILLAGE STORY tag, title, given by | | Backed | Title from `JournalObjective` first line (OCA:60, OJ:70) or `selected.Title` (OJ:82); giver `ResidentName(Giver)` (OJ:83). Main story "Given by Elowen" derivable (guide). |
| Giver role ("village guide", "innkeeper") | | Backed (residents) / Missing (Elowen) | Residents have `role` (Mara innkeeper, Wren logger, Edda memorial keeper...). Guide has no role in world.json. |
| Region / place label | "WILLOWMERE", "EASTMERE . COPPER SCAR", "King's Rest" | **Missing** | Stories carry no region/place. `regions` exist (Rookwood, Greywatch Reach...) but story-to-region mapping is not in data; names in mockup (Eastmere, Copper Scar, Greywatch) come from step text. |
| Intro quote | italic | Backed (data) | `LocalStoryDefinition.Intro` (LocalStoryRules.cs:7). Not shown in the journal today (shown in dialogue); main story has no intro text. |
| Step track (5 icons: Repair, Smelt, Forge, Eat, Warden) | main story | Backed (partly) / Contradicts | Real stages: 0 Repair (5 logs to Elowen), 1 Prepare a blade, 2 Clear the mire, 3 Return to Elowen, 4 Complete (AUL:36-40, `AdventureStage` OCA:9). Sub-goals Smelt/Forge/Eat are derived inside `NextStep` (AUL:8-31) from item counts, not an authored list. **"Return to Elowen" is missing** from the mockup. |
| Step list with ticks and current highlight (RsQuests) | local stories | Backed | `LocalStoryRules.Step(story,state)` (OJ:87); steps text/resident/items from world.json. |
| Current objective card + title | "Smelt a copper bar at the furnace" | Backed | `CurrentJourney()` Title/Instruction (OJ:17-25, AUL:8-31). |
| Item requirement chips with have/need | ore 7/2, logs 12/1 | Backed (data) / Presentational | Game prints "Logs 3/5" in instruction text and "Item n / m" lines for local steps (OJ:88-89); counts from `inventory`. Chips = restyle. Mockup caps `have` at 99; game uses `Math.Min(count, need)`. |
| "Show furnace on map" | opens Atlas at destination | Backed | `ShowJourneyOnMap` OJ:39-43 (bag destination opens backpack instead; button label "Open backpack" OJ:115). |
| Track-on-screen eye toggle, aria-pressed | independent per entry | **Missing** (as designed) | Game keeps ONE `TrackedStory` string; main story = "" (OJ:17, 116); tracking is set by the "Show on map" button or by starting a story in dialogue (OSt:168). No independent toggle, no multi-track. |
| Story text paragraph | | Backed | `Instruction` + extra journal lines (OJ:72-76); mockup string is paraphrase, not in data. |
| Rewards "ON COMPLETION" | Supply contracts, Artisan orders (journal) / coins + skill XP + item (quests) | Backed (local) / Contradicts (main) | Local rewards `rewardCoins/rewardXp/rewardSkill` shown as "Reward: N coins / M Skill XP" (OJ:82). Main story pays per stage (5c/50 XP, 20 XP per bar and 30 XP sword, 15c/100 XP, 20c/100 XP) AUL:36-39. **Mockup main reward "30 coins, +30 Combat XP, Warden blade" is wrong**; Warden blade is forged (Smithing 5), not a reward. Supply contracts reward 10c/40 XP (AUL:40). |
| Quest-list pips and place text | | Backed (pips) / Missing (place) | Pips from step index. |
| Quest log header "N active . 0 completed" | counts all 4 as active | Backed (derivable) | Not-started stories are not "active" in game semantics ("Not started / Speak with X to begin", OJ:83). |
| Atlas link | | Backed | `SetMapExpanded(true)` (OJ:42, key M OathmereMap.cs:132). |
| Quest log footer lock "Artisan orders open at Smithing 5" | | Contradicts | Real gate: Smithing 3 + stage 4 (world.json recipe artisan_contract). |

## Part B. Game UI not in the mockup

- **Body paging** "Page x / y" with Previous/Next (OJ:99-113, StoryPanelLayout.Pages SPL:11).
- **Tracked-objective HUD tile** top-left: "[J] Title" + clipped instruction; clicking opens the journal (OCA:50-73, OCS:147). Mockup includes `RsQuest` only as import (not audited).
- **Primary action label switching** "Open backpack" vs "Show on map", hidden for completed stories (OJ:79-84, 115).
- **"Not started" and "Completed"** body states with copy (OJ:83-84).
- **Reconnect fallback** text when offline (OJ:71, OCA:60).
- **Pending reward / receipt flow**: story completion needs claim ("Claim your pending rewards first", World.cpp:532; receipt message World.cpp:536).
- **Story start/advance via dialogue action** (OSt:161-168), not via journal. Mockup has no way to see a quest become active.
- Compact layout rows and font 12/14 (SPL:9-10, 34).

## Part C. Behaviour differences

- Mockup selection = click a list row; game = Prev/Next cycle through main + 3 stories (journal selector 32 px buttons).
- Track: mockup toggles per quest; game tracks exactly one and changes it as a side effect of "Show on map"/starting dialogue.
- Mockup main story is "step 2 of 5" with a rich step track; game has only the current instruction (derived each frame from counts), so history ("done" ticks) of Smelt/Forge sub-steps is not stored (a forged-then-sold sword would regress it; AUL:13 uses current inventory).
- Mockup list rows include non-story entries (contracts, locked recipe); game has none.
- RsJournal docked (240 + 432) vs RsQuests modal 980x640 with dimming backdrop: pick one; game has a single docked panel (OCS:99).
- Keys: J only (OCS:141). No `Esc`-only path beyond OI:275.

## Part D. Sample-data warnings

- Main story reward and "Warden blade" (above); rewards "30 coins, 30 XP".
- Story "A Light in the Mire" title is real? `JournalObjective` stage 2 title is "CLEAR THE MIRE"; stage 0 "REPAIR THE VILLAGE"; **"A Light in the Mire" appears only as the offline fallback line** (OCA:60). Confirm naming before adopting as the story title.
- Journal sample: stage 1 with ore 7, logs 12 (fine) while Skills sample has Smithing 12 and Combat 19; quest log tracks a local story with `at:1` while main also at step 1, all valid but personas conflict across screens.
- Local stories texts/givers/rewards copied correctly from world.json (verified: empty_hearth 10c/25 XP woodcutting, safe_cutting 18c/60 XP mining, names_in_stone 12c/40 XP smithing).
- "Artisan orders open at Smithing 5" (real 3). Mockup `PACK` bread 4, ore 7 fine.
- Local-story roles "village guide" (Elowen) invented.
- Journal list "locked until the Warden story is done" matches stage-4 gate (correct).

## Counts

Backed 17, Presentational 4, Missing/Contradicts 9 (region/place, independent tracking, filter tabs, contract rows, main-story steps incl. Return, main rewards, artisan gate, completed-count, Elowen role).

## Top risks

1. Main-story step track and rewards do not match the real five-stage staged data; the track would need an authored stage/step list (server-agnostic but new data) and corrected rewards.
2. Per-quest tracking and filter tabs imply new client state (and probably persistence); game has a single `TrackedStory`.
3. Contract rows and region labels have no data source; porting them 1:1 means fabricating content or extending world.json.
