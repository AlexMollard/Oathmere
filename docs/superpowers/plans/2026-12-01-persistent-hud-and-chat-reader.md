# Persistent HUD and chat reader implementation plan

> **For agentic workers:** Use superpowers:executing-plans for each owned task.

**Goal:** Apply the approved UI density corrections and make history reading a
clear, reliable local interaction on Vulkan and WebGPU.

**Architecture:** Keep HudLayout and ChatUiLogic as the shared geometry/behavior
contract. Reuse existing social history, focus handling, widget owner and skins.
Add no server state, protocol or UI dependency.

**Tech stack:** Existing C# gameplay SDK, source-linked C# tests, Python/Node
qualification helpers and original AetherCore Release publisher/runtime.

## Ownership

- UI writer: game/scripts/HudLayout.cs, ChatUiLogic.cs, OathmereSocial.cs,
  OathmereSocialUi.cs, the local initial-message assignment in OathmereClient.cs,
  relevant tab font bindings only if needed, and focused client tests.
- Root: qualification geometry/helpers, frozen candidate, publishing, GPU use,
  runtime screenshots, evidence and documentation. Root alone controls apps.
- Read-only gameplay auditor: next shared-world progression recommendation;
  no implementation or overlap with this UI pass.
- Host writer: tools/host_world.py and focused peer-capacity tests only, forwarding
  the existing server option for exclusive QA admission. Preserve default 64,
  previous runtime-config compatibility and secure owned-stop behavior.

## Steps

- [ ] Add source-linked regressions proving current tab clipping, separate
  expansion/latest intent, paged history bounds, unread/anchor/draft preservation
  and modal control inactivity. Run and retain meaningful red results.
- [ ] Implement tab allocation and objective/chat density within the approved
  area/typography bounds. Use shipped glyph metrics for every label and actual
  authored tracker text, with no copied fake width oracle.
- [ ] Implement expanded Older/Newer plus independent Latest using existing
  history offsets. Keep More/Less size changes independent of unread state.
  Expose public native observations/physical centers for the new controls.
  Add optional reading state to the shared layout API while retaining existing
  calls. Remove only the redundant local prejoin welcome assignment.
- [ ] Run focused real UI dispatch, pure layout/font and SDK compilation checks.
  Inspect unchanged action/focus/history safety. Fix real failures and rerun
  affected checks, without repeated broad gauntlets absent engine changes.
- [ ] Root updates actual compiled layout geometry and existing two-owned-client
  social qualification. Verify helper changes, freeze authored inputs and bind
  original SDK. Publish fresh native/Web packages; preserve station candidate.
- [ ] Exercise ordinary Vulkan and hardware WebGPU at DPR1/2: default seven-line
  view, expanded twelve-line view, Older/Newer bounds, anchored unread arrival,
  independent More/Less, Latest, modal draft restoration and sidebar actions.
  Retain failed attempts and real screenshots; no private bridge or direct
  gameplay packet injection. Serialize GPU use and preserve host/profile data.
- [ ] Review rendered text and input results, bind package/source/runtime scope,
  show screenshots, update evidence/guide and leave the broader RS3 goal active.

No commit, push, worktree creation or history operation is part of this plan.
