# Oathmere

An original multiplayer village RPG built with AetherCore. Willowmere is the starter
village, with willows beside the mere. One persistent dedicated server owns movement,
gathering, inventory, equipment, quests and combat. Native Vulkan and browser WebGPU
clients share the same C# gameplay project and join the same world.

Train Woodcutting, Mining, Smithing and Combat to unlock faster gathering, double
yields, tempered swords, warden blades and artisan orders. Open Bag's **Skills**
tab or press **K** for progress and the next unlock. See [skills and recipes](docs/skills-and-unlocks.md)
for requirements and how earlier characters keep their XP.

Backpack slots stay where you arrange them. Drag to swap slots or equip weapons;
drag equipped gear into an empty slot to remove it. Click actions happen on release,
and releasing a backpack drag over the world drops the item. Escape or right-click
cancels. See [backpack controls](docs/backpack-controls.md).

The framed HUD has **Bag**, **Skills** and **Journal** tabs, square inventory slots,
a health bar and a compact village map. Press **K** for Skills or **J** for Journal;
click the objective to read its details. The self-hosted browser page gives the
game more space and keeps help in a disclosure. See [HUD qualification](docs/qualification/2026-11-08-hud-visual-polish.md).

Skills now use an icon grid with level badges and a selectable guide covering
every level through 20. The activity card shows real gathering/smelting progress,
earned items and XP, and a **Run** toggle with server-owned energy. Click the
minimap to travel, or press **M** for the larger map and numbered landmark key.

The village uses adult modular Quaternius characters, weathered timber and stone,
restrained greens, cool shadows and warm hearths. Houses occupy their real interior
footprints: walk through the doorway on the current map and the roof hides to
reveal furniture, indoor stations and residents. No map transition is involved.
The Gear panel supports four Ranger armor pieces and persistent appearance choices;
Elowen sells the pieces for earned coins. See [gear and appearance](docs/gameplay/armor-and-appearance.md)
and [continuous interiors](docs/gameplay/continuous-interiors.md).
Current evidence is recorded in the
[grounded world qualification](docs/qualification/2026-11-08-grounded-world-modular-characters-and-interiors.md).

Idle, walking, running, gathering, crafting and combat use imported skeletal
clips. The default camera faces into the village; **Home** restores that view.
See [modular character sources and reproduction](docs/curated-modular-characters.md),
[world metrics](docs/world-scale.md) and [retained KayKit sources](docs/kaykit-import.md).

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

## Build

Use Python 3.11+ for builds and asset tests; Windows Web publishing requires Python 3.12+. Install the engine's
documented native, .NET and Web toolchains. Append `--dry-run` to inspect commands.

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

Exports go to `game/Builds/Windows/Oathmere` and `game/Builds/Web/Oathmere`.
`python tools/build.py editor` launches detached from the engine build root.

## Self-host a world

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

Public routing token `oathmere-local` and target alias `oathmere` are client
configuration. The gateway permits exact Web origins. The host overrides network
configuration in served `project.js` in memory without modifying the export.

## Playing and development

[CLIENT.md](CLIENT.md) documents controls and gameplay. The server validates commands;
clients cannot grant items, XP, damage or movement. Local load measurements are
prototype qualification, not an MMO or Internet capacity guarantee.

[A Light in the Mire](docs/gameplay/a-light-in-the-mire.md) is the complete starter
adventure: help Elowen, smelt ore, forge a blade, prepare food, defeat the Mire Warden
and return for rewards. Village protectors can then complete repeatable supply work.
See the [adventure qualification](docs/qualification/2026-11-08-village-adventure.md)
for current source and runtime evidence.

The [classic village overhaul](docs/qualification/2026-11-08-classic-overhaul.md)
records the current movement, character, sky and layout pass, with native Vulkan,
browser WebGPU, low-frame-rate and local crowd qualification.

The browser application ID and resume key retain their original Willowmere values
to preserve credentials when the host origin is unchanged. Renaming the game does
not reset server profiles.

See [engine workflow](docs/engine-workflow.md) for engine development and publication.
