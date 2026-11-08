# Terrain, buildings and skeletal animation qualification

Date: 8 November 2026, Australia/Sydney. Upstream engine:
`246c23f2eb8c13277c193b14102e54e1c20e7244` on `master`, also the game submodule pin.
The original developer checkout and the pinned checkout match for all 28 reviewed
engine files. Existing unrelated TestingProject work was excluded.

## Resulting behavior

Grass, earth and paths use continuous UVs and feathered RGBA vertex opacity over
an opaque ground surface. The engine preserves that opacity in native forward,
depth/shadow and WebGPU paths; AEP3 prepared meshes retain AEP2 read compatibility.
Web device limits now cover the nine-attribute, 104-byte runtime vertex layout.

The Traveller and Guide are original clothed, skinned humans. Idle/walk reuse the
existing engine Mixamo rig/motion; Chop, Mine, Attack and Hit are original skeletal
clips. Planar root motion is locked; server snapshots continue to own movement,
inventory and damage. Tools follow hand skinning and keep animating while their
renderers are hidden. See [provenance](../art/2026-11-08-character-animation-provenance.md).

Building plaster previously overlapped the foundation wall skins. Timber end caps
also shared wall planes. Stacked wall sections and corrected timber joins remove
97/97/115 positive-area conflicting triangle pairs across the three buildings.
Tests also check complete wall coverage and rail/post joins. Remaining same-material
wood joins share identical normals and world UVs. No roof overlap pair was found.
The Village has 40,550 triangles; building changes preserve terrain buffers,
scene/world positions and texture bytes. Final Village.bin SHA-256:
`61fb881e608033ee724206f43b7ef5c13012e2d299b804a39a3da216a12991c9`.

The game canvas cancels the browser context menu while preserving right-button
gameplay. Normal page context menus remain available outside the canvas.

Native animation scratch now grows geometrically from actual immutable draw/job
demand, independently for each fenced frame slot. Configured animator/node/joint
limits remain unchanged. Allocation is transactional and old slot buffers retire
through the existing fence-driven resource destruction ring. A small world no
longer reserves the configured worst case. Valid snapshots received after a long
frame stall also reset the client silence timer correctly; genuine silence and
transport disconnects still time out.

## Checks and evidence

| Check | Result / retained evidence |
| --- | --- |
| Engine full Debug gauntlet | PASS: GPU abstraction guard, all four CTest suites, 1,734 native cases / 243,818 assertions, clean Vulkan Editor/runtime smokes and graceful shutdown. `AetherCore/logs/oathmere-memory/engine-gauntlet.json` |
| Game test entry point | PASS: five server suites, 325 client assertions, 23 real-adapter/stub-SDK assertions, ten deterministic terrain/building/rig tests. `python tools/build.py test` |
| Engine regressions | PASS: native packed alpha and old/new prepared formats, worker packing, Web limits, browser hierarchy/visibility, browser right-button retention; native shaders, Web WGSL and managed WASM link/import audit. |
| Native publish | PASS: `a9e444e1-15b4-4bfd-b54d-6a4661c136cf`, complete bake/pack/script build and packaged startup verification. |
| Web publish | PASS: `55f7f0eb-a5da-44a9-8f9f-e1cb99c921fe`, manifest/import audit, relocated ZIP and iframe startup; manifest records the published engine revision. |
| Hardware browser gameplay | PASS: 17 stages, 1,081 snapshots, equipment/drop/pickup, camera/picking, gathering/quest/mining/combat, second browser presence, reconnect/reload persistence. Chrome 157, AMD RDNA4 hardware adapter; zero page/console errors. `logs/oathmere/terrain-animation-browser/browser-gameplay.json` |
| Browser rendered motion | Stationary chopping and mining pairs changed 311 and 243 pixels respectively above the unchanged comparison threshold. Both body/tool image pairs were inspected. Real camera input selects a clear side view past the willow canopy. |
| Browser context menu | PASS: trusted canvas event is cancelled, normal body event is not; actual game item menu captured. Full browser gameplay also asserts the trusted cancellation. `logs/oathmere/browser-contextmenu.json` |
| Building/terrain appearance | Four camera angles captured and inspected on each backend. Native `terrain-animation-native-final/native-buildings-0..3.png`; browser `terrain-animation-browser/webgpu-buildings-0..3.png`, under `logs/oathmere`. Geometry tests independently prove conflicting face removal. |
| Native gameplay | PASS: 13 stages, Walk/Idle/Chop/Mine/Attack clip time advancement, hit reactions, equipment/menu/camera lifecycle, gathering/quest/mining/combat and seven earned coins. No allocation or validation failures. `logs/oathmere/memory-native-final/native-gameplay.json` |
| Native package lifecycle | PASS: three fresh launches and graceful verified-window WM_CLOSE shutdowns, zero allocation/validation errors, exit zero, all 214 package files unchanged. `logs/oathmere/native-package-lifecycle-final.json` |
| Actual native animation storage | Two-character scene: six queue/slot allocations of 45,056 bytes, 270,336 bytes total (264 KiB), versus the former 216 MiB fixed reservation. Mapped storage is additional and recorded in growth logs. |
| Actual crowd growth | PASS: 63 ENet probe clients plus the native player; peak 64 players and 65/65 ready animated actors. Twelve seconds / 15,060 delivered probe snapshots; animation device scratch grew to 1,081,344 bytes (about 1.03 MiB), no overflow/allocation/skinning diagnostics, then returned to the original player count. This includes pose deduplication, not 64 unique animation states. `logs/oathmere/memory-crowd/report.json` |
| Capacity regression | PASS: seven focused cases / 2,075 assertions cover deduplication, overrides, overflow-safe bounded growth and 2→64→1,024 distinct crossfading states. Configured capacities were not reduced. |

## Qualification limits

The live self-host and private data remain at the existing origin/ports; no save
migration or reset was needed. Test clients use separate local credentials. The
browser storage ID and resume key remain unchanged. Refresh an open browser page
to load the rebuilt export at http://127.0.0.1:18991/.

Before the memory fix, native qualification encountered actual
`VK_ERROR_OUT_OF_DEVICE_MEMORY` failures and a failed script export under substantial
machine memory pressure. Source inspection confirmed that models already share
their mesh/animation database; the avoidable cost was the eager 216 MiB animation
scratch reservation. Those failed diagnostic logs are retained. The final results
above are fresh post-fix runs with allocation warnings treated as failures. Other
user applications were left running. These checks establish the measured reduction
and successful fixture runs, not immunity to arbitrary external memory exhaustion.

This qualifies a local installed-hardware fixture, not complete engine feature
parity, a clean machine, fresh Linux graphics, Internet hosting or MMO capacity.
Native wheel injection remains unavailable; real browser wheel input is checked.
No automatic CI trigger or hook was added.

`logs/oathmere/qualification-current.json` retains source/evidence hashes and the
four original profiles' credential/progress continuity check. All test clients were
closed; the existing self-host remains running. Native binaries were built and
qualified from the exact three-file memory patch before its commit object existed;
those sources were then compared with the clean published pin. The final Web
manifest records that published engine revision. Build products, logs and private
world/profile data remain ignored.
