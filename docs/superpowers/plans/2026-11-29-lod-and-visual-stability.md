# LOD and visual stability

Alex requested reusable engine LOD and fixes for building depth conflicts,
clothing intersections, NPC idles and inverted vertical camera dragging. Build
directly under the standing instruction to choose sensible defaults.

Use authored mesh representations in exclusive distance bands. A reflected
engine LOD Level component applies to its entity and descendants, measured from
its transformed local anchor independently for each camera. The same predicate
filters native and WebGPU extraction before mesh/pose submission. Shadow and
blob submissions use the viewing camera's representation. Existing grass LOD
continues to operate independently. Rendering selection never disables gameplay.

Generate reduced distant Oathmere geometry deterministically from source models,
retaining near geometry, coordinated materials, semantic identities and all
harvesting/depletion/regrowth/canopy behavior. Fix visual bugs at their verified
geometry, visibility, animation-space or input source rather than depth bias or
global scale offsets.

| Scenario | Acceptance |
| --- | --- |
| Near/far transition and exact threshold | Exactly one representation; lower distant triangle count; no missing geometry |
| Two cameras at different distances | Independent selection, with matching visible/shadow geometry per view |
| Hierarchy, transformed anchor, invalid configuration | Stable bounded traversal, documented exclusive ranges, no NaN submissions |
| Editor save/load and Web package | LOD fields survive reflection, serialization and publishing |
| Gather a distant-LOD tree and approach its stump | One authoritative resource; all representations deplete and restore |
| Village exterior/interior orbit | No coincident foundation/window/wall faces; doors and furnishings remain usable |
| Both bodies, clothing and equipped armor in motion | Correct body coverage and skinning without intersecting underlayers |
| Residents idle, walk and resume work | Correct world-space animation translations, no foot sliding caused by coordinate conversion |
| Drag camera up/down and use UI | Correct vertical direction; yaw, clamps and UI capture preserved |
| Vulkan and hardware WebGPU | Matching sources, actual play checks, original pacing gates and clean lifecycle |

- [x] Root: engine component, reflection and per-camera extraction, regression checks.
- [x] Game LOD agent: ignored draft for reduced representations and harvesting integration.
- [x] Geometry agent: ignored draft for building and clothing fixes with evidence.
- [x] Animation/input agent: ignored draft for coordinate conversion and camera direction.
- [x] Root: review/apply drafts, regenerate, verify source/build/runtime and record evidence.

Root is the sole canonical writer. Agents write only ignored drafts/diagnostics.
Preserve unrelated engine work, all player data and the stopped protected main
host. Main-save restoration and public deployment remain outside this pass.
Alex separately authorized master integration: push the engine first, update the
clean engine pin, then commit and push the game.
