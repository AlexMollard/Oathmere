# Approved Oathmere UI implementation

> Superseded on 2 December 2026 by `docs/superpowers/plans/2026-12-02-ember-forge-ui-port.md`.
> Kept for history.

Approved reference: `docs/ui/2026-11-30-ui-mockups.md` and its two image boards.
Alex requested a shorter/wider, more useful chat box and smaller persistent
elements. This is a normal UI behavior/design pass with real input qualification.
No server/protocol change or new gameplay content is required.

## Acceptance

- Implement the slate/bronze/ivory frame, readable body type and separated
  sections in the actual game, including inventory, skills, dialogue and work.
- Keep the character's central movement space clear. At 1280×720, aim for no more
  than 30% combined persistent panel area. Shrink ornament and excess framing
  before shrinking readable text or click targets.
- Place objectives upper left, minimap/compact vitals upper right, backpack lower
  right, and chat lower left. Preserve all map navigation and public controls.
- Keep all 28 inventory slots as four columns/seven rows; separate title, tabs,
  grid and footer. Preserve click, reorder, equip, context and drag-out drop.
- Show at least seven short chat lines by default at 1280×720 and twelve when
  expanded, with scrolling and readable body text. Compact views keep at least
  three lines and an accessible expand/collapse control.
- Avoid overlapping actual text regions for long player/item/quest names,
  messages, skill benefits and dialogue. Wrap or paginate instead of shrinking.
- Keep heading, XP/progress, unlocked/locked rows and action buttons in distinct
  regions. Show crafting state without covering chat or the character.
- Compact layouts may collapse or overlay secondary docks while preserving all
  actions. Do not force a full desktop dock and minimap into the same tiny area.
- Preserve DPI-aware logical HUD versus physical input/world projection.
- Qualify actual Vulkan and hardware WebGPU at normal and high DPI. Capture
  main HUD, skills, dialogue, inventory context/drag and work states. Observe
  authoritative commands and verify HUD clicks do not become world actions.

## Ownership and sequence

1. Layout/flow writer owns game layout/partial sources and source-linked input
   tests, except the theme files and the story-panel files delegated below.
2. Skin writer owns those two theme files and skin-specific tests. Existing
   `FramedPanel`, `PlaceSkin`, `StyleTab` and visibility interfaces stay stable.
   Coordinate header/vital geometry through the shared `HudLayout` contract.
3. Asset/UX worker upgraded only the four Ranger icons where actual model renders
   improved clarity; the other eleven icons remain unchanged. After asset freeze,
   this worker owns `OathmereClientAdventure.cs`, `OathmereJourney.cs`,
   `OathmereStories.cs`, the pure story/dialogue layout helper and dedicated
   checks. Coordinate any main test runner registration with the layout writer.
4. Coordinator owns qualification helpers, documentation, packaging and all GPU
   clients. Serialize GPU use, use only isolated QA data, and serve test packages
   with the temporary-page helper without restarting the existing host.

Retain failing geometry/input evidence, then recheck actual rendering. All
workers preserve existing dirt. No Git/index/pin changes are authorized by this
plan; the project requires an explicit current-message Git request.

## Shared text prerequisite

The existing character-count width guesses cannot guarantee readable line flow
with a proportional font. The engine now exposes exact UTF-8 advance measurement
in authored units and an explicit authored line-height override. Shaping and
measurement share the decoder and glyph advances; zero line height preserves
existing behavior. Native and Web use their existing font registry. Web keeps
the registry registered through script detach and removes it before scene reset.
Game chat, journal and dialogue use measured wrapping and matching row spacing.
