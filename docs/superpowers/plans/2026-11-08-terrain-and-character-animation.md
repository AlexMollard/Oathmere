# Terrain and character animation implementation plan

> **For agentic workers:** Use superpowers:subagent-driven-development for scoped
> tasks and dispatching-parallel-agents only across the independent owned files.

**Goal:** Blend terrain transitions and animate proper skinned travellers on both renderers.
**Architecture:** Portable mesh materials, deterministic rigged assets, shared C# visual states.
**Tech Stack:** Python/glTF, existing Mixamo rig/idle/walk, public C# Animation SDK, Vulkan/WebGPU.
**Spec:** ../specs/2026-11-08-terrain-and-character-animation-design.md

## Global constraints

- Master is explicitly user-authorized; initial published base b40ad53/fd4e9071.
- No server authority/save or private progress changes; same shared C# client.
- New animated prefab names TravellerAnimated and GuideAnimated; clip names
  Idle/Walk/Chop/Mine/Attack/Hit (Death optional); human visual1.7–1.9m.
- Keep original image bytes; use portable render features and existing SDK.
- No worker git/engine/shared builds/live processes/Mind/Axiom writes.

## Review focus

- Alpha borders, diagonal/corner intersections and water banks: no holes/z-fighting.
- Bind pose, centimetres/metres, root translation and child transform duplication.
- Missing clips/first async model readiness, frequent snapshots and one-shot hit reset.
- Remote activity visibility without exposing private inventory/equipment.
- Actor teardown, skin/database lifetime and published assets on both backends.

### Task 1: Portable terrain blending

**Owner:** terrain worker. **Files:** tools/generate_art.py; game/assets/models/Village.*;
game/scenes/Willowmere.scene.toml; new tests tools/tests/test_terrain.py and optional
terrain helper module. Do not touch character assets/prefabs or C#.

- [x] Inspect existing portable COLOR_0/vertex_color and alpha-blend implementation.
- [x] Add meaningful failing geometry/coverage/continuity tests.
- [x] Implement smooth grass variation and feathered earth/path transitions using
      deterministic shared border values and continuous UVs; keep opaque substrate.
- [x] Generate/validate affected world assets without changing gameplay positions.
- [x] Report exact features/flags, geometry budget, tests and final source freeze.

### Task 2: Mixamo-compatible original skinned characters

**Owner:** rig/assets worker. **Files:** new tools/generate_characters.py and tests;
game/assets/models/characters/**; new TravellerAnimated/GuideAnimated prefabs;
docs/art/2026-11-08-character-animation-provenance.md. Do not touch village generator,
existing generated actor prefabs, C# or ProjectSettings (root handles publication).

- [x] Inspect existing HumanDemo rig/idle/walk and public SDK/scene examples.
- [x] Test bind-pose/weights/units/root lock/clip channels before generation logic.
- [x] Produce original clothed low-poly geometry skinned to the existing rig;
      preserve source idle/walk motion and author named skeletal action clips.
- [x] Provide a deterministic, validated generator with explicit source input and
      self-contained checked-in source/generated dependencies; do not depend on an
      external sibling checkout when someone clones Oathmere.
- [x] Coordinate prefab child names/tool visibility and clips directly with client worker.
- [x] Report source provenance, clip durations, scale and final asset freeze.

### Task 3: Shared character animation states

**Owner:** client worker. **Files:** game/scripts/OathmereClient.cs, new character
state/helper files; client-tests/Program.cs/ClientTests.csproj; qualification helpers.
Do not edit assets, server, engine or ProjectSettings.

- [x] Inspect actual public Animation SDK and animator-child lookup semantics.
- [x] Add tests for visual state decisions, one-shot hits, snapshot idempotence and
      missing/delayed clips, including movement priority while approaching actions.
- [x] Use animated prefabs; select/crossfade named skeletal clips only on transitions;
      derive gathered tool from canonical resource proximity, face movement/target,
      apply locomotion speed and expose scalar observations for real qualification.
- [x] Preserve camera/menu input, profile continuity and authoritative command paths.
- [x] Compile client/run tests; extend existing runtime helpers with animation
      observations without adding a production test bridge; report final freeze.

### Task 4: Integration, review, qualification and publication

**Owner:** root. **Files:** ProjectSettings, docs/qualification, build/provenance integration.

- [x] Inspect Mixamo official sources and record the compatible import workflow.
- [x] Add new prefab/model/animation dependencies and portable feature declarations.
- [x] Review each task and final whole change; fix material findings.
- [x] Build/publish native and Web; verify actual smooth terrain and idle/walk/actions
      changing poses, multiplayer/menu/camera/gameplay and clean lifecycle.
- [x] Preserve data through owned host handoff; update publication/evidence and
      commit/push final game changes to master (engine first if generic fixes needed).

### User follow-ups during qualification

- [x] Suppress the browser context menu on the game canvas while preserving right
      button gameplay and normal page context menus. Red/green input regression
      and a trusted real browser event verify cancellation; inspect the game menu.
- [x] Fix reported building z-fighting in authored geometry, preserving the terrain,
      world layout and textures. Add a meaningful geometry regression, regenerate
      Village, republish and inspect native/Web camera sweeps before publication.

### Task 5: Preserve RGBA vertex opacity in engine render paths

**Owner:** engine worker; new dependency discovered by Task1. Work in original
C:/Users/alexm/source/repos/AetherCore; root later copies reviewed engine sources
to the submodule and publishes first. Root has declared appended MeshVertex
colorAlpha at offset100/stride104, preserving existing member offsets, and added
CPU/Node regressions. CPU test URI needs a valid VFS scheme before red rerun.

- [x] Verify red on native baked COLOR_0 alpha0/.5/1 preservation and Node worker
      prepared output; keep missing COLOR_0 alpha1.
- [x] Decode packed RGBA alpha into the appended scalar. Preserve old prepared
      AEP2 stride100 by per-vertex copy/defaultalpha1; emit/read AEP3 stride104.
- [x] Append matching native shader Vertex field offset100. Pass scalar opacity
      through the native standard vertex/fragment, alpha-mask prepass and both
      directional/local shadow paths, gated by vertex-color material flag.
- [x] Keep native existing RGB varyings/graph VertexColor contract RGB; add an
      explicit opacity varying or opt-in macro rather than breaking graph code.
- [x] WebGPU input append location8 float32 at colorAlpha offset; update BOTH
      main and custom mesh vertex layouts. Existing RGB stays location1.
- [x] Web standard mesh vertex shader uses that alpha when vertex_color enabled;
      existing raw RGB/looks behavior stays unchanged. Validate finite opacity.
- [x] Update resources/web/streaming-worker.js to emit104-byte vertices including
      alpha and AEP3 magic, with correct admitted budget including32-bit indices.
- [x] Tests exercise native decode and prepared old/new format semantics, worker
      packing and shader compilation. No scene/ECS access on render thread,
      unrelated user edits, hooks/automatic CI, git mutations, runtime launches,
      host/private-state changes or memory writes. Root owns full gauntlet,
      actual hardware captures, submodule update and final publication.

### Task 6: Memory pressure and stalled-frame liveness

The user explicitly requested fixing the memory issue before final qualification
and publishing the updated engine pin. Preserve animation/shadow features and the
configured maximum world capacity; do not close unrelated user applications.

- [x] Replace eager worst-case native animation scratch allocation with demand-sized,
      geometrically growing per-frame-slot storage. Count immutable draw/job data,
      share exact dispatcher dedupe keys, retain configured hard caps, and keep all
      existing in-flight resources valid. Allocate replacements transactionally.
- [x] Test small-world footprint, deduplication, capacity boundaries and growth with
      meaningful GPU-free regressions before native implementation verification.
- [x] Correct snapshot age after a long frame stall: a newly received valid snapshot
      must reset silence to zero; genuine missing snapshots must still time out.
      Four client regressions observed red then green; shared client compiles.
- [x] Review lifetime/budget logic independently; run full engine gauntlet, rebuild
      both exports and run gameplay, multiplayer, allocation/lifecycle checks.
- [x] Publish engine first, fast-forward the submodule pin, update evidence and push
      Oathmere master; leave the self-host and private data intact.
