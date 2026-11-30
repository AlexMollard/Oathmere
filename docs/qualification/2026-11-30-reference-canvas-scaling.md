# Reference canvas scaling qualification

The shared engine now applies its existing reference-resolution canvas mode.
Oathmere uses a 1280×720 reference with a minimum scale of one, preserving compact
layouts and increasing readable UI size on larger outputs. Resolved rectangles,
public hit probes, world projection and global input stay in physical pixels.
Authored layouts and custom HUD input calculations use logical canvas units.

This is local working-tree qualification. Engine master remains `c3ef7e78`, game
master/pin remains `da2ad97`; no new engine pin or release has been published.
The protected main world and its player saves are untouched.

## Actual native captures

![Vulkan at 1280×720](../images/oathmere-vulkan-ui-reference-720-20261130.jpg)

![Vulkan at 2560×1440, resized for documentation](../images/oathmere-vulkan-ui-reference-1440-20261130.jpg)

Both original PNGs, frame metadata and state reports are retained in the engine's
ignored `logs/reference-ui-native-{1280,2560}/` directories. These are actual
Vulkan renders from the bounded desktop runner, not edited illustrations.
Each run joined the isolated localhost 27059 world, opened Skills with an
internal test key event, completed 180 updates, and shut down cleanly. Runtime
logs contained no warnings or errors. No Windows mouse/keyboard input was sent.

State assertions passed for Skills being open, logical HUD width 1280, exact
physical dimensions and scales one/two. The capture copy differs from the frozen
candidate only by its isolated server-port property and cooked model outputs.
This qualifies source-runtime rendering, not the separately published executable
or real pointer interactions on native.

## Mechanical evidence

| Check | Evidence | Result |
| --- | --- | --- |
| Original ignored canvas scaling | Engine `logs/reference-canvas-red.log` | Failure reproduced before fix |
| Shared UI layout/draw/input/API | Engine `logs/reference-canvas-ui-green.log` | 147 cases / 1,443 assertions passed |
| Full native suite | Engine `logs/reference-canvas-full-engine-tests.log` | 1,787 cases / 255,172 assertions passed; 8 skipped |
| Managed SDK | Engine `logs/reference-canvas-sdk-green.log` | 219 passed; 4 existing rig-fixture skips |
| Game build | `logs/ui-reference-game-final.log` | Release, zero warnings/errors |
| Game pure logic and actual dispatch | `logs/ui-reference-client-final.log`, `logs/ui-reference-dispatch-final.log` | Passed |
| HUD skins | `logs/ui-reference-skins-final.log` | Passed |
| Actual C# geometry bridge and scale policy | `logs/hud-layout-reference-policy-check.log` | Passed |
| Actual fitted-map point across scales | `logs/hud-layout-map-point-green.log` | Passed within 0.001 physical pixel |

The frozen working-tree candidate is
`.temp/reference-ui-candidate-20261130-0837/game`; its source/payload hashes are in
the parent `source-snapshot.json`. Native publication
`0a37a7c3-9259-4f9b-8164-601749fba870` passed using the fresh Release publisher.

Independent review, matching hardware WebGPU captures and DPR 2 pointer checks
remain pending. The village composition, pond banks, broader game flow and art
still need additional passes; this is not acceptance of the overall quality goal.
