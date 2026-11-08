# Village Adventure Implementation Plan

> **For agentic workers:** Use executing-plans with independent parallel domain
> workers and a fresh final reviewer. Steps use checkbox syntax for tracking.

**Goal:** Deliver a complete persistent village adventure with original new models.
**Architecture:** Additive server-owned progression and transactional interactions;
shared C# presentation consumes snapshots; deterministic art generators supply
prefabs. Preserve the existing engine and host boundaries.
**Tech Stack:** C++23, nlohmann JSON, C#/.NET10, Python, AetherCore Vulkan/WebGPU.
**Spec:** ../specs/2026-11-08-village-adventure-design.md

## Global Constraints

- No git mutations, commits/pushes, pin updates, hooks or automatic CI.
- Preserve existing working changes and live private data; candidate data isolated.
- Root owns builds/publication/live qualification; workers never touch live host.
- Exact IDs/recipes/wire fields/values are defined by the spec.
- Models use original code-generated geometry, preserve rig and existing assets.

## Review Focus

- Full inventory or integer overflow cannot partially consume recipe inputs.
- Same/replayed commands and repeated guide clicks cannot double-pay rewards.
- Stop, move, disconnect and missing equipment cannot complete stale work.
- Old saves default new fields without losing items, credentials or progression.
- New enemies/stations cannot bypass proximity, authorization or privacy checks.

### Task 1: Persistent authoritative adventure

Files: server/World.hpp, World.cpp, Persistence.cpp; server/tests/AdventureChecks.hpp
and existing WorldTests.cpp. Consumes world metadata from spec. Produces v1 additive
adventure fields, interact/eat commands, Warden and crafting/contract semantics.

- [ ] Add behavioral tests first for a complete arc, missing/full/overflow inputs,
  replay, cancellation, combat gates, food/death, old and new save continuity.
- [ ] Run to establish missing behavior; implement focused helpers rather than
  expanding the already large command handler unnecessarily.
- [ ] Build in isolated out/server-adventure and pass all server CTest suites.

### Task 2: Original activity and creature models

Files: tools/generate_adventure_art.py, tools/tests/test_adventure_art.py; owned new
models/prefabs/icons and improved MeadowSlime only. Does not modify world JSON,
Village/scene/character assets or shared generate_art.py without coordination.
Produces six prefabs and three icons using the exact names in spec.

- [ ] Test mesh/material/prefab validity, distinct silhouettes, deterministic bytes.
- [ ] Implement generator with existing Mesh/prefab helpers, then generate and pass
  deterministic art tests and existing validator (extend validator only if needed).

### Task 3: Shared game content, journal and actions

Files: game/assets/world/world.json (root), game/scripts/OathmereClient*.cs,
InventoryUiLogic.cs, VillageProtocol.cs, AdventureUiLogic.cs, client-tests.
Consumes Task1 fields and Task2 prefab/icon names.

- [ ] Add tests for objective texts/progression, known items/food, protocol optional
  additive fields and privacy, station context actions and compact layout.
- [ ] Implement station/enemy spawning, hover/left/right-click, eat input, current
  journal objectives/reward/completion, minimap and disconnect cleanup.
- [ ] Pass pure client/animation suites and shared script compilation.

### Task 4: Qualification and delivered local world

Files: tools/qualify_adventure_native.py, tools/qualify_adventure_browser.mjs,
tools/build.py test integration, docs/qualification and CLIENT/README.

- [ ] Build server and isolated Windows/Web packages from frozen canonical source.
- [ ] Run old gameplay regressions plus full new fresh-profile loop on both targets;
  prove crafted/eaten inventory and stage rewards from real wire/server state.
- [ ] Review frozen diff with fresh reviewer, fix actionable findings with tests.
- [ ] Back up latest live private save and old exports after owned stop; rebuild
  delivered server, install qualified packages, restart same origin and verify
  profile/ground-stack continuity. Run package lifecycle checks.
- [ ] Record evidence, update memory and leave local playable host running.
