# Oathmere migration and village implementation plan

> **For agentic workers:** Use superpowers:subagent-driven-development for the
> independent tasks below. No commits or pushes without the root's explicit ruling.

**Goal:** Separate the game from its engine and deliver an original redesigned
Willowmere with water-side willows, an orbit camera, textured items, inventory and
contextual interaction on both renderers.

**Architecture:** Pinned engine submodule; standalone game/server; explicit engine
source/build overrides; one shared C# client and canonical world definition.

**Tech:** CMake, existing C++/ENet server, C# SDK, procedural glTF, Vulkan/WebGPU.

**Spec:** ../specs/2026-11-08-oathmere-repository-and-village-design.md

## Global constraints

- Preserve original playable copy and private progress until replacement passes.
- Generic SDK/render/input fixes stay in AetherCore; game rules stay in Oathmere.
- Keep CI manual, git publication gated by engine instructions, no paid hosting.
- No copied RuneScape assets; canonical water/resource locations per spec.

## Review focus

Missing/uninitialized/dirty submodule; renamed paths and spaces; old profile IDs;
water routes/saved positions; perspective picking after resize/orbit/zoom; HUD
occlusion/input capture; ownership on stop/reload; browser/native parity.

## Task 1 — Foundation and engine boundary (root)

- [x] Create private repo and local master repository/submodule at engine/AetherCore.
- [x] Copy only game sources to the new layout; preserve prior qualification records.
- [x] Overlay reviewed generic engine changes into the child, with provenance;
      remove game-specific root engine CMake integration.
- [x] Add root ignore/agent guidance and verify no old machine paths are tracked.

## Task 2 — Server, builds and hosting migration (worker)

- [x] Adapt root/server CMake, SDK references, host/qualification/build helpers to
      the frozen layout; default submodule, explicit developer overrides.
- [x] Add failing tests for external paths and water obstacles/profile relocation.
- [x] Implement canonical water validation/path blocking; retain authority/privacy.
- [x] Verify standalone build/tests and owned start/stop using alternate ports.

## Task 3 — Village art and canonical world (worker)

- [x] Update the generator and shared world JSON with specified pond/bank willows.
- [x] Rebuild original terrain, detailed village/characters/trees and scene.
- [x] Verify dependencies, deterministic generation, willow-to-water distance and
      no decorative tree placements that contradict the requested biome.

## Task 4 — Camera, client and HUD (worker)

- [x] Test perspective ray picking, orbit bounds and input capture before code.
- [x] Implement client name, orbit/follow/zoom/reset and less cluttered brown HUD.
- [x] Keep protocol, resume storage compatibility and teardown behavior.
- [x] Compile C# and verify pure tests; coordinate qualification projection helpers.

## Task 5 — Integration, review and qualification (root)

- [x] Run relocated native/server/client builds, hardware browser and gameplay,
      camera/resize/water/lifecycle/reconnect checks; inspect screenshots.
- [x] Request independent final review and resolve material findings.
- [x] Refresh docs/evidence and safely hand over hosting after preserving data.
- [x] Prepare concrete engine/game publication changes for approval if required;
      never claim a clean reproducible engine pin while relying on dirty fixes.

## Task 6 — Authoritative inventory and item actions (server worker)

- [x] Parse the canonical item catalog, grant a once-only starter kit, and enforce
      28 backpack slots with transactional capacity checks and equipment swaps.
- [x] Add equip/unequip/drop/pickup/use commands, persisted bounded shared drops,
      pending coin rewards, recipient-only equipment and legacy-save migration.
- [x] Test persistence, races, stale sequences, full bags, tool requirements and
      untrusted commands; refresh real network probes and endpoint defaults.

## Task 7 — Inventory UI and contextual interaction (client worker)

- [x] Implement textured 28-slot inventory, equipment, descriptions and quantities.
- [x] Add bounded menus for inventory, actors, scenery, resources, water and ground;
      primary actions, use targeting, examine, cancellation and input consumption.
- [x] Test pure interaction/protocol behavior, then extend both runtime qualifiers
      to verify menus and authoritative item actions without accidental movement.

## Task 8 — Original item and material textures (art worker)

- [x] Generate each icon/texture with the built-in image tool and retain provenance.
- [x] Save assets in the game workspace and wire UVs/materials and scenery metadata.
- [x] Validate dependencies, deterministic geometry and both actual renderers.
