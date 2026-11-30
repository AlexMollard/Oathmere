# Whole-model station and resource picking source checks

The picking correction is source-frozen. This receipt covers authored-bounds
selection and actual hover/context dispatch, not the subsequent recipe UI's tiny
row repair or native/Web rendered acceptance. The accepted workshop candidates,
images and bound qualification report remain unchanged.

## Resolution contract

`OathmereClient.Pick` now resolves one nearest world volume using the existing
`WorldInteractionMath.TryBounds`. Stations bind their authored scenery bounds to
the same-ID station catalog entry; physical scenery proxies7010→602 and7011→601
use explicit `interactionTarget` references. Proxies retain their own collision
IDs/bounds. Alias values must be positive integers, reference exactly one
furnace/anvil catalog entry and not redirect an existing functional station to
another station. Unknown, ambiguous, malformed and noncraft references fail.
Names and proximity never supply identity.

Ore uses the pick extents already recorded by `BindResourceVisual`. Depleted
ore follows the actual .45/.18/.45 visual scale and retains Examine without
gathering. Existing tree canopy/trunk/stump rules remain intact. Resource scenery
duplicates are excluded. Nearer opaque props, resources and the actual visible
workshop wall bands win; hidden upper walls and the doorway do not create an
invisible blocker. Water retains a surface Examine fallback without obscuring
an opaque target behind it. Explicit visible player labels retain priority.

The ordinary station hover remains `interact` with the actual station identity
so the UI owner can open its recipe view without sending work. Right-click
refreshes Pick immediately, because inventory input runs before the ordinary
update's hover refresh. Its menu therefore uses the same current hit and
retains base/specialty quick actions. The old projected station/ore circles and
independent ground-footpoint scenery fallback are removed. Noninteractive
scenery owns Examine rather than borrowing a station behind it.

## Verification

The RED regression compiled the original production Pick/OpenWorldMenu and
failed a real authored anvil edge at DPR1. GREEN compiles those actual methods,
the actual new resolver and actual workshop wall helper with recording SDK
boundaries plus production camera/ray math. 81 checks pass, covering:

- Station edge hover and base/specialty context identity at DPR1/DPR2, with zero
  work commands from opening menus.
- Both explicit proxy aliases at both densities, overlapping functional/proxy
  bounds without duplicate actions, preserved physical IDs and no name borrowing.
- Rejection of malformed, fractional, unknown, noncraft, conflicting same-ID and
  ambiguous-catalog alias references.
- Nearer opaque props/walls/trees blocking station and ore hits; visible player
  label priority; hidden canopy, surviving trunk and depleted stump behavior.
- Actual full/depleted ore edge hover/context at DPR1/DPR2; rays outside the
  old depleted extent do not retain an invisible full-size target.
- Actual303 doorway/hidden upper clearance, restored far/near upper occlusion and
  retained low-wall occlusion.

Eight focused Python tests passed in 3.241s across world picking, workshop dispatch
and house interiors. The shared InventoryDispatch project links the real new
resolver; its recording boundary supplies resource fields and preserves
explicitly seeded menu targets. Its owner confirmed that suite and all 13
extracted dispatch cases passing. The actual working-SDK game build passed with
zero warnings/errors before the separate tiny-row UI repair. No engine API,
physics collider, mesh regeneration or host/GPU action was introduced.

The generator's two aliases preserve every furniture ID, movement flag and
footprint. A scenery-only generation compares exactly equal to the server
owner's canonical world scenery. All 13 accepted workshop model outputs still
match their frozen hashes; no model/prefab/icon was regenerated.

Commands:

```powershell
rtk proxy python -m unittest tools.tests.test_world_picking_dispatch tools.tests.test_workshop_dispatch tools.tests.test_house_interiors
rtk proxy dotnet build game/scripts/AetherGame.csproj --configuration Release -p:AetherCoreRoot=C:/Users/alexm/source/repos/AetherCore -v minimal
```

Machine evidence and scoped method/file hashes:
`logs/station-picking-source-checks-20261201.json`.

## Changed ownership and remaining gates

Production: `game/scripts/OathmereWorldPicking.cs` (new), `OathmereClient.Pick`,
`OathmereInventory` scenery field/loader and menu/pick methods, plus the alias
metadata emission in `tools/house_interiors.py`. The server owner changes the
world catalog/aliases. The UI owner changes ordinary station interception and
recipe/modal behavior; those are separate source scopes.

Tests: `test_world_picking_dispatch.py`, `fixtures/WorldPickingHarness.cs`,
the existing workshop dispatch fixture/link and house alias/footprint check.
The dispatch test is discovered by the existing standard `test_*_dispatch.py`
entrypoint. Shared InventoryDispatch recording updates belong to the UI owner.

An initial static recipe-UI review missed that a two-line 32px label did not fit
the tiny 416×234 list row. Root added a failing geometry test and the UI owner
repaired dynamic row count/paging. That pre-fix review is not UI acceptance.
Complete tests and fresh native/hardware-WebGPU station-center/edge/occlusion/
crafting screenshots remain separate gates. No complete RS3-quality claim
follows from these checks.

## Post-tiny-fix read-only UI source review

This review follows the separate dynamic-row repair; it does not change the
picking source freeze or convert the earlier missed issue into acceptance.
The existing HudLayoutTool was queried against the actual canonical C# sources
using an absolute `GameScripts` property, with list/detail requests at 416×234
and 416×210. Raw compiled results are retained in
`logs/station-recipe-post-tiny-layout-review-20261201.json`.

| Recipe-only layout | List rows | Actual row height | Label height | Detail body |
| --- | --- | --- | --- | --- |
| 416×234 | 2 | 42px | 36px for two 16px lines | 372×48px / 3 lines |
| 416×210 robustness case | 1 | 64px | 58px for two 16px lines | 372×32px / 2 lines |

At 416×234 the third row is zero/inactive. Detail mode hides every list row and
offers three text rows per page; its pager occupies Y154–178 and footer Y184–212,
leaving 6px between them. List mode hides Craft. RowCount drives list paging,
page count and first-row alignment after resizing, so all three anvil recipes
remain reachable with two-row or one-row lists. Recipe-detail pagination retains
the measured-width wrapping and clamps the selected page.

The source input review found the matching-sequence acknowledgement/rejection,
pending-send guard and dismissal behavior consistent: opening/selecting/paging
do not send work; Craft sends the selected catalog command once; a matching
accepted response closes, while rejection retains a reason. Close/Escape send
neither work nor Stop. Explicit Stop is handed to the existing action owner;
chat, map and other modal handoffs close the recipe view without inventing a
craft or cancellation. Active-row/Craft guards protect hidden controls.

No additional actionable source finding remained in this focused post-fix
review. These are compiled geometry and source-flow checks, not actual glyph
rendering or ordinary completed-craft qualification.
