# Workshop visibility and reliable navigation

## Intent and evidence

The approved HUD is now qualified in Vulkan and WebGPU, but a settled smelting
capture shows the near workshop wall hiding most of furnace601. A roof-only
cutaway exposes the room without exposing the work. Its existing hearth also
faces away from the worker. Improve the authored interior at the normal orbit,
preserving the recognizable building and authoritative world.

The same source audit found two concrete flow defects: the Journal's slime
destination cannot resolve its map pin, and Party0/4 immediately closes the empty
panel opened by its own button. Both should behave as their visible controls
promise. This pass does not change crafting recipes, progression or networking.

## Workshop behavior

- Split only workshop303's authored upper shell into four directional groups
  above0.75m. Associated window, door, lamp and timber details follow their wall.
- Keep floor, lower walls, furnishings and station identities intact. The
  exterior union of all pieces must reproduce the original shell.
- Outside the workshop, render every wall group. Inside, hide the upper groups
  on the camera-facing sides using the current camera. Rotating restores the
  former near walls and hides the new near walls; leaving restores the exterior.
- Reuse existing roof discovery, visibility and teardown primitives. No new
  engine rendering API or collision state is required.
- Orient the hearth toward its actual western work area within the existing
  reserved footprint. Keep its ore tray and semantic station identity.
- Hidden upper-wall geometry must not leave an invisible selection barrier over
  the visible station. Retained lower walls still support their house Examine.
- Preserve navigation/collision, floor heights, scenery IDs and other houses.

## Navigation and social behavior

- A slime Journal objective resolves exactly one map destination tied to the
  actual slime identity, including the current authored landmark that lacks a
  target. Honor an explicit authored target without adding a duplicate.
- Showing that objective opens the Atlas and selects its destination. It does
  not send an attack, move or crafting command.
- Party0/4 opens an empty state explaining how to invite a nearby traveller.
  Its second click or Escape closes it. Existing party members, invites,
  expiry, privacy and modal/danger dismissal remain intact.
- Empty-state copy fits the real measured normal and compact panel bounds.

## Acceptance

1. Generator tests compare the full exterior geometry union, lower-wall retention,
   hearth footprint and actual default-camera visibility rays. Unrelated world
   and navigation data remain unchanged.
2. Production dispatch regressions execute camera-dependent cutaway/restoration,
   actual station picking and lower-wall Examine, plus the Journal and Party
   paths above. Preserve real UI activation/focus ownership.
3. Matching builds from a new frozen source snapshot pass native Vulkan and
   hardware WebGPU checks. Ordinary controls gather supplies, enter the workshop,
   smelt, orbit to the opposite side and leave; screenshots show the settled
   action, station and restored exterior. Package/source identities are recorded.
4. Preserve the1428 package, its private world on18998, other running worlds and
   all existing profiles. Use a new owned QA world and verify process identity.

Alex authorized direct implementation with sensible defaults and screenshots.
No Git mutation, main-world restoration or public deployment is part of this pass.
The broader goal of RS3-comparable presentation and gameplay remains active.
