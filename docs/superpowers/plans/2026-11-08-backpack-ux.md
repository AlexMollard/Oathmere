# Backpack UX Implementation Plan

**Goal:** Stable persistent inventory slots and deliberate drag/click interaction.
**Architecture:** Authoritative slot placement with aggregate economic state;
shared C# gesture/rendering layer and private bounded protocol additions.
**Spec:** ../specs/2026-11-08-backpack-ux-design.md
**Execution:** Independent server and client domains through dispatching-parallel-agents;
root integration, runtime qualification and fresh cross-domain review. User opted
out of questions/approval and authorized direct current-master work. No git writes.

## Constraints and review focus

Preserve dirty skills/adventure/classic source, profiles, private saves, origin,
engine pin and manual CI. Do not allocate per-unit arrays from unbounded counts.
Watch duplicated-item hint removal, coin stacks, source changes during drag,
queued food and rearrange, release leaking to world, remote-private fields,
corrupt saved layouts, and legacy-overfull profiles.

### Task1: Server placement — server/**

- [ ] Add failing coverage for28 persisted slots, reorder exact fields/replay/bounds,
  holes/coin stacks, all receipts/removals and hinted transactions.
- [ ] Add Profile slots, pure bounded reconciliation, strict optional migration,
  private snapshots, reorder and optional slot hints; preserve existing packet forms.
- [ ] Verify all five CTest suites in isolated out/server-backpack Release. Review
  client protocol/gesture wiring after implementation.

### Task2: Client interaction — game/scripts/** and client-tests/**

- [ ] Add failing pure and actual-input tests for the gesture and protocol contract.
- [ ] Render28 authoritative slots/holes, bounded overflow fallback, delayed click,
  drag ghost/targets/equipment, explicit cancellation, tooltip/hit UX and observations.
- [ ] Verify pure, animation and actual-dispatch suites plus real original SDK build.
  Review server economic/persistence boundaries after implementation.

### Task3: Integrate and deliver — root tools/docs

- [ ] Adapt browser/native input helpers for held/released click and server slot map;
  create targeted backpack real-input routes and compact UI checks.
- [ ] Run source suites, review/fix, stage isolated candidate and publish native/Web.
- [ ] Qualify both renderers, earned receipt, reconnect/reload/server restart; freeze
  canonical source and preserve honest failure evidence if any.
- [ ] Backup latest live state after owned stop, install qualified exports/server,
  verify125+ existing profiles plus additive layouts and perform3 Windows lifecycles.
- [ ] Record qualification and durable boundary changes; leave host running/uncommitted.
