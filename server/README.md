# Oathmere dedicated world

The server runs the complete authoritative village simulation without linking Engine,
Vulkan, GLFW, the editor, or either scripting host. It owns paths, movement speed,
range and action timers, resources, inventory, XP, quest rewards, combat and profiles.
Clients send versioned JSON intents. Disconnecting removes the live actor while the
world clock and respawn timers continue at 20 Hz.

## Build

The repository root builds only the renderer-free dedicated server. The engine
submodule remains a separately configured project. Targets are `OathmereWorld`,
`OathmereServer`, `OathmereServerTests`, `OathmereInventoryTests` and `OathmereProbe`.

```powershell
cmake --preset server-win
cmake --build --preset server-win --parallel 8
ctest --preset server-win
# Equivalent portable orchestration:
python tools/build.py build-server
python tools/build.py test
```

`OATHMERE_DEPENDENCY_DIR` reuses already downloaded ENet and nlohmann_json
sources (`WILLOWMERE_DEPENDENCY_DIR` remains a compatibility input). It is optional;
the standalone project otherwise fetches the same existing
project dependency versions, ENet 1.3.18 and nlohmann_json 3.11.3. There are no new
libraries. A Linux host uses the same source directory with Ninja or Unix Makefiles:

```sh
cmake --preset server-linux
cmake --build --preset server-linux --parallel 8
ctest --preset server-linux
```

## Run locally

```powershell
out/server-win/server/Release/OathmereServer.exe --world game/assets/world/world.json --data-dir .temp/oathmere-private-data
```

The default endpoint is **127.0.0.1:27056 UDP**. Supply `--bind` explicitly to listen
elsewhere. Native clients connect directly; the existing WebSocket/ENet gateway
uses a configured target alias `oathmere` pointing at this loopback endpoint.
The server has no gateway/admin secret to embed in a client build. Browser gateway
URLs, allowed origins and access tokens are operator configuration.

Options: `--world <world.json>`, `--data-dir <directory>` (required), `--bind <ip>`,
`--port <1..65535>`, `--max-peers <1..128>` (default 64),
`--interest-radius <2..100>` (default 32 metres), `--run-seconds <duration>`
(bounded qualification run). SIGINT/SIGTERM perform a final save. The shutdown
report includes tick cost and actual traffic/player counts.
`--stop-file <private-path>` also requests graceful shutdown when that file appears;
the local host supervisor uses this so Windows shutdown saves before process exit.

`Start-World.ps1` / `Start-World.sh` launch the server, engine NetGateway and static
Web host with private state under `.temp/oathmere-host` and logs under
`logs/oathmere/selfhost`. Their matching Stop scripts authenticate to the owning
supervisor after verifying its OS process creation identity. The supervisor waits
for the server's graceful final save before terminating its other children.
Published files default to `game/Builds/Web/Oathmere`, never the data directory.
The default gateway admission token is `oathmere-local` for this local recipe.

Python host options `--engine-dir` and `--engine-build` select an engine source and
compiled tree (default `engine/AetherCore/build/vs2026-msvc` on Windows,
`engine/AetherCore/build/linux-clang` on Linux). `--server-build` independently
selects the root server build, default `out/server-win` or `out/server-linux`.
`--config Release` selects server binaries; `--gateway-config Debug` selects the
engine gateway binaries. `--server` / `--gateway` accept exact executable paths.
PowerShell exposes these as `-EngineDirectory`, `-EngineBuild`, `-ServerBuild`,
`-Configuration`, `-GatewayConfiguration`, `-ServerPath` and `-GatewayPath`.

`tools/build.py` also supports `inspect`, `build-engine`, `publish-web`,
`publish-native` and detached `editor`. Supply `--engine-dir`, `--engine-build`
and `--configuration` for engine development. `--server-config` defaults to
Release independently; `--jobs` defaults to eight. `--dry-run` prints resolved
commands without running them. The inspect/publish actions use the selected
engine's existing gameplay pipeline with explicit tool/build environment paths.
Python 3.10+ runs the host/build helper; Web publishing requires Python 3.12+ and
the engine's existing Web toolchains. `AETHER_PYTHON` overrides the interpreter
used for the gameplay pipeline; Web tool overrides such as
`AETHER_WEB_ASSETPACKER`, `AETHER_WEB_SLANGC` and `EMSDK` remain operator inputs.

For a copied installation, copy the executable and canonical
`../game/assets/world/world.json`, then pass `--world` with its installed path. The
compiled default path is a development convenience. Keep one server process per
data directory. The data directory must be private and writable only by the server
operator; it contains bearer reconnect credentials. Configure the Windows account
ACL accordingly. Newly created Linux data directories receive owner-only access.
The server acquires an exclusive OS-held `server.lock` before loading any save and
holds it through the final graceful save. A second process using the same data
directory fails before loading or writing world state, even on different ports.
Process exit or a crash releases ownership automatically; the harmless lock file
may remain and must not be deleted while a server owns the directory.

Profiles and world state are saved together through a flushed temporary file and
atomic replacement, every five seconds, after joins/leaves, and on graceful exit.
Welcome credentials are persisted before they are sent. Load validates the save
before accepting clients; a corrupt/unwritable save fails visibly. The save format is
version 3 (seven skills, eight slots, saved enemies). Version 1 and 2 saves load and
keep everything; the file is copied to `world.v<old version>.json` before the first
new save. A removed world resource must be listed in `retiredResources`, or saves that
remember it are refused. Do not edit the
save while the server runs. A crash can lose up to the last periodic interval of
gameplay, while a graceful restart preserves progress and pending respawn timers.
Cooldowns survive reconnect and restart. Restart resumes the saved world clock;
offline wall-clock catch-up is not simulated.

## Protocol and limits

Packets are raw UTF-8 JSON with `v:1`. Channel 0 is reliable for hello, welcome,
commands and explicit error replies; channel 1 carries sequenced unreliable full
snapshots. The contract is in
`docs/history/2026-11-07-willowmere-hosted-prototype-design.md`.
Elowen exchanges five logs for five coins once, with 50 XP. Death restores player HP at the village spawn and preserves belongings.

Items, recipes, skills, gathering tiers and enemies are data in `world.json`,
generated from `tools/progression.py`. A gathering tier names its skill level, tool
tier, XP and time; an enemy names its health, timings, rewards and drop chances.
Adding a tier means adding rows there, with no server change.

Equipment has eight slots: weapon, offhand, head, body, hands, legs, feet and
trinket. Block adds up across them to at most 75% of a hit.

The starter tools are `bronze_axe`, `bronze_pickaxe` and `bronze_sword`. New profiles receive one of each; existing
version-1 saves migrate once through persisted `starterGranted`. Legacy inventory
overflow remains intact. Normal item additions respect a 28-slot backpack: coins
stack, logs/ore/equipment each occupy one slot. Equipped weapons sit outside the
backpack; swaps and unequips are transactional. Gathering requires the appropriate
owned or equipped tool. Combat deals two damage unarmed, or the equipped weapon's
server-catalog damage, on that weapon's own swing time.

Additional version-1 commands are `equip {item}`, `unequip {slot}`,
`drop {item,count}`, `pickup {target}`, and `use {item,target}`; all include `seq`.
Using logs on guide 101 follows the same path/range/quest logic as talking.
Unsupported uses and ordinary capacity/missing-item failures are nonfatal game
feedback. Malformed counts, unknown items and stale sequences are rejected.
Pickup follows a server path and rechecks range, capacity and availability on
arrival. Each drop has a unique persistent ID at least 1,000,000, a count of
1..1,000,000 and a server-chosen position. There are at most 256 ground records.
Only one player can acquire a record in a pickup race.

The recipient's player snapshot contains `inventory:[{item,count}]`,
`equipment:[{slot,item}]`, `inventorySlots:28`, `slotsUsed` and `pendingCoins`.
Other players never receive these private fields. Public `groundItems` entries
contain `{id,item,count,x,z}` within the interest radius. When coin rewards cannot
fit, they remain as persistent pending coins and are automatically claimed once
space permits. Full-backpack gathering/pickup never grants XP, depletes a resource,
or destroys items. Saves persist equipment, the migration flag, pending coins,
ground items and the next ground ID alongside the existing progression/cooldowns.
Incomplete or semantically invalid item state fails before changing the world.
XP rewards saturate at the save format's maximum rather than overflowing or
creating a profile that cannot reload.

Commands are capped at 2 KiB, JSON nesting at eight levels, 40 commands/player per
second, and eight received packets/peer per simulation interval. The host processes
at most 256 events or two milliseconds per polling batch. Unknown fields, forged
items/damage, nonfinite destinations, stale sequences and unknown credentials are
rejected. Repeated invalid commands or floods disconnect that peer. A hello must
arrive within five seconds. ENet incoming waiting data is bounded at 64 KiB/peer;
outgoing command queues are bounded at 256 entries/256 KiB. Snapshots are capped
at 64 KiB. Only the recipient receives inventory/XP/quest progress; distant actors,
resources and enemies are omitted. Profile storage has a 10,000-profile ceiling.

Reconnect credentials use 256 bits from BCryptGenRandom on Windows and getrandom
on Linux. They are anonymous prototype bearer credentials, not production account
authentication. Native UDP is not encrypted; keep this development host private.
A public deployment needs the operator's selected destination, TLS gateway/origin
policy, firewall and process supervision, private storage/backups, and an account
authentication decision. No public deployment or paid infrastructure is installed.

## Qualification

`OathmereServerTests` checks authority, movement speed and paths around houses/water,
range/cooldowns, malformed/oversized/nonfinite/stale commands, private progression,
single-use rewards, death/respawn, depletion/respawn, reconnect/restart cooldowns,
proximity, empty-world ticking, and corrupt/unwritable storage.
Water rectangles are finite, ordered, within world bounds, uniquely identified,
and aligned to the navigation grid. Their minimum edges are blocked and maximum
edges are walkable banks. Loading a profile stranded by updated content moves only
its position to the validated spawn; credentials, IDs, inventory, XP, quest and
action cooldown remain intact. Host/build tests cover external paths, process
identity, publication boundaries, runtime gateway settings and build preflight.
`OathmereInventoryTests` additionally checks capacity, tools, catalog damage,
equipment/privacy, drop/pickup races and range, persistent unique ground IDs,
bounded ground records, once-only legacy migration, use actions and full-bag rewards.
`OathmerePacing [hours] [level] [skill]` is not a test: it plays a fresh character
through the real rules and prints when each level and kit is reached. Run it after
changing XP, recipes, enemies or resources.

`OathmereDataLockTests` starts actual server processes to check exclusive ownership,
continued client service after a rejected second owner, and lock reacquisition
after graceful exit or forced process termination.

The real ENet probe supports `--clients N --seconds N`, `--exercise` (gather,
quest, combat and shared-state assertions), `--resume-file <private-file>`
(reconnect across a restart), and `--flood` (one hostile peer while healthy peers
continue). A Windows end-to-end run starts detached local servers, exercises the
world, restarts it, then runs 64-client and flood checks:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File server/tests/Qualify.ps1 -Port 27056
```

Use `-LoadOnly` or `-FloodOnly` to repeat just those checks. Evidence is retained
under `logs/oathmere/`; server data and credentials stay in ignored `.temp/`.

Historical prototype baseline before this repository migration (Windows Release,
2026-11-07): 64 simultaneous
loopback ENet clients for six seconds, 7,616 delivered snapshots and 44.8 MB read by
the probe; minimum client tick span 118. The server averaged 7.57 ms/tick and peaked
at 17.58 ms including serialization, periodic persistence and flushing. A 200-command
flood disconnected its sender while three healthy clients continued for 118 ticks.
Two-client gameplay and a real process restart preserved player identity, the
completed quest and seven earned coins. Linux GCC 15 independently built all
targets, passed the core suite and ran 40 headless ticks in two seconds.

These are bounded local prototype measurements, not Internet/MMO capacity claims.
The current proximity filter scans connected players, and co-located clients still
produce quadratic snapshot traffic. Measure representative hardware/network loads
before selecting an operational peer limit.
