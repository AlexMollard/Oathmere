# HUD shell gap audit (Ember Forge)

Mockups: RsPlay, RsHud, RsMinimal, RsQuest, RsRibbon, RsChat (minimap is in `minimap.md`).
Game owners: OathmereClient.cs, HudLayout.cs, VillageHudLayout.cs, OathmereActivityHud.cs,
ActivityUiLogic.cs, ChatUiLogic.cs, OathmereSocial.cs, OathmereSocialUi.cs (all under `game/scripts/`).
Categories: Backed = game data/behaviour exists; Presentational = visuals only; Missing = needs new data/system.

## 1. Element table

| Element | Mockup detail | Cat | Notes |
|---|---|---|---|
| Quest tracker frame, "STORY" kicker | 330x196, left rail, teal diamond | Presentational | Game objective box is 260x60 (HudLayout.cs:35); copy is "[J] Title" (OathmereClientAdventure.cs:67). |
| Story title "A Light in the Mire" | H2 above steps | Backed | String exists only as the offline fallback (OathmereClientAdventure.cs:60); tracker never shows a story name today. |
| Step checklist (done / current / upcoming, 4 rows) | check, diamond, hollow diamond | Missing | Game exposes ONE goal, `CurrentJourney()` (OathmereJourney.cs:17, AdventureUiLogic.cs:8-31). No completed or upcoming list; needs a stage-to-steps table. |
| Current step title + sub-hint | "Smelt a copper bar..." / "2 copper ore + 1 willow log" | Backed | `JourneyGoal.Title/Instruction` (AdventureUiLogic.cs:5). Copy differs, see section 4. |
| Done-step strike-through | "Repair Willowmere" struck | Missing | Derivable from `AdventureStage` (OathmereClientAdventure.cs:77) but not modelled per step. |
| "Journal [J]" button | opens Journal | Backed | J key OathmereClientSkills.cs:141; click on tracker opens Journal :147. |
| XP tracker pill (top centre) | skill icon, "Woodcutting 2", bar | Missing | No always-on XP widget. Data: `skillXp`, `skillLogic.Level/Progress` (SkillUiLogic.cs:45; OathmereClientSkills.cs:116). "Last trained skill" is new state. |
| XP numbers "120 / 150 XP", bar 70% | absolute XP vs next threshold | Backed | progression.xpThresholds [0,50,150,...] in world.json; (120-50)/100 = 70% matches `Progress`. |
| "+10 XP" floating gain | teal text under pill | Backed | `ActivityReceiptTracker` xp delta (ActivityUiLogic.cs:39); needs its own timer (`receiptNotice`, OathmereActivityHud.cs:15). |
| Backpack panel frame, "BACKPACK", close X (B) | 240px panel, 4x7 grid | Backed / Presentational | Title text OathmereInventory.cs:194. Desktop has NO close: backpack is a permanent dock (`BackpackVisible`, OathmereInventory.cs:15). Belongs to the inventory audit too. |
| 28 slots, icon + count, selected glow | 4 columns x 7 | Backed | OathmereInventory.cs:160-193; selection colour :190. |
| Coins footer "248 coins" + icon | gold number, coin icon | Backed | "Coins N" / "N +M held" (OathmereHudTheme.cs:102). Icon is Presentational. |
| Slots used "8 / 28" | footer | Backed | `Bag {InventorySlotsUsed}/28` (OathmereClient.cs:793). Sample value is wrong, see section 4. |
| Right-click menu | "CHOOSE OPTION", Use/Drop/Examine/Cancel | Backed | OpenInventoryMenu (OathmereInventory.cs:312-323); header is the item name, action set differs. |
| Receipt chip | "+1 Willow logs . +10 Woodcutting XP" | Backed | `ActivityReceiptTracker.Observe` (ActivityUiLogic.cs:33-44), shown as "GAINED" (OathmereActivityHud.cs:101-102,120). |
| Activity card title + percent | "Cutting willow logs 60%" | Backed | Heading/Detail (ActivityUiLogic.cs:25-26), `ActivityProgress` (OathmereActivityHud.cs:95). |
| Activity progress bar | teal fill | Backed | `activityFill` (OathmereActivityHud.cs:97). |
| Activity "Stop" button | in the card | Backed | Command exists (`SendCommand("stop")`, OathmereActivityHud.cs:65) but the widget is force-hidden (:93, layout Stop default ActivityUiLogic.cs:19). Real Stop lives in the chat header (OathmereUiFlow.cs:59). |
| Ribbon frame (7 icon buttons) | bottom-right column, 52px | Presentational | No ribbon today. Game uses sidebar tabs Bag/Skills/Journal (HudLayout.cs:22-26) plus a separate Gear button (OathmereWardrobe.cs:56). |
| Ribbon: Backpack (B) | toggle | Backed / Missing key | `BackpackOpen` (compact only). No B key anywhere. |
| Ribbon: Skills (K) | toggle | Backed | OathmereClientSkills.cs:140. |
| Ribbon: Gear (G) | toggle | Backed / Missing key | `gearToggle` click only (OathmereWardrobe.cs:168). |
| Ribbon: Journal (J) | toggle | Backed | OathmereClientSkills.cs:141. |
| Ribbon: Party (P) + red badge | badge dot | Backed / Missing key | Badge = invites pending (`social.Invites`, OathmereSocialUi.cs:174 shows "!"). No P key. |
| Ribbon: Atlas (M) | toggle | Backed | OathmereMap.cs:132. |
| Ribbon: Game menu (Esc) | toggle | Backed / Missing key | `SessionOpen` via Menu button (OathmereUiFlow.cs:41). Esc only closes layers, never opens (OathmereInventory.cs:271-277, OathmereUiFlow.cs:48). |
| Ribbon: Close all panels (Shift+Esc) | button | Missing | No "close everything" action; each panel has its own Set*Open. |
| Ribbon: Hide UI (F10), "UI hidden" toast, eye restore button | RsPlay `hidden` state | Missing | No hide-UI flag, no F10 (only K, J, M, Enter, Esc, Home, Tab, arrows are read). |
| Active-panel highlight + diamond | teal glow | Presentational | `StyleTab` (OathmereClientSkills.cs:99). |
| Chat panel frame | 500x236 | Presentational | Game panel is `HudLayout.Bottom` 568x210, rows 7 (12 expanded), ChatUiLogic.cs:41-60. |
| Channel tabs | All, Near, World, Party | Backed | ChatUiLogic.cs:21 order is Near, World, Party, All; labels Nearby/World/Party/All (OathmereSocial.cs:64). |
| Party tab unread badge "2" | red pill | Missing | Only a scroll-back counter `chatUnread` (OathmereSocialUi.cs:146); no per-channel unread. |
| Collapse chevron / collapsed chat (RsMinimal) | fading last 3 lines + pill input | Missing | No collapsed or auto-fade mode. Game "More/Less" only changes row count (OathmereSocialUi.cs:111). |
| Coloured chat runs ("[World] Wren:" blue, XP teal, level gold, system red) | per-span colour, bold | Missing | `chatLog` is ONE text entity, one colour, newline-joined (OathmereSocial.cs:42; OathmereSocialUi.cs:154). Needs rich text or per-row entities. |
| Message content (system, world, near, receipts) | 6 sample lines | Backed (partial) | Tags are `[N]/[W]/[P]/[System]` (ChatUiLogic.cs:82). Gather XP lines and level-up lines are NOT written to chat. |
| Input row chip "NEAR" | channel chip | Backed | `ChatChannel` (OathmereSocial.cs:18); chip is new visual. |
| Input label "Traveller:" | display name | Backed | `DisplayName` (OathmereSocial.cs:12). |
| Placeholder "Press Enter to chat" | | Backed | Game: "[nearby] Enter to chat..." (OathmereSocialUi.cs:128). |
| RsMinimal composition | quest + minimap + ribbon + collapsed chat | Missing | No HUD density/"minimal" mode. |
| RsPlay: bag and stub panels share one anchor | right:74 bottom:18 | Presentational | Game detail panels are centred modals (HudLayout.cs:37). |

Tally (40 rows): Backed 26 (4 of them only the action; the B, G, P and Esc key binds are Missing), Presentational 5, Missing 9.

## 2. In the game today, NOT in the mockup (port would drop them)

1. **Player name and equipped-weapon socket** in the vitals header (HudLayout.cs:27,31; OathmereHudTheme.cs:96,100; OathmereHudViewport.cs:14).
2. **Connection status line** "N online / M nearby" / "Reconnecting..." / "Offline / progress saved" under the map (OathmereClient.cs:788; HudLayout.cs:33).
3. **Menu/Close and Stop buttons in the chat header** plus the World Connection panel: rename, Reconnect, Disconnect (OathmereUiFlow.cs:14-67; OathmereSocialUi.cs:122-123,130).
4. **Activity banner states**: APPROACHING, SMELTING/SMITHING/TRADING/DELIVERING, LOW HEALTH (<=25%, bread hint), LEVEL UP, RECOVERED, MIRE SLAM / MOVE CLEAR countdown, WARDEN RECOVERING, RECONNECTING/OFFLINE (OathmereActivityHud.cs:98-116; ActivityUiLogic.cs:25). Mockup has only progress + receipt.
5. **Combat target frame** top centre (HudLayout.cs:30; OathmereCombatPresentation.cs:171). It collides with the mockup XP pill position (top 14, centred).
6. **World-space UI**: enemy plates, station and NPC hover labels, speech bubbles, player name colours for party (OathmereSocial.cs:104-111; OathmereSocialUi.cs:161-168; OathmereAdventure :72-73). Obstacle rects for label placement use `hud.Map/Vitals/Region/Objective/Sidebar` (OathmereSocialLabels.cs:42) and must be repointed to the new rects.
7. **Hover/action hint** shown in the chat input row (OathmereSocialUi.cs:124-128), e.g. "Eat Fresh bread / right-click for more".
8. **Item tooltip** with wheel scroll (OathmereInventory.cs:228-263).
9. **Chat reader controls**: Older / Newer / Latest(+N), wheel scroll, More/Less expand, 64-message cap (OathmereSocialUi.cs:62-65,85-88; SocialState.cs:41). Mute list, `/unmuteall` (OathmereSocialUi.cs:47).
10. **Party roster popup**: "Party n/4", Accept/Decline/Next/Leave, auto-open on invite (OathmereSocialUi.cs:71-84,170-183; OathmereSocial.cs:121). Mockup moves party to the ribbon + RsParty; accept/decline must exist there.
11. **Backpack extras**: paging beyond 28 ("1/2 / no drag"), pending coins "+N held", weapon socket, drag/drop gestures (OathmereInventory.cs:194-201; OathmereHudTheme.cs:102).
12. **Layout tiers** Compact / Small / Tiny and canvas scale (HudLayout.cs:8-10, MinimumDesktopHeight 660; HudViewport.cs:10). Mockup is 1280x720 only.
13. **Region name** at top-left (`titleText` set to `CurrentRegion`, OathmereMap.cs:173). Mockup moves it to the minimap plate (see minimap.md).
14. **Keyboard UI mode** (Tab focus), camera keys Home/arrows/wheel/middle-drag (OathmereClient.cs:374-403).

## 3. Behaviour and interaction differences

- **Backpack**: desktop dock is always visible unless Skills/Journal/Recipe is open (OathmereInventory.cs:15); mockup toggles it with B and an X. Compact mode already toggles via the Bag tab (OathmereClientSkills.cs:144).
- **Keys**: game reads K, J, M, Enter, Esc, Home, Tab only. B, G, P, Shift+Esc, F10 and Esc-opens-menu are new. Esc currently closes the top layer in order: context menu, selected item, skills/journal (OathmereInventory.cs:271-277), session (OathmereUiFlow.cs:48), map (OathmereMap.cs:132).
- **Panel exclusivity**: ribbon implies one active panel. Game panels exclude each other through `SetSkillsOpen/ResetWardrobe/SetMapExpanded`, but Gear keeps the backpack visible (OathmereInventory.cs:15).
- **Chat tab order/default**: game default filter is All (`chatFilter=3`, OathmereSocialUi.cs:20), send channel "nearby" until a tab is chosen; clicking a tab also switches the send channel (:66-70). Party tab without a party blocks send (:48).
- **Chat limits**: single line, 240 UTF-8 bytes, no control chars (ChatUiLogic.cs:24-35).
- **Chat in modals**: history hides and the dock collapses to a 38px input bar while any modal is open; compact hides it entirely (ChatUiLogic.cs:13-19). Mockup keeps full chat.
- **Stop**: mockup puts Stop in the activity card; game keeps it in the chat header and shows it only when `CurrentAction` is not idle (OathmereUiFlow.cs:59).
- **Activity card visibility**: game shows it only while working, warning, or after a receipt (`ActivityExpanded`, OathmereActivityHud.cs:29), placed above the chat (ActivityUiLogic.cs:14). Mockup shows it bottom centre, always.
- **Tracker click**: clicking the objective opens the Journal (OathmereClientSkills.cs:147); objective hides in Tiny or Compact+activity (OathmereHudViewport.cs:16).
- **Right-click menu**: keyboard nav (Home/End/Up/Down/Enter, OathmereInventory.cs:424-436), wheel scroll (:282), outside click closes (:290). Actions are Unequip/Equip/Eat/Use/Drop one/Drop stack/Examine/Cancel (:315-323); mockup lists Use/Drop/Examine/Cancel.
- **Hide UI (F10)**: any hidden state must also stop `PointerOnHud()` (OathmereClient.cs:767) swallowing world clicks and keep world labels logic (`WorldLabelsVisible`, OathmereUiFlow.cs:10) coherent.
- **Offline**: `ReadActivitySnapshot` resets run/action state when disconnected (OathmereActivityHud.cs:78-80); ribbon and tracker need an offline presentation (tracker text "Reconnect to continue your adventure.", OathmereClientAdventure.cs:60).

## 4. Sample-data warnings (mockup values that contradict the game)

- "Willow logs" everywhere (bag, menu, chip, chat): the item is named **"Logs"** (world.json items id `log`; icon file is willow_logs.png). Bread is **"Fresh bread"**; others match (Copper ore, Copper bar, Bronze axe/pickaxe/sword).
- **Bag stacking**: the game does not stack non-coin items; `SlotCount` counts every unit as a slot (InventoryUiLogic.cs:45). Sample bag (12 logs, 7 ore, 2 bars, 4 bread, 3 tools, coins) would use 29 slots, not "8 / 28", and would spill onto page 2.
- **Quest vs bag**: tracker says "Smelt a copper bar" while the bag holds 2 Copper bars. Game rule `bars>=2` gives "Forge a copper sword / Use 2 bars at the village anvil" (AdventureUiLogic.cs:14).
- Quest copy: game says "Smelt copper bars / At the furnace: 2 ore + 1 log per bar" (:17) and "Forge a copper sword" (:14), not "Forge a sword". Story has stages 0-4: Repair Willowmere, Prepare a blade, Clear the mire, **Return to Elowen** (missing from mockup), then the endless "Village protector" supply-order loop (AdventureUiLogic.cs:27-30,34-41).
- Chat: **Wren** and **Tamsin** are NPC residents (world.json residents 104, 113); NPCs do not post to World/Near chat. "Welcome to Willowmere. Meet Guide Elowen beside the fountain." and "You get some willow logs." are not produced by client or server. Real system lines are server messages such as "Equipped X." and "Ate bread, restoring up to 25 health." (World.cpp:1123,1156). "Copper Scar" is a real location (world.json). Tag style is `[W]`, not `[World]`.
- Party "2 unread": party chat unread is not tracked; party size cap is 4.
- XP sample is consistent (Woodcutting L2 at 120 XP; L2 unlock "Faster chopping" exists), but a level-up line with "+10 XP" lines after it implies a timeline the game never writes to chat.
