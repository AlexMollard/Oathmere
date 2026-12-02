# Ember forge UI: later work

Status: backlog. These were deliberately left out of the first port
(`docs/superpowers/plans/2026-12-02-ember-forge-ui-port.md`) on 2 December 2026.
Every item has an Ember forge mockup already (sources in `docs/ui/ember-forge/mockups/`),
but needs a system the game does not have yet. Each one gets its own design and
server plan before any UI work. The client stays non-authoritative throughout.

Mockup names are the `Rs*.dc.html` files; each also has a 1440p wrapper (`Xl*`).

## New systems (server and client)

| Item | Mockup | What the mockup assumes | What the game has today |
|---|---|---|---|
| Mail | `RsMail` | Inbox and sent folders. Letters with up to 6 item attachments plus coins. Postage is 1 coin + 1 per item. Items return to the sender after 7 days. Take one or take all, limited by free backpack slots. Name rules come from `VillageProtocol.TryNickname`. | Nothing. |
| Trading post (auction house) | `RsAuction` | Buyout listings with categories, search and sort. Price history. Sell with a deposit (12h/24h/48h) and a 5% cut. Purchases and sale coins arrive by mail. Limit of 10 active listings. | Nothing. Item shop values exist in `world.json`. Depends on Mail. |
| Guild | `RsGuild` | Crest, motto and level. Message of the day. Weekly project (give logs and copper bars). Ranks are Leader, Officer, Member and Recruit; officers can promote, demote and remove lower ranks. `/ginvite`. | Nothing. Party exists (`OathmereSocialUi.cs`). |
| Friends | `RsFriends` | Friends, requests and ignored lists. Online, busy, away and offline status with the current activity. Whisper and invite. Appear offline. | Nothing. Chat and party exist. |
| Achievements | `RsAchievements` | 12 achievements over skills, combat, stories and collection. Points, title rewards, the Dance emote reward, a secret achievement, tracking of up to 3. | Nothing. Skills, the Mire Warden, Meadow Slimes and village stories are real and could feed it. |
| Emotes | `RsEmotes` | Wheel of 8 emotes (hold T, 1–8, `/wave`). Dance and Smith's salute are locked. Broadcast to nearby players. | Nothing. Avatars only have Idle/Walk/Chop/Mine/Attack/Hit clips, so emotes also need animation. |
| Accounts and login | `RsLogin` (Account tab) | Account name and password, remember me. | Guest nickname only. The guest path of `RsLogin` is in the first port. |
| Character select | `RsCharacters` | Up to 4 travellers per account, a preview on a plinth, worn gear, skill tiles, delete with name confirmation. | One character per session. Depends on Accounts. |
| Bank | `RsBank` | Shared storage separate from the backpack. | Nothing. |
| Player trade | `RsTrade` | Two-sided offer, add and remove items, both accept. | Nothing. |

## Client-mostly screens

These need little or no new server data. They are out of the first pass only because
the first pass covers screens the game already has.

| Item | Mockup | Notes |
|---|---|---|
| Death and respawn | `RsDeath` | The server already respawns at 100 health at spawn (`server/Combat.cpp:108`). The screen needs a death event on the client. |
| Loading | `RsLoading` | Stages: Connecting, Loading the land, Placing residents, Ready. Map these to the real connect and world-load steps. Includes 5 tips. |
| Settings | `RsSettings` | Needs a client settings store. The engine's `SettingsService` may cover the graphics part. |

## Other themes

Runestone, Wildwood and Parchment & ink exist as full token sets in
`docs/ui/ember-forge/RsTheme.dc.html`. Alex chose Ember forge only for the game.
Adding a theme picker later means: keep the palette in `HudTheme.cs` swappable,
and generate the extra palettes with `docs/ui/ember-forge/themes.js`.

## Suggested order

1. Death and respawn, loading, settings (smallest, client-mostly).
2. Friends, then mail (mail needs a name lookup and an offline inbox).
3. Trading post (built on mail delivery).
4. Bank and player trade.
5. Accounts, then character select.
6. Guild, achievements, emotes (emotes need animation work).
