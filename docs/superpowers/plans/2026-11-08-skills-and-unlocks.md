# Skills and Unlocks Implementation Plan

> **For agentic workers:** Execute with independent domain workers under
> dispatching-parallel-agents, root integration and a fresh final code review.

**Goal:** Persistent activity XP, levels and usable unlocks in the playable game.
**Architecture:** Shared progression/recipe metadata; authoritative server state
and transactions; shared native/Web C# skills UI. No new engine API.
**Tech Stack:** C++23 server, C#/.NET10, Python-generated icons, Vulkan/WebGPU.
**Spec:** ../specs/2026-11-08-skills-and-unlocks-design.md

## Global Constraints

- No git mutations or pin updates; preserve previous uncommitted work.
- Root owns world JSON, shared builds, publication and host/data handoff.
- Independent server/client/icons writers do not share source ownership.
- Exact formulas, data schema, rewards and unlocks are in the spec.
- Main private data never replaced by qualification fixtures.

## Review Focus

- XP never comes from failed, replayed or cancelled actions.
- Double yields and specialty exchanges cannot partially consume resources.
- Shared definitions and displayed requirements agree with server gates.
- Legacy XP/progression survives additive migration and integer saturation.
- Hidden bag controls, text focus and skill tabs do not leak world intents.

### Task1: Authoritative skills and unlocked work

Own server/World.hpp,World.cpp,Persistence.cpp,new Skills.hpp and tests/SkillChecks.hpp.
Consumes progression/recipes schema from spec; produces private skills/legacyXp,
work command, gathering perks, item/wield and combat gates.

- [ ] Red tests for level49/50,149/150,cap9500 and activity XP routing.
- [ ] Implement profile progression, threshold/perk/recipe parsing with old fixtures
  defaulting, transactional delayed work, success-only XP and melee/wield gates.
- [ ] Test failed/cancelled/replayed work, full inventory, final-hit-only combat,
  paired migration/invalid saves, overflow and remote privacy.
- [ ] Build isolated out/server-skills and pass all five CTest suites.

### Task2: Shared Bag/Skills UI and unlock actions

Own game/scripts/OathmereClient*.cs,OathmereInventory.cs,InventoryUiLogic.cs,
VillageProtocol.cs,CharacterAnimationState.cs,new SkillUiLogic.cs,client/animation tests.
Consumes exact metadata/snapshot/work/item contracts from Task1/spec.

- [ ] Red tests for level/bar/next unlock, max, initial/reconnect notification
  suppression and multiple-level jumps; protocol complete/bounded/private skills.
- [ ] Implement right-panel tabs, four skill rows and selected details, K capture,
  level-up notices, locked recipe menu actions/work packets, new item/wield tool visuals.
- [ ] Test real linked inventory input for hidden-slot/tab/skill selection safety.
- [ ] Pass all client/animation tests and original developer SDK script build.

### Task3: Two original weapon icons

Own tools/generate_adventure_art.py,tools/tests/test_adventure_art.py and only the
new tempered_sword.png/warden_blade.png icon outputs. Preserve all other asset bytes.

- [ ] Add valid RGBA/CRC/alpha/distinct silhouette/color and deterministic tests.
- [ ] Extend original sword icon generator and produce recognizable tier icons.
- [ ] Pass asset tests and report byte identity of the existing outputs.

### Task4: Integration, qualification and delivery

Root owns world metadata/item roots, tools/qualify_skills_native.py,
tools/qualify_skills_browser.mjs, build test integration and docs/qualification.

- [ ] Stage shared definitions and two items/three recipes; validate publication roots.
- [ ] Integrate and run all source suites, review frozen changes and fix findings.
- [ ] Publish isolated Windows/Web candidates; run earned-XP skill journeys using
  real inputs (including locked then unlocked equipment, perks and artisan work).
- [ ] Inspect skills UI on both targets; verify new progress on server restart.
- [ ] Backup latest live data after owned stop, install qualified artifacts and
  rebuild delivered server; verify old profile values and additive skills migration.
- [ ] Run package lifecycle, document results, update memory and leave host running.
