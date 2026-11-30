# Recovery and Warden sightline

The previous source freeze is immutable at
`.temp/combat-presentation-candidate-20261130-1305`. Its component receipt is
`logs/combat-mechanics-qualified-20261130/summary.json`. Melee mechanics, native
sword/punch selection, compact fight visibility, camera density and the full
Warden quest passed. Two rendered results prevent complete visual acceptance:
the Warden blends into masonry, and an instant respawn displays the previous
delayed HP frame briefly at the new position.

## Changes and ownership

- [x] Client worker: use the snapshot carrying a new player recovery as a monotonic
  actor-local presentation floor. Align sampled HP, action, animation and recovery
  cue; reset position history at the exact life boundary, including short warps.
  Suppress that victim's old pending/active badges. Preserve ordinary delayed
  damage, first-interest suppression, global timing and enemy corpse timing.
- [x] World worker: relocate boundary wall 5035 from Z-25 to Z-31, preserving the old
  level footing with the existing foundation primitive. Preserve scenery IDs,
  actor positions and unrelated outputs. Regenerate in scratch, compare, then
  promote only the justified Village/world outputs. The verified issue is gray
  backdrop silhouette merging; foreground depth occlusion was not established.
- [x] Coordinator: stage a new source-bound candidate and fresh owned QA world;
  preserve old hosts, packages and all player data. Publish matching native/Web
  builds, qualify through ordinary controls and inspect actual captures.

## Acceptance

| Scenario | Required result |
| --- | --- |
| Recovery event predates its received snapshot | Floor uses received snapshot tick and immediately shows recovered state |
| Global clock catches up | Actor time never rewinds; one reset and one cue |
| Old victim hit or badge crosses recovery | No stale hit appears at spawn; other victims and later legitimate hits remain |
| First interest contains historical recovery | No historical cue, floor or hit replay |
| Short respawn warp | Position history resets at life boundary without changing ordinary movement |
| Ordinary damage/enemy defeat | Existing three-tick alignment and corpse hold remain unchanged |
| Warden arena | Articulated body/action and defeat read against clear background; ID5035 retained |
| Arena terrain/navigation | Prior fighting footing and actor positions retained; relocated wall avoids dodge area |
| Fresh native/Web gameplay | Sword, punch, delayed damage, recovery, camera and compact HUD pass with screenshots |
| Full Warden arc | Ordinary supplies, warning, dodge, opening, reward, contract and reconnect pass |

Use focused source regressions and actual SDK builds, then real Vulkan/WebGPU
qualification. The tiny browser route must test Menu/Stop camera blocking with
compiled Party/Menu/Stop obstacles and an independent ground-picking oracle.
Keep failures, exact input/package identities and image reviews. No Git mutation
or main-world restoration is authorized. The earlier smelting pickaxe image was
an unsettled transition: eight-tick stationary, same-cycle work evidence now shows
empty hands. Partial wall occlusion of the furnace remains a separate scene-pass
follow-up; it is not a missing workstation or an incorrect settled Work tool.

## Completed bounded qualification

- [x] Actor-local received-snapshot recovery floor, life-boundary history/animation
  reset and victim-targeted stale badge suppression have focused regressions.
- [x] Wall 5035 relocation preserves IDs, actor positions and serialized terrain;
  deterministic scratch promotion includes only justified masonry/world/grass-mask outputs.
- [x] Full standard local entrypoint passes: 6 CTest, 158 world/asset, 6 dispatch
  tests and all shared client/adapter/UI suites.
- [x] Final native/Web packages pass from 751 frozen inputs; native UI/recovery,
  sword and safe Warden body views pass. Hardware WebGPU DPR1/DPR2 both pass all
  eleven melee/recovery checks and the ordinary rematch.
- [x] WebGPU ordinary Warden arc proves two food uses, dodge, opening, exact
  15-coin/100-XP/100-Combat-XP reward, contract and reload; late windup-body and
  settled full-HUD work evidence are retained.
- [x] Direct-host 416x234 Menu/Stop camera guards and independent picking pass;
  all 49 hosted files pass byte closure with the documented QA transforms.
- [x] Aggregate receipt, accepted image hashes, gallery and failed attempts are
  preserved in [the qualification record](../../qualification/2026-11-30-combat-readability.md).

`logs/recovery-arena-qualified-20261130/summary.json` records the accepted bounded
scope. The original 1305 component remains immutable. Furnace wall cutaways,
unsupported 384x216/320x180 compositions and full RS3-quality presentation remain
outside this completed vertical slice. No main-world deployment or Git change.
