# Larger world and directed game UI

**Goal:** Make Willowmere the starter hub of a larger walkable world, and make
the UI explain goals, costs, actions and outcomes as the player explores it.

**Scope:** Continue the existing locally qualified UI changes. Keep the shared
C# client, authoritative dedicated server and current engine pin. Implement
directly under Alex's earlier sensible-defaults/no-interview instruction.
This request does not authorize commits, pushes or damaged-live-save recovery.

## Design

Expand playable bounds from 80×80 m to 240×240 m, within the existing 256-cell
authored limit. Preserve all original village coordinates, obstacles, IDs,
actors, stations and progression. Add eight surrounding countryside regions,
connected roads, water-side willows, copper outcrops and existing licensed props.
Do not add unsupported enemy populations or stretch the village's existing scale.

The expanded map becomes an atlas with most of the available canvas, aspect-correct
projection, wheel/button zoom, drag pan, region labels, local landmarks and recenter.
Clicking previews a destination; Travel explicitly requests walking. Panning,
inspection, zoom and closing send no gameplay intent. The minimap follows the
player at useful local scale instead of shrinking the whole world into a thumbnail.

The journal and compact objective show the next useful step from authoritative
progress and inventory, including requirements and rewards. Tracking an objective
locates it on the map without automatically moving or spending anything. Skills
continue to expose all 20 levels and distinguish earned benefits from future goals.

## Performance and correctness

Alex clarified that the map must be hand-authored. Region layout, terrain
features, roads, groves, stones, resources and landmarks use explicit authored
coordinates; mesh export is deterministic and never scatters gameplay content.
The original village remains flat, while the outer countryside has a shared
triangulated heightfield used for rendering, actors, picking and camera clearance.

Alex also requested engine improvements instead of reducing content to fit WebGPU
ceilings. Keep the authored geometry. Replace arbitrary mesh admission limits
with configured resource budgets and actual device limits, and add lossless
vertex reuse in the shared loader after capturing legacy identities. Native Vulkan is the primary qualification
target; retain the browser path while native-only remains a tentative suggestion.

Preserve .5 m village terrain sampling and use 2 m outer samples in a shared
nonuniform lattice. Include water/path edges; support all water bodies and move
decorative distant forests outside the new playable rectangle.

Reuse path-search storage with generation stamps and cache immutable lattice
walkability/edges. Preserve analytic off-grid start/destination connectors and
circle/diagonal clearance. Do not raise actor, packet or resource limits.

Playable ground gains rolling hills around the level starter village. Serialize
the exact nonuniform height lattice in the shared world asset. Mesh export,
runtime actor/resource grounding and triangle ray picking use those samples;
the authoritative server keeps its compatible X/Z movement and save contract.
Feather pond shores into flat water and verify gentle slopes across every cell.

## Acceptance checks and implementation sequence

- [x] Add failing atlas projection/zoom/pan/clipping and goal-selection tests;
  implement responsive atlas/local minimap and explicit destination travel.
- [x] Add world-region and preservation checks. Author the enlarged world and
  regenerate terrain/scene through the existing deterministic pipeline.
- [x] Add cached/off-grid/doorway path regressions; implement static navigation
  cache and reusable workspace. Benchmark long paths and bursts on the real server.
- [x] Add directed objective/journal tracking without automatic gameplay intents.
  Review action costs, rewards, state transitions and compact text across panels.
- [x] Run source/asset/server/dispatch suites. Publish matching native Release and
  Web candidates; verify travel outside Willowmere, region navigation and changed
  UI flows on Vulkan and hardware WebGPU at normal and compact sizes.
- [x] Inspect screenshots, check cadence/lifecycle, record actual results and
  leave the preview available. Preserve the unapproved live-save recovery boundary.

Root owns production edits. Read-only recon/review and isolated QA helpers may run
independently; timing checks run with no competing rendering client.
