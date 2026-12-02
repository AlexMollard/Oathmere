# Gap audit: Dialogue (RsDialogue)

Game owners: `game/scripts/OathmereStories.cs` (OST), `LocalStoryRules.cs` (LSR), `StoryPanelLayout.cs` (SPL), `OathmereWardrobe.cs` (OW, HUD hide). Data: `game/assets/world/world.json` (`residents`, `localStories`). Server: conversation text is server-authored (`conversation.text`, LSR:89-93).
Line numbers are per file.

## Part A. Element table

| Element | Mockup detail | Category | Notes |
|---|---|---|---|
| Focus vignette | Dark wash over world | Presentational | Game has none; dialogue sits on its own canvas, sort bias 15 (OST:46-47). |
| Slab chrome (4 corner ornaments) | Bottom-centred panel | Presentational | `StoryPanelLayout.Dialogue` (SPL:44) places it bottom-centre, max 520 wide (OST:70). |
| Portrait | 110x118 SVG, "placeholder" | Missing | No portrait art or field per resident (residents have id, name, role, dialogue only). Needs 16 portraits or a generic bust. |
| Speaker name | "Tamsin" (Cinzel) | Backed | `ResidentName(DialogueTarget)` (OST:31,128); title font Cinzel (OST:49). |
| Role line | "QUARTERMASTER" | Backed | `residentRoles` from world.json `role` (OST:40); game capitalises first letter only (OST:67). Uppercase is presentational. |
| Speech paragraph | One long paragraph | Backed | `conversationText` (server) or the resident `dialogue` text when "About this place" is on (OST:128). |
| Responses list | 4 numbered buttons | Missing | The game has no response tree. It has one primary action, "About this place", and "Goodbye" (OST:54,129-148,153-161). The four mockup lines are invented content. |
| Response 1 "What does the village need most?" | numbered | Missing | No branching dialogue data or server step. |
| Response 2 "Where can I mine copper?" | numbered | Missing | Same. Tamsin has no story (see warnings). |
| Response 3 "Tell me about Elowen." | numbered | Missing | Nearest real thing is "About this place" (OST:158) which shows the resident's `dialogue`. |
| Response 4 "Goodbye." | numbered | Backed | `dialogueClose` button "Goodbye" (OST:54), Esc (OST:153). |
| Key hints "Press 1-4 or click" | Footer | Missing | No digit-key handling in `HandleDialogueInput` (OST:150-171). |
| Key hint "Esc to leave" | Footer | Backed | OST:153. Also sends `stop` if a walk is pending (OST:155). |
| Divider rule | Thin line | Presentational | |
| Chat collapsed to one line | "[World] Wren: ..." | Presentational (verify) | Game docks chat as a modal-dependent panel (`SocialModalOpen` includes `DialogueOpen`, OathmereSocial.cs:29); but see Part C: the whole HUD canvas is hidden during dialogue, so no chat line is shown today. |
| Quest tracker, minimap, bag, ribbon visible behind | HUD stays | Presentational | Game hides the HUD canvas while dialogue is open (OW:125: `hudVisible=!AppearanceOpen && !DialogueOpen`). Port must either keep that or move these widgets onto the dialogue canvas. |

## Part B. In the game today, NOT in the mockup (the port would drop these)

- **Story title line** above the body (`dialogueStory`, gold) when a story is active (OST:50,141).
- **Primary action button** with state: "Offer help" / "Hand over supplies" / "Continue" / "Open journal", and "Approaching..." while pending (OST:129-133,147-148,161-169). This is the only way to advance the village stories.
- **Item requirement lines** "Copper bar: 1 / 2" appended to the body (OST:137).
- **"About this place" / "Back to story" toggle** (OST:146,158).
- **Paging**: Previous / Next buttons and "n / m" label when text exceeds the slab (OST:143-145,159-160; SPL:44 `Pages`). Server text can be up to 2048 chars (LSR:92), so paging is required. The mockup assumes one short paragraph.
- **Overflow handling**: title/role/story wrapped to 2 rows, spill into the body (OST:71-83).
- **Pending state and lock**: action disabled while `storyPending>0` or offline (OST:147).
- **Auto-close on disconnect** (OST:126) and on other panels opening (OathmereStationRecipes.cs:45 closes dialogue).
- **Journal hand-off**: when the resident has no story, the action opens the journal (OST:164).
- **Small-screen layout** (`StoryPanelLayout.Font/LineHeight`, OST:70).

## Part C. Behaviour and interaction differences

- **Interaction model**: mockup is a branching chat with 4 replies. Game is "read, then one action". The server owns `story` commands keyed by (story id, step) (LSR:63-67) and the conversation text; the client cannot invent replies.
- **Keyboard**: mockup 1-4. Game: Esc only; no keyboard activation of the action. Digit hotkeys need new input code, and must not collide with chat focus or other number-key uses.
- **HUD visibility**: mockup keeps the HUD; game hides it entirely (OW:125, OST:96 re-enables it on close).
- **How it opens**: server pushes `conversation` in the snapshot after interacting with a resident (OST:112-121); it also closes map, wardrobe, session menu, context menu (OST:119). Revision gate prevents re-open after close (OST:95,115).
- **Walk-to-speak**: "Approaching..." shows while the character walks to the NPC (OST:148, `storyPending=4`).

## Part D. Sample-data warnings

- Tamsin's speech line is verbatim the resident's authored `dialogue` (world.json id 113). In the game that string is the **"About this place"** text, not the opening conversation text.
- **Tamsin has no story**: she is not a giver and not a step resident in any of the 3 `localStories` (empty_hearth, safe_cutting, names_in_stone). The primary action would read "Open journal" (OST:129,164).
- Reply "Where can I mine copper?" implies Hedd/Tovin content (ids 108, 109, safe_cutting); Tamsin does not say that.
- "[World] Wren: anyone heading to the Copper Scar?" uses the resident name Wren (logger, id 104) as a player. Copper Scar is a real landmark (75, -71).
- Bag panel + ribbon "bag" active during dialogue: the game does not close the backpack on dialogue open (OST:119 resets wardrobe, map, session menu only) but hides the whole HUD canvas (OW:125), so the bag is invisible today.

## Tally

16 element rows: Backed 5 (name, role, speech, Goodbye, Esc), Presentational 5 (vignette, chrome, divider, chat line, HUD-behind), Missing 6 (portrait, responses list, responses 1-3, 1-4 key hint). Top risks: response tree does not exist (needs server design or a reduced mapping to action/About/Goodbye); mockup drops paging, story action and item progress; HUD-visibility contradiction.
