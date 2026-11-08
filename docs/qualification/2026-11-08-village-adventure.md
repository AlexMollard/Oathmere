# Village adventure qualification

This pass implements **A Light in the Mire**, an original persistent starter
adventure for Oathmere. See [the play guide](../gameplay/a-light-in-the-mire.md)
and [design](../superpowers/specs/2026-11-08-village-adventure-design.md).

## Delivered systems

The existing five-log repair quest leads into copper smelting and sword forging,
food preparation, a gated Mire Warden fight, a one-time return reward and repeatable
supply deliveries. The journal follows each stage. Crafting/trading/eating/rewards
remain server-owned and transactional, with delayed one-shot work, cancellation,
bounded progression and additive version-1 save migration. One queued food intent
can heal at the next shared cooldown boundary without cancelling combat.

Original new furnace, anvil, bakery, noticeboard and Mire Warden models accompany
an improved Meadow Slime and three new RGBA item icons. General art regeneration
also regenerates these models, preserving the improved creature rather than
overwriting it with the old geometry. All dynamic Web prefab/icon roots are
declared explicitly. No additional engine changes were needed for this pass.

## Source verification

- `tools/build.py test` passed against `out/server-adventure`: all five CTest
  suites, client checks, 369 animation adapter assertions, actual-source inventory
  dispatch checks and 22 deterministic art/world tests.
- New server tests cover the arc, full/missing/overflow ingredient rollback,
  duplicate sequences/rewards, work cancellation and completion rechecks, one
  queued food intent, death, equipment gates, final-hit credit, respawn and save
  continuity. The unit arc seeds resources to isolate rule behavior; runtime
  qualification earns resources through real input instead.
- Two complete normal art generation passes produced identical bytes: 12 static
  models, 13 prefabs, 89 material primitives and 99,921 triangles.
- Fresh static review found and resolved the combat-food timing issue and one
  direction typo. Final reviewed production additions have no remaining important
  findings. Reviewer runtime claims are explicitly separate from root evidence.

## Runtime evidence

Reports and screenshots below live under ignored `logs/oathmere/adventure/`.

**Native Vulkan fresh adventure: passed.** `native/native-gameplay.json` records a
fresh profile earning its five logs, repairing the village, gathering and crafting
the sword, eating during Warden combat, defeating it, claiming the return reward,
rejecting a duplicate reward, completing a supply contract and reconnecting. The
final profile had adventure stage 4, one contract, 48 coins and 560 XP. No progress
or ingredients were injected into this runtime journey.

The unchanged native camera/menu/inventory/gathering/combat regression route
completed its first 14 checks in the preceding attempts. Those attempts then
failed a synthetic click at food preparation and remain marked failed in their
retained reports. Actual-source dispatch tests and settled live probes confirmed
the client Eat paths. The final native input helper waits for gameplay to sample
both release and press states; holding down alone did not resolve the missed
release. A separate fresh-adventure mode avoids repeatedly running the unchanged
regression route while preserving it for normal qualification.

**Hardware WebGPU fresh adventure: passed.** `browser/browser-gameplay.json` records
the complete earned-resource adventure, one-time reward, contract and reload with
stage 4, one contract, 48 coins and 550 XP preserved. Chrome 157 used the hardware
AMD RDNA 4 adapter, received 6,364 snapshots and reported zero page/console errors.
The native character was present in the same dedicated world.

The preceding full browser regression route verified equipment/drop/pickup,
context-menu suppression/lifetime, camera arrows/drag/wheel/Home, nickname capture,
four building views, changing chop/mine frames, quest/combat, blocked-water session
continuity, another browser joining/leaving and credential-preserving reload.
Its retained overall reports are failed because later adventure automation hit a
partly harvested shared vein, an overlapping object projection or a target behind
the journal. The helpers now choose a fresh vein, use real Walk here menus for
overlapping projections, approach interactions within two metres and sample both
mouse states across gameplay frames. Fresh-adventure mode retains the unchanged
standard regression route as a separate option. Failed attempts remain evidence,
not passing release reports.

**Actual server restart: passed.** `server-restart-persistence.json` records a
graceful owned-host stop/start with the same private save and a real native
Reconnect click. Identity, stage, contract count, coins, XP, HP, inventory and
equipment matched exactly afterward.

**Delivered Windows lifecycle: passed.** `native-package-lifecycle.json` records
three fresh-state launches using the bundled .NET runtime and Vulkan validation,
verified owned-window closes, exit 0 and complete shutdown. No error, VUID or
allocation failure appeared; the 214-file bundle remained unchanged.

**Live profile handoff: passed.** `profile-safe-handoff.json` verifies all 120
existing profiles and two ground stacks survived, with no position relocations.
Old progression fields remained intact and the additive adventure defaults matched
the legacy quest flag. Candidate QA saves were never installed into the live world.
The latest pre-upgrade private save and old exports remain in
`.temp/adventure-live-backup`; private data stays outside the Web root.

**Source identity: passed.** `source-freeze.json` hashes 77 canonical game files
and 110 game/server/tool/test sources. All game files match the qualified candidate.
The art pipeline preserves unused legacy unskinned reference avatars rather than
silently restyling them during village generation. The actual actors still use the
qualified animated prefabs. Native model views were also inspected, including the
workshop and the Warden from an unobstructed camera orbit; console errors were zero.

The live world remains at `http://127.0.0.1:18991/`, gateway 8789 and native UDP
27056 with the original browser storage and resume keys. Qualification browser,
Editor and candidate-host processes were closed; the delivered host remains running.

## Packages and scope

Windows publication: `8df50e6f-7801-48a9-97e3-03a84ce606e6`.
Web publication: `3af5a0de-7773-40b7-b616-953e25775f26`.
Both publication jobs passed package verification; Web also passed its managed
import/shared-memory and 335-source closure audits and relocated zip/iframe checks.

These are uncommitted working changes over published Oathmere `da838342` and the
existing qualified AetherCore working tree over submodule HEAD `246c23f2`. No
commit, push or pin update was authorized for this pass. Prior unrelated engine
TestingProject edits remain untouched. CI stays manual-only.

Runtime qualification is on the installed Windows machine and hardware browser
adapter. It is a playable prototype loop, not an MMO capacity measurement or a new
Linux qualification. Engine-wide rendering parity is outside this evidence.
