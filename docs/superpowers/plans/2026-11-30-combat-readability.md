# Combat readability implementation plan

**Goal:** Make normal combat readable and fluid on Vulkan and WebGPU: attacks
wind up, make one authoritative impact, recover, and show their actual results.

**Architecture:** The dedicated server owns transient melee cycles. The game
samples their public descriptors on the existing delayed movement timeline and
uses the existing authored-time animation API. Existing Warden slam geometry,
damage formulas, progression, belongings and cooperative reward pools remain.

**Tech stack:** Existing C++ dedicated server, shared C# game, AetherCore public
animation/UI APIs, licensed Quaternius/KayKit source animations and current
qualification tools. No new dependency or client-authoritative combat.

The user has explicitly chosen sensible defaults and direct building without
further questions. Git mutations, live save recovery and host replacement are
not authorized. This is a heavy server/client contract change and requires
focused independent review plus actual joined checks on both renderers.

## Design and evidence

At the start of this plan, ordinary player damage was immediate and repeated every 20 server ticks.
The authored sword clip is 1.533333 seconds long; its dominant contact is around
0.432655 seconds. Incoming HP changes interrupt it with a 0.4-second Hit state,
but the noncyclic Hit clip loops after 0.333333 seconds. Enemy deaths hide their
models immediately. Unarmed players use the sword motion without a sword.

- Player melee uses 32 ticks per cycle, impact at tick 9. Retain the actual damage
  formulas. Map animation windup to the source contact and recovery to clip end.
- Slime ordinary strikes use 20 ticks / impact 6; Warden ordinary strikes use
  20 ticks / impact 9. Keep the existing 24-tick slam windup, 20-tick recovery,
  fixed 1.8-metre area, dodge/bystander rules and cooperative reward pool.
- Public `melee` describes only visible combat: `phase`, `target`, `sequence`,
  `startTick`, `impactTick`, `recoveryEndTick`, `outcome`, `damage`. A zero idle
  descriptor is valid; completed/cancelled descriptors are retained without
  replay. Sequence is the monotonic start tick, not a reconnect-reset counter.
- Starting windup deals no damage. Impact rechecks intent, target, range, life,
  equipment and authorization. Stop/move/replacement/disconnect cancels pending
  impact while preserving cooldown. Repeated same-target intent cannot restart
  or accelerate a cycle. Persist no unresolved attack.
- Public `lastDeathTick` makes existing instant player recovery observable.
  Keep the existing recovery/belongings rules; show an explicit recovery cue.
- Compact per-victim `hit` contains its tick and actual damage, aggregated for
  simultaneous hits at that tick. It covers ordinary attacks and area strikes
  without inferring damage from HP changes. Do not duplicate outgoing hit events.
- Stopping cancels the player's own unresolved strike. It cannot cancel an
  enemy's already committed strike while the victim remains in reach; moving
  out of reach can cause that strike to miss. Recheck snapshot byte limits with
  active cycles, recent hits and maximum supported names, not only idle actors.
- Sample ordinary attack pose and scene HP on the existing presentation tick.
  Keep safety-critical HUD health and Warden slam warnings current. Hit feedback
  uses resolved server damage, not guesses from HP subtraction. Do not replay
  old hits or corpses when an actor first enters interest.
- Add the existing licensed `Punch_Cross` as `UnarmedAttack` after the first ten
  clips. Preserve their indices, dictionaries and binary prefix, including Mine.
  Map the punch's 0.260-second contact to the authoritative impact deadline.
- Full-body Hit must not restart an active attack or freeze locomotion. Clamp
  Hit/Death one-shots before their looping boundary. Show enemy defeat briefly
  before hiding it, with no live attack/pick interaction on a dead enemy.
- Present enemy health and bounded per-hit feedback clearly in the world and
  activity HUD. Give the slime a readable windup/impact/recovery using its
  existing body/grounding primitives. Keep text away from essential controls.
- Normalize orbit input by the engine's actual display scale, independently of
  authored HUD scale. Equal screen-distance drags must turn equally at DPR 1/2.

## Ownership and execution

- [x] Audit actual server timings, clip FK/contact, hit wrapping and public APIs.
- [x] Camera worker: camera-only math/dispatch and selected-package tool contract.
- [x] Server worker: cycle state, snapshots, impact/cancel/reconnect/reward tests.
- [x] Asset worker: append punch, preserve ten clips, deterministic reproduction.
- [x] Client worker: bounded combat history/events and one-shot animation tests.
- [x] Coordinator: actor integration, damage/health/death presentation, slime
  feedback, normal-input combat qualification and combined source review.
- [x] Build matching candidates. Use a new owned private world for the changed
  server contract; preserve existing hosts, ports and all player data.
- [x] Inspect real Vulkan/WebGPU sword, punch, incoming hit, cancel, defeat and
  recovery views, at normal/compact sizes and both browser display densities.
- [x] Record exact source/package identities, failed attempts and screenshots.

Completed within the aggregate scope recorded in
`logs/recovery-arena-qualified-20261130/summary.json`: 11 passed receipts, 7 accepted
views, 751 inputs, 215 native/49 Web package files. Full local checks passed;
hardware WebGPU DPR1/DPR2 both passed eleven mechanics checks and rematch. Native
UI/sword and Warden body viewing passed; WebGPU establishes the full ordinary
Warden battle/quest/reload arc. Native punch selection also has retained passed
actual evidence. Direct-host tiny Menu/Stop camera guards and picking passed at
416x234. See [qualification and gallery](../../qualification/2026-11-30-combat-readability.md).
This is a working-tree private-QA vertical slice, not full RS3-quality acceptance,
main-host deployment or detailed face/hand rendering qualification.

## Acceptance checks

| Scenario | Pass condition |
| --- | --- |
| Walk into range and hold attack | Visible windup precedes damage; one impact per cycle; recovery completes |
| Repeat the same attack command | Sequence/deadlines stay fixed; no reset or accelerated impact |
| Move/Stop/unequip before impact | No stale hit; cooldown cannot be skipped |
| Disconnect/reconnect during cycle | No pending impact replay or cooldown bypass |
| Two attackers / simultaneous kill | Correct public target and one existing reward allocation |
| Unarmed and equipped sword | Distinct punch/sword; contact agrees with impact; correct equipment visibility |
| Damage while attacking/moving | Feedback appears once; attack/locomotion does not restart |
| Hit one-shot / late frame | No end-to-start head snap; fresh event is not consumed before first display |
| Enemy defeat / interest re-entry | Readable one-shot defeat; no replay from old state; dead target is inactive |
| Player lethal recovery | One explicit recovery cue; belongings/progression remain unchanged |
| Warden warning and dodge | Existing fixed-area/slam/recovery and contributor rewards remain correct |
| Dense UI / display density | Feedback readable; equal display-distance orbit at DPR 1/2 and native resize |

Passing this plan advances the full RuneScape-quality goal; it does not prove
that the entire world, renderer or game has reached that goal.

## Live review findings

- The first native sword capture passed combat and reward assertions but its
  enemy frame covered the fighter. Move the frame to clear HUD space; the next
  native capture passed and showed the fighter unobscured.
- The first new WebGPU combat route passed its authoritative sword, cancellation,
  unarmed and recovery checks. Reject compact visual acceptance: at 834x469,
  chat and the activity card hide the punch. Preserve the receipt and screenshots,
  narrow compact chat while retaining seven/twelve rows, and condense the card.
- Authoritative hit deadlines alone do not prove a rendered punch. Require an
  unobscured actual capture and native animation/clip assertions.
- The existing Warden route carries one combat loaf and never proves a dodge.
  Update it to bring two loaves and observe the ordinary warning, movement out
  of the fixed slam area, recovery opening and exact reward.
