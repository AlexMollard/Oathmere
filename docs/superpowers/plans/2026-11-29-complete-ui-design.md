# Complete Oathmere UI design pass

Alex rejected the current interface as a whole. Implement directly under the
existing instruction to choose sensible defaults and build without more questions.

## Visual direction

Dark weathered timber and stone, thin muted brass edges, warm ivory body text,
Cinzel headings and clear Roboto controls. Reserve bright brass for selection and
primary actions. Panels are rectangular with deliberate spacing, rather than
equally outlined rounded olive boxes. Normal body text is 14px, compact 11px;
headings are 18–20px normal and 15px compact. Keep long copy out of small buttons.

## Screen contracts

- Shared HUD: larger readable four-column bag, coherent player header, clear
  health/weapon/coins hierarchy; top-left region/objective remain subordinate.
- Inventory: distinct recessed cells, visible hover/drag/target states, readable
  counts, clear footer and tooltip. Drop/arrange/equip authority remains unchanged.
- Skills: legible icon/level/progress cards, selected skill heading and next
  meaningful benefit. Keep every level accessible in the full guide.
- Journal: quest title, objective, requirements/reward and one clear Track action.
- Character: readable slot rows, visible live appearance preview, explicit
  preview/apply/cancel states, clear shop prices and availability.
- Context menu: clear target heading, padded action rows, distinguish default
  action and destructive Drop; preserve right-click and Escape behavior.
- Atlas: consistent title/controls/selection card and strong Travel action;
  real routes, clipped pan/zoom and preview-only selection stay intact.
- Activity: gathering/work feedback has clear title/progress/receipt; idle HUD
  avoids repeating the same objective. Keep run state and energy readable.
- Connection: labelled name field and state-appropriate primary connection action.

## Acceptance

Inspect actual normal and compact captures of every surface. Titles, prices,
counts and actions fit without clipping or overlapping input targets. Modal
ownership, appearance cancel, item drag/drop and keyboard shortcuts retain their
contracts. Preview/navigation actions send no gameplay commands; explicit actions
send one. Same C# UI and font assets work on native Vulkan and hardware WebGPU.
Run source/layout/dispatch/recovery suites, publish matching frozen candidates,
check native pacing/lifecycle, and record screenshots and artifact hashes.

Root owns production edits. Draft-only workers own disjoint skill/journal,
character/shop and activity/session patches, which root reviews and applies.
The countryside work remains included. Do not commit, push, update the engine pin
or restore/deploy the damaged live save under this request.
