# Workshop native capture review

The four existing native captures from the immutable 759-input workshop stage
were reviewed read-only. The workshop work area is readable from both recorded
camera directions. This is a bounded visual review, not overall native/Web
qualification acceptance: the functional route still failed its final wall
selection point by selecting the nearer anvil, and the later compact Party
layout belongs to a new candidate.

## Observations

- `native-workshop-interior-default.png`: the full floor and low near wall
  remain visible. The chimney, masonry hearth, ore tray and adjacent anvil read
  as separate objects. The former tall near wall no longer hides the lower
  furnace/working area. Upper far walls and room furnishings remain present.
- `native-workshop-settled-smelt.png`: the active SMELTING card and furnace
  hover label accompany a visible worker at the hearth. The working arms/hands
  clear the near wall and are not covered by the chat or inventory panels.
  The hearth faces the working aisle, with the warm opening visible beside
  the masonry. This full-game-distance frame does not qualify detailed finger
  contact or facial presentation.
- `native-workshop-interior-opposite.png`: the previously hidden sides are
  restored, including the doorway wall; the new near sides are cut away. The
  floor, furnishings and low boundary continue to define the room. The hearth
  front and glow remain visible and distinguishable from the restored shell.
  No confirmed new material/geometry defect warrants another product change
  from these three pictures.

All three images include the surrounding Editor. Their actual game viewport is
the central panel; this review does not confuse Editor chrome with game HUD.

## Registered final-color texture

`native-workshop-game-target.png` is a 2560×1421 **game-only capture with the full
game HUD**, including title/objective, vitals/run, minimap, chat and inventory.
It contains no Editor chrome. The registered `PostProcess.FinalColor` texture is
therefore suitable for clean native gallery captures.

The saved moment has an open **VILLAGE ANVIL** context menu over the room center,
covering the hearth and part of the actor. Keep it as selection evidence rather
than the workshop hero image. A later clean settled-smelt/opposite-orbit frame
from the same registered target would show the workshop better.

This classification is also consistent with the actual render source:
`RenderingSubsystem.cpp` registers the game UI renderer against
`m_postProcessStack.GetFinalColor()` before `$SceneViewportReady`, and
`ViewportPanel.cpp` displays that texture inside the Editor viewport.

The large original PNG exceeded the image transport limit. Its pixels were
viewed through lossless in-memory PNG recompression after asserting decoded RGBA
bytes exactly equal the original. No crop, resize, pixel change, image-file
write, GPU action or app launch occurred.

## Evidence scope

Original images are retained under
`logs/workshop-flow-native-screen-rerun/`. The source stage is
`.temp/workshop-flow-candidate-20261201/game`, whose original frozen snapshot
SHA256 is `f437fdb55b8a3d26d54e5b17e968734e1cd980a4e968a568a853d7297fbef9d6`.
The full renderer/ordinary-input acceptance and any new compact Party candidate
remain separate from this review.

| Original image | SHA256 |
| --- | --- |
| native-workshop-interior-default.png | `c84b470504029d1d17344f2498c9e93d28bd7334377d408c92ba21357d346c0c` |
| native-workshop-settled-smelt.png | `bb1e4baae1b4b7a0df3ba6fb3d9d66b5b3a64dfc8b915cc19068e91338aea0d1` |
| native-workshop-interior-opposite.png | `3d319867c8c813781ee8f2b8487cc2d028982303ec4c73eac54ba83c901291da` |
| native-workshop-game-target.png | `ddb37801c06d15762883ee5dc1932779a1beb9d72b630cebda1d77579c00362b` |
