# Weathered Village Composition Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans or
> superpowers:subagent-driven-development task by task. Preserve exclusive file
> ownership and integrate generated outputs sequentially.

**Goal:** Give Willowmere recognizable working-building silhouettes, authored
ground relief and a richer cohesive woodland while preserving its playable routes.

**Architecture:** Reuse the existing Python authoring/import pipeline, serialized
terrain lattice, continuous-interior meshes and trunk/canopy/LOD bindings. Engine
and server authority remain unchanged unless verified requirements demand otherwise.

**Tech Stack:** Python 3.13, existing numpy/Pillow, glTF, AetherCore AssetPacker,
shared C# game and authoritative dedicated world.

**Spec:** `../specs/2026-11-30-weathered-village-composition.md`

## Global constraints

- No desktop input, live-save restoration, cloud costs or automatic CI.
- Keep original identities, resource semantics, footprints, doorway and work routes.
- Keep drooping bank willows; all trees remain cuttable and props examinable.
- Keep the same terrain triangles and art on Vulkan and WebGPU.
- Commit substantial milestones; integrate and push to master, engine before pin.

## Review focus

- Level doorstep pads must connect to relief without steep seams or floating props.
- Tall chimneys, gables and awnings must not remain opaque inside the hidden roof.
- Tree import must preserve material semantics and picking bounds in every LOD.
- New materials must suit the frontier palette rather than introduce bright toy art.
- Source previews and mechanical checks must not be reported as live visual proof.

## Tasks and ownership

- [x] Root: inspect creator-supplied free nature models and license; select a
  coherent family only after reviewing actual contents and silhouettes. Own new
  nature importer/source records and later tree-family integration.
- [x] Building worker: own `tools/house_interiors.py` and its
  focused tests. Establish baseline, add distinct inn/workshop/cottage roof and
  chimney geometry, preserve every doorway/furniture route and roof ownership;
  verify generated bounds, noncoplanar surfaces and source geometry before commit.
- [x] Relief worker: own new `tools/village_relief.py`, focused
  relief tests and necessary `tools/generate_art.py` terrain/grounding integration.
  Establish baseline, define authored rises and locked pads, adapt baked village
  ground/props to that surface, and verify shared samples, slopes and water edges.
- [x] Root: review source changes, integrate worker source changes, regenerate
  canonical output once after dependencies settle, and inspect all changed files.
- [x] Root: run relevant combined tests, deterministic regeneration, identity and
  interaction/bounds audits, texture audit and actual desktop/Web asset packs.
- [ ] Root: record exact source/package evidence and pending rendered acceptance;
  commit/push the coherent art milestone. Do not overwrite the open old package.

## Additional accepted scope

- Model biome climate from latitude, elevation, moisture, coast and rain shadow,
  following Alex's chart. Keep this small valley temperate; give authored shores,
  exposed hills and cultivated ground distinct habitats. Fantasy overlays retain
  their natural base and have a specific cause in the world.
- Feed the same biome query into terrain tint, grass growth and woodland family
  choice. Preserve the handcrafted map and existing resource identities.
- Use three tree levels and real stump visibility on authoritative depletion.
- Correct equipped-item grip in the canonical modular avatar, retaining existing
  authored animation channels. This milestone is pushed as `da2ad97`; source pose
  tests and real asset baking pass, rendered gameplay checks remain pending.

Native managed worktree creation did not return a usable checkout. Workers used
exclusive files in the canonical checkout instead; only root operates the shared
Git index. No duplicate worktree creation or manual checkout fallback was used.
