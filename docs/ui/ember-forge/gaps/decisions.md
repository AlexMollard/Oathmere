# Ember forge port: gap decisions

Status: approved by Alex on 2 December 2026, with the four answers at the end.

This page summarises the per-screen audits in this folder. Each audit sorts every mockup element into one of three groups: backed by game data, presentational only, or needing a system the game lacks. The baselines for comparison are in `logs/oathmere/2026-12-02-ember-baseline/` (native and WebGPU).

## Rule 1: the mockup's look, the game's data and controls

Every screen takes its layout, materials, fonts and icons from the Ember forge mockup. What it shows and what it does come from the game. Where they disagree, the game wins. Where the mockup invents data, the port leaves that element out (plan: "Missing data").

## Rule 2: nothing the game does today is dropped

The mockups leave out working features. Each one moves into the Ember layout:

- **Party:**
  - Invite Accept, Decline and Next, with the 20-second countdown.
  - Invite stays the world right-click action.
- **Menu:**
  - The traveller name box with "Apply name".
  - Reconnect, Stop, Disconnect.
  - The connection line: online and nearby counts, or "Reconnecting".
- **Login and connection** (the join at startup becomes the new login gate; see the answers at the end):
  - Automatic reconnect (1, 2, 4, 8, 16, then 20 s) with its countdown.
  - The device-bound resume credential.
- **Minimap and Atlas:**
  - Click-to-walk, right-click preview, and the title opening the Atlas.
  - Party, destination and resident markers.
  - Pan, wheel zoom, Fit world, Find me, Objective.
  - Atlas clicks select a place, and Travel commits.
- **Dialogue:**
  - The story action ("Offer help", "Hand over supplies", "Continue").
  - "About this place", "Goodbye", paging, item progress lines and the story title.
- **Crafting:**
  - The panel stays limited to its own station's recipes.
  - The three blocked reasons, in their current order.
- **Appearance:**
  - Cancel, the "Saving" state and the offline guards.
  - Entry stays through Gear.
- **HUD:**
  - Activity banners: low health, level up, Mire Slam countdown, recovered, offline.
  - The combat target frame.
  - Player name and weapon socket.
  - The Compact, Small and Tiny layout tiers.
- **Backpack:** click actions, the right-click menu and drag. Items don't stack.
- **Journal:** arrow cycling, a single tracked story, and the real story stages, including "Return to Elowen".
- **Skills:** the 4 real skills with a level cap of 20, and all 11 combat unlocks.

## Rule 3: the Atlas keeps the game's orientation

The game draws +z at the top: Rookwood is in the lower left (baseline `native/normal-08-world-map.game.png`). The mockup has it upside down. The port keeps the game's orientation, matching the minimap, and keeps the game's ±120 bounds with equal axis scaling.

## Left out: needs a new system (backlog)

None of these are drawn, not even as disabled placeholders.

| Screen | Left out |
|---|---|
| HUD | Multi-step quest checklist beyond the real stages; XP lines in chat that the server never sends |
| Minimap | — (see questions) |
| Backpack, shop | Sort; "x N owned"; "Buy and wear" |
| Gear | Off-hand slot; outfit sets; WHEN HIT table (the client has no creature damage data) |
| Skills | 7 extra skills; type filters; unlock icons |
| Journal | Contracts list; filter tabs; region labels; per-entry tracking |
| Party | Combat level; "..." member menu; Nearby list; HUD party frames |
| Dialogue | Numbered replies and 1–4 keys; portraits |
| Atlas | Category filters, count badges, kinds, danger tags, the HERE row |
| Crafting | Quantity stepper, Max, job queue; Furnace/Anvil tabs |
| Appearance | Rotate and zoom preview |
| Menu | Graphics, Audio, Controls; UI scale; chat opacity; the 8 HUD toggles |
| Login | Server status, ping, settings link, quit |

## Alex's decisions (2 December 2026)

1. **Chat colours: added to Phase 1.** The engine gains per-run text colour, so chat can colour channel tags and system lines as the mockup does.
2. **Client-only additions: built in this port.**
   - Hotkeys: B, G, P, Esc to open the menu, Shift+Esc to close all.
   - F10 hides the UI. Hidden UI must not swallow world clicks.
   - Atlas place search.
   - Randomise appearance.
   - On the minimap: a facing arrow and an objective marker.
   - The top-centre XP pill. It must not collide with the combat target frame.
3. **Login screen: added as a new pre-join gate.**
   - It has guest name entry, connecting (with Cancel) and failed (with Back).
   - It validates the name with `VillageProtocol.TryNickname`, counting UTF-8 bytes, and includes the lone-surrogate error.
   - The device resume credential and automatic reconnect after a drop stay as they are.
   - A returning device may still need to pass through the gate. Settle this in the login screen's port.
4. **N stud: snaps the camera to face north.** This is a client camera action, and the stud becomes a real button.
