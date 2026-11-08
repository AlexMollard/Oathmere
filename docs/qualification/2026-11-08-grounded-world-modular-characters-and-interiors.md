# Grounded world, modular characters and continuous interiors

Qualification of the shared C# game on Windows Vulkan and hardware WebGPU.
This supersedes earlier character/world screenshots; those reports remain
historical evidence for their own source revisions.

## Delivered behavior

The original three building plots are hollow, furnished rooms in the same world.
Doorways are 1.4m wide and 2.1m high, with .24m walls. Roofs and gables hide on
entry and return on exit. The inn contains Mara, seating, a hearth and the bakery
counter; the forge contains the original furnace and anvil stations. Furniture
collision matches generated geometry. Half-metre navigation preserves the actor's
.22m clearance and saved coordinates. Floors clear the terrain at .04m; rendered
feet use the same height while server/save positions remain unchanged.

The adult modular rig has 65 joints, independent clothing/armor parts and ten
retargeted clips. Four Ranger pieces equip separately from the weapon. Six bounded
appearance fields persist on the server. Elowen sells armor for earned coins;
refused purchases are atomic. Nearby players see appearance and equipment while
inventory and progression stay private. The existing storage identity is retained.

The metric audit covers the complete physical prop catalog, including resources,
stations, furniture, lamps, wall rubble, barrels, crates, vegetation and monsters.
Textures and original character sources are licensed and pinned for offline
reproduction. See [world metrics](../world-scale.md),
[character sources](../curated-modular-characters.md),
[rules](../gameplay/armor-and-appearance.md) and
[interiors](../gameplay/continuous-interiors.md).

## Engine and package evidence

Engine master/submodule: `a9ee1423` (includes `648e7c23` same-frame skeletal
updates and `028d83d7` browser material overrides).

- Full Debug gauntlet: 1,736 tests; Editor and GameRuntime Vulkan validation smokes;
  zero validation findings and graceful exit codes 0.
- Browser tooling: 13 tests, including explicit verification gateway routing.
- Native publish: `a92ce2da-199d-4eb5-8a45-fa4f87021858`.
- Web publish: `467370a5-6f2d-4630-a47f-8640c3e1eb61`; preflight, compilation/import
  audit, relocated package and iframe checks pass.
- The verifier routes only its served deployment configuration to the isolated QA
  gateway. Original manifest hashes are checked first; artifact files are unchanged.
- Source freeze matches 208 game files and 422 total source/art/provenance files.
- Shared source suites: five CTest suites, 70 Python tests, pure protocol/UI tests,
  actual inventory/wardrobe/HUD/recovery dispatch tests, 457 animation assertions,
  and 448,571 actual-manifest avatar adapter assertions pass.

## Runtime evidence

Machine-local evidence is under `logs/oathmere/grounded-modular/` (ignored).

| Check | Recorded result |
| --- | --- |
| Native modular gear/appearance | 10 steps: four purchases using 38 earned coins, four equips, preview Cancel with no intent, six-field Apply/ack, hood drag to an empty bag slot |
| Native continuous rooms/reconnect | Nine steps: all roofs hide/restore; inside-cottage disconnect/reconnect retains position, appearance, armor, inventory and coins |
| WebGPU functional journey | 73 steps: rooms, Mara talk, appearance, four purchases/equips, drag, native/player visibility/privacy, reconnect and reload |
| Final Web artifact | 63 capture steps; served manifest, game package and actual assembly hashes match the canonical published package; all three floors visibly clean |
| Native fresh adventure | 12 recorded steps through repair, gathering, indoor smelting/forging/bread, combat food, Warden, story reward, repeat contract and reconnect; actual Chop/Mine/Work/Hammer clocks and pose pairs |
| Web fresh adventure | 226 steps on the final artifact; same full loop and reload/resume; final 550 XP, 48 coins, 17 HP, one repeat contract |
| Shipped native lifecycle | Three separate owned hidden launches, startup ready, clean GPU shutdown, exit 0 and no error lines; package hashes unchanged |
| Browser errors | Zero page/console errors in the functional and final-artifact runs; AMD RDNA-4 nonfallback adapter |

The final Web manifest SHA256 is
`1fb29084d3fe0c918079cac59e15a128db716c645b89a6d20148f27dc684bfc9`;
game.pak SHA256 is
`5a1c6ffcc737d03d08b256e61a55356445aaba77858f2046f502aed5ec556b97`.

## Defects found and corrected

Runtime inspection caught componentless roofs: implicit meshes drew, but SDK
visibility toggles require explicit renderer components. House prefab generation
now emits them, with a regression test. Full canvas captures then exposed floor
coplanarity with grass/path layers; separated floors and matching visual feet fix
it. Wardrobe HUD creation now follows map creation so the dialog draws above it.

Web linking exposed missing entity material tint/texture exports. The engine now
resolves real browser textures through its color-managed registry and preserves
other material channels. A failed export verification retained the old destination
transactionally; subsequent checks used verified new artifacts, then completed the
publisher with explicit isolated gateway deployment routing.

## Scope

This is a local self-hosted vertical slice. The server accepts at most 128
connections and selects self plus the nearest 63 visible peers deterministically.
The worst-density packet test, including full armor and 256 drops, is 47,027 bytes,
within the unchanged 64KiB transport contract. This is a correctness/bounds check,
not an Internet, MMO or populated-rendering capacity benchmark. No public cloud
hosting or Linux requalification is claimed by this Windows/Web pass.

## End-of-session boundary

The user requested an immediate end to testing/development and publication of
the source changes. Both fresh adventures and three owned native package lifecycle
checks completed. Three joint server restart cycles also completed with automatic
native/browser recovery, unchanged appearance/equipment/profile and no intent replay.
The longer frozen-page/manual-disconnect run was stopped at the user's request.

Independent review found no blocking issues. Its minor conversation-facing finding
was corrected: local talk faces the selected resident, and remote talk faces the
nearest talkable character. That final cosmetic correction was not rebuilt or
requalified after the stop request. Package IDs, artifact hashes and the source
freeze above describe the preceding qualified candidate.

Final pacing measurements and installation of this pass into the live self-hosted
world were not performed. The existing live host remains unchanged. This report
does not claim those outstanding gates passed.
