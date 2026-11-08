# Grounded world and modular characters implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Correct scale and gritty presentation while adding real modular armor
and persistent customization before publishing Oathmere.

**Architecture:** Keep authority and persistence in the C++ dedicated world. One
C# client renders public equipment/appearance through a shared modular rig on both
backends. Import and retarget reviewed online art offline; derive metric scenery
and material presentation without touching live saves.

**Tech Stack:** Existing C++/CMake server, C# gameplay SDK, Python glTF pipelines,
native Vulkan and hardware WebGPU qualification.

**Spec:** docs/superpowers/specs/2026-11-08-grounded-world-and-modular-characters-design.md

## Global constraints

All shell commands use rtk. Preserve current dirty work and live profiles. No
automatic CI/hooks. User authorizes engine master push, clean submodule pin and
Oathmere master push. Separate source authorship; no concurrent scene/publish runs.
Use real online licenses and provenance. Current prior qualification is historical.

## Review focus

Bind/rest mismatch and head/neck/armor seams; mixed-body clothing; malformed public
appearance or equipment packets; failed purchases/swaps losing items; hidden panel
input, drag cancellation and suspended/disconnected previews; actual GPU/CPU budget.

## Additional approved scope

Buildings are continuous rooms in the current map. Author separate House_301,
House_302 and House_303 roots with complete Roof_* child groups, 1.4m doorways,
0.24m perimeter walls and furniture sized for adults. Preserve plot bounds and
saved positions. Hide the current room's roof on entry; restore it on exit.
Move the existing three stations inside the inn/forge and add resident Mara's
ordinary proximity dialogue. Match all furniture AABBs to generated geometry.
Use half-metre navigation for these doorways and verify all four orientations,
collision, stations and saving/reconnecting inside without any scene transition.

Keep the complete gateway/engine 64KiB packet boundary. Select self and nearest
63 other visible players deterministically; retain all authoritative sessions.
Verify the worst populated snapshot including equipment, appearance and drops.

## Tasks

1. Engine integration: full gauntlet and system-order tests; commit/push five
   engine fixes; verify remote master; reconcile identical submodule working files
   without discarding them, advance clean pin. DONE engine648e7c23, followed by browser material parity028d83d7 and isolated verifier routinga9ee1423.
2. Modular art worker: new tools/import_modular_characters.py, focused offline
   tests, third_party/quaternius/source and runtime vendor/prefabs. Validate actual
   CC0 sources; bake reviewed 65-joint parts, head/collar and hair, rest-aware ten
   clips and tool grips. Supply runtime part/appearance manifest and item icons.
3. World presentation worker: tools/presentation_scene.py, generate_art.py,
   generate_adventure_art.py and focused tests. Use measured architecture and
   authentic weathering, human-scale stations and visible collision footprints.
   Curate online medieval modules/textures where appropriate; no world/save edits
   or staging while other workers author. Supply reproducible geometry/materials.
4. Rules worker: server/World.hpp/.cpp, Persistence.cpp, isolated rules helpers,
   server tests; owns world.json additions for items/shop only. Red/green bounded
   appearance, four equipment slots, public visual fields, atomic shop/economy,
   defense, legacy defaults and restart persistence. Publish exact wire contract.
5. Root/client: modular body visibility integrated with CharacterAnimationVisual,
   public appearance/equipment parsing, Gear/Appearance/Supplies UI and deliberate
   drag/drop/input behavior. Add focused pure/actual dispatch tests, preserve old
   weapon API and existing controls. Coordinate source files before edits.
6. Review and qualify: source/SDK/server suites; actual native/Web purchase,
   equip/unequip/cosmetic/remote/reconnect journeys, starter loop, metric/hero views,
   small-screen UI, timing and lifecycle. Fix concrete failures, safely install
   with latest-save backup, document bounded evidence. Commit/push Oathmere master
   with enginea9ee1423 pin; verify both remotes and repo hygiene.
