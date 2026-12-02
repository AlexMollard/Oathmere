# Ember Forge UI Port Implementation Plan

**Goal:** Rebuild every screen the game already has so it matches its Ember forge mockup one to one, on native Vulkan and hardware WebGPU.

**Design source:** The Oathmere UI Redesign canvas (private claude.ai artifact AojTwoCmskwtrNuV8tWowW, Version 38). Ember forge is the default theme. The minimap is the forged ring with gem sockets.

**Architecture:**
- AetherCore gains the native UI primitives the mockups depend on: SDF shapes, gradients, shadow and glow, strokes, rotation, rounded and circular clipping, and text shadow and outline.
- The game then replaces its HUD skin and screens with Ember forge layouts built on those primitives.
- Layout and logic stay in pure, testable C# types, the way `*UiLogic.cs` and `*Layout.cs` already work.

**Decisions (Alex, 2 December 2026):**
- Only existing screens are in scope.
- Visual effects come from new engine primitives, not baked textures.
- The game ships Ember forge only, with no theme picker.
- This direction supersedes `docs/ui/2026-11-30-ui-mockups.md`.

## Global constraints

- **In-game captures as we go (Alex, 2 December 2026):**
  - Every step that changes what a player can see ends with real in-game screenshots on native Vulkan and hardware WebGPU.
  - Each set goes next to its baseline under `logs/oathmere/`, as a baseline | new | diff sheet, and is sent to Alex.
  - Engine-only steps that the unchanged game can't show yet are captured through a temporary demo panel in an owned QA copy of the game, never in canonical sources.

- **Engine work:**
  - Engine changes go in `engine/AetherCore` and its upstream, following `engine/AetherCore/AGENTS.md`.
  - The game pin moves only after the engine commit is published upstream. Never publish a dirty pin.
  - Engine git mutations follow the engine's own rule: only on request.
- **Platforms:** the same C# game runs on Vulkan and hardware WebGPU. Every rendering or input change is qualified on both, using `.agents/skills/oathmere-qualification`.
- **Authority:** the client never becomes authoritative. Previews (the gear "try" strip, the run toggle) only send requests the server already accepts, or display server state.
- **Missing data:** mockup elements whose data or system doesn't exist in the game are left out, not faked. Each screen's gap audit (step 3.0) lists them.
- **Git and CI:** commits and pushes need Alex's explicit authorisation. CI stays manual-only.

## Phase 0: Foundation

1. **Keep the mockups durable.** Copy the mockup sources out of the session scratchpad into `docs/ui/ember-forge/`. That covers the Runestone originals, `themes.js` and the generated `RsTheme` palette. The resolved Ember colour tokens go into a single `ember-forge-tokens.md` table.
2. **Supersede the old direction.**
   - Mark `docs/ui/2026-11-30-ui-mockups.md` and the specs that cite it as superseded by this plan.
   - Add `docs/ui/2026-12-02-ember-forge.md` with the screen inventory below and the token table.
3. **Record a baseline.** Build the engine (`python tools/build.py build-engine`) and the game at the current pin. Capture baseline screenshots of every in-scope screen on Vulkan and WebGPU.
   - **After every engine rebuild,** restage the editor bundle before `publish-native`. A rebuild wipes both steps, and the publish then fails with a missing runtime or a missing `notices/managed-inventory.json`:
     - `pwsh scripts/Stage-DotnetRuntime.ps1 -SourceRoot "C:\Program Files\dotnet" -Version 10.0.15 -PayloadDir build/vs2026-msvc/src/app/Debug`
     - `pwsh scripts/Add-ManagedPackageNotices.ps1 -PayloadDir build/vs2026-msvc/src/app/Debug -NugetPackages 'D:\caches\nuget'`. The script's default path ignores `$env:NUGET_PACKAGES`; that is an upstream fix candidate.
     - Both run from `engine/AetherCore`.
4. **Fonts.** Bake Metamorphous (the Ember heading face) with `AssetPacker bake-font`, following `game/assets/fonts/README.txt`, and register it in `ProjectSettings.toml`. The body face stays Source Sans 3 style; check that Roboto metrics match or bake Source Sans 3.

## Phase 1: AetherCore UI primitives (upstream)

The changes are listed in order. Each one has CPU builder tests in `tests/ui/UiDrawBuilderTests.cpp` and browser parity coverage in `tools/web-runtime/ui_parity_oracles.py`, and the engine gauntlet must pass.

1. **One shading source.**
   - Move fragment shading into `src/shaders/include/UiShading.slangh`, used by both `ui_shapes.slang` (Vulkan) and `resources/web/ui_shapes_web.slang` (WebGPU).
   - Write it in the WebGPU style, computing derivatives before any branch.
   - This ends the two hand-maintained copies.
2. **A richer draw command.**
   - Grow `UiDrawCommand` from 80 to 112 bytes with `data2` and `data3`, and add a `ShapeSdf` type.
   - Keep `UIStructs.slangh`, the inline web struct and the `static_assert` in sync.
3. **The SDF shape fragment.**
   - **Shapes:** a rounded rect with per-corner radii, an antialiased circle (it is currently a hard discard), a regular n-gon (the octagon tiles), and a ring or arc with start and sweep angles (gem fills, gauges).
   - **Fill:** solid, or a linear or radial gradient with two or three stops.
   - **Stroke:** width and colour.
   - **Shadow:** an outer shadow or glow (the vertex stage inflates the quad by blur plus offset) and an inner shadow.
   - Textured images respect the corner radius, fixing `ui_shapes.slang:91`.
4. **Rotation.** Add `rotation` to `UIRect`, rotate the quad around its pivot in the vertex stage, and inherit it through children.
5. **Rounded and circular clipping.** Add a radius to `UIMask` and the command clip, and make `UiClipDiscard` an SDF test. Its main use is the round minimap disc.
6. **Text shadow, outline and run colour.**
   - Shadow: emit the glyph run twice, offset and recoloured, on the CPU.
   - Outline: offset-coverage taps behind a flag.
   - Run colour: one text entity can colour byte ranges differently, for coloured chat (Alex, 2 December 2026).
7. **C# API.**
   - New setters:
     - `Ui.SetImageGradient`
     - `Ui.SetImageStroke`
     - `Ui.SetImageShadow`
     - `Ui.SetImageShape` (n-gon, ring and arc)
     - `Ui.SetRotation`
     - `Ui.SetClipRadius`
     - `Ui.SetTextShadow`
     - `Ui.SetTextOutline`
   - `Ui.SetTextRunColors`
   - Each needs exports in `UiExports.cpp`, `Native.cs` imports, reflection `AE_FIELD` lines and serde.
8. **Icons.** The mockup icons are stroked SVG paths. Bake them into an icon font and draw them through the glyph curve path. First verify that `FontRegistry` loads an icon TTF; if it can't, fall back to a PNG atlas generated from the same SVGs.
9. **Publish and pin.**
   - Run the gauntlet and the browser parity checks.
   - With Alex's go-ahead, publish upstream and move the game pin.
   - Then qualify the unchanged game on both backends to prove there is no visual regression.

Rough size: about 300 shader lines, 400 to 500 C++/C# lines, 150+ test lines, plus the icon pipeline.

## Phase 2: Ember forge skin in the game

1. Replace the `HudTheme.cs` palette with the Ember tokens, keeping semantic names: surface, trim, accent ember, text, gold, danger, mana blue.
2. Rebuild `OathmereHudTheme.cs` (`HudSkin`, `Skin`, `PlaceSkin`, `FramedPanel`) on the new primitives:
   - The 170° panel gradient, inset highlight, 1/3/4 px outline stack and drop shadow.
   - Hammered-iron texture as a tiled noise image.
   - Corner rune studs.
3. Add shared helpers for the recurring mockup parts:
   - Octagon tiles and slots.
   - Segmented tabs.
   - Primary, plain and danger buttons.
   - Stat tiles and progress bars.
   - Toast, chip and badge.
4. Add tests: skin geometry checks join `client-tests/HudChecks` and `ApprovedHudChecks`.

## Phase 3: Screens, one at a time

3.0. **Gap audit, per screen and before its port.** List every mockup element as one of three kinds:
   - backed by existing game data,
   - presentational,
   - needs a missing system (left out).

   Alex reviews the list. Done: the audits and Alex's decisions are in `docs/ui/ember-forge/gaps/`, starting at `decisions.md`. They add a pre-join login screen, a north-snap N stud and the client-only additions listed there.

Each screen is ported in its existing owner file. Layout goes into the pure layout type with checks. Each screen is qualified on both backends before the next one starts.

| # | Mockup board | Game owner |
|---|---|---|
| 1 | Play / HUD, quest tracker, ribbon, chat | `OathmereClient.cs`, `HudLayout.cs`, `VillageHudLayout.cs`, `OathmereActivityHud.cs`, `ChatUiLogic.cs`, `OathmereSocial*.cs` |
| 2 | Minimap: forged ring, gem sockets (health, run energy) | `OathmereMap.cs`, `VillageMapLayout.cs`, run state from `ActivityUiLogic.cs` |
| 3 | Inventory / backpack (4×7) | `OathmereInventory.cs`, `InventoryUiLogic.cs`, gestures |
| 4 | Gear with stats and try-from-backpack | `OathmereInventory.cs` (gear) |
| 5 | Skills | `OathmereClientSkills.cs`, `SkillUiLogic.cs`, `SkillPanelLayout.cs` |
| 6 | Journal and quests | `OathmereJourney.cs`, `OathmereClientAdventure.cs`, `AdventureUiLogic.cs`, `StoryPanelLayout.cs` |
| 7 | Party | `OathmereSocialUi.cs`, `PartyPanelLayout.cs` |
| 8 | Dialogue | `OathmereStories.cs` |
| 9 | World map (Atlas) | `WorldMapView.cs`, `OathmereMap.cs` |
| 10 | Crafting stations | `OathmereStationRecipes.cs`, `StationRecipeUiLogic.cs`, `StationRecipeLayout.cs` |
| 11 | Appearance | `OathmereWardrobe.cs`, `WardrobeUiLogic.cs` |
| 12 | Menu | `OathmereUiFlow.cs` |
| 13 | Login, guest path only (name entry, connecting, failed, reconnect) | `OathmereUiFlow.cs`, name box at `OathmereClient.cs:705` |
| 14 | Shop, if "Supplies" turns out to be the shop (confirm in 3.0) | `OathmereInventory.cs` |

Each screen also gets a 1440p at 125% check through the existing reference-canvas scaling.

## Phase 4: Wrap-up

1. Replace the baseline screenshots with the final ones and do a full review against the canvas, screen by screen.
2. Write a qualification record in `docs/qualification/`.
3. Update `docs/engine-workflow.md`, whose pin reference is stale.

## Out of scope (each needs its own design and server plan)

The backlog with details and a suggested order is in `docs/ui/2026-12-02-ember-forge-later.md`.

- Mail.
- Trading post.
- Guild.
- Friends.
- Achievements.
- Emotes.
- Accounts, the login account tab and character select.
- Bank.
- Player-to-player trade.
- Death and respawn screen.
- Loading screen.
- Settings.
- The Runestone, Wildwood and Parchment themes.

## Review focus

- The Vulkan and WebGPU shading stay a single source.
- Command struct size and layout match across C++, Slang and the web struct.
- Glow quads inflate without breaking clip or hit rectangles.
- Circular clipping works for the minimap disc and nested content.
- Pointer hit rectangles keep matching what's drawn, including rotated and inflated elements.
- No screen shows data the game doesn't have.
