# Oathmere playable vertical slice qualification

Qualified locally on 8 November 2026. Oathmere owns the game/server; Willowmere is
the starter village. One shared C# client runs on native Vulkan and hardware WebGPU
against the same persistent authoritative server.

## Delivered behavior

The rebuilt village includes timber/stone buildings, original textured surfaces,
a pond with bank-side willows, and perspective follow/orbit/zoom controls. The
28-slot backpack has six original item icons, equipment, descriptions, quantities,
legacy overflow paging and item targeting. Context menus cover inventory, resources,
NPCs, enemies, players, buildings, water, props, ground and drops. Equip, gathering,
quest use, combat, dropping and pickup remain server-authoritative.

The server grants starter tools once, requires appropriate tools, validates slot
capacity and pickup races, persists shared drops/equipment/pending rewards, and
holds an OS lifetime lock on its private data directory. Existing profiles migrate
without losing progression. Water is an authoritative navigation obstacle.

## Verification

| Check | Result and retained evidence |
| --- | --- |
| Engine Debug gauntlet | PASS: 1,727 native cases, all four CTest suites, GPU abstraction guard, clean Editor/runtime Vulkan validation smokes. `logs/oathmere/engine-gauntlet-final.json` |
| Windows standalone server | PASS: five CTest groups, including inventory authority/persistence and real-process data-lock rejection plus graceful/crash reacquisition. `logs/oathmere/server-ctest-final.log` |
| Linux standalone server | PASS: GCC 15 build, five CTest groups; real ENet gameplay, restart/resume, 64-client load and hostile-peer isolation. `logs/oathmere/linux-server-tests.log`, `logs/oathmere/linux/result.json` |
| Shared client | PASS: 296 assertions, clean C# build; camera, protocol, responsive inventory/menu layout, texture assignment lifetime, widget ownership and popup text geometry. `logs/oathmere/client-tests.txt`, `client-build.txt` |
| Native Vulkan gameplay | PASS: equip/unequip/drop/pickup, arrows/MMB/Home, nickname capture, walking, five logs, use-on-guide quest, ore, sword combat and blocked water feedback. `logs/oathmere/native-final/native-gameplay.json` |
| Menu layout/lifetime | PASS: final actual native text rectangles all fit inside the popup; six open/close cycles each return to 148 UI elements and 229 scene entities. World menus separately checked for guide, building, barrel, water and willow. `logs/oathmere/native-menu-final/native-gameplay.json`, `native-world-contexts.json` |
| Hardware WebGPU gameplay | PASS on AMD RDNA 4, nonfallback adapter: same gameplay/inventory, real drag/wheel/Home, menu resize/input consumption, private progression, join/leave, reconnect and reload. Zero browser/page errors. `logs/oathmere/browser-final/browser-gameplay.json` |
| Mixed clients | PASS: native Vulkan plus two independent browser contexts share one world; three visible players, leave propagation and recipient-only inventory/equipment verified. |
| Native package | PASS: publish job `4b4a5ac6-324d-414a-935c-cab6d661d262`, all nine publication stages. Three delivered-package hidden startup/shutdown cycles, bundled .NET 10.0.11, zero error/VUID diagnostics and byte-unchanged package. `logs/oathmere/native-package-lifecycle-final.json` |
| Web package | PASS: publish job `f385b108-7c89-4451-a77a-19f7efaefa45`; compilation/import audit, manifest integrity, relocated ZIP and iframe startup. `game/Builds/Web/Oathmere/manifest.json` |
| Art | PASS: deterministic generation, 23,760 triangles, 57 globally unique material names, referenced textures and original PNG bytes retained. `logs/oathmere/art-validation.json`, `art-image-validation.json` |
| Independent source review | All findings resolved, including icon texture churn, data ownership, resize handling, solution path, XP limits and menu/HUD child cleanup. `logs/oathmere/final-review.md` |

Native/browser gameplay ended with seven earned coins and 160 XP; two ore were
collected while the mining action continued before the combat click. Windows
64-client six-second probe measured mean 7.958 ms / maximum 18.294 ms server ticks.
These are bounded local prototype measurements, not an Internet/MMO capacity claim.

The browser drag qualifier waits for real production ticks around pointer edges.
An earlier harness failure moved before middle-down was processed, losing the
first drag segment; the corrected expected pose matches the actual move packet
within 0.000003 world units. No game behavior or tolerance was weakened.

Final visual inspection found popup text using local offsets while the UI expected
canvas coordinates. The last correction places owned menu labels at absolute
positions inside their panel. Native rendered-rectangle/lifetime assertions and a
fresh hardware WebGPU inventory-menu capture pass after this correction. The full
gameplay loop above preceded this final placement-only change; gameplay, protocol,
camera and server behavior did not change. Both packages were rebuilt afterward.

The stock lifecycle helper could not close hidden runtime windows through
CloseMainWindow and forced its first diagnostic runs. The final hidden-package
qualification instead sent WM_CLOSE to the GLFW HWND verified against each owned
PID, then required exit code zero and the final shutdown marker. It did not modify
engine behavior or the delivered package.

## Local hosting handoff

The prior host was stopped through its authenticated ownership path and saved
gracefully. Its private world file was copied byte-for-byte with a separate backup;
all four existing profiles, credentials, inventory, XP, HP and quest state were
verified preserved. Test-world data was kept separate. The browser storage ID
`aethercore.willowmere.prototype`, resume key `willowmere_resume` and Web origin
remain unchanged.

The Oathmere host is running at **http://127.0.0.1:18991/**, with gateway
`ws://127.0.0.1:8789/net` and native UDP `127.0.0.1:27056`. Private data is in
`.temp/oathmere-host/data`, ownership records in `.temp/oathmere-host/runtime`.
`logs/oathmere/host-handoff.json` and `final-host-smoke.json` record the final handoff
and a hardware browser connection with starter items. Qualification apps/browsers
were closed; only the intended self-host services remain.

## Reproducibility and limits

The initial qualification used original engine commit
`d3b23c8308bd72a2d4127d864931f5ffb48f02b8` plus the recorded generic overlay.
On explicit authorization, those identical 37 files were committed and pushed to
AetherCore `master` as `fd4e9071efcb414458dbed4c615caa424775f82b`, then pinned by
Oathmere's initial `master` publication. The historical package manifests record
the earlier build identity; source correspondence was verified before publication.
See [publication record](2026-11-08-publication.md).

Native wheel injection is unavailable through the control endpoint; physical
native-wheel input was not separately injected. Browser wheel input was tested,
and both clients share the same camera code. Current Linux checks cover the
headless server, not a fresh Linux graphical package. This is local installed
hardware qualification, not a clean-machine or public-host deployment.

Passing this game fixture does not establish complete Vulkan/WebGPU engine effect
parity; the engine's published bounded coverage remains applicable. No paid/public
hosting, automatic CI triggers, hooks, trade, bank or crafting systems were added.

Original generated image prompts, exact asset paths and built-in image tool mode
are retained in [art provenance](../art/2026-11-08-generated-asset-provenance.json).
All eleven final images are under `game/assets/ui/items` and `game/assets/textures`.
