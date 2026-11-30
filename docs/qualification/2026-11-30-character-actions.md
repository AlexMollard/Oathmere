# Character action qualification — November 30, 2026

Status: final source reproduction, native/Web publication, front-view Vulkan and
front/rear hardware WebGPU Mine checks passed. **Mine presentation is qualified
within this bounded scope.** Earlier baseline evidence is distinguished from
the final-asset runs below. This does not sign off the full game goal or a host
update. The main world and hosts were
unchanged by this review/documentation work; no Git state was mutated.

## Mine correction and independent review

The offline adapter constrains the support hand above the primary pickaxe grip.
It derives separation from actual FK-skinned male/female hand, glove and wrist
surfaces across clothing variants, rather than finger landmarks alone. Both
hands must fit the finite wooden shaft. The closest common frame translation
places both wrists within their reach bounds with a bend margin; shaft direction
and primary-hand orientation remain authored. Elbows retain the authored pole
and minimal-swing roll. No per-frame gameplay solver was added.

Only the six `Mine` upper-arm, forearm and hand rotation samplers are replaced.
The nine other clips, node hierarchy, 52 mesh parts, skins, materials and textures
are preserved; new animation data is appended after the unchanged original binary
prefix. The tests check those boundaries and the Mine loop seam.

Independent read-only review found no remaining substantive static issue in
`tools/import_modular_characters.py` and
`tools/tests/test_import_modular_characters.py`. World/local frame conversion
matches the actual clavicle → upper arm → forearm → hand hierarchy. Importer
shortest-arc NLERP matches the engine CPU/GPU sampler. The common-frame projection
is the nearest point in the intersection of the two wrist reach balls.

An in-progress integration hazard was closed: assembled mesh primitives are now
assigned before surface measurement; missing/nonfinite extents fail explicitly
and have a regression test. The initial below-primary candidate had approximately
8.8 mm of outer-hand overlap and was rejected. Its earlier large translation
measurements are superseded by the final above-primary candidate.

## Candidate mechanical evidence

These are **models-agent measurements**; the independent reviewer inspected the
code and retained results without rerunning the measurements. Final canonical
source/reproduction checks passed 18 tests in 49.104 seconds; the separate finite
haft regression passed in 4.045 seconds.

| Final candidate measurement | Result |
| --- | --- |
| Surface-derived grip separation in world space | 12.49 cm |
| Common-frame translation, maximum / RMS | 1.886 cm / 0.677 cm |
| Dense phases, including quarter-key steps | 1,793 |
| Maximum offhand palm radial error | 1.177 mm |
| Maximum palm/shaft axis error | 0.0768° |
| Maximum bone-length error | 3.752 × 10⁻⁹ m |
| Minimum authored-pole hemisphere dot | 0.99959 |

The actual hand/glove surface separating-plane check covers 61 phases. A separate
welded, wrist-capped skin audit checks both bodies at nine phases each; sampled
vertices and triangle centers have zero measured interior penetration depth.
This sampled winding audit is not a continuous collision proof. Loop positions
close exactly; finite velocity changes remain in the authored/retargeted motion
and still require the final rendered inspection.

Evidence: [dense audit](../../logs/character-presentation-audit-20261130/candidate-dense-audit.json),
[skin audit](../../logs/character-presentation-audit-20261130/candidate-hand-surfaces.json),
[baseline FK measurements](../../logs/character-presentation-audit-20261130/fk-measurements.json)
and [asset identity receipt](../../logs/character-presentation-audit-20261130/frozen-files.json).
The [isolated source snapshot](../../.temp/character-action-candidate-20261130-1215/source-snapshot.json)
records 747 source inputs, working-tree patch identity and the publishing payload.

## Final packages and actual Mine checks

| Run | Identity and result |
| --- | --- |
| Native publication | `5dfd6af3-38c4-4c80-90d6-4b60b671b91e` — passed |
| Web publication | `ea1f93cf-c82f-43a6-8fa9-1dd6579f734d` — passed, 301,524 ms |
| Actual front-view Vulkan | `d0aa0959-2073-4546-bc35-4eef22059eab` — passed |
| Actual rear-view hardware WebGPU Mine | Character route passed, two active phases |
| Actual front-view hardware WebGPU Mine | Character route passed, two active phases |

Publisher reports are retained under peer AetherCore
`logs/gameplay-jobs/<job-id>/`. Web publication passed hardware verification,
relocated ZIP startup and iframe checks. This package readiness evidence is
separate from joined gameplay.

The geometry `.mesh` remained unchanged: this correction changes animation
channels. The real AssetPacker bake refreshed ignored
`game/animations/OathmereAdultModular_Mine.anim` from 152,244 to 192,564 bytes;
its final SHA256 is
`25364df1e51b98b521daa84656c00967638be0ac4f31cc4d385445cdb0d36435`.
The native publisher's `runtime.log` independently records the fresh Mine payload
as 188.1 KB before compression. Publication baked the isolated candidate freshly
even while the original canonical cache was initially old; the canonical animation
cache is now baked too. An old unchanged mesh cache does not establish stale
animation in these packages.

The actual native front-view run used the isolated preview with refreshed models,
scripts and baked Mine animation, and a scene-only control port of 27059. It ran
2,350 fixed ticks and passed its checkpoints/final assertions. Its exact input is
in peer AetherCore `logs/character-native-final-request.json`; the
[Vulkan image](../images/oathmere-mining-vulkan-20261130.png) is an actual runtime
capture. The separate [grip comparison gallery](../images/oathmere-mining-grip-source-20261130.png)
is CPU source rendering from immutable before/final assets; it is not a substitute
for the Vulkan or WebGPU capture.

The [final rear-view browser Mine report](../../logs/character-presentation-after-webgpu-20261130-mine/browser-gameplay.json)
passed on hardware AMD RDNA 4 with zero browser errors and zero console errors.
Both stationary captures retained authoritative active `gather` before and after
capture, with 3,290 changed crop pixels. The equipped bronze pickaxe earned two
ore, 30 XP and 30 Mining XP. The route explicitly scopes this to character
presentation against the existing host, not latest-world qualification.

The [final front-view browser report](../../logs/character-presentation-after-webgpu-20261130-mine-front/browser-gameplay.json)
also passed on the hardware adapter with no browser/console errors. Ordinary
middle-drag input produced the measured half-turn without gameplay commands;
the subsequent real gather targeted full ore node 5. Both captures retained
active stationary mining before and after capture, with 3,171 changed crop
pixels and an authoritative reward of two ore / 30 Mining XP. Root inspection
of both actual frames confirms the supporting hand follows the shaft.

![Actual WebGPU mining closeup](../images/oathmere-mining-webgpu-20261130.png)

The [full WebGPU context](../images/oathmere-mining-webgpu-context-20261130.jpg)
and source comparison remain separately labelled. The [aggregate receipt](../../logs/character-presentation-qualified-20261130/summary.json)
binds five passed reports, all 215 native package files, 49 Web package files and
747 matching input snapshots (including derived caches) with SHA256 hashes.
The isolated native run differs from canonical game inputs only by its scene
port override. Source acceptance is `passed-character-mine-scope`.

## Retained actual rendering evidence

Native Vulkan baseline captures are retained at
[2560 × 1440](../../logs/character-native-baseline-active-vulkan.png)
and [1280 × 720](../../logs/character-native-stage1-vulkan.png).
Their capture receipts record frames 2,135 and 1,399 respectively. They establish
baseline rendering evidence, not after-correction Mine acceptance.

The [third browser baseline rerun](../../logs/character-presentation-before-webgpu-20261130-rerun3/browser-gameplay.json)
used hardware AMD RDNA 4 (`isFallbackAdapter: false`). Its Chop subsection records
two stationary captures with authoritative `gather` active before and after each
capture, 6,019 changed crop pixels, an equipped bronze axe and earned deltas of
two logs, 20 XP and 20 woodcutting XP. The retained
[first canvas frame](../../logs/character-presentation-before-webgpu-20261130-rerun3/webgpu-animation-chop-canvas.jpg)
and [second canvas frame](../../logs/character-presentation-before-webgpu-20261130-rerun3/webgpu-animation-chop-b-canvas.jpg)
are ordinary rendered gameplay evidence.

That browser report remains **FAILED overall**: subsequent Mine setup timed out
waiting for a full ore node outside snapshot interest. Empty browser error arrays
and a passing Chop subsection do not make the complete route pass.

Failed attempts and their reports remain retained. Diagnosed qualification issues
include projection selecting a neighboring resource, insufficient approach reach
for a large oak, PNG capture work outlasting the active gather interval, and
waiting for far ore outside snapshot interest. Native setup also encountered an
arrival check accepted too early, a reopened Map intercepting input, and partial
ore depletion. These observations require precise targeting, active-action
receipts and correct local resource availability checks; they do not establish
a host-capacity limit or authorize reduced content/thresholds. Earlier browser
attempts are under `logs/character-presentation-before-webgpu-20261130/` and
`-rerun1/`, `-rerun2/`; their failures were not relabeled as passes.

## Bounded native input checks

The peer AetherCore runner now shares mouse dispatch between `DesktopGameplayRun`
and headless `GameplayRun`. `launchConfig.input` preserves `{tick,key,down}` and
adds explicit events:

```json
[
  { "tick": 30, "type": "mouse-position", "x": 240.5, "y": 120 },
  { "tick": 30, "type": "mouse-button", "button": "left", "down": true },
  { "tick": 32, "type": "mouse-button", "button": "left", "down": false }
]
```

Ticks are zero-based; tick N applies before update N+1. Buttons are `left`, `right`
or `middle`. Coordinates use `Input.GetMousePos()` / `GetMouseTargetSize()` space:
standalone native window-client coordinates, not OS screen or framebuffer pixels.
Do not multiply by DPI or render scale. Finite off-canvas positions are valid.
Malformed, mixed or unknown events, nonfinite/float-overflow coordinates, invalid
ticks and repeated same-control writes within one tick fail before execution.

Engine sources: `src/app/scripting/GameplayRun.{hpp,cpp}`,
`tools/project/DesktopGameplayRun.cpp`,
`tests/scripting/DesktopGameplayRunTests.cpp`; CLI help and the complete input
contract are in `tools/project/gameplay_jobs.py` and `docs/agent-iteration.md`.
Release `EngineTests` and `aether-project` builds passed. The focused desktop
runner checks passed seven cases / 101 assertions; combined gameplay/input checks
passed 27 cases / 209 assertions. Python job/reference checks passed 18 tests with
two GPU integration tests skipped. The existing optional Rust-module body was not
executed without its environment fixture. These checks verify dispatch/validation
and preserve press/hold/release edges, including target-space scaling. The
separate actual Vulkan after-change run is recorded above.

## Acceptance boundary

The changed Mine clip passed mechanical, reproduction, native and hardware WebGPU
checks. The nine unchanged clips retain their source/binary invariants; the
earlier real Chop captures provide additional one-handed-action evidence. This
does not mark the combined default character route or every action qualified.

The front-view test also confirmed raw render-pixel camera drag sensitivity.
A fixed CSS-distance drag can rotate farther at higher display density; that
camera UX issue remains outside this animation correction. No host was updated,
no live save was restored and no commit or push was performed.

This record does not approve a live host update or claim complete renderer,
performance, capacity or deployment qualification.
