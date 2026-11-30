# Independent workshop source review

Reviewed on 2026-12-01. No blocking product-code findings were identified.
This is a source review, not renderer or release acceptance.

## Frozen scope

The comparison uses these immutable game roots, relative to the Oathmere repository:

- Baseline: `.temp/combat-recovery-arena-candidate-20261130-1428/game`.
- Candidate: `.temp/workshop-flow-candidate-20261201/game`.

`logs/workshop-frozen-inputs.json` records 759 frozen inputs and an 18-path
delta: five C# files and 13 generated asset outputs, with no removed inputs.
The review compared the named C# files between these roots rather than treating
the whole dirty working tree as the change. All five current C# file hashes
matched the frozen manifest before the independently run checks below.

Game HEAD remains `da2ad97ef1a79b6baf75a7626fa308da487dcc4d`; engine attribution
is `c3ef7e78` with the previously qualified dirty SDK unchanged. These identifiers
describe the reviewed inputs; they do not claim a clean engine checkout.

## Reviewed boundaries

- Workshop303 directional wall discovery, actual camera update ordering,
  facing hysteresis, opposite orbit and restoration on exit, disconnect,
  reset and scene rediscovery.
- Authored shell separation at 0.75m, retained floor/lower walls and associated
  wall details; west-facing furnace generation and its existing footprint/tray.
- Actual station candidate picking and the workshop-only scenery-volume branch,
  including doorway clearance and retained lower-wall house Examine.
- Map fallback target identities, explicit authored targets and same-name,
  same-position merging only for compatible identities. Distinct nonzero
  identities remain separate.
- Empty Party panel lifecycle, invitation/member controls, input/focus callers,
  and normal/compact help text bounds.
- Supporting host `--world` resolution, world hash receipt attribution and
  focused workshop qualifier route guards received a bounded read-only check.

The review also read the approved workshop readability spec and implementation
plan, generator sources, nearby callers and recording-boundary test fixtures.
No product files, Git state, hosts, browsers or GPU applications were changed
or launched by this reviewer.

## Independently executed checks

Commands ran from `C:/Users/alexm/source/repos/Oathmere`:

```powershell
rtk proxy python -m unittest tools.tests.test_workshop_cutaway tools.tests.test_workshop_dispatch
rtk proxy python -m unittest discover -s tools/tests -p test_journey_navigation_dispatch.py
rtk proxy dotnet run --project client-tests/social-ui/SocialUiTests.csproj
```

- Workshop checks: 3 tests passed. The fixture compiles actual discovery,
  occupancy, cutaway, reset, station pick and scenery pick methods with recording
  SDK boundaries and actual projection/bounds mathematics.
- Journey navigation: 1 test passed. Actual map construction and objective/Travel
  dispatch preserve target identities, select the destination and emit only the
  expected ordinary Travel move command.
- Social UI executable passed its feedback/history, modal/focus handoff and
  empty-party open/help/close checks. It also checks actual authored font metrics
  against normal/compact panel bounds and retains member/leave/invite dispatch.

An exploratory discovery command for `test_social_ui_dispatch.py` found zero
tests; it is not counted as validation. The real social check is the executable
listed above. These checks establish source behavior with their stated
boundaries, not live rendering or a complete local gauntlet result.

## Remaining acceptance

Actual native Vulkan and hardware WebGPU observation remains pending: settled
smelting visibility, default/opposite camera views, exterior restoration,
shadows, station selection and lower-wall Examine. Screenshots require visual
inspection before accepting the presentation.

Actual slime Journal activation must also be exercised separately on both
renderers. The focused workshop routes do not exercise that control. Web Party
opening currently relies on screenshot/visual-review evidence; native additionally
asserts the reflected open state. The passing extracted Journey dispatch check
does not substitute for the actual Journal activation acceptance.

The root agent subsequently reported qualification-environment/fixture issues:
a stale Editor ABI, an initial gateway that was not running, and Python3.11
being used for a strict check requiring a different toolchain. Those reports
are outside this reviewer's independent product-code proof and do not turn
these source checks into renderer acceptance. Root reported the native Release
Editor rebuilding; this reviewer did not run a GPU application.

Verdict: no blocking source findings. Complete actual renderer and Journal
acceptance before closing the spec or claiming the candidate qualified.
