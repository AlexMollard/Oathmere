# Lit woodland wind qualification

This pass connects the existing engine wind deformation to the new woodland.
Source and asset results below do not establish observed in-game motion. No host,
player saves or game windows were changed by this pass.

![Actual cooked leaf attachment weights before and after](../images/oathmere-canopy-wind-source.png)

The diagnostic uses the real broadleaf cooked mesh: purple dots are stationary
attachments; green/yellow triangles contain vertices that can sway. It is not a
gameplay screenshot or a rendering of the engine shader.

## Fixes

- Mark only runtime canopy materials as foliage, retaining source metadata and
  avoiding the prelit flag. Bark, primary UVs, normals, AO and geometry stay fixed.
- Bake wind weights for unskinned lit foliage. Parse the five relevant material
  flags as exact top-level booleans; false, nested or nonboolean keys cannot enable
  wind, sky, prelit or character behavior.
- Use island-relative rigid attachments for lit leaves. The old fixed 5 cm contact
  shell and flat-card rules pinned nearly every small normalized leaf; neighbouring
  leaves also incorrectly acted as rigid supports. Legacy prelit tuft/fringe/decal
  rules remain unchanged.
- Advance the existing model-bake behavior revision so unchanged older assets are
  rebuilt. Keep mesh formats, primitive identities and authored material ownership.
- Pad native static visibility spheres by 10 cm in world space, covering the shared
  wind displacement as WebGPU already does. Preserve skinned/contact-shadow bounds.
- Restrict the native directional shadow's old 60 cm caster bias to prelit foliage.
  New lit canopies use their actual swayed depth on both backends.

## Evidence

| Check | Evidence | Result |
| --- | --- | --- |
| Lit/legacy leaf contacts, small flat/tilted leaves, false flags and skin exclusion | Engine `logs/lit-leaf-final-tests.log` | 5 cases, 404 assertions passed |
| Native visibility margin and model-cache ownership regression | Engine `logs/lit-foliage-combined-tests.log` | 6 cases, 277 assertions passed |
| Final integrated Release build | Engine `logs/lit-foliage-combined-build.log` | EngineTests and AssetPacker built |
| Full native unit suite | Engine `logs/lit-foliage-full-engine-tests.log` | 1,778 cases / 253,253 assertions passed; 8 skipped |
| Required clangd configuration | Engine `logs/lit-foliage-clangd-configure.log` | Configured/generated |
| Actual native shadow shader compilation | Engine `logs/lit-foliage-shadow-compile.log` | SPIR-V compilation passed |
| Canonical cooked weights and unchanged geometry | `logs/woodland-wind-final-audit.json` | All 12 models passed |
| Twelve actual canonical model bakes | `logs/woodland-wind-final-bakes.log` | Passed |
| Runtime importer and LOD source integrity | `logs/woodland-wind-importer-tests.log` | 10 tests passed |
| Desktop/WebGPU asset packages | `logs/woodland-wind-desktop-pack.log`, `logs/woodland-wind-webgpu-pack.log` | Both passed |
| Actual binary package index | `logs/woodland-wind-pack-audit.json` | All 27 required assets present in both targets |

Asset-only packages are under `.temp/woodland-wind-packages/`. Desktop is
165,170,030 bytes, SHA-256 `c6bdfbcef4440daaeaba0b6e75c3f4cd83cd9686c0d04d3e5a3be1b1af6a7cd0`;
WebGPU is 237,573,284 bytes, SHA-256
`78988767be01e0320f4adee6e5a3f5d2ccb5b2d0681b8b7042a72be7b52d343a`.
These packages contain the updated cooked assets, not newly published runtime
executables/WASM or the local runtime shader fixes.

The independent binary audit hashes every mesh byte except the two UV2 wind
floats against the pre-pass bake. All twelve hashes match, proving that this pass
preserves positions, primary UVs, normals, colors, indices and mesh identities.
The original baseline is retained in `logs/woodland-wind-baseline.json`.

Joined Vulkan/WebGPU views must still verify subtle leaf motion, contact stability,
camera-edge visibility, distance transitions and matching shadows. The engine
changes and game assets are local; the existing engine pin has not been advanced.

## First rendered candidate

![Joined Vulkan village capture](../images/oathmere-vulkan-village-20261130.jpg)

This is an actual Vulkan render, resized for documentation. The original
2560×1440 capture and frame metadata are in the engine's ignored
`logs/lit-world-native-joined-capture/` directory. The bounded public desktop
runner completed 180 fixed ticks, joined a fresh isolated world on localhost
27059, and shut down cleanly with no runtime warnings or errors. All 79
mesh-bearing model sources were cooked before this run; the animation-only
Mixamo source was excluded. The earlier uncooked offline capture is retained
as failed visual evidence, not used for acceptance.

This source-runtime check does not qualify the published executable, woodland
views, motion, or WebGPU parity. It reveals remaining presentation work: a
sparse village square and small HUD text at 1440p.

The separate working-tree candidate under
`.temp/lit-world-candidate-20261130-0748/game` passed native publication through
job `43b0cac7-7dfb-4e81-90ff-a5de5637fe93`. Its snapshot records the engine
working diff and tool hashes. It is an isolated qualification candidate, not
a pinned release or a self-host update.

![Vulkan waterside woodland capture](../images/oathmere-vulkan-woodland-20261130.jpg)

The second actual Vulkan view uses the same cooked scene, with only the
capture copy's camera-focus spawn moved to `(-95, -80)` and networking redirected
to an unused localhost port. It is an offline scenery view, not a gameplay
teleport or a canonical world edit. Evidence is in the engine's
`logs/lit-world-native-woodland-capture/` directory. The 180-tick run passed.
The view confirms that leaf materials render and willows remain beside water;
motion and LOD transitions still need separate acceptance. The rectangular
pond banks remain a visible world-art limitation.

## Published WebGPU and actual joined UI

Working-tree Web publication `4ed517fb-934b-47d9-8b99-21498e21d1a9`
passed compilation/import audits, relocated ZIP startup, nested hosting, iframe
startup and hardware-adapter checks on AMD RDNA 4. Its initial canvas showed
reconnecting: changing only the verifier gateway URL left the client requesting
UDP 27056 while the isolated gateway alias allowed 27059. The gateway correctly
rejected that mismatch after upgrading the WebSocket. No gateway validation was
weakened. The owned QA host's existing deployment configuration supplies both
the gateway URL and server port.

The actual published package is served only by the isolated QA host on 18994,
with fresh data under `.temp/lit-world-qa-27059/`. The canonical host and its
player data remain untouched. The hardware WebGPU skills route then joined,
observed 110 authoritative snapshots, checked remote progression privacy, and
passed at browser widths 1440, 900 and 640. Switching tabs and selecting a skill
sent zero gameplay commands, with no page or console errors. Evidence:
`logs/lit-world-skills-browser-fixed/browser-gameplay.json`.

![Actual joined WebGPU skills panel](../images/oathmere-webgpu-skills-compact-20261130.png)

The first skills attempt failed because the test used obsolete two-tab positions
and clicked an inventory item. That failure is retained under
`logs/lit-world-skills-browser/`. Browser qualification now builds the actual
pure C# HUD layouts through `tools/hud-layout/` instead of maintaining copied
layout formulas in JavaScript. This is test tooling; it adds no production bridge.
These checks qualify joining and the skills flow, not the complete game loop or
matching animated Vulkan/WebGPU frames.
