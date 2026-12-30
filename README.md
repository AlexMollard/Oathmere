# Oathmere

**Timber, iron, and a village worth defending.**

An original multiplayer village RPG built with [AetherCore](engine/AetherCore).
Begin in Willowmere, a settlement of weathered stone, timber houses and warm
hearths beside the mere. Gather what you need, learn a trade, forge your equipment
and take on the Mire Warden. Beyond the village, a winter flood has stranded
carters, spoiled stores and put pressure on the quarry crews.

![Current native Vulkan gameplay: a recovered traveller at 100 HP with belongings and the village HUD intact](docs/images/oathmere-recovered-native-20261130.png)

*Native Vulkan gameplay from the November 30 working-tree qualification: back in
Willowmere with belongings kept, a brief recovery cue and the shared village HUD.*

[Build and run](#build-and-run) · [Host a world](#host-a-world) ·
[Controls](CLIENT.md) · [Skills and recipes](docs/skills-and-unlocks.md)

## Life in Willowmere

- **Find your company.** Talk nearby, across the world or in a four-player party.
  Greet and invite other travellers, follow companion map markers and share
  Warden credit. See [playing together](docs/gameplay/social-world.md).
- **Work your way up.** Train seven skills from felling and fishing to smithing and
  combat. Mine copper, iron and coal, cure hides, and forge or stitch full sets of gear.
- **Help the village.** Help Elowen, smelt ore, forge a blade, prepare food and
  defeat the Mire Warden. Return for rewards and repeatable supply work. See the
  [starter adventure](docs/gameplay/a-light-in-the-mire.md).
- **Make your character yours.** Arrange a persistent backpack, equip metal
  or leather gear across eight slots, and choose your appearance. See [backpack controls](docs/backpack-controls.md)
  and [gear and appearance](docs/gameplay/armor-and-appearance.md).
- **Walk straight inside.** Cross a doorway and the roof hides, revealing
  furniture, residents and workstations without a map transition. See
  [continuous interiors](docs/gameplay/continuous-interiors.md).
- **Meet the frontier.** Follow residents between their work and rest stops.
  Help Mara feed a stranded cart team, hear why the quarry is unsafe, and learn
  whose names Greywatch remembers. Three local stories connect seven furnished
  countryside homes. See [the inhabited frontier](docs/world/inhabited-frontier.md).
- **Work the woodland.** Find sheltered copses, weathered outcrops and reed-lined
  banks. Every standing tree can be cut; shared stumps regrow, and the landscape's
  props have interactions or Examine text.

Native Vulkan and browser WebGPU clients share one C# gameplay project. A persistent,
authoritative dedicated server owns movement, gathering, inventory, equipment,
quests and combat; both clients join the same world.

This is a playable village prototype. Local qualification does not establish MMO
scale, Internet capacity or complete platform parity.

## In the village

![Current WebGPU gameplay: the Mire Warden's late windup remains visible after the traveller moves out of the marked slam](docs/images/oathmere-warden-windup-webgpu-20261130.jpg)

*A Mire Slam in browser WebGPU gameplay. Leave the amber circle before impact,
then use the Warden's recovery to strike. Nearby fighters share the reward pool.*

![The traveller strikes during the Mire Warden's recovery opening](docs/images/oathmere-warden-opening-webgpu-20261130.jpg)

*A real recovery-window strike from the same ordinary quest route. Two loaves,
a dodge and a forged blade carry the traveller through the Warden encounter.*

![A traveller among Rookwood's trees and ground cover, with foreground canopies cleared from the view](docs/images/oathmere-rookwood-woodland.png)

*Rookwood's planted woodland in native Vulkan gameplay. Foreground leaves yield
to the camera while trunks stay grounded and the route remains readable.*

![A weathered stone outcrop beside a traveller on the woodland route](docs/images/oathmere-stone-outcrop.png)

*Lichen-covered stone marks the older ground beyond the village. These are real
game captures from the November 29 interactive woodland pass.*

![Wren explains how Rookwood timber connects to the unsafe quarry, beside the willow pool](docs/images/oathmere-wren-story.png)

*Wren's story links the timber crew, stranded carters and quarry workers. Residents
follow shared work routines, and local story progress belongs to your character.*

![A traveller enters the furnished Rookwood Lodge with its roof hidden](docs/images/oathmere-rookwood-interior.png)

*Rookwood Lodge is one of seven new countryside homes, entered directly from the
same landscape. Native Vulkan gameplay at the normal camera angle.*

![WebGPU smelting inside Willowmere's forge, with the hearth, working hands and full village HUD visible](docs/images/oathmere-workshop-smelting-webgpu-20261201.jpg)

*Smelting in the continuous forge interior. Near upper walls yield to the camera,
leaving the hearth, working hands and current recipe visible. This full-HUD
capture comes from the accepted December 1 hardware WebGPU DPR2 route.*

See the [opposite workshop view](docs/images/oathmere-workshop-opposite-webgpu-20261201.jpg),
[empty Party help](docs/images/oathmere-empty-party-webgpu-20261201.jpg) and
[Journal objective in the Atlas](docs/images/oathmere-slime-atlas-webgpu-20261201.jpg).
The [earned supply objective](docs/images/oathmere-supply-journey-webgpu-20261201.jpg)
follows ordinary gathering, forging and food use.

![The anvil recipe view after earning Smithing 2, with exact materials and an explicit Forge action](docs/images/oathmere-station-recipes-webgpu-20261201.jpg)

*Learn the trade before making the blade. The anvil shows recipe unlocks,
owned materials, work time and XP; choosing a recipe leaves crafting to an
explicit Forge action. This actual hardware WebGPU capture follows ordinary
gathering and smithing. The [compact view](docs/images/oathmere-station-recipes-compact-webgpu-20261201.jpg)
uses the same requirements in a single column. See the
[matching Vulkan view](docs/images/oathmere-station-recipes-vulkan-20261201.png) and
[station qualification](docs/qualification/2026-12-01-station-recipes.md) for
the completed Vulkan and hardware WebGPU checks.*

![Oathmere's Worn Gear panel alongside the 28-slot backpack](docs/images/oathmere-ui-gear-20261130.png)

*The Worn Gear panel beside the village market. These captures come from the
browser build qualified on 29 November 2026.*

The [grounded-world qualification](docs/qualification/2026-11-08-grounded-world-modular-characters-and-interiors.md)
records the modular characters, weathered materials and interiors. See
[character sources and reproduction](docs/curated-modular-characters.md) for imported
art and animation provenance, and [world metrics](docs/world-scale.md) for scale.
The [adventure qualification](docs/qualification/2026-11-08-village-adventure.md)
records the starter quest's source and runtime evidence.
The [interface design pass](docs/qualification/2026-11-29-complete-ui-design.md)
records the shared Vulkan/WebGPU interface and its qualification. The
[inhabited frontier qualification](docs/qualification/2026-11-29-inhabited-frontier.md)
records resident routines, connected local stories and continuous countryside homes. The
[texture audit](docs/art/2026-11-29-texture-theme.md) records every image family,
licensed sources and the frontier palette. The
[interactive woodland qualification](docs/qualification/2026-11-29-interactive-woodland.md)
records harvestable trees, scenery actions and dense-world rendering checks. The
[social-world and Warden qualification](docs/qualification/2026-11-30-social-world-and-warden.md)
records the shared chat, parties, cooperative rewards and new frontier landmarks,
including the remaining live acceptance checks. The
[host recovery report](docs/qualification/2026-11-29-final-facing-and-host-update.md)
records the separate live-world recovery status.
The [current combat and recovery qualification](docs/qualification/2026-11-30-combat-readability.md)
binds the November 30 working-tree native/Web packages, complete local checks and
actual UI, work and Warden captures. This is an isolated private-QA vertical slice;
it does not claim a main-world deployment or full RuneScape 3 graphics quality.
The [December 1 workshop and journey acceptance](docs/qualification/2026-12-01-workshop-final-acceptance.md)
records the clearer forge, empty Party help and actual Journal-to-Atlas route.
Its nine qualification gates passed, including native Vulkan and hardware
WebGPU at DPR1/DPR2, with 21 accepted views. Earlier captures remain historical evidence.

## A traveller's tools

![Compact WebGPU recovery: 100 HP, a neutral traveller and one brief recovery cue](docs/images/oathmere-recovery-webgpu-20261130.jpg)

*Recover without losing your belongings, then return to play. The compact layout
keeps chat, movement, health and map controls available.*

![Actual WebGPU rematch: Combat level 2 unlock, 44 HP and a defeated Slime beside the traveller](docs/images/oathmere-combat-level-up-webgpu-20261130.jpg)

*A completed rematch earns real progress. The level unlock, remaining health and
defeated Slime stay readable beside the chat panel.*

![Oathmere's slate and bronze skills panel with separate skill cards, XP and level unlocks](docs/images/oathmere-ui-skills-20261130.png)

*Train a trade and see what each level brings. Dark stone panels, brass accents
and clear item cells carry through the backpack, journal, gear and world atlas.*

![Oathmere appearance screen with a visible character preview and separate Apply and Cancel controls](docs/images/oathmere-ui-appearance-20261130.png)

*Preview your appearance before saving it. These are actual Windows Vulkan
captures from the November 29 interface pass; the browser uses the same UI code.*

## Repository layout

| Path | Responsibility |
| --- | --- |
| `game/` | Shared client, scenes and authored/imported assets |
| `third_party/kaykit/source/` | Pinned original art sources and creator licenses |
| `third_party/quaternius/`, `third_party/polyhaven/` | Modular adult sources, weathering textures and provenance |
| `server/` | Headless authoritative world, persistence, probes and tests |
| `tools/` | Builds, art generation, local hosting and qualification |
| `client-tests/` | Pure camera, protocol and interaction tests |
| `animation-tests/` | Character animation adapter and hidden-tool regression |
| `engine/AetherCore/` | Pinned upstream engine submodule |
| `docs/` | Architecture, art provenance and qualification |

Clone with submodules initialized. Game rules belong here; reusable SDK, renderer,
input and export changes belong in AetherCore. Build the engine as its own top-level
CMake project. The root CMake project builds the dedicated server only.

## Build and run

Use Python 3.11+ for builds and asset tests; Windows Web publishing requires Python 3.12+. Install the engine's
documented native, .NET and Web toolchains. Append `--dry-run` to inspect commands.
See the [engine workflow](docs/engine-workflow.md) and
[server prerequisites](server/README.md#build).

```powershell
python tools/build.py build-engine
python tools/build.py build-server
python tools/build.py inspect
python tools/build.py test
python tools/build.py publish-native
python tools/build.py publish-web
```

Windows defaults to engine preset `vs2026-msvc`, Debug engine tools and a Release
server. Linux uses `linux-clang`. Select a developer checkout/build explicitly with
`--engine-dir`, `--engine-build` and `--configuration`. `--project-tool` can select an
installed engine package's tool and bundled runtime. `--server-build`,
`--server-config`, `--dependency-dir` and `--jobs` configure server builds.
See [server/README.md](server/README.md) for prerequisites and network probes.

`test` runs server, client, animation-adapter and deterministic asset tests. Playable
characters use the curated adult modular import; original downloaded files are kept outside
the packable asset tree. See [current character provenance](docs/curated-modular-characters.md).
The earlier generated avatars remain legacy reference fixtures.

CI is manual-only: workflows use `workflow_dispatch` alone, with no automatic
triggers or installed git hooks. Runtime evidence lives in
[docs/qualification](docs/qualification).

Exports go to `game/Builds/Windows/Oathmere` and `game/Builds/Web/Oathmere`.
`python tools/build.py editor` launches detached from the engine build root.

## Host a world

Build the server, engine NetGateway and Web export first, then run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Start-World.ps1
```

Open **http://127.0.0.1:18991/** in a WebGPU-capable desktop browser. The gateway is
`ws://127.0.0.1:8789/net`; native clients use `127.0.0.1:27056` UDP. The world keeps
running when players leave. Save and stop the owned host with:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Stop-World.ps1
```

The scripts supervise hidden processes and serve WASM with required MIME/isolation
headers. They do not build or download dependencies. Preserve private world/profile
data in `.temp/oathmere-host/data` across restarts; process identity/control records
live separately in `.temp/oathmere-host/runtime`. Keep private state outside the Web
root. Stop verifies ownership and rejects stale PIDs.

`-EngineDirectory`, `-EngineBuild`, `-ServerBuild`, `-ServerPath`, `-GatewayPath`
and `-WebRoot` select artifacts. `-Configuration` selects the server configuration;
`-GatewayConfiguration` selects the gateway configuration. `-DataDirectory`,
`-StateDirectory` and `-LogDirectory` relocate private state. Pass the same custom
`-StateDirectory` to Stop.

Linux uses the equivalent standard-library supervisor:

```sh
sh Start-World.sh --server /path/to/OathmereServer --gateway /path/to/NetGateway.dll --web-root /path/to/Oathmere --state-dir /private/oathmere/runtime --data-dir /private/oathmere/data --log-dir /private/oathmere/logs
sh Stop-World.sh --state-dir /private/oathmere/runtime
```

Loopback is the default. LAN binding requires `-AllowLan`, a reachable `-PublicHost`
and suitable operator networking. Remote browser clients require HTTPS/WSS through
an operator-managed TLS proxy. Advertise paired `-PublicWebUrl https://your-host.example`
and `-PublicGatewayUrl wss://your-host.example/net`. No firewall rules, router mappings,
certificates or Internet hosting are installed automatically.
