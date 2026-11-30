# Initial harvest windup — authoritative server checks

The first gather reward now follows a real work interval. A one-charge node remains available throughout that interval and grants its complete yield, XP and depletion only at the deadline. This addresses the actual reviewed Web run where a node with one charge immediately yielded its last log and became idle before a Chop work window could be captured. The earlier failed receipt remains preserved.

This report covers deterministic server and real ENet verification plus the authorized private QA backend update. Matching native/Web gameplay and image acceptance remain separate root-owned qualification steps.

## Timing contract

At the first valid in-reach tick `T`, gathering uses the existing fields:

```
nextAction = max(existing nextAction, T + current gathering-perk interval)
gatherStartedAt = T
gatherInterval = nextAction - T
```

This overlaps an existing combat or food cooldown instead of adding another full interval after it. The action snapshot exposes the actual interval, including any longer existing recovery. An accepted command remains queued/approaching until its timer exists; every active snapshot then keeps the same `tick - progressTicks` identity through the initial cycle.

Accepted same-target clicks update their sequence without replacing the action, path or timer. Movement, Stop, another target and disconnect cancel the pending gather; reconnect starts a fresh interval and retains the existing profile cooldown. No cancelled cycle grants late loot. Approach time does not accrue work.

Existing tool, availability and full-yield capacity checks apply before starting work and again at completion. A double yield needs room for both items; no partial yield, early XP or early resource depletion is allowed. Following rewards retain the existing perk intervals, yields, XP caps and one-charge consumption rules. No wire field, persisted state, item economy, client source or published package changed.

## Verification

The new regression first failed against the old server: `initial harvest tick starts work without loot XP or depletion`.

All seven final CTest suites passed in **34.01s**, including authority, inventory, ownership locks, social transport and actual recipe/harvest transport. Tests cover:

- Command snapshot, first active snapshot, stable progress identity and the exact first deadline on a one-charge node.
- Same-target repeated clicks; approach; Stop, movement, retarget and disconnect; reconnect without replay.
- A pending 32-tick melee recovery overlapping a 31-tick initial gather interval, with no cancelled player strike replay.
- Food cooldown overlap without a second cooldown or extra heal.
- All existing gathering skill tiers, atomic double yield, 26-slot admission and a full 28-slot rejection.
- Unchanged inventory-hole placement, XP saturation and pickup-race assertions. Older instant-first-reward fixtures now wait the explicit windup or preserved cooldown; their correctness predicates remain intact.

The real two-client ENet test used a fresh geometry-only arena and ordinary gathering, without granting fixture inventory. Its one-charge tree reported:

| Observation | Actual value |
|---|---:|
| Active cycle start | Tick 4 |
| Initial interval | 20 ticks |
| First reward/depletion | Tick 24 |
| Settled active work before reward | Observed at progress ≥8 |
| Charge before/after deadline | 1 → 0 |
| Receiving snapshots | 320 |

Every observed active snapshot retained the same start and had no log, Woodcutting XP or depletion. The test then earned two ore and smelted one bar, retaining exact private command-result correlation, one-shot crafting and 60 total XP (10 Woodcutting, 30 Mining, 20 Smithing).

## Bound artifacts and private QA update

The new renderer-free MSVC Release server is `out/server-harvest-windup/Release/OathmereServer.exe`, SHA-256:

```
4b28442aa684a26cbb58cf18cd004cbd4b4d6425fbddd693e16817b5f9280317
```

Backend source hashes, seven-suite output and the actual ENet timing receipt are sealed in `logs/station-recipe-harvest-windup-backend-binding-20261201.json`, SHA-256 `1284f590e9971fad46a4bc6211ef0616e978ec0b11d7d0298beae5630c6be47e`. The preceding `306d777b…8d140ac` server remains unchanged.

On explicit root authorization, only owned QA27063 was gracefully reloaded to the new binary. PID and OS birth identities were checked for the previous supervisor/world/gateway before using the secure owned stop API. The reviewed world `bf2fa5d9…485cadf5` and reviewed Web root remain unchanged. All four legitimate profiles1000–1003, including the failed run's earned 10XP and one log, were identical before stop, after the graceful save and after restart. The entire graceful and restarted save files were byte-identical, preserving resources, nodes, timers and profiles without reset or restoration.

Lifecycle receipt: `.temp/station-recipe-qa-27063/harvest-windup-host-identity.json`. Private raw audits remain outside served roots. Existing failed attempts, older candidates, published packages and earlier qualification-tool archives remain preserved. The latest 70 qualification-tool source files have a new versioned archive under the reviewed candidate; these are historical evidence copies, not a standalone tool distribution.
