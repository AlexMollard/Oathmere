# Station selection and recipe flow

**Status: reviewed packages, complete hardware WebGPU DPR1/DPR2 and Vulkan routes, and all 54 recipe/edge/context images passed.**

This pass follows the [station recipe design](../superpowers/specs/2026-12-01-station-recipe-flow.md)
and [implementation plan](../superpowers/plans/2026-12-01-station-recipe-flow.md).
It continues the approved interface direction. The accepted workshop candidate,
its screenshots and its aggregate receipt remain unchanged.

## Resulting behavior

An ordinary furnace/anvil click opens a recipe view. Opening, selecting, paging
and closing do not send gameplay commands or stop an existing activity. The
explicit Smelt/Forge action sends the existing authoritative `interact` or `work`
command. Recipes show item icons, skill/story locks, owned/required ingredients,
duration and XP. Selection is remembered per station for the session.

The server returns a private reliable acceptance tied to the exact request
sequence. This acknowledges the intent, not a completed craft. Rejections carry
the corresponding sequence where valid; unrelated replies cannot close the
pending panel. Dismissed or disconnected views cannot reopen from late replies.
Inventory, progression and rewards remain server-owned.

Station and ore selection now uses existing authored model bounds and the nearest
visible world hit. Explicit furniture proxies `7010 -> 602` and `7011 -> 601`
resolve to the anvil and furnace while retaining their collision identities.
Names and proximity never supply identity. Nearer opaque props, trees and visible
wall bands block selection behind them; doorways and hidden cutaway bands remain
open. Existing explicit visible player-label priority is retained.

## Source verification

- Existing `world.recipes` now owns base and specialty crafting metadata. Server
  tests vary authored base costs, duration, output and XP to prove it drives the
  transaction. Existing economy, cancellation and repeat behavior are preserved.
- Seven CTest suites passed, including actual two-client reliable transport,
  interleaved chat, success/rejection correlation and private delivery. Eight
  authored-world tests passed.
- Actual game compilation against the original AetherCore SDK passed with zero
  warnings and errors. Client, recipe-layout and real UI dispatch tests passed.
- Thirteen extracted production dispatch tests passed, including 81 nearest-hit
  checks covering station/ore edges, proxy identity, occlusion and display density.
- The first tiny layout failed: two-line recipe labels did not fit its rows.
  Dynamic row counts and paging fixed the defect without reducing text size.
  Actual UI dispatch reaches every recipe with one or two visible rows. Compiled
  layout checks cover normal, compact and 416x234 at both display densities.

Local logs: `logs/station-recipe-{sdk-build,dispatch-tests,layout-tests,client-tests,extracted-tests}.log`.
Qualification helper checks are recorded separately under
`logs/station-recipe-root-*.log`; these do not substitute for rendered gameplay.

## Runtime findings

V1 Windows publication `4c5acb6f-de90-4376-8727-96c89d4ca627` passed in
12.542 seconds. Web publication `a0f5a0c2-2b57-4a88-8992-223222d3014d`
passed in 321.854 seconds. The frozen snapshot remains
`50f53128886f20120801797d8a2aab303b3df5a3d73e628018b2735dffe8d24b`.
Package closures and all 49 files served from the isolated final Web root were
verified, with protected source/derived cook provenance recorded separately.

The first hardware WebGPU route stopped at the valid HUD obstruction guard when
a tiny viewport covered the station. The rerun opened the view before resizing
and captured readable normal, compact and actual 416x234 list/detail pages.
It then gathered repair timber and crafting materials, but stopped because an
old navigation helper clicked the visible anvil while trying to walk and waited
for a gameplay command. Opening the recipe view correctly sent none. These are
retained route failures, not permission to weaken picking or the HUD guard.

The actual captures showed excessive blank space. A separate frozen V2 draft
reduces normal/compact panel height to 360/260 logical pixels, retains readable
tiny paging and hides single-page navigation. A production-dispatch regression
also proved that a new rejection could remain on an invisible detail page;
new status messages now return to the first page. Apparent compact-header
clipping was refuted: saved-image title/Close ink bounds were identical and
fully inside their authored rectangles. No engine clipping workaround was made.

The subsequent candidate adds real keyboard context-menu navigation. Deliberate
world walking selects the existing Walk here action with ordinary input and
must emit one move without first starting gathering, combat or crafting.
Its runtime qualification remains pending.

An independent final review found three reachable defects before acceptance:
craft intent was acknowledged before ingredient/capacity validation, compact
Backpack/Gear context-menu Enter could be consumed by chat, and scenery behind
a visible player torso could take the player's context menu. The fixes now
preflight the same authoritative transaction on a disposable profile, give an
open context menu ownership of Enter, and compare existing player-body ray
distance against the nearest opaque hit. Completion still revalidates the craft.
The reviewed candidate must include these fixes; earlier published candidates
are retained evidence and are not final acceptance.

The real hidden native Editor also exercised the owned OS-window resize helper:
1280x720, 834x469 and 416x234 actual client/render extents were reached without
showing or activating the window. The first tiny check falsely failed because
the script's float height was `233.99998474121094`; the exact texture and Win32
client height were both 234. A narrowly scoped subpixel comparison corrects that
tool check while integer extents, process identity and visibility remain exact.
Both attempts are retained. This was a resize-helper probe, not final gameplay
qualification. Its owned Editor was gracefully closed.

## Reviewed runtime results

The reviewed client snapshot is
`297868bfaf228c3f14821ff7d2d1e292e0bc902be9aa19ea9485616e53091091`.
Windows publication `b90dcfe8-8c22-4286-b956-3b8da0f3e7eb` and Web publication
`24d6986c-c501-4923-ae4b-5ea6d71fe07a` passed. Separate audits bind the
authored inputs, derived cook outputs, both packages and all 49 served Web files.

The complete reviewed DPR1 rerun passed on the hardware AMD RDNA 4 adapter with
zero gameplay or console errors. Ordinary gathering and base crafting earned
110 Smithing XP; one explicit tempered-sword action consumed two bars and five
coins, produced one sword and raised Smithing XP to 155. Its private acceptance
matched request sequence 133. Locked, unlocked and missing-material inspections
sent no gameplay commands, including actual 416x234 canvas views. The four
station-edge/outside probes passed visual review: the outside anvil ray selected
Ground, and the outside furnace ray selected Village Store, with no borrowed
station actions.

The first reviewed attempt exposed a real initial-harvest timing defect: a
one-charge node awarded its first log immediately. The authoritative
[harvest windup fix](2026-12-01-harvest-windup-server-checks.md) now requires
the full work interval before any reward, XP or depletion. All seven server
suites and the actual one-charge ENet timing check passed before the successful
browser rerun. Only the owned QA backend was gracefully updated; legitimate
profiles and the complete saved world were preserved. Failed attempts remain
available alongside the successful `logs/station-recipe-reviewed-webgpu-dpr1-rerun`
receipt and actual images.

The complete DPR2 route also passed on the hardware adapter, with zero gameplay
or console errors and the same exact transaction. Its request sequence 127
matched private acceptance. All 17 recipe and edge images from each successful
browser run passed visual review. The normal, compact and tiny logical layouts
render at twice the backing resolution at DPR2; no fallback adapter was used.
Receipts: `logs/station-recipe-reviewed-webgpu-dpr1-rerun/browser-gameplay.json`
and `logs/station-recipe-reviewed-webgpu-dpr2/browser-gameplay.json`.

The Vulkan rerun also passed ordinary gathering and crafting to Smithing 2,
then the exact tempered-sword exchange: two bars and five coins consumed,
45 Smithing XP awarded (110 to 155), and the sword present in the backpack.
Its nine actual window resizes reached 1280x720, 834x469 and 416x234 integer
client/render extents. Twenty station, recipe and context-menu images were
captured. The owned Release Editor was stopped and gracefully closed;
its launch receipt records `cleanupRequired:false` and its wrapper exited zero.
Receipt: `logs/station-recipe-reviewed-native-rerun/native-gameplay.json`.
The Windows published package closure is a separate check from gameplay in
this source-bound Release Editor; a standalone adaptive-window playtest is
not claimed.

All 20 native captures passed visual review, including both tiny detail pages,
keyboard selection/hints and the postcraft shortage. The native outside-anvil
ray selected Iven's foreground body, retaining Talk-to/Walk/Examine/Cancel and
no Forge action; the browser's corresponding ray selected Ground. Both retain
the nearest valid non-station identity. The outside-furnace ray selected Village
Store on both platforms. The known native wheel-injection limitation remains
explicit in the runtime receipt; the route does not claim a native wheel test.

Actual in-game [normal](../images/oathmere-station-recipes-webgpu-20261201.jpg)
and [compact](../images/oathmere-station-recipes-compact-webgpu-20261201.jpg)
captures are included in the README. They are byte-identical copies from the
accepted DPR1 route, not mockups.

The first final native route reached its context-keyboard check, then failed
because the control endpoint rejected the `end` key name. The endpoint's actual
`Input::KeyCodeFromName` supports Home and arrows, so the helper now selects
Walk here from the received action list using Home and the required number of
Down presses. Three helper tests passed, including menus with different action
indices. The original failed native receipt is retained; the rerun uses a new
report directory and the same still-owned, unprogressed character. No engine,
client, package, profile or input-name acceptance check was changed to bypass
the unsupported key.

No claim of public hosting, MMO capacity or full RuneScape 3 quality follows from
these source checks. No commits, pushes or submodule-pin changes are authorized
in the current message.
