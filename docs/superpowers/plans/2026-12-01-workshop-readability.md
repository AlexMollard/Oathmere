# Workshop Readability Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task.

**Goal:** Make the workshop work area visible from ordinary gameplay cameras and repair two misleading navigation/social controls.

**Architecture:** Author directional upper-wall groups for workshop303 and reuse
the existing house visibility lifecycle. Preserve server data and route identity;
fix the map pin and empty Party state in their existing UI owners.

**Tech Stack:** Python asset generation and unittest, C# gameplay/UI, existing
Vulkan/WebGPU publishers, owned dedicated-server and browser/native qualifiers.

**Spec:** [Workshop visibility and reliable navigation](../../specs/2026-12-01-workshop-readability.md)

## Global constraints

- Preserve world collision/navigation, scenery and station identities, floors and other houses.
- Keep the same C# game on native Vulkan and hardware WebGPU.
- Preserve immutable candidate1428 and all existing world/player data.
- Use fresh owned QA directories/ports and exact frozen-source attribution.
- No Git mutations/remotes, automatic CI, main-world restoration or public deployment.

## Review focus

- Camera orbit across side boundaries must restore previously hidden walls.
- Leaving, disconnecting and script teardown must not strand hidden exterior parts.
- A visible station must be selectable without an invisible upper-wall proxy.
- Empty Party instructions must fit actual measured normal and compact text bounds.
- Opening a Journal destination must not attack the indicated enemy.

## Task 1: Authored workshop geometry and cutaway lifecycle

**Files:**
- Modify `tools/house_interiors.py` and `tools/generate_adventure_art.py`.
- Modify `game/scripts/OathmereHouses.cs`, its update call in `OathmereClient.cs`, and the inside303 selection branch in `OathmereInventory.cs`.
- Add `tools/tests/test_workshop_cutaway.py`; update the orientation assertion in `tools/tests/test_metric_world.py` and add extracted production-dispatch coverage.
- Promote only justified generated workshop303 wall groups/prefab and furnace outputs after scratch comparison.

- [x] Pin failing full-shell geometry, default-camera occlusion and orientation/footprint checks.
- [x] Export four upper-shell sides above0.75m; retain the lower shell and exact exterior union.
- [x] Rotate the hearth core toward the western work position while preserving its reserved bounds and tray.
- [x] Apply existing mesh visibility after the current camera update, scoped to inside303.
- [x] Cover opposite orbit, boundary behavior, exit/disconnect/teardown restoration, actual station picking and lower-wall Examine.
- [x] Run focused house/metric, generation and production-dispatch regressions; inspect generated changes before promotion.

Source evidence: [Workshop source checks](../../qualification/2026-12-01-workshop-source-checks.md).
These checks cover geometry and extracted production dispatch; Task3 remains the
renderer acceptance gate for visibility, picking and shadows.

## Task 2: Reliable Journal and empty Party actions

**Files:**
- Modify `game/scripts/OathmereMap.cs` and `game/scripts/OathmereSocialUi.cs`.
- Extend the existing production social/UI and navigation dispatch fixtures.

- [ ] Reproduce the slime objective's unresolved pin and same-frame empty Party closure.
- [ ] Bind the fallback slime pin to its actual identity, preserving authored targets and avoiding duplicate target201.
- [ ] Keep the explicitly opened empty Party panel visible and show concise invite guidance.
- [ ] Verify real Journal activation opens/selects the Atlas without sending an attack/move; test empty Party open/second-click-close/Escape, compact text fit and existing invitation/member flows.
- [ ] Run shared client, relevant dispatch and real SDK compilation checks.

## Task 3: Source-bound native and WebGPU play qualification

**Files:**
- Extend existing `tools/qualify_native.py` / browser route entry points only where needed for a focused ordinary-input workshop route.
- Record ignored requests, package hashes, logs and screenshots in a fresh dated evidence directory.
- Add the final bounded report under `docs/qualification/` and actual accepted screenshots under `docs/images/`.

- [ ] Wait for both implementation owners to finish; freeze a fresh candidate from canonical game inputs.
- [ ] Publish matching native and Web packages with the original engine working-tree SDK attribution.
- [ ] Start a separate owned world only after OS port/process checks; preserve18998 and all older hosts.
- [ ] Use ordinary controls to acquire supplies, enter303, smelt in a settled active cycle, rotate to the opposite orbit, exit and inspect the restored exterior.
- [ ] Observe real station selection and retained lower-wall Examine; verify default and opposite orbit captures on both renderers.
- [ ] Exercise actual slime Journal and empty Party controls; retain network receipts proving no unintended gameplay command.
- [ ] Inspect the screenshots before accepting readability; keep failed attempts and fix actual defects rather than weakening assertions.
- [ ] Record exact sources/package/host identities and limitations; keep the overall RS3-quality goal active.

Commit/push steps are deliberately absent: the current user message does not
authorize Git mutations. Recipe-panel design is a separate subsequent pass.
