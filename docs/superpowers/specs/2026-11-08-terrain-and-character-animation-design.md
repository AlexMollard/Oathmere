# Blended terrain and animated travellers

The user requests blended tiles and proper animations, with Mixamo investigated.
Prior authorization to choose defaults and build directly applies. The qualified
base is published Oathmere master b40ad53 and AetherCore master fd4e9071.

## Terrain

Remove the one-cell checkerboard of separate grass tints. Keep the original grass,
earth and stone textures, world-scale continuous UVs, village layout and navigation
contract. Make grass variation continuous and soften grass/earth/path transitions
with a visible transition band rather than abrupt square material edges. Use the
existing portable standard mesh vertex-color/alpha-blend capabilities if suitable;
do not introduce arbitrary unsupported shaders or bake random tile images.
Feathered overlay edges must avoid z-fighting, holes and shadow fringes. Keep opaque
terrain under the transition and preserve water/building/resource coordinates.

## Characters and motion

Use genuine skeletal skinning and named clips, with crossfades, stable feet and
facing. One C# animation state controller serves local and remote travellers plus
the guide. Idle, Walk, Chop, Mine, Attack and Hit are the required playable states;
a Death clip may be provided for future use, but do not claim a death event that
the current instant-respawn protocol does not expose. Slime can use a deliberately
simple organic squash/recoil animation, separate from humanoid skeletal clips.

An existing engine asset at projects/HumanDemo/assets/models/Human/Human.gltf has
a Mixamo skeleton and source clips mixamo.com (used as idle) and Walk, with two
buffers. Reuse those source rig/clip data where appropriate. Prefer an original
low-poly clothed traveller/guide skinned to that skeleton, preserving the village's
style, over displaying the stock robot geometry. Original action clips must be
labelled as original authored skeletal clips, not advertised as Mixamo downloads.
Retain source/provenance and the Adobe links. Do not fetch unverified mirror assets
or require account credentials to continue. New authenticated Mixamo downloads can
replace clips through a documented compatible workflow later.

Movement remains authoritative on the dedicated server; clips are in-place and
cannot move the server player, grant damage or accelerate gathering. Derive visuals
from received action, actual displayed movement, resource proximity/kind and HP.
Use existing snapshot fields without weakening private inventory/equipment. Do not
restart clips every frame. Smooth facing should follow travel/interaction direction;
local tools can be displayed according to actual equipment, remote gathering tool
can follow the visible activity. No server save/protocol migration is necessary.

## Asset/client interface

- New prefabs: TravellerAnimated and GuideAnimated, under assets/prefabs.
- New generated assets: assets/models/characters/, owned by a separate character
  generator; the existing village generator must not overwrite them.
- Required clip names: Idle, Walk, Chop, Mine, Attack, Hit. Death optional.
- Source units may be centimetres; the visual prefab must render a human about
  1.7–1.9 metres tall at normal game scale. Root/child scene transforms stay valid.
- Every generated glTF material name includes its model name. Preserve child mesh
  indices, skins, inverse bind matrices, finite normalized weights and complete
  animation references. New mesh/animation feature dependencies must be published.
- C# uses public Animation.Find/CrossFade/GetTime APIs and shared SDK only.

## Constraints and verification

Work on the user-requested master branch in the dedicated clean Oathmere checkout;
the existing hosted export remains untouched until replacement verification.
Root coordinates publication and live processes. No worker modifies git, engine,
shared builds, private saves, host processes or memory. CI remains manual-only.

Tests must cover continuous terrain boundaries/alpha coverage, deterministic asset
generation, skin bind-pose/weight validity, nonconstant skeletal channels, root lock,
clip transitions (idle/walk/action/hit and missing clips), repeated snapshots and
actor removal. Actual native Vulkan and hardware WebGPU captures must prove the
blend and changing skeletal poses, along with the ordinary gameplay/menu/camera
checks. Preserve current host data and port18991/storage identity. Publish final
reviewed changes to master after qualification within the current authorization.

Sources: Adobe Mixamo FAQ https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html
and animation workflow https://helpx.adobe.com/creative-cloud/help/animate-characters-mixamo.html.
Adobe confirms royalty-free game use and bipedal rigging; this task's existing
rig/clip reuse does not claim new Adobe downloads.
