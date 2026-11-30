# Weathered village composition

The target remains an original, social fantasy RPG comparable to RuneScape 3 in
visual quality, gameplay flow and cleanliness. This pass addresses visible limits
in the current scene: most woodland is built from a 50-triangle tree, foliage has
nearly uniform flat colour, the starter village is an 80-metre flat platform, and
its three main homes share the same box and gable silhouette.

Alex has asked us to choose sensible defaults and build directly. The following
are implementation choices, not a claim that the target quality is already met.

## Direction

Use weathered, irregular woodland and a settlement shaped by its work and water.
Keep the existing olive/umber/cool-stone palette and warm hearth lights. Avoid
another random scatter pass or using darker lighting to hide simple geometry.
Imported art must be licensed, cohesive and physically scaled. New trees need
actual branching and crown variation; compare the freely licensed Quaternius
Standard nature sources before replacing the existing family. Preserve the
authored drooping willows beside water.

Give the Copper Kettle, forge/store and cottage distinct roof/chimney/frontage
silhouettes. Their existing six-metre footprints, door gaps, furniture, work
stations, collision and resident routes remain usable. Everything above the
interior camera must participate in the existing removable roof hierarchy.

Replace the blanket central flattening with authored shallow rises and hollows,
keeping complete level building/door/work pads and readable waterside transitions.
One serialized triangle surface must continue to drive rendering, navigation
queries, grounded props, actors and grass. Baked village meshes currently assume
Y=0; adapt their real geometry rather than allowing props or paths to float.

## Acceptance

- Preserve existing resource/prop/building identities and tree gathering behavior.
  Every standing playable tree remains cuttable; all persistent new props need
  an interaction or Examine identity.
- Preserve bank willows, water planes, clear doorways, furniture/station approach
  routes, roof hiding and scenery grounding. Changes to authored terrain height
  are intentional; do not silently move unrelated world records.
- Validate any downloaded source against its creator's licence and record the
  archive/selected-file hashes. Retain unmodified selected originals outside the
  packable asset tree and ship the required notices.
- Keep canopy/trunk semantics, every LOD representation, depletion/regrowth and
  foreground canopy hiding synchronized. Derive bounds from actual geometry.
- Demonstrate distinct building silhouettes and meaningful relief in source
  geometry and isolated previews. Run deterministic generation and relevant
  terrain/interior/interaction/LOD tests, then actual desktop/Web asset bakes.
- Final visual acceptance still requires joined Vulkan/WebGPU views at the real
  orbit. Desktop input was stopped with Escape; no resumed desktop control is
  assumed, and offline previews do not count as a rendered-gameplay pass.

No new cloud hosting, account system, frame-pacing change or save restoration is
part of this art pass. The existing protected damaged live save stays untouched.
