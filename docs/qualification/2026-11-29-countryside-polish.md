# Authored countryside composition

This pass keeps Windows Vulkan primary and retains the same game on WebGPU.
Local qualification passed against the separate QA world. The final packages
include the [complete interface pass](2026-11-29-complete-ui-design.md).

## Changes

- Eight authored winding routes replace the outer rectangular road strips. Four
  village approaches connect to existing lanes; original village paths remain.
- Six smooth soil fields give quarries, logging clearings and the old stones
  worn ground without visible rectangular region boundaries.
- Forty explicitly placed oaks frame clearings and views. Twenty worksite props
  use existing CC0 KayKit timber, carts, barrels, sacks and stumps. There are 111
  authored dressing records overall, with stable appended IDs.
- Worksite objects have matching collision footprints and individual examine
  text. Roads and gathering approaches remain clear.
- One generated 2048-pixel transparent atlas overlay renders the same route
  segments as the terrain. A parented clip container prevents zoom/pan overflow;
  positioning the full image preserves its scale instead of stretching a crop.

Actor motion, heights, item definitions, progression and network authority are
unchanged. The existing 58081-sample triangle surface still grounds the world.
The same licensed assets and palette are reused across every region.

## Acceptance evidence

| Check | Evidence |
| --- | --- |
| Deterministic authored export, connected trailheads, segment distance, soil continuity, resource/route clearance and atlas raster | `tools/tests/test_countryside.py`; generation report under `logs/oathmere/2026-11-29/countryside/` |
| Original village, navigation, profiles and game contracts | Source suite and five server CTest suites |
| Atlas fit/detail/pan/selection clips correctly and sends no gameplay intents | Native and hardware WebGPU ordinary-input captures |
| Licensed props have correct metric scale and grounding | Metric source tests; native inspection of all 60 appended placements |
| Walk to the worksites and inspect objects | Ordinary native Travel and context interaction evidence |
| Fresh matching native/Web exports and clean lifecycle | Publish, pacing and lifecycle reports |
| Candidate matches canonical source | Final source freeze and manifest/pak/managed payload hashes |

Reports are stored in `logs/oathmere/2026-11-29/countryside/`. The QA host uses
separate data and ports 27057/8790/18992. The damaged main save is untouched.
No git mutation, engine pin update or live deployment is included in this pass.

The complete source suite passes five server suites and 78 Python tests. Native
travel reached Eastmere in 36.61 seconds and the logging clearing in 82.97 seconds,
using one Move intent for each destination. All 60 added placements match the
canonical triangle surface within 0.00000043 metres. Examine actions leave the
profile and economy unchanged. The final export contains 19 models, 16 prefabs,
121 material primitives and 299599 triangles.

Final native/Web package hashes and all 443 canonical source hashes are in
`logs/oathmere/2026-11-29/ui-design/source-freeze.json`. That combined pass also
records hardware browser review, frame pacing and clean native lifecycle checks.
