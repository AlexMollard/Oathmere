# Gap audit: Game menu (RsMenu)

Game owners: `game/scripts/OathmereUiFlow.cs` (UF), `OathmereConnection.cs` (OC), `OathmereSocial.cs` (OS, name apply), `OathmereHudViewport.cs` (HV). Server: `rename` in `server/Social.cpp`.
Line numbers are per file.

## Part A. Element table

| Element | Mockup detail | Category | Notes |
|---|---|---|---|
| Panel chrome, title "GAME MENU" | Window + gear icon | Presentational | Game panel is titled "WORLD CONNECTION" in Cinzel (UF:16,24); it is a small panel, not a two-pane window (HudLayout `Session`, UF:23). |
| Close X "(Esc)" | Button | Backed | Esc closes (UF:48); header toggle reads "Menu"/"Close" (UF:60; OathmereSocialUi.cs:130). |
| Resume (Esc) | Rail button | Backed | Same as Close (UF:39-42, 48). |
| Rail: Interface | Current section | Missing | No Interface settings section; the game panel has no tabs. |
| Rail: Graphics | Link to RsSettings | Missing | No settings store or UI. Backlog item "Settings" (docs/ui/2026-12-02-ember-forge-later.md). No graphics, audio or controls options exist in game/scripts. |
| Rail: Audio | Link to RsSettings | Missing | Same. |
| Rail: Controls | Link to RsSettings | Missing | Same. |
| Rail: Appearance | Link to RsAppearance | Backed (action) | `AppearanceOpen=true` exists (OathmereWardrobe.cs:202) but is reachable only through the Gear panel. Needs a second entry point. |
| Disconnect | Red button | Backed | `disconnectButton` -> `Leave("Disconnected...")` (UF:51). Visible only when connected or auto-reconnecting (UF:57). |
| UI scale slider 75-150% | Range + "100%" | Missing | Scale is derived from the viewport (`HudScale=next.Scale`, HV:45; reference canvas, HV:32). No user setting or stored preference. |
| Chat opacity slider | 0-100%, 90% | Missing | No opacity control; chat panel uses fixed `FramedPanel` skin (OS:54-57). |
| "Show on screen" toggles (8) | Story tracker, Minimap, XP tracker, Party frames, Names above heads, XP drops, Activity receipts, Ribbon hotkeys | Missing | No HUD-visibility settings or store. Related partial state: `ActivityExpanded` (OathmereActivityHud.cs:92) and `WorldLabelsVisible` (UF:10, automatic only). Party frames and Ribbon hotkeys do not exist as game features yet. |
| Key hint "Hide UI - F10" | kbd chip | Missing | No `F10` handler (no `Key.F` use in game/scripts). |
| Key hint "Close all - Shift+Esc" | kbd chip | Missing | Esc closes one layer at a time (UF:48). |
| Key hint "Chat - Enter" | kbd chip | Backed | `Key.Enter` focuses chat (OathmereSocialUi.cs:55). |
| World connection: "12 travellers online - 3 nearby" | Live counts | Backed | `SocialOnlineCount / SocialNearbyCount` (UF:61; OS:119). |
| "Progress saves with this world" | Reassurance line | Backed | Same text appears in game (UF:61). |
| Online status dot | Green dot | Presentational | Game derives connected/reconnecting/offline text (UF:61). |

## Part B. In the game today, NOT in the mockup (the port would drop these)

- **Traveller name text box** with label "TRAVELLER NAME" (`nameBox`, `sessionNameLabel`, UF:18,56; created OathmereClient.cs:705, max 32 chars). The mockup's login hint says "You can change it later in the game menu", but the menu mockup has **no name field**.
- **Primary button "Apply name" / "Reconnect"** (`reconnectButton`, UF:49-50,58): while connected it sends `rename` (`ApplyDisplayName`, OS:171-175, validates with `VillageProtocol.TryNickname`); offline it calls `Join()` (OC:17).
- **Enter in the name box** submits (UF:49-50).
- **Offline and recovery copy**: "You are offline. Reconnect..." and "Reconnecting in Ns / Disconnect to stop retries." (UF:61; ConnectionRecovery.cs backoff 1,2,4,8,16,20 s). The mockup has only a connected state.
- **Feedback strip** (bottom message panel) with speaker/WORLD heading (UF:62-66). Not part of the menu panel but UF owns it.
- **Stop action button** (`stopButton`, UF:45,59) shown beside the header toggle while an action runs.
- **Name persistence**: preferred name saved to `oathmere_name` and restored (OS:157-161,169-170), with warning text if the device cannot store it.
- **Muted-names housekeeping** (`/unmuteall` in chat, OathmereSocialUi.cs:47) not surfaced anywhere in the mockup.
- **Closes other panels when opened** (skills, backpack, UF:41) and is blocked while map, wardrobe or context menu is open (UF:38).

## Part C. Behaviour and interaction differences

- **Shape**: mockup is a full settings hub with a rail. Game is a single modal about the connection. Rail entries other than Resume, Appearance and Disconnect have no backing screen.
- **Where Appearance lives**: game = Gear tab > Appearance (OathmereWardrobe.cs:202). Mockup = Menu rail. Pick one owner; do not duplicate open logic.
- **Name editing**: moved from menu (game) to login only (mockup). Removing it from the menu would leave no way to rename in-world; the server `rename` command and OS:171-175 would be orphaned.
- **Disconnect** disappears while offline/not retrying (UF:57); mockup shows it always.
- **Esc layering**: closes just this panel (UF:48). Mockup's "Close all (Shift+Esc)" is new.
- **Persistence of toggles/sliders**: needs a client preferences store; the only existing local stores are `SaveData` keys for name, mutes and resume credential (OS:138,144,169; OathmereClient.cs:448).

## Part D. Sample-data warnings

- "12 travellers online, 3 nearby": plausible; real values come from `onlineCount` and the visible actors (`social.ReadSnapshot`, SocialState.cs). `nearby` counts actors within the snapshot, not the 24 m chat radius.
- UI scale 100% / chat opacity 90% / "Activity receipts" off / "Ribbon hotkeys" off are defaults with no game counterpart.
- Toggle "Party frames on" assumes frames that do not exist yet (see party audit).
- "Names above heads" maps loosely to `WorldLabelsVisible` (UF:10), which is automatic, not a setting.

## Tally

18 rows: Backed 7 (Appearance link needs a second entry point), Presentational 2, Missing 9 (Interface, Graphics, Audio, Controls rails; UI scale; chat opacity; HUD toggles; F10; Shift+Esc; all of them need a new preferences store). Top risks: name field and Apply/Reconnect missing from the mockup (breaks rename and offline reconnect); all settings controls need a new preferences store; Appearance has two competing entry points.
