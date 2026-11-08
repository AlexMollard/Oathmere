# Oathmere

An original multiplayer village RPG built with AetherCore. Willowmere is the starter
village, with willows beside the mere. One persistent dedicated server owns movement,
gathering, inventory, equipment, quests and combat. Native Vulkan and browser WebGPU
clients share the same C# gameplay project and join the same world.

## Repository layout

| Path | Responsibility |
| --- | --- |
| `game/` | Shared client, scenes and original assets |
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

`test` runs server, client, animation-adapter and deterministic asset tests. Character
geometry and action clips are original; idle/walk reuse the engine's existing Mixamo
rig and motion. See [character provenance](docs/art/2026-11-08-character-animation-provenance.md)
for reproducible generation and compatible motion replacement.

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

The browser application ID and resume key retain their original Willowmere values
to preserve credentials when the host origin is unchanged. Renaming the game does
not reset server profiles.

See [engine workflow](docs/engine-workflow.md) for engine development and publication.
