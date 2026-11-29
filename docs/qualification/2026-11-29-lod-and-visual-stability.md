# LOD and visual stability

This pass adds reusable engine mesh LOD and corrects building depth conflicts,
clothing intersections, idle retargeting and inverted vertical camera dragging.

## Implementation

- The reflected **LOD Level** component defines an inclusive minimum and exclusive
  maximum camera distance; zero maximum is unbounded. Its local anchor transforms
  once into world space and applies to descendant meshes. Native and WebGPU
  extraction use the same predicate. Main-view directional, local and blob shadows
  select the same representation. Render-target cameras select independently;
  their existing shared main-view shadow atlas remains unchanged.
- Selection affects rendering only. Collision, scripts, resource identities and
  Examine targets remain active. Existing Grass chunk LOD is independent.
- Oathmere's 235 denser woodland trees switch at 48 metres from 220 to 114
  triangles each, a 48.2% reduction per distant tree. The shared derivative retains
  materials, attribute seams, bounds and checked manifold surfaces. Already-small
  50-triangle trees retain their original geometry. This is authored LOD support,
  not a general automatic decimator for arbitrary assets.
- Every representation shares harvesting, grounded stumps, canopy clearing and
  regrowth. The catalog still contains 706 authoritative resources.
- Foundation and plaster occupy stacked wall sections; window crossbars join
  without overlapping faces. Furniture caps and supports avoid coincident skins.
- Modular head extraction uses anatomical neck/head ownership, excluding shoulder
  and torso skin beneath clothing. Measured collar overlap remains 3.37 cm for the
  broad body and 4.21 cm for the slender body.
- Retargeted pelvis translation converts world-space motion through the animated
  parent inverse. The old local-Y addition beneath a rotated root caused idle
  sliding; measured planar foot movement falls from 8–11 mm to below 0.3 mm.
- Mouse Y-down subtracts orbit pitch. Horizontal orbit, keyboard controls,
  pitch limits and UI input capture retain their existing behavior.

## Verification

The full Debug engine gauntlet passed 1,758 tests and both Vulkan validation
smokes with zero validation findings. LOD tests cover exact thresholds, transformed
anchors, independent camera queries, nested ranges, corrupt parent cycles and
reflection/TOML round trips. Web preflight passed 49 checks, including the new
component allowlist regression.

Game verification passed all 122 Python checks, the client suites and five server
CTest suites. Harvest integration passed 37 checks, including complete near/far
depletion and restoration. Regeneration is byte deterministic; the texture audit
passed all 52 canonical images. Original red cases and failed tool invocations
remain in the local logs.

Native ordinary input confirmed yaw +10 degrees and pitch -10 degrees for a
40-pixel down/right drag, with no commands, reconnect or economy mutation.
The inverse gesture restores the view. Actual idle playback, both body previews
with Cancel restoration, three village building approaches and native near/far
captures passed. Tree 12064 moved from 40.26 to 62.30 metres from the camera,
crossing its 48-metre band. Native render stats do not expose per-mesh triangle
submissions, so its numeric LOD evidence remains predicate/range based.
The owned Editor closed cleanly after all five helper modes passed.

Hardware WebGPU gameplay also passed camera-direction reversal without commands,
inn exterior orbit views, a furnished continuous interior and a stationary NPC's
three-second idle sequence. Actual Ranger equipment and movement, both body
previews and Cancel restoration passed at 1280×720 and 640×360 without visible
skin breakthrough or profile changes.

Tree 16657 awarded exactly three logs and 30 woodcutting XP. With the player
22.56 metres away and an ordinary zoomed-out camera selecting the distant mesh,
its canopy disappeared and regrew naturally. Three stable samples per state
recorded static submitted triangles 455,028 → 454,944 → 455,028, an exact
84-triangle difference matching the distant canopy; camera-visible triangles
changed by the same amount. This demonstrates the distant representation's
harvesting behavior, beyond merely predicting its distance band.

Earlier helper failures targeted the inn wall, used a conservative navigation
clearance at its exit, or placed the player outside the server's 32-metre resource
interest radius. Ordinary server movement and an in-interest distant camera
resolved those qualification routes. Raw failed reports remain beside passing
continuations. One stale raw report note claiming triangle counts were absent is
superseded by its recorded counter samples and the exact difference above.

The first diagnostic counter omitted skinned/custom/sky submissions by incrementing
only after their conservative culling bypass. The actual outfit preview caught
this; the final Web-only counter fix moves accounting before that branch. It
changes statistics only, and native CMake excludes the WebGPU implementation.

The initial Web build attempts exposed missing local invocation settings:
Python 3.13, the installed Emscripten/.NET roots, `OS=Windows_NT` and the existing
Playwright/Chrome paths. The .NET targets otherwise construct a colon-separated
Windows PATH and can select an older compiler. Failed reports remain recorded;
no third-party toolchain files were modified.

The matching exports are native job `90d6bddb-aabb-4d6b-b657-0483d82d3a45`
and final Web job `8a79235e-601c-4869-b517-d52e37cd0645`. Hardware WebGPU relocated
ZIP and iframe startup passed. The Web manifest SHA-256 is
`6c16de6a2eb5eef97108dcf78f127bd22782ddeee663483524831605d28e1348`;
the native executable SHA-256 is
`a7f1a7787f0d952d8b6c4632e649af3f2292f7aa9bd55a6509779431a5fc960e`.
The gameplay visual sequence used preceding Web job
`8a527c44-643c-4cba-99de-7192ca192a6b`; only diagnostic accounting changed
afterward. Fresh normal/compact checks on the final export passed positive
triangle counts for isolated skinned previews, world restoration and unchanged
profile/economy with zero commands. Exact final source and artifact hashes are
bound in `source-freeze-counters-verified.json`.
All final manifest entries and native runtime/assembly/PAK files are checked in
that report. `qualified-artifacts.json` retains the preceding visual candidate.

The final hardware browser package passed all unchanged pacing gates in six- and
thirty-second village windows and a thirty-second moving woodland window. Worst
rendered-window median was 13.74 ms, p95 20.92 ms, p99 27.77 ms and maximum
48.46 ms, with no interval over 100 ms. Display-loop median stayed near 6.95 ms;
rendered submissions are reported separately rather than counted as display FPS.
The counter regression and pacing browsers closed cleanly.

The shipped native runtime passed its thirty-second producer-cadence gate after
seven seconds of warmup. Across ten rolling 600-frame windows, worst median was
15.91 ms, p95 21.02 ms, p99 23.98 ms and maximum 27.01 ms. It exited cleanly and
package hashes remained unchanged. The window was hidden: this is producer/GPU
backpressure evidence, not a measurement of visible displayed frames.

Three additional native startup/shutdown cycles each reached scene readiness,
reported zero runtime errors and exited with code zero. The package remained
byte-identical. All owned rendering clients are closed. Evidence is retained
under `logs/oathmere/2026-11-29/lod/`; engine reports are under
`logs/qualification/2026-11-29-lod-*`. Source freezing records the external engine
overlay explicitly; the existing committed pin alone does not identify this build.
The qualified engine changes are now committed and pushed as
`955ec494790de6cc5aca3ad81ac15f39a9bffb71`, and Oathmere pins that clean revision.
Git integration preserves the qualified runtime sources and package bytes;
the retained manifests describe their original pre-commit export revisions.
Regenerable mesh/animation caches and AssetPacker's generated model-material
metadata are excluded from canonical source comparison; shipped bytes remain
covered by the package hashes.

The protected main world remains stopped. Separate QA and manual playtest data
are preserved; no main-save restore or public deployment belongs to this pass.
