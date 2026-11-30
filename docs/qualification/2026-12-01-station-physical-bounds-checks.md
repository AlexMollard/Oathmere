# Station physical picking bounds correction

This source-only follow-up corrects a gap in the earlier 81-check picking receipt. That receipt did not test the asymmetric logical station overhang or the stale physical proxy tops. Existing candidate drafts and accepted workshop receipts remain historical and unchanged. No rendered acceptance is claimed here.

Independent decoding of every serialized float32 POSITION vertex gives:

| Model | Vertices | Local minimum | Local maximum |
| --- | ---: | --- | --- |
| VillageAnvil | 948 | (-0.8899999857, 0, -0.375) | (1.375, 1.2474999428, 0.375) |
| VillageFurnace | 2118 | (-0.7099999785, 0, -0.6299999952) | (1.1150000095, 1.6000000238, 0.5600000024) |

Physical proxies 7010 and 7011 already have the correct asymmetric XZ footprints. Their former heights, 1.5 and 2.2, exceeded the actual tops. The generator now derives heights 1.2475 and 1.6 from the existing mesh factories. Float32 serialization explains the differences below 1e-7 in the independent regression. Collision footprints, identities, geometry, actor positions and aliases are preserved.

When a distinct explicitly aliased physical proxy exists, the production resolver skips the same-ID logical station volume. This removes the otherwise selectable empty west overhang of the symmetric logical boxes. Without an explicit physical proxy, the logical fallback still works. Existing alias validation remains mandatory; names and proximity confer no identity.

The new production-resolver regression tests both stations with horizontal rays above their serialized tops, rays through empty west space, visible physical west edges, and fallback after proxy removal. Existing actual hover/context dispatch, both display densities, opaque obstruction, resource/depletion/canopy, malformed aliases and workshop wall tests remain in the suite. The new serialized mesh regression checks generated vertical endpoints and unchanged collision/identity/XZ metadata.

RED evidence: the production test failed on empty space above the model; the generator regression measured anvil height 1.5 against serialized top 1.2474999428. Before the coordinated world edit, fresh scenery-only generation retained every ID and differed from canonical scenery in exactly the two proxy pickHeight fields.

After the server worker applied exactly the two world height changes, all 13 focused Python tests passed (5.502 seconds), including 89 actual production resolver/dispatch checks. Fresh scenery-only generation equals canonical world scenery exactly. The actual SDK build passed with zero warnings/errors, and the shared InventoryDispatch suite passed. Runtime render qualification remains a separate gate.

Frozen source fingerprints (SHA-256):

| File | SHA-256 |
| --- | --- |
| game/scripts/OathmereWorldPicking.cs | 99a1552349a4f56dcf08fc8cc443408fe4fb0d53d38fa0873f3c1fd54d56351b |
| tools/interaction_bounds.py | 5b2452ffdc93e9a1a5ccb96b87a06c88636a1ef1a63613b955afafe728218454 |
| tools/tests/fixtures/WorldPickingHarness.cs | b4b98c57ee5a73dc98c2e7342344892291c30ff364e93f3dbf8481f9fc282865 |
| tools/tests/test_interaction_bounds.py | 360220cc37916b4c131f46e259a1cafaaa0a16526e0abad2c69997b4f89ee93c |
| game/assets/world/world.json (server-owned) | bf2fa5d9f9615ab89b7e2b656d9f24863c56fedf10a7b610ee977640485cadf5 |
