# Oathmere client

One C# project (`game/scripts/AetherGame.csproj`) and the Willowmere scene serve
native Vulkan and hardware WebGPU. Oathmere is the game; Willowmere is its starter
village. The client sends intents to the dedicated server. Movement, inventory,
damage, gathering timers and quest rewards remain server authoritative.

Click ground to walk, a willow to gather logs, copper to gather ore, Guide Elowen
to talk/deliver five logs, or a Meadow Slime to approach and attack. Stop action
cancels the server action. Display names must fit 32 UTF-8 bytes. Open **Menu**
for Apply name, Disconnect and Reconnect controls. Apply name updates your existing
character while connected; when offline, enter a name and reconnect. Escape ends
name editing first; a subsequent Escape closes the drawer.
Disconnect/Reconnect preserve the server-issued profile credential.
The device saves that opaque credential under the existing `willowmere_resume`
key, along with its preferred name and per-character mute list. Character progress
stays on the server. The publish storage ID is retained for compatibility.

Native defaults are `127.0.0.1:27056`; the script's public `Host` and `Port` fields
can override them. Browser routing uses `[publish.web.network]`, alias `oathmere`;
gateway configuration must match. Routing tokens are public configuration.

## Playing together

Open Menu to choose your display name, then select Apply name. Your character,
party and progress stay with you when the name changes.

Press Enter to type and Enter again to send; Escape cancels. Near reaches nearby
travellers, World reaches the connected world, and Party reaches only your party.
All shows the combined log and sends to Nearby. More expands chat; the mouse wheel
scrolls its history. Typing keeps camera and inventory shortcuts out of your message.

Right-click another traveller or their visible name to greet, invite them to a
party, or mute/unmute their chat. Open Party to accept or decline invitations,
see member health or leave. Cyan names and map markers identify companions.
Your party place is kept for 30 seconds if disconnected. See
[playing together](docs/gameplay/social-world.md) for reward and privacy rules.

## Backpack and context menus

**Gear** opens five worn slots (weapon, head, body, legs and feet). Drag a piece
to its matching worn slot, or drag worn gear into an empty backpack slot to remove
it. Elowen's supplies sell four Ranger pieces for earned coins. Appearance previews
body, hair, skin, hair colour, clothing and beard locally; Apply saves the choices
on the server, while Cancel sends no appearance command.
Appearance opens a close character view with the other HUD panels hidden; leaving
it restores the game camera. The interface uses the same stone/timber styling and
licensed Cinzel headings on native and WebGPU. During ordinary travel, Run and
energy stay compact; gathering, work, earned items and low health expand feedback.
Gear sits beside the backpack. Escape dismisses its context menu first; from
Appearance or Supplies it returns to Gear. Selecting Bag, Skills or Journal closes
the auxiliary Gear panel. Purchases explain missing coins or space; exact payment
can remove the coin stack and make room for the purchased item.

Willowmere's houses are part of this map. Walk through their open doorways; the
current roof hides and returns when you leave. Furniture blocks movement, the inn
contains Mara and its bakery counter, and the forge houses the furnace and anvil.
Disconnecting inside preserves your position and gear.

The Bag tab contains 28 physical backpack slots with original textured item icons,
quantities, tooltips and descriptions. Logs, ore and tools occupy one slot per
item; coins share a stack. Old over-capacity profiles retain their items and show
additional pages. Paging renders at most 28 slots even for very large legacy
counts. The equipped weapon has a separate icon and is removed from the backpack.
Left-click tools/weapons to equip, and the equipped icon to unequip. Hover shows
description, quantity, value, weight and damage.

Right-click an item for Equip (where applicable), Use, Drop one, Drop stack (where
applicable), Examine or Cancel. Right-click the equipped weapon to unequip or
examine it. Use selects an item and highlights its slots; click a world target to
combine them. Willow logs used on Elowen deliver the existing five-log quest.
Unsupported combinations show harmless feedback. Escape cancels selection.

World context menus cover resources, guide, slime, other players, buildings,
water, props, ground and dropped items. They offer implemented actions (Chop,
Mine, Talk-to, Attack, Walk here or Take), Examine and Cancel. Menus clamp to the
canvas; outside clicks and Escape close them and consume the click. A viewport
resize closes an open menu and consumes that frame's input. Camera and
underlying HUD input are blocked while a menu is open. The named stations and
Elowen's supplies provide their listed actions; decorative props offer Examine.

All equipment, dropping and picking up goes through sequenced server commands.
Drops are shared persistent ground items with IDs allocated by the server;
pickup paths to the item and rechecks range/capacity on arrival. The client shows
ground icons and labels without simulating ownership. Starter tools are granted
once by the server, axes/pickaxes enable gathering, and pending coin rewards
remain visible until backpack space permits collection.

## Camera and interaction

Middle mouse drag or arrow keys orbit the local traveller; wheel zooms; Home
restores yaw 225 degrees, downward pitch 42 degrees and distance 18. Pitch is
limited to 15–70 degrees, distance to 10–40, with a 45-degree vertical FOV.
Lower the camera to see the blue daylight sky, clouds and distant landscape.
Orbit and zoom targets ease into place; the focus follows the displayed traveller
directly, without a second layer of positional lag.

Characters play back a bounded history of server positions with a 150 ms buffer.
Clicks send intents and never predict movement. Walking uses eight directions at
2.6 metres per second, with clearance around buildings, water, solid props and
resource cores. Diagonal paths cannot cut obstacle corners. Leaf canopies hide
when they obstruct the traveller; trunks and collision remain present.

Arrows control the camera until the player enters UI navigation with Tab or a
HUD click. Focused UI and nickname editing capture keyboard controls. Clicking the
world returns to gameplay. Middle drags and HUD clicks do not issue move intents.
Ground picking intersects an analytic perspective ray with the ground plane;
nonfinite input, empty canvases, parallel rays and intersections behind the camera
are rejected. Entity targeting uses `Camera.WorldToScreen` in actual canvas pixels.

The stone, bronze and parchment HUD responds to `Ui.GetRect(canvas)`. Its sidebar
has Bag, Skills and Journal tabs, square backpack slots, equipment and a health
bar. Press K or J to toggle Skills or Journal; these shortcuts stay captured by
nickname editing. Clicking the compact objective opens the full Journal locally.
A north-up local minimap shows paths, water, buildings and activity locations.
The bottom panel occupies at most 52% of canvas width, capped at 500 pixels. The layout compacts with
canvas height, retaining square slots. Resources, props, stations and the guide
label on hover; combat health remains visible when appropriate.
Low health changes both the bar and heading, with a bread/bakery hint. Dialogue
separates the speaker from the message; inventory and recipe hover hints share
the feedback panel. Full overlays suppress world labels and item tooltips.
Resources, guide and enemy positions come from `game/assets/world/world.json`.
Water is visible geometry and an authoritative server obstacle.

The **Skills** tab presents four icon cards with current levels and XP bars.
Click a card to browse its level-by-level unlock guide; the arrow controls cover
all 20 levels, including levels without new abilities. Selecting and paging
skills stays local and never sends a world command.

The activity card above the message panel identifies chopping, mining and station
work, with an approach state, a server-timed progress strip and earned item/XP
receipts. Joining or reconnecting does not replay old rewards. The **Run** button
enables running at 1.6 times walking speed. Energy drains only during actual
running and recovers while walking or idle; exhaustion falls back to walking.
The server persists your run preference and energy with your character.

The authored world is 240 by 240 metres, with Willowmere as the starter hub and
eight surrounding countryside regions. Houses remain seamless interiors. Outside
the village, characters and click picking follow the same triangulated hills as
the visible terrain. Paths, groves, stones and gathering sites have fixed authored
placements; willow trees grow beside five water bodies.

Click the minimap to request travel. Press **M** or click its header to open the
world atlas. Drag to pan, wheel or +/- to zoom, and use Fit world or Find me to
recenter. Click or right-click a place to preview it; **Travel** explicitly starts
walking. Press M/Escape or Close to return. M stays captured by nickname editing.
Overview labels give way to local landmarks as you zoom in. Opening the atlas
cancels an active camera drag and hides Gear where it would overlap Close.
The Journal's **Show next step** and atlas **Objective** locate a useful gathering
spot, guide or station from current progress without issuing a gameplay command.
If a blade is already owned, the next step explains equipping it in Bag.
Map travel follows the same server pathfinding and collision rules as world clicks.
Backpack drags released over the world drop one physical item (the whole stack
for coins) at your feet. Escape/right-click, invalid HUD destinations and releases
outside the canvas cancel the drag. Equipment returns to the bag before dropping.

## Verification and observations

See the [UI flow qualification](docs/qualification/2026-11-29-ui-flow-polish.md)
for the current drawer, overlays, map and shop edge-case checks.

From the repository root:

```powershell
dotnet run --project client-tests/ClientTests.csproj --artifacts-path .temp/client-check
dotnet build game/scripts/AetherGame.csproj --artifacts-path .temp/client-check
python tools/qualify_native.py --ctl <engine-build>/tools/control-client/Debug/aether-ctl.exe --port 19010
node tools/qualify_browser.mjs
```

The pure suites cover buffered playback at normal and low frame rates, jitter,
stalls, camera smoothing and horizon limits, canopy visibility, compact layout,
context geometry and lifetime, backpack actions, protocol validation and feedback.
Independent
view/projection matrices round-trip ground points at different camera angles,
distances and canvas sizes. A compiled client alone is not gameplay qualification.
The root integration run supplies a running native Editor/server and browser
publication before executing the qualification helpers.

Native qualification uses `camera.info` position, forward and FOV to independently
project canonical targets. Width/height default to the script's actual HUD size;
`--width`, `--height`, `--entity`, `--ctl`, `--port` and `--report-dir` are available.
Both helpers exercise real equip/unequip/drop/pickup inputs, context examine and
close without accidental move intents, required gathering tools and logs used on
Elowen. Native qualification additionally opens/closes six menus and checks both
UI and scene entity counts return to baseline, catching orphaned menu children.
It also checks actual rendered menu text rectangles fit inside the panel and saves
an open-menu screenshot, catching canvas-versus-panel coordinate mistakes.
Its control protocol supports arrows, middle drag and Home; physical native wheel
input requires a separate check. Browser qualification observes real wire packets,
uses actual canvas pixels and settled following-camera positions, exercises real
arrow/drag/wheel/Home input and verifies the resulting ground intent against an
independent perspective projection. It requires a hardware WebGPU adapter and
does not install a production test bridge. Configure `OATHMERE_URL`,
`OATHMERE_REPORT_DIR`, `OATHMERE_EXPECT_NATIVE`, `AETHER_PLAYWRIGHT_MODULE` and
`AETHER_CHROME_EXECUTABLE` as needed. Reports/screenshots go to `logs/oathmere/`.

`OathmereClient` exposes connection/progress fields (`Connected`, `Status`,
`PlayerId`, `PlayerCount`, `ServerTick`, `Health`, `MaxHealth`, `Experience`, `Logs`,
`Ore`, `Coins`, `QuestComplete`, `CurrentAction`, `LastMessage`, `Feedback`, `Ticks`).
`PlayerX/Z` expose authoritative position. Scalar `CameraYaw/Pitch/Distance/Fov`,
`CameraX/Y/Z`, `CameraTargetX/Z`, `CameraDragging`, `KeyboardCaptured` and
`CommandSequence` support integration checks; pitch is a positive downward angle.
`HudWidth/Height`, `CompactHud`, `ReconnectX/Y`, `DisconnectX/Y` and `NameX/Y`
expose actual canvas layout and control centers.
`EquippedWeapon`, `InventorySlotsUsed`, `PendingCoins`, `BackpackPage`,
`BackpackItems`, `GroundItemCount`, `SelectedItem` and `HoverItem` expose inventory
presentation. `ContextOpen`, `ContextTitle`, `ContextActions`, `ContextX/Y/Width/Height`
describe the current menu; `FirstSlotX/Y`, `SlotStepX/Y` and `WeaponX/Y` expose
resolved control positions for native input qualification.

The protocol validator checks whole snapshots before applying state, discards
early unreliable snapshots until the reliable welcome, and preserves established
connections on rejected commands. Rejection feedback remains visible for four
seconds. Detach disposes the connection, destroys all owned entity hierarchies and
restores prior camera/cursor state. No offline game simulation or account
authentication is provided.

## Starter adventure

Follow the on-screen journal through [A Light in the Mire](docs/gameplay/a-light-in-the-mire.md):
repair the village, forge a copper sword, prepare bread, defeat the Mire Warden and
return to Elowen. The supply board then offers repeatable resource contracts.
Click stations for one crafting/trade action, click bread to eat, or right-click
for options. Food can be queued during combat without cancelling your attack.
