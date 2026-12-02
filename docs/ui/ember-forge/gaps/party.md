# Gap audit: Party (RsParty)

Game owners: `game/scripts/OathmereSocialUi.cs` (SUI), `PartyPanelLayout.cs` (PPL), `OathmereSocial.cs` (OS), `SocialState.cs` (SS), `OathmereSocialMap.cs` (OSM); server `server/Social.cpp` (SC).
Line numbers are per file. Backed = real data or behaviour exists. Presentational = visuals only. Missing = needs data or a system the game lacks.

## Part A. Element table

| Element | Mockup detail | Category | Notes |
|---|---|---|---|
| HUD party frames: list | Pills under the quest tracker, other members only, stay when panel closes | Missing | No HUD frames today. Only the world name label turns cyan for party members (SUI:161-168) and the map gets a marker (OSM:32-41). |
| Frame: portrait initial | Round tinted disc with first letter | Presentational | Initial derived from name; no portraits exist. |
| Frame: name | Short name | Backed | `SocialMember.Name` (SS:7). |
| Frame: combat level | Red sword icon + number | Missing | `SocialMember` has no level (SS:7: Id, Name, Position, Health, MaxHealth, Online). Server party snapshot sends only id, name, x, z, hp, maxHp, online. |
| Frame: HP bar | Width = hp%, colour by threshold | Backed | `Health`/`MaxHealth` (SS:7); client validates maxHp==100 (SS ReadSnapshot). Bar colours are presentational. |
| Panel chrome, corner ornaments | 3 decorative spans | Presentational | Replaces `FramedPanel` (OS:47). |
| Title "PARTY" | Heading | Backed | Game text "PARTY n/4 (* leader)" (SUI:179). |
| Count "3/4" | Members / 4 | Backed | `social.Members.Count` (SUI:174,179). Server cap 4 (SC accept: `members.size() >= 4`). |
| Close X "(P)" | Close button | Backed (click) / Missing (P key) | Close = toggle button (SUI:71), Esc (SUI:74), click outside (SUI:83). There is no P hotkey anywhere (no `Key.P` in game/scripts). |
| Member card: portrait initial | 40px disc, near = lighter ring | Presentational | "near" ring needs a nearby test (see Location). |
| Member card: leader crown | Gold crown on leader | Backed | `social.Leader` (SS ReadSnapshot); game marks "* " (SUI:181). Server leader = `members.front()` (SC party_invite check). |
| Member card: highlight for self | Teal border on "you" | Presentational | `PlayerId` is known client-side; no data gap. |
| Member card: name | "Traveller (you)" etc. | Backed | Name <=32 chars (SS), clipped 12/18 (SUI:181). "(you)" suffix is new text. |
| Member card: combat badge | Sword + level | Missing | Same gap as frames. Needs a server field per member (derive from `skillXp.combat`, SC/World). |
| Member card: HP bar | hp% bar + aria | Backed | SS:7; game shows "N HP" text (SUI:181). |
| Member card: location line | "Nearby · Willowmere" / "Copper Scar" | Backed (derived) | Member `Position` (x,z) exists; region name via `RegionAt` (OathmereMap.cs:40). Landmark names such as "Copper Scar" are NOT derivable (only 9 regions are looked up; a member there would read "Slate Hills"). "Nearby" needs a distance rule (server chat radius is 24 m, SC greet/chat). |
| Member card: "..." options | Per-member menu, hidden for self | Missing | No kick, promote, whisper or mute-from-party messages. Server party types are only `party_invite`, `party_accept`, `party_decline`, `party_leave` (SC:136-171). Mute exists but is a client list (OS:132-140) via world right-click. |
| Empty slot "Invite" | Dashed card with + | Missing | Invite exists only as a world right-click action "Invite to party" (OathmereInventory.cs:335,361 -> `InvitePlayer`, OS:130). No panel flow or player picker. Server: only the leader of a party with room can invite (SC party_invite). |
| Empty slots count | Mockup shows exactly one empty slot | Presentational | Real cap is 4; with 1 member there are 3 empty slots. |
| NEARBY header + list | Rows: initial, name, level, + invite | Missing | No nearby-player list in the game; only `SocialNearbyCount` (OS:119). `actors` (names) exist client-side but carry no level; server may not interest-filter identically. Invite target must be an online non-party player, not necessarily nearby (SC party_invite). |
| NEARBY: invite button | "Invite <name>" | Backed (action) | `InvitePlayer(id)` (OS:130) sends `party_invite`. |
| Chat button | "Party chat" | Backed | Party channel exists (chat tabs, SUI:66-70; send gated by `social.PartyId` SUI:48; server SC chat). In the game it is a channel tab, not a panel button. |
| Leave button | Icon only, "Leave party" | Backed | `party_leave` (SUI:75, SC:136). Game button is labelled "Leave". |

## Part B. In the game today, NOT in the mockup (the port would drop these)

- **Pending-invite UI**: Accept / Decline / Next buttons and the "Invite: <name> (Ns)" line with countdown (SUI:76-82,177-178,182). The mockup has no way to accept an invitation. **Highest risk: players could not join parties.** Server invites expire after 20 s (SC party_invite) and up to 16 can be pending (SS ReadSnapshot).
- **Invite badge**: toggle label "Party n/4 !" when invites are waiting (SUI:174).
- **Auto-open**: panel opens when you join a party or receive an invite, non-compact HUD only (OS:121).
- **Offline state**: "reconnecting" instead of HP for a member who dropped (SUI:181; `SocialMember.Online`). The mockup has no offline card state.
- **Empty-state hint** "Right-click player: Invite" and a shorter 64px panel (SUI:180, PPL:12).
- **Compact/tiny layouts**: the button moves to the sidebar when `hud.Tiny`; panel sits below the map when `hud.Compact` (PPL:6-13).
- **Party map markers** on minimap and atlas (OSM:32-41; OathmereMap.cs:208) and cyan world name labels (SUI:161-168).
- **Mute / greet** actions for other players (OathmereInventory.cs:335,361,451-453). Not party-specific, but they share the player context menu where Invite lives.
- **Party chat guard**: "Join a party before using party chat." (SUI:48).

## Part C. Behaviour and interaction differences

- **Entry point**: mockup opens from the ribbon ("party" active). Game opens from a "Party n/4" button in the chat header (OS:47; PPL:6) and the panel is docked beside the chat. No ribbon exists yet in game.
- **Persistent HUD frames** in the mockup survive closing the panel; the game has no equivalent at all.
- **Dismissal**: game closes on Esc, outside click, or when chat modal/pointer rules change (SUI:61,74,83). Mockup only shows an X.
- **Invite model**: mockup invites from two places (empty slot and Nearby +). Game invites only via right-click on a world player; server allows inviting any online player, not just nearby.
- **Leadership**: mockup shows member "..." menus for any non-self member regardless of leader. The server has no leader powers beyond inviting, so these menus have nothing to call.
- **Click-through**: game consumes pointer events over the panel and toggle (OS:38, SUI:89).

## Part D. Sample-data warnings

- **Combat 22 (Ash)** exceeds the level cap: `progression.maxLevel` is 20 in world.json. Use values <=20.
- **"Wren" as a player** collides with the resident NPC Wren (logger, id 104, world.json residents). Pick a non-resident name to avoid confusing screenshots.
- **"Copper Scar" as a member location** cannot be produced by the planned region lookup (would be "Slate Hills"). Either add landmark lookup or change the sample.
- **Nearby levels 4 and 11**: no source in the game; shown only if a per-player level is added.
- **"Traveller (you)" with 100% HP and crown** is plausible; HP is always out of 100 in the game (maxHp must equal 100, SS ReadSnapshot).
- Mockup has one empty slot at 3/4. With 1/4 it needs 3 empty slots or a single Invite row.

## Tally

23 rows: Backed 12 (one is mixed: close X is backed, the P key is missing; one is derived: location), Presentational 5, Missing 6 (HUD frames, frame combat level, card combat badge, "..." menu, empty-slot invite, nearby list). Top risks: no accept/decline in the mockup; combat level not in the party snapshot; "..." menu has no server commands.
