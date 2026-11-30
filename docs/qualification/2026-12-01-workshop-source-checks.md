# Workshop readability source checks

This is the earlier source-only receipt. See the
[current workshop/journey status](2026-12-01-workshop-and-journey.md) for later
package and actual renderer evidence; the original checks below are retained.

The workshop303 source correction is ready for a fresh candidate. Native Vulkan
and WebGPU screenshots have not yet qualified this change. Candidate1428 and its
completed recovery/arena receipt remain immutable.

## Authored change

Only workshop303 exports directional upper-wall groups, starting at 0.75m. Its
floor, lower walls and furniture stay visible. Associated upper windows, door,
lantern and timber move with their wall. Outside the house all groups render;
inside, the actual updated camera selects the near sides. A normalized facing
dead band of ±0.035 (about 2 degrees) avoids visibility alternation during tiny
edge-on orbit changes. Opposite orbit, exit, disconnect, reset and scene
rediscovery are exercised by extracted production methods.

Default 225-degree camera hides West and North; 45 degrees hides East and South.
Generated child names are `Cutaway_West_<material>` and corresponding East,
North/South names. Existing `Roof_*` and `Structure_*` names remain usable.
Visibility uses the existing MeshRenderer API; no engine feature was added.

The hearth core now faces west toward the central working aisle. Its full
reserved bounds remain X[-0.71,1.115], Z[-0.63,0.56], Y[0,1.6] relative to
station601 at (13,0,-4.5). The side ore tray stays fixed. The rotation fits the
existing reserved footprint rather than changing world collision or furniture.

Production station picking already prioritizes station candidates. Inside303,
context scenery picking now tests the actual remaining wall bands, including
the clear west doorway and visible lintel, instead of skipping the house
entirely. The lower wall retains Examine access. Other houses keep their
existing context behavior.

## Mechanical evidence

- RED: the focused test rejected the absent cutaway export contract and the
  original coal position/orientation. GREEN: full exterior wall-plane coverage
  remains, the floor remains, and every separated upper vertex starts at0.75m.
- The actual settled-smelt baseline camera ray to the original coal center
  intersects the full shell and clears the selected near-wall cutaway. This is
  geometric evidence, not a new rendered screenshot.
- 24 focused tests passed in 24.565s: workshop geometry/dispatch, house interiors,
  metric world and adventure art.
- The dispatch fixture compiles actual house discovery, occupancy, visibility,
  reset, `Pick`, `PickSceneryVolume` and wall-pick methods with recording SDK
  boundaries and actual projection/bounds mathematics. It exercises station601
  selection, lower-wall context selection, doorway clearance, axis stability,
  opposite orbit, exterior/disconnect/reset restoration and scene rediscovery.
- Full asset validation passes 45 models, 25 prefabs, 241 material primitives and
  463,719triangles, retaining water/bank/ID/reference validation.
- Production SDK build passes with 0 warnings and 0 errors using
  `-p:AetherCoreRoot=C:/Users/alexm/source/repos/AetherCore`. The default pinned
  submodule SDK attempt retains its known missing existing Ui APIs; the pin was
  not changed. Extracted dispatch tests use recording boundaries, not an SDK
  replacement claim.

Commands from the Oathmere root:

```powershell
rtk proxy python -m unittest tools.tests.test_workshop_cutaway tools.tests.test_workshop_dispatch tools.tests.test_house_interiors tools.tests.test_metric_world tools.tests.test_adventure_art
rtk proxy dotnet build game/scripts/AetherGame.csproj --configuration Release -p:AetherCoreRoot=C:/Users/alexm/source/repos/AetherCore -v minimal
rtk proxy python tools/generate_art.py --validate --report logs/workshop-asset-validation-20261201.json
```

## Bounded generation

The scratch procedure invoked `house_interiors.generate(scratch, world)` for all
authored houses and `generate_art.prefab('VillageFurnace', furnace())` for the
furnace, then repeated into a separate scratch directory. All 61 generated files
matched between runs. 48 were byte-identical to canonical. Exactly 13 changed files
were promoted after checking the allowlist and before hashes:

- `game/assets/models/WillowmereHouse303Structure.gltf` and `.bin`.
- `game/assets/models/WillowmereHouse303Cutaway_West.gltf` and `.bin`.
- `game/assets/models/WillowmereHouse303Cutaway_East.gltf` and `.bin`.
- `game/assets/models/WillowmereHouse303Cutaway_North.gltf` and `.bin`.
- `game/assets/models/WillowmereHouse303Cutaway_South.gltf` and `.bin`.
- `game/assets/prefabs/WillowmereHouse303.prefab.toml`.
- `game/assets/models/VillageFurnace.gltf` and `.bin`.

The furnace prefab, 303 roof, every other house and all unrelated runtime files
were unchanged by promotion. No actor/station/scenery IDs, positions, navigation
or collision records changed. World SHA256 remains
`04093472e7839ec5833a32efcdbd9e898e5e2e1894fae80c7a6398a4347b847b`;
Willowmere scene SHA256 remains
`b0cf66eb9a36e87799df28f56f2c85a0c17554c5987a5b259d82110fee0ef096`.
The exact before/after output and source hashes are retained in
`logs/workshop-regeneration-20261201.json`; deterministic scratch directories
are `.temp/workshop-regeneration-20261201/{first,second}`. The bounded local
invocations were `rtk proxy python .temp/regenerate_workshop.py` followed by
the same command with `--promote`.

Frozen generated SHA256 values (paths relative to `game/assets`):

| Path | SHA256 |
| --- | --- |
| models/VillageFurnace.bin | `83a7639a19a93d0472ff55c5d107fa4f43ce65b9eb99daa76802f01f6ca49484` |
| models/VillageFurnace.gltf | `a8063d2dba6143accf731a7885b1bddbc8b8b48e98aafb810703729506c65158` |
| models/WillowmereHouse303Cutaway_East.bin | `101ae23638bca83c00f2801866b30e5528b1b54aa42fef7dbe80be40c2377a22` |
| models/WillowmereHouse303Cutaway_East.gltf | `f82ed38b48b639d2dce65dc08d5601a7b7dcd3a20a38473cc641f5e1c72c5c88` |
| models/WillowmereHouse303Cutaway_North.bin | `f7fb7005b3d6ed2b0af933be85ba90cab8445dbb8086804c687be7f4e33a10b1` |
| models/WillowmereHouse303Cutaway_North.gltf | `6abfd7a963cc808cc071110a925b1496a1dc973bc6c523c86747b77962ce5507` |
| models/WillowmereHouse303Cutaway_South.bin | `2de5be2e0decb59316512bd189c7761a91102347bf090083de95e7a2c1a004f8` |
| models/WillowmereHouse303Cutaway_South.gltf | `156433cfc9546034f7caa3663eb99ad1dad55d5f0ee2b53aabdcabcea40336c9` |
| models/WillowmereHouse303Cutaway_West.bin | `8be8dc75a9b4ea7c4255137249ea96fd77f7efd2d5558872dd023d946d13054d` |
| models/WillowmereHouse303Cutaway_West.gltf | `30d2f7e54fc93a46fae97e0fa093603a1aa62b83ed1312a327823b9967be40d1` |
| models/WillowmereHouse303Structure.bin | `7746e0bf6bf55ef407ae64e1adc0284705643d3c8b5442d62314c894adef32a6` |
| models/WillowmereHouse303Structure.gltf | `21d889ff5501262dea5b170ce5af8e8e96ab0ffd815f4a58490c1c1fcc5087b5` |
| prefabs/WillowmereHouse303.prefab.toml | `3b25e137bd5b510aae9b47affb2d50762694727d8a76b6b6f95df992d8e9d5a5` |

## Source scope and remaining acceptance

Production edits: `tools/house_interiors.py`, `tools/generate_adventure_art.py`,
`game/scripts/OathmereHouses.cs`, one call in `OathmereClient.cs`, and the303-only
context branch in `OathmereInventory.cs`. Tests: `test_workshop_cutaway.py`,
`test_workshop_dispatch.py`, `fixtures/WorkshopCutawayHarness.cs`, the furnace
orientation assertion in `test_metric_world.py`, and registration in
`tools/build.py`. The shared inventory recording fixture uses a no-workshop
default in `client-tests/inventory-dispatch/WorkshopRecordingBoundary.cs`;
its owner reports the shared InventoryDispatch suite passing twice and the
complete extracted dispatch discovery passing all 8 tests. The actual workshop
helper is exercised separately by the workshop dispatch fixture above.

Fresh native and hardware WebGPU qualification must still inspect the full
hearth and working hands at225/42/18, opposite-orbit restoration, exterior
appearance and shadows, and ordinary station/lower-wall selection. Passing
source checks alone does not establish the final visual result or full
RS3-quality goal.
