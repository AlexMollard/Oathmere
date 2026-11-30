# Station interaction and recipe implementation

The approved UI direction and the direct-build authorization continue to apply.
Use the [station flow design](../specs/2026-12-01-station-recipe-flow.md) as the
behavior contract. This pass is heavy because it consolidates the authoritative
recipe catalog and connects modal input to server acknowledgements.

## Ownership and sequence

1. Server implementer owns server catalog/transactions and authored recipe data.
   Establish the shared schema with the UI implementer before consumers change.
   Keep costs, duration, XP, stage/skill gates, repeat and cancellation identical.
2. Picking implementer owns nearest authored-bounds hit resolution and context
   attribution, plus production dispatch tests. Coordinate shared-file hunks with
   the UI implementer. Physical proxy 7011 explicitly targets furnace 601.
3. UI implementer owns the recipe panel, layout and modal/input integration.
   Read the shared catalog; never duplicate economy constants in presentation.
4. Coordinator owns integration review, route qualification helpers and records.
   Freeze a new candidate after source checks. Preserve every accepted previous
   candidate and receipt; use a separate owned QA host and player data.
5. Review the combined change, fix reachable failures, then publish matching
   Vulkan/WebGPU packages. Exercise ordinary input and inspect actual screenshots.

No Git mutations are authorized in the current message. Work remains in the
existing dirty checkout, with explicit hunk ownership to preserve unrelated work.

## Acceptance checks

| Scenario | Pass condition |
| --- | --- |
| Station center, edge and explicit furnace proxy | Hover/left/right resolve one station; opening sends no command |
| Nearer wall, tree, ordinary prop, doorway/cutaway | Visible nearest hit wins; no station through an opaque occluder |
| Full and depleted ore edges, DPR1/DPR2 | Authored bounds retain resource identity and depletion behavior |
| Base and specialty catalog | Server/client consume one validated definition; prior transactions unchanged |
| Fresh player inspects anvil | All recipes discoverable, locks and owned/required counts readable |
| Smithing 2 tempered craft | Existing two-bar/five-coin cost, sword and 45 XP occur once |
| Missing material, locked level/stage, full backpack | Server rejects without grants or duplicate send |
| Inventory changes between selection and action | Authoritative revalidation; clear rejection and selected recipe retained |
| Selection/Close/Escape during other activity | No Stop or replacement command |
| Craft activation and pending acknowledgement | Exactly one command; late reply cannot reopen a dismissed screen |
| Chat, Map, Skills, Journal and disconnect | Modal ownership preserved; typing cannot trigger crafting |
| Normal, compact and supported tiny layout | Actual readable text, scrolling/paging and visible footer/close controls |
| Vulkan and hardware WebGPU | Matching candidate, real interaction and craft screenshots, no runtime errors |

Focused production tests precede implementations where feasible. Server economy,
modal dispatch and visible selection require behavioral evidence, not only build
success. Keep failed attempts and rerun the same owned process after an observation
timeout unless authoritative state proves it stopped.

## Runtime findings and refinement

V1 published successfully and its ordinary hardware WebGPU route captured readable
normal, compact and tiny views. Two valid-route failures were retained: a tiny
world click was covered by the HUD, and a projected walking waypoint hit the
visible anvil. The latter correctly opened a recipe view without sending a
command; the old navigation helper incorrectly waited for a command before its
object fallback. Do not weaken the HUD guard or expand station hotspots.

Inspect tiny layouts by opening the view at an unobscured size and resizing through
ordinary browser controls. Add proper keyboard navigation to the existing context
menu: arrows/Home/End select, Enter activates exactly once, and selection stays
visible through scrolling. Mouse movement restores pointer selection. Chat and
camera input retain their owners. World navigation can then deliberately choose
the existing Walk here action with ordinary input and assert exactly one move.
It must never issue a speculative gather, attack or crafting command first.

V2 draft captures the independently proved error-page correction and reduced panel
height. Preserve that draft; publish a subsequent frozen candidate including the
keyboard-menu change. Matching rejection and blocked Craft messages must start on
their visible first page. Normal/compact panel caps are 360/260 logical pixels;
tiny text sizes and paging remain intact. Hide page controls when only one page
exists. Apparent header clipping was refuted by exact saved-image pixel bounds;
no engine clipping workaround is justified.
