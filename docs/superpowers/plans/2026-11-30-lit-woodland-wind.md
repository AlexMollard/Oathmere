# Lit woodland wind

Normal graphics change under Alex's direction to choose defaults and keep
improving the world. Reuse the existing engine wind field; introduce no new
material flag, settings layer or game-specific shader.

## Verified gap

`SharedFoliageWindOffset` already admits ordinary lit foliage while excluding sky
and independently animated actors. AssetPacker's material predicate still
requires `baked_lighting`, and the curated tree importer does not mark its canopy
materials for the baker. Consequently these trees have no useful baked UV2 wind
weights despite correct scene foliage lighting.

## Work and ownership

- Engine worker: map baking across separate trunk/canopy meshes, adapt foliage
  admission to the existing shader contract, and verify real baked weights with
  focused native tests. Preserve legacy prelit assets and all unrelated materials.
- Import worker: mark only runtime canopy materials as foliage. Preserve original
  source bytes, bark, textures, AO and existing extras. Keep baked lighting off.
- Root: review both paths, regenerate runtime imports, build/bake with the changed
  AssetPacker, independently inspect production weights, and rebuild both target
  asset packages. Preserve all resource identities and existing art tests.

## Acceptance

| Scenario | Pass condition |
| --- | --- |
| Lit foliage beside bark/ground | Free tips have nonzero weights; real contacts remain anchored |
| Bark, sky, object-lit actor or character | No unintended wind weights or displacement |
| Material explicitly disables foliage | It remains static; string presence cannot enable a false flag |
| New tree near/mid/far | Each retains its anchored shape, primary UVs, AO, materials and valid weights |
| Look strength zero | Shared wind displacement is zero |
| Vulkan and WebGPU | Forward/depth/shadow use the same existing displacement function |
| Source and package closure | Focused tests, real bakes and both target packages pass |

Final visual acceptance requires joined gameplay views. Desktop input remains
stopped; source math, binary inspection and offline asset previews do not replace
that gate. No host, player-save or Git mutation is part of this continuation.
