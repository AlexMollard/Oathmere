# Oathmere client

One C# project (`game/scripts/AetherGame.csproj`) and the Willowmere scene serve
native Vulkan and hardware WebGPU. Oathmere is the game; Willowmere is its starter
village. The client sends intents to the dedicated server. Movement, inventory,
damage, gathering timers and quest rewards remain server authoritative.

Click ground to walk, a willow to gather logs, copper to gather ore, Guide Elowen
to talk/deliver five logs, or a Meadow Slime to approach and attack. Stop action
cancels the server action. The nickname applies on the next join and must fit
32 UTF-8 bytes. Disconnect/Reconnect preserve the server-issued profile credential.
Only that opaque credential is saved on the device, under the existing
`willowmere_resume` key. The publish storage ID is also retained for compatibility.

Native defaults are `127.0.0.1:27056`; the script's public `Host` and `Port` fields
can override them. Browser routing uses `[publish.web.network]`, alias `oathmere`;
gateway configuration must match. Routing tokens are public configuration.

## Backpack and context menus

The journal contains 28 physical backpack slots with original textured item icons,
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
underlying HUD input are blocked while a menu is open. No trade, bank, crafting
or fishing systems are implied by scenery.

All equipment, dropping and picking up goes through sequenced server commands.
Drops are shared persistent ground items with IDs allocated by the server;
pickup paths to the item and rechecks range/capacity on arrival. The client shows
ground icons and labels without simulating ownership. Starter tools are granted
once by the server, axes/pickaxes enable gathering, and pending coin rewards
remain visible until backpack space permits collection.

## Camera and interaction

Middle mouse drag or arrow keys orbit the local traveller; wheel zooms; Home
restores yaw 35 degrees, downward pitch 55 degrees and distance 30. Pitch is
limited to 30–70 degrees, distance to 12–40, with a 50-degree vertical FOV.
The focus follows the displayed local player smoothly at height 0.8. A free
perspective camera is script driven through the public SDK.

Arrows control the camera until the player enters UI navigation with Tab or a
HUD click. Focused UI and nickname editing capture keyboard controls. Clicking the
world returns to gameplay. Middle drags and HUD clicks do not issue move intents.
Ground picking intersects an analytic perspective ray with the ground plane;
nonfinite input, empty canvases, parallel rays and intersections behind the camera
are rejected. Entity targeting uses `Camera.WorldToScreen` in actual canvas pixels.

The earth-colored square panels respond to `Ui.GetRect(canvas)`. The bottom panel
occupies at most 46% of canvas width. Below 900 pixels wide or 500 pixels tall the
layout compacts. Guide labels stay clear; resources and enemies label on hover or
within five world units, and the local health label appears when damaged.
Resources, guide and enemy positions come from `game/assets/world/world.json`.
Water is visible geometry and an authoritative server obstacle.

## Verification and observations

From the repository root:

```powershell
dotnet run --project client-tests/ClientTests.csproj --artifacts-path .temp/client-check
dotnet build game/scripts/AetherGame.csproj --artifacts-path .temp/client-check
python tools/qualify_native.py --ctl <engine-build>/tools/control-client/Debug/aether-ctl.exe --port 19010
node tools/qualify_browser.mjs
```

The pure suite includes 296 assertions: 3 context text geometry,
3 explicit widget ownership,
6 icon texture lifetime/call-count,
132 backpack/context, 65 perspective/input,
17 equipment/ground-item protocol and the existing 70 protocol, feedback, legacy
math and responsive-layout assertions. Independent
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
