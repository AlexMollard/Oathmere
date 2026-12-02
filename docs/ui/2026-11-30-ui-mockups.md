# Oathmere UI concept 01

Status: superseded on 2 December 2026 by the Ember forge direction
(`docs/ui/2026-12-02-ember-forge.md`). Kept for history.

Alex approved the designs, with two corrections: the chat box should be more
compact and show more messages, and persistent elements should occupy less of
the main viewport. These corrections take precedence over the concept's exact
proportions. Keep the visual language and clear section hierarchy.

Alex requested proper mockups after observing overlapping and tightly spaced
text. These boards were produced with the built-in image-generation tool.
The HUD uses an actual Vulkan village capture as its composition reference;
the generated overlay and reconstructed obscured background are concept art.
The panel study uses illustrative items, progression values and dialogue.
It does not introduce those items or rules into the game.

![HUD concept](../images/oathmere-ui-hud-concept-01.png)

![Panel study](../images/oathmere-ui-panels-concept-01.png)

## Recommended design rules

- Keep health/run, objectives, inventory and chat in separate regions.
- Use slate surfaces, thin aged-bronze borders and warm ivory text. Decoration
  should support readability and the weathered village theme.
- Reserve the decorative typeface for headings. Use a readable body face with
  explicit line height; start from 16 logical units / 24-unit lines.
- Start with 16-unit panel padding, 8-unit control gaps and 16–24-unit gaps
  between sections. Measure actual text and wrap it; do not shrink it to fit.
- Keep item names, quantities, actions and counters in their own bounded areas.
  The backpack has four columns and seven rows, with its footer outside the grid.
- Give skills a real selection grid and a separate detail/unlock list. Level
  badges, benefit text and earned/locked state have independent columns.
- Separate an NPC's name, speech and response list. Crafting separates recipe,
  progress, queue and Stop, rather than stacking labels into a single bar.
- Preserve visible world space around the character. Long chat, tooltips,
  context menus, compact layouts and high-DPI output need explicit variants.

The next deterministic layout pass should test long names, wrapped messages,
all inventory rows, unlock descriptions, empty/full states, drag/drop, focus,
resize and display-density changes. These images establish direction rather
than exact production coordinates or final gameplay data.

## Implemented game captures

These are Vulkan gameplay captures of the implemented design, rather than
generated concepts. The chat image uses seven sample messages exchanged by
two owned clients through the isolated QA world. Production world data was
not used for these checks.

![Implemented HUD and seven-message chat](../images/oathmere-ui-hud-20261130.png)

![Implemented Skills panel](../images/oathmere-ui-skills-20261130.png)

![Implemented Journal panel](../images/oathmere-ui-journal-20261130.png)

![Compact Skills panel](../images/oathmere-ui-compact-20261130.png)

Detailed panels take priority over the HUD. Desktop chat reduces to an input
bar beneath the panel; compact panels hide the dock. Enter returns to chat
without discarding its draft or history. Closing a compact panel restores the
underlying HUD, and hidden controls cannot receive pointer actions.

The same design runs on hardware WebGPU. These compact canvas captures use a
high-density browser display; the inventory check moves items through the
server and restores their original slots.

![WebGPU inventory drag](../images/oathmere-ui-drag-webgpu-20261130.png)

![WebGPU compact Skills](../images/oathmere-ui-skills-webgpu-20261130.png)

The remaining panel retakes show real resident dialogue, worn equipment,
Elowen's stock, the base-outfit preview and the Atlas. The stock images use the
four new renders of the actual Ranger equipment. The preview keeps the model
outside the controls, and the Atlas keeps place names clear of live markers.

![Resident dialogue](../images/oathmere-ui-dialogue-20261130.png)

![Worn gear and backpack](../images/oathmere-ui-gear-20261130.png)

![Elowen's supplies](../images/oathmere-ui-supplies-20261130.png)

![Character appearance](../images/oathmere-ui-appearance-20261130.png)

![World Atlas](../images/oathmere-ui-atlas-20261130.png)

## Qualification

This is a local working-tree UI qualification, rather than a pinned release or
a certification of complete Vulkan/WebGPU feature parity. The 747 authored
candidate inputs match the canonical game inputs; the aggregate receipt records
source, runtime, native package and Web package hashes.

| Check | Result |
| --- | --- |
| Full native Debug gauntlet | 1,793 tests passed; 8 skipped; editor and runtime Vulkan validation had zero findings |
| Final WebGPU chat, inventory and Skills | Passed at display density 1 and 2; normal and compact sizes; no runtime or console errors |
| Resident dialogue, Journal, Gear, supplies, Appearance, Session and Atlas | Passed at both densities with profile/economy restoration |
| Equipment names | Authored names visible; exactly one equip and unequip; original profile restored |
| Gameplay flow | Running/energy, gathering, mining, smelting, item drop/pickup and XP receipts passed; affected final panels were rechecked after cosmetic changes |
| Native and Web publishing | Passed; Web included import/source audits and relocated ZIP/iframe startup |

Iven's authored conversation fits one page. Long-text pagination is covered by
source-linked cases, rather than claimed as exercised by that short conversation.
The gameplay click oracle now uses the authored terrain triangles; the game
already picked hills correctly. Failed attempts and their diagnoses remain in
the local logs.

Machine-local evidence is under `logs/approved-ui-qualification/summary.json` and
the referenced `logs/approved-ui-final-*` reports. These ignored logs are not part
of the repository history. Production world data and saves were not changed.
Automatic approval review blocked launching the optional local preview server,
returning no specific reason beyond "blocked by policy"; no preview process was
started or retried.

## Generation briefs and final prompts

HUD generation brief: replace the existing screenshot UI while retaining the
visible village composition. Build a readable PC MMO interface with a compact
objective at upper left, minimap/vitals at upper right, a 28-slot backpack dock,
an icon-and-label tab strip, and readable chat. Use restrained slate/bronze,
cohesive illustrated items, generous padding and sparse text; label it a concept.

Final HUD correction prompt, verbatim:

> Edit this Oathmere HUD mockup with a single precise layout correction. Preserve the village/world backdrop, all other UI positions, fonts, colours and visual style. Correct the BACKPACK grid to exactly FOUR COLUMNS and SEVEN FULLY VISIBLE ROWS = 28 square slots. The current image has only six rows. Shrink the slots and spacing enough to fit all seven rows comfortably ABOVE the footer, with no overlap or clipping. Keep the dock the same overall bounding rectangle. First row: logs, ore, bread, axe. Second row: pickaxe, sword, empty, empty. Rows THREE, FOUR, FIVE, SIX and SEVEN: four empty slots EACH. Show all 28 slot frames distinctly; seven complete horizontal rows. Footer must say '6 / 28 slots' and the existing coins '248'. Preserve stack counts 12 logs, 7 ore, 4 bread. The row count and clear padding are essential. Do not change any other content. Keep 'OATHMERE — HUD CONCEPT 01' caption. This is a design mockup, not a gameplay screenshot.

Panel generation brief: use the HUD as a style reference for a generously spaced
three-column component board. Show inventory, item actions and dragging; four
skill cards with a dedicated Woodcutting XP/unlock section; Elowen's conversation
with separate responses; and furnace recipe/progress/queue/Stop. Keep text large,
sections distinct and the frame/icon language consistent.

Final panel correction prompt, verbatim:

> Make one precise correction to this OATHMERE — PANEL STUDY 01 design board. The backpack visibly contains TWELVE occupied slots, so change only its bottom-left footer text from '6 / 28 slots' to '12 / 28 slots'. Preserve every other pixel/layout/art element/text as closely as possible: all seven rows of four slots, item illustrations, numbers, context menu, skill panel, dialogue and crafting. No other changes. Keep all text crisp and comfortably spaced. This is a mockup, not gameplay.
