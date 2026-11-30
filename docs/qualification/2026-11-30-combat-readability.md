# Combat readability qualification - November 30, 2026

Status: **passed within the recorded UI/melee/recovery/work/Warden vertical slice.**
`logs/recovery-arena-qualified-20261130/summary.json` binds 11 passed receipts,
7 root-accepted visual reviews, 751 source inputs, 215 native package files and
49 Web package files. Native Vulkan and hardware WebGPU DPR1/DPR2, the full Web
Warden arc and direct-host tiny controls passed their stated scopes. The full
RS3-quality goal remains unproven. Furnace readability, unsupported smaller
canvases and other limits below remain explicit; no main-world deployment or
Git mutation is claimed. The earlier 1305 component receipt remains immutable.

## Current candidate 1428: latest source and package inventory

Current isolated source:
`.temp/combat-recovery-arena-candidate-20261130-1428/game`.
Its source-snapshot SHA256 is
`cfb72f0067b6d2fe70267b0139e7e6cf6b16a59749b8c4d0d23b8452ff816764`.
All 751 staged canonical/derived input hashes matched at this inventory. The world
SHA256 is `04093472e7839ec5833a32efcdbd9e898e5e2e1894fae80c7a6398a4347b847b`.
This includes the relocated wall 5035, preserved old footing, meadow semantic pick
bounds, corrected recovery presentation and smaller activity cards. It remains a
working-tree local qualification candidate; the final recorded acceptance is the
bounded aggregate scope, not a clean pinned release or deployment.

| Current gate | Receipt / result |
| --- | --- |
| Native package | `69e8ee94-19e8-4793-890e-6afb9ea15468`, passed |
| Web package | `5365dcad-9f23-4471-814c-d3b95b26cbbf`, passed |
| Complete standard local checks | `logs/recovery-arena-complete-checks.log` and `logs/recovery-arena-complete-checks-stderr.log`, passed |
| Native smaller-card recovery/UI | `73325bb7-789b-4ce2-9e7a-03f5e560485e`, passed |
| Latest ordinary native sword cleanup | `6938fbf7-4e1a-4a28-a544-dae8376eca0b`, passed |
| Native later Warden arrival/body check | `c0b3afa4-b750-4990-9cb3-631a7dfde910`, passed |
| WebGPU DPR1/DPR2 melee and rematch | `logs/recovery-arena-webgpu-dpr{1,2}/browser-gameplay.json`, passed |
| Full WebGPU Warden/quest arc | `logs/recovery-arena-warden-webgpu-dpr2/browser-gameplay.json`, passed |
| Direct-host tiny controls/picking | `logs/recovery-arena-hosted-tiny-webgpu-dpr2/browser-gameplay.json`, passed within its HUD/input scope |
| Served Web byte closure | `logs/recovery-arena-hosted-hashes.json`, all 49 files passed |

The complete standard entrypoint passed 6/6 CTest cases in 24.99s, 158 world/asset
tests in 331.569s, 6 extracted dispatch tests in 5.663s, and all client, animation,
avatar, inventory, social, HUD, connection, harvest and slime checks. The retained
log reports 457 animation assertions, 449,953 actual-manifest avatar assertions,
53 harvest checks and 13,314 slime checks. Earlier stale density/material/icon
expectations and the social/HUD fixtures are resolved in this complete pass.
See [source regression reconciliation](2026-11-30-source-regression-followup.md)
and [arena source qualification](2026-11-30-warden-arena-sightline.md).

Current native reports and images live under AetherCore `logs/`:

- `recovery-arena-native-publish-report.json`, `recovery-arena-web-publish-report.json`.
- `recovery-arena-native-ui-rerun-report.json` and
  `recovery-arena-native-ui-rerun.png`: accepted exact 300x76 activity card and 100 HP recovery view.
- `recovery-arena-native-sword-ui-cleanup-final-report.json`.
- `recovery-arena-native-warden-rerun-report.json` and
  `recovery-arena-native-warden-rerun.png`: later arrival and clearer Warden body.

Preserve the failed predecessors. Native UI job
`2855d1cf-aa53-4328-b11c-bf930660c6fa` expected ScreenHeight 701 but observed the
actual 720. Native Warden job `e9f72ae1-966b-458c-b444-821c0b58ad2a` asserted arrival
at tick 1500 while the actor was still walking near 24.975,-22.25, before the expected
27.5,-22.5 destination. Corrected later measured reruns passed; those earlier
tool/arrival assumptions do not count as product visual acceptance.

### Current 1428 WebGPU and bounded visual acceptance

`logs/recovery-arena-webgpu-dpr2/browser-gameplay.json` now reports a functional
pass: 1,449 received snapshots, 1,442 ledger samples, zero dropped samples, empty
error/console-error arrays, actual nonfallback AMD RDNA4 and a closed browser.
All combat checks are true, including `recoveryReturnToPlay`; ordinary recovery
returns to another completed encounter. Ten captures include
`webgpu-combat-recovery-rematch-complete.jpg` alongside sword/punch phases,
compact health and death recovery. Compact game CSS remains 834x469.125,
backing 1668x938/logical 834x469, at DPR2.

Root visually accepted the bounded DPR2 compact recovery/rematch sequence. Early
death-recovery now immediately shows 100 HP, a neutral pose, one brief RECOVERED card
and no stale damage badge. Rematch-complete shows LEVEL UP Combat 2/Tempered swords/
+1 melee, 44 HP and a readable flattened Slime corpse without chat overlap. All eleven
mechanics checks plus cleanupRematch passed. This is not a face/hand close-up or
full graphics-quality acceptance.

Both final DPR1/DPR2 routes pass all eleven mechanics checks and the cleanup
rematch. Root's accepted views are recorded with image hashes in the aggregate;
that separate review does not silently rewrite per-capture `visualReview` fields.
The hosted final 1428 tiny route independently verifies Menu and Stop middle-drag/
wheel camera guards and ordinary ground picking at a real 416x234 game canvas
(832x468 backing, DPR2). It explicitly does not qualify compact combat. The
384x216 and 320x180 compositions remain unsupported.

The final Web Warden arc used ordinary gathering, smelting, forging, two purchased
combat loaves, warning, dodge, recovery strike, defeat, contract and reload. Its
reward is exactly 15 coins/100 XP/100 Combat XP, with two observed food uses and no
reward replay. Late windup-body capture follows dodge input, so taking evidence
does not consume the dodge window. Native Warden evidence covers the clearer body/
background view; the actual warning/dodge/contact/defeat arc is established in WebGPU.

Settled work evidence waits eight ticks, remains stationary in one active cycle,
and includes full-HUD JPEGs plus changing actor frames. Smelting is empty-handed
after settling; the earlier pickaxe frame was a transition, not evidence that the
settled Work pose holds a mining tool. Recipe, progress, yield and XP feedback are
accepted. The 1.6m furnace still suffers partial wall occlusion: the roof cutaway
leaves 2.6m walls, with coal/plinth sightlines blocked in the recorded view. A
camera-facing wall cutaway and hearth orientation remain a next scene-pass issue.

These whole-gameplay views do not establish face/hand close-up quality or the full
RS3-quality goal. No original main-world restoration or deployment occurred.

### Owned 27061 QA restart and identity

The owned restart audit is
`.temp/combat-recovery-arena-qa-27061/lifecycle-audit-before-stop/result.json`.
It reports four profiles exactly preserved, readiness true, Web 200, and matching
world 04093472 above. Exact server binary SHA256:
`2b81e6209804ad3fa9fe36d46e8b3c6cb0524d66f24c0c3e20b5e2ce92aed4a8`.

| Process | PID | OS birth identity |
| --- | --- | --- |
| Owner |17608|`134405244233973866`|
| World |22184|`134405244235032728`|
| Gateway |38328|`134405244235124552`|

Ports are 27061/18796/18998. The audit notes that its bootstrap Web root was not
the latest UI package; it proves owned lifecycle/profile preservation and exact
server/world identity. Final served-UI closure is separately established by
`logs/recovery-arena-hosted-hashes.json`: all 49 served files match the qualified
export with documented `index.html` host-shell and `project.js` QA network transforms.
`logs/recovery-arena-support.json` binds the full local-check logs, lifecycle audit
and native QA scene's sole override, `Oathmere Client.Port=27061`; no other native
scene property differs. The aggregate preserves exact package/input hashes.
No lifecycle or host operation was performed by this documentation worker.

### Current actual gallery

These are unchanged copies of accepted gameplay captures, not source previews:

![Native recovered traveller, 100 HP and intact backpack](../images/oathmere-recovered-native-20261130.png)

![Compact WebGPU recovery with the single recovery card](../images/oathmere-recovery-webgpu-20261130.jpg)

![Actual combat rematch unlock and defeated Slime](../images/oathmere-combat-level-up-webgpu-20261130.jpg)

![Settled empty-handed smelting with recipe and progress feedback](../images/oathmere-smelting-workshop-webgpu-20261130.jpg)

![Warden body and late fixed-area windup after dodge input](../images/oathmere-warden-windup-webgpu-20261130.jpg)

![Actual recovery-window strike against the Warden](../images/oathmere-warden-opening-webgpu-20261130.jpg)

## Immutable 1305 mechanics component and earlier source history

`logs/combat-mechanics-qualified-20261130/summary.json` is an immutable accepted
component receipt binding nine passed receipts, 751 inputs and both packages.
Its source-snapshot SHA256 is
`ffa649f4dae7b660b12f257e117754015df9a136e67bb0054388cde7fc74e233`.
Its scope is authoritative mechanics, native sword/punch selection, compact fight
visibility and camera density, with Warden mechanics only. It explicitly excludes
full presentation/RS3 acceptance and records the then-pending masonry backdrop,
recovery position/HP synchronization and tiny camera-button limitations. Do not
rewrite that component receipt using later 1428 results.

The following sections retain the earlier publication/source chronology and its
failures. Current 1428 status above supersedes historical pending statements where
the matching newer receipt exists.

## Earlier source and candidate identity

The isolated candidate is `.temp/combat-presentation-candidate-20261130-1305/game`.
At the first inventory its `source-snapshot.json` recorded 751 source-file hashes,
all matching the staged files. The earlier snapshot SHA256 was
`9ab32f15c0c5d864855dc2d4d1701cb06022e4f8997bccd57701636fa2b41d36`.
After compact and rendered-HP staging, the manifest SHA256 is
`c4271aff6f9c26b622f4300057fcd1eeb180715b5820ab781e959d22ffcf637a`;
the subsequent welcome-health/pointer correction freeze is
`53cb222c9f3a35efbe546ccda8fd25c3e2abdb10a55e0bb0fb9004ee2285d96f`.
All 751 staged source hashes match that latest manifest. Its own `liveAcceptance`
remains `pending`.

| Input | Recorded identity |
| --- | --- |
| Game base commit | `da2ad97ef1a79b6baf75a7626fa308da487dcc4d` |
| Engine base commit | `c3ef7e7811e7045ed48e936228b0e4e44df22ae9` |
| Engine working patch SHA256 | `9a9733a6c2be6c857e6b8ff0901519fb9ef316408510e33b051f49e0a00a01d5` |
| SDK root | `C:/Users/alexm/source/repos/AetherCore` |
| Managed Web mode | `split-aot-candidate` |

These are working-tree qualification inputs, not a clean pinned release. The
snapshot also records extra sunlight shader/test files, native runtime/SDK payload
hashes and the generated nature-texture properties file. Preserve the full manifest
and `engine-working.diff`; base commits alone do not identify this candidate.

The compact occlusion correction changes ChatUiLogic, ActivityUiLogic,
OathmereActivityHud and their header-layout integration. **The first sword/package
receipts below precede that correction; later receipts are separated explicitly.**
Final corrected publication passed; actual combat review is still underway. Record the exact QA server
executable, world/input hashes and served package hashes with the final receipt;
this inventory has not independently tied the running server process to a binary
hash and does not infer that identity from a build-tree path.

## Source evidence and checks

The sword source clip lasts 1.533333s. FK-skinned blade geometry crosses the main
forward contact plane at approximately .432655s; the authoritative player cycle is
32 ticks with impact at tick9. The new UnarmedAttack appends licensed existing
Punch_Cross at clip index10, duration1s, with measured right-knuckle contact near
.260s. The previous ten clips, including Mine, remain identical and the previous
7,261,792 binary bytes remain an unchanged prefix. CPU source previews establish
asset motion and provenance, not rendered gameplay acceptance.

Frozen canonical hashes:

| Asset | SHA256 |
| --- | --- |
| OathmereAdultModular.gltf | `2a7bf5666d1c8d229f674f57b27f8752d02781eb3c7c5f0227072619899d680f` |
| OathmereAdultModular.bin | `74fa2fda477c0f18054b86f1bfe0463b24b709000fee16a8c48c3128659c5901` |
| import-manifest.json | `81575411b091fffc8a23b3b4a40688782bd0ff72fb9f212672092d48c4fbe148` |

Retained source verification:

- Full importer suite: 20 tests, including fresh/cached deterministic reproduction,
  prior payload isolation, authored Punch fingers, finite FK and Mine regressions.
  Canonical Python3.13.3/numpy2.3.5/Pillow12.3.0; see the models report below.
- Slime visual adapter: 13,314 focused checks, including actual five-contact surface
  support, finite deformation, bounded lunge, one-shot death and exact child/root
  reset. Separate actual-SDK compilation passed with zero warnings/errors.
- ClientTests and actual inventory-dispatch suites passed after tiny and compact
  layout changes. Tests include delayed combat state, movement/recovery behavior,
  hidden input guards, readable layout geometry and Journal access.
- Actual extracted enemy snapshot dispatch regression passed: omission differs
  from explicit death, stale combat/grounding resets, first dead interest suppresses
  historical corpses and alive re-entry suppresses retained hits.
- Avatar adapter suite passed 449,892 assertions, including grounding override
  clearing and retained controller bindings on reset.
- `logs/combat-game-integration-build.log`: full game script build passed with zero
  warnings/errors at that source revision. It precedes the last layout correction.
- `logs/combat-social-transport-final.log`: source transport test passed in5.23s.
  Do not treat this single-test receipt as evidence of a complete server suite.

Detailed source reports remain in
`.superpowers/sdd/2026-11-30-combat-presentation/{models-report,slime-report,tiny-hud-report}.md`.

## Actual package and native receipts

| Check | Receipt | Result and limit |
| --- | --- | --- |
| Native publication | `54fa68c3-d3c4-43f4-ac45-c6b1650c4fc2` | Passed validation, bake, pack, runtime staging, managed build and package verification |
| Web publication | `fb938e32-80e8-4a2c-9e83-d237e57671b5` | Passed Web preflight, compilation/import audit and relocated ZIP/iframe checks |
| Final native sword run | `955990ab-a292-4a56-bb5d-f79237afb99b` | Passed desktop runtime, fixed ticks, state assertions and managed compilation; diagnostics empty |
| Native unarmed run, before later layout | `6902a2a3-7c6f-4dc0-8ae2-9aaba15ff871` | Passed runtime, fixed ticks, state assertions and managed compilation; diagnostics empty |
| Intermediate compact Web publication | `42923190-ed39-4832-9e3e-c1d5e09a5f99` | Passed; package used for the bounded tiny/camera checks below, before rendered-HP change |
| Final rendered-HP native publication | `d38093c0-ef80-481b-9dc9-387be06890e0` | Passed native package checks; actual final combat acceptance pending |
| Latest two-edge-correction native publication | `464871b6-9ed3-452b-9d06-5e4703475265` | Passed; latest 751-source freeze |
| Latest two-edge-correction Web publication | `9e2eaa0c-8089-4cab-b514-ba81f32c0e44` | Passed; latest 751-source freeze |

Publish console receipts are
`logs/combat-presentation-{native,web}-publish-target-console.log`.
Native run receipt is `logs/combat-native-sword-final-console.log`; complete job
reports live under the AetherCore `logs/gameplay-jobs/<job-id>/` directories.
The unarmed report is retained at AetherCore
`logs/combat-native-unarmed-before-layout-rerun2-report.json`.
The rendered-HP native receipt is
`logs/combat-presentation-native-publish-final-console.log`. Its matching final Web
publication was previously running in root session81016; that session identifier
is historical and is not itself a passing publish receipt. The latest matching
native/Web package IDs supersede those intermediate publications for final runs.

The native run used the separate
`.temp/combat-presentation-native-qa-20261130/game` project. Its ordinary input
route asserted Connected, Coins2, Experience30 and MapExpanded=false. Root accepted
the target HUD occlusion correction in
`logs/combat-native-sword-final-vulkan.png`. The sidecar records frame1900,
2560x1421 display/render extent and exposure.9. This native sword check does not
establish native unarmed/Warden/tiny behavior or acceptance of the later layout.

Web publication carries bounded graphics coverage caveats in its report. A passed
export does not range-qualify every material/effect/lighting/skinning combination.

## Actual hardware WebGPU mechanics; compact visual rejection retained

`logs/combat-final-webgpu-dpr2/browser-gameplay.json` reports a functional pass with
empty error/console-error arrays and a closed browser. Browser157.0.8103.38 used a
nonfallback AMD RDNA4 adapter at DPR2, with2,852 mesh draws. There are953 received
snapshots and947 retained combat ledger samples, with zero dropped samples.

All route checks are true: server windup, exact cycle, stable re-click, cancelled
impact, reserved recovery, held-kill reward once, private progress, unarmed damage,
death recovery and compact captures. Sword cycle35664/35673/35696 dealt6 damage
at the observed impact tick35673 (enemy30->24). Unarmed cycle36157/36166/36189
dealt2 at36166 (enemy30->28). Sword kill produced XP30/coins2; death recovery
restored HP100 and retained that progress. These are authoritative packet facts;
the rendered actor uses delayed presentation time and must be graded separately.

Actual normal game CSS was1374x772.875, backing2748x1546, logical1280x720.116.
Compact game CSS was834x469.125, backing1668x938, logical834x469. The outer browser
viewports were1440x1000 and900x650 respectively; they are not the game sizes.

Nine JPEG captures are retained in `logs/combat-final-webgpu-dpr2/`:

- `webgpu-combat-sword-{windup,contact,recovery,kill-normal}.jpg`
- `webgpu-combat-punch-{windup,contact,recovery,health-compact}.jpg`
- `webgpu-combat-death-recovery-compact.jpg`

The receipt explicitly marks `combat.visualReview` and every capture review as
`pending`. Root accepted the mechanics but **rejected compact visual occlusion**:
the512px chat and420x132 activity card covered too much of the fighters at834x469.
No functional-pass label supersedes that rejection.

The source correction narrows normal non-Tiny compact chat to
`min(existingWidth,max(340,Width*.42))`, preserving3/6 small or7/12 medium history
rows and full expanded width.340px is the minimum for four shorthand channel
buttons plus Party/Connection/Stop. Compact activity becomes300x108 with16px
heading,14px/two18px-line detail and12px progress/receipt; duplicate activity Stop
is removed while chat Stop remains. Tests cover834x469 and640x360 center reserves,
header separation and actual hidden Stop activation. Tiny416 and desktop1280
geometry remain unchanged. Runtime visual acceptance is pending republish/review.

## Later bounded tiny HUD and camera checks

These actual checks used the intermediate compact package42923190 and precede
only the later rendered-HP change; their layout/camera source is unchanged by that
HP change. They do not sign off final combat HP presentation or Warden gameplay.

- `logs/combat-tiny-webgpu-dpr2/browser-gameplay.json`: passed, empty errors and
  console errors, actual nonfallback AMD RDNA4 DPR2. The640x360 browser contains a
  real416x234 CSS/logical game canvas, backing832x468. Root inspected
  `webgpu-tiny-world-hud.jpg` and accepted its absence of panel overlaps. The
  machine receipt still marks visualReview pending and explicitly sets
  combatQualified=false; root's bounded inspection does not broaden it to combat.
- `logs/combat-camera-webgpu-dpr1-rerun/browser-gameplay.json` and
  `logs/combat-camera-webgpu-dpr2/browser-gameplay.json`: both passed with empty
  errors/console errors on hardware WebGPU. Equivalent80x40 display-point drags
  used approximately80.013x40.006 physical pixels at DPR1 and160.026x80.013 at DPR2.
  Both derive +20 degrees yaw/-10 degrees pitch, reaching yaw245/pitch32 from the
  normal225/42 pose. Independent ground picking produced actual move commands;
  nickname capture and horizon checks also passed. Four camera screenshots in
  each directory retain arrows, orbit/zoom, reset and horizon evidence.
- `logs/combat-camera-webgpu-dpr1/browser-gameplay.json` retains the earlier
  failure: `Selected compiled camera density and sensitivity required`. Root
  identified a qualifier guard rejecting the valid negative pitch sensitivity,
  corrected the tool guard and reran. Preserve the failed receipt; it is not
  evidence of a product camera failure or an accepted route.

## Retained failures and explicit limits

- Final read-only integration review found two bounded edges: welcome could show
  0/0HP before the first state, and relocated tiny Menu/Stop controls were absent
  from camera pointer obstacles. The client worker fixed both with two production
  lines. Root reports RED-to-GREEN extracted health-gap and actual
  PointerOnHud/UpdateCamera regressions plus a zero-warning SDK build. The latest
  package pair above includes those fixes; final actual acceptance is still pending.
- `logs/combat-polished-webgpu-dpr2/browser-gameplay.json` preserves a setup-only
  failure: a prior native unarmed encounter left a living partially damaged slime.
  The route deliberately rejected that fixture rather than silently replenishing
  it. Error/console-error arrays are empty; this is not a completed measured fight.
  Ordinary native sword cleanup `78b71499-1aff-4a64-ba19-040f258007db` passed and
  killed it for2coins/30XP, retained in AetherCore
  `logs/combat-native-slime-cleanup-report.json`. Natural respawn elapsed during the
  117-second publication. Later native routes end by ordinary sword equip/re-click/
  kill to leave a clean fixture; no QA health/inventory mutation is accepted.
- Latest actual native runs are underway. Final Web evidence is expected at
  `logs/combat-accepted-webgpu-dpr2/` and `logs/combat-accepted-webgpu-dpr1/`;
  ordinary Warden evidence at `logs/combat-warden-webgpu-dpr2/` is pending.
  These named destinations are pending evidence, not passing receipts.

- The immutable1215 baseline remains in
  `logs/combat-before-presentation-webgpu-20261130/`. Its browser route failed
  `Target unobscured by HUD` at the real416x234 game canvas. Its successful sword
  mechanics before that failure are partial evidence, not an overall pass.
  `webgpu-failure.png` retains actual tracker/vitals/chat collisions.
- `logs/combat-flow-red.log` preserves the missing NextStep overload RED;
  `combat-flow-green.log` records the subsequent source suite pass.
- The earlier native run `80f5278e-efc0-4fde-9ac0-df52c572aced` passed functional
  assertions but its older image is not the final accepted target presentation.
  Preserve it alongside `logs/combat-native-sword-vulkan.png`.
- Tiny416x234 persistent-dock geometry and actual hidden-input tests pass in
  source. The later actual416x234 HUD-only check is recorded above.384x216 and320x180
  cannot fit the retained three-row chat/readable-vitals composition; tests retain
  the measured overlaps rather than reducing fonts or silently dropping access.
- The separate social-ui fake suite earlier failed compilation on missing fixture
  members in OathmereSocialUi (storyPending, SendCommand, CloseDialogue, socialDock
  and others). That failed attempt remains evidence; the fixture was subsequently
  repaired and the complete current standard entrypoint now passes it.
- Ordinary Warden gameplay, two-bread supply/dodge route, native/Web slam/impact/
  recovery/death visuals, final rendered-HP combat captures, crowded active resolved cycles plus victim-hit packet
  budget, exact final QA binary/input/package hashes and matching final manifests
  require root receipts. No final combat/graphics/full-game or live-host acceptance
  is claimed here.
