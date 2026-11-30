# Persistent HUD and chat reader — paused qualification

**Status: source checks passed; runtime qualification is pending. Alex paused
the goal and requested wrap-up before the new playtests.**

The approved UI continuation improves label fit and chat reading while retaining
the existing fonts, item slots, authority and player data. The previous accepted
station candidate and playable preview remain unchanged.

## Implemented source

- Unequal sidebar tabs fit the shipped Roboto labels at existing 13/12 font sizes.
- Normal region/objective width is 260, objective height 60; default chat is
  568x200, retains seven rows and stays within the normal 30% persistent-area gate.
- Expanded chat retains twelve rows with labelled Older/Newer controls. Latest
  is separate from More/Less, so unread messages do not replace the size action.
- Reader intent and logical character anchors survive reflow, modal restoration
  and offset-zero pinned tail rows. Navigation uses the actual displayed page,
  including histories shorter than expanded capacity.
- The redundant local prejoin welcome is removed; authoritative joined feedback
  and distinct repeated notices remain.
- Host tooling forwards the server's existing peer limit, default 64. Exclusive
  QA admission uses one native client or two browser clients, in addition to the
  existing authoritative online-audience checks.

## Completed evidence

The frozen candidate is `.temp/hud-reader-candidate-20261201/game`, snapshot
`4c4aeea6b60726b1d7612d1d0c7917af4b5da554700af8be62bcc718d435dd8c`.
All 763 original inputs and 434 protected inputs are bound. The native QA clone
has only typed Port 27064 as an authored exception. Its user directory was empty
at preparation. The authored world remains
`bf2fa5d9f9615ab89b7e2b656d9f24863c56fedf10a7b610ee977640485cadf5`.

Source-linked layout, shipped-font, social dispatch, inventory and shared client
checks passed; the original SDK build had zero warnings/errors. Sixteen extracted
tests passed, including 101 world-picking checks. Independent review found two
reader defects; both exact production/shipped-font regressions were retained
RED then passed GREEN before source freeze. Details are in
`logs/persistent-hud-client-report.md`.

Qualification helper checks passed, including both display densities and the
actual shell's height constraint. Source-level reviewer findings strengthened
the anchor crops, native command counts, per-key camera assertions, named tab
states and unread modal/resize checks. These are prepared checks, not evidence
that the new live gameplay route has passed.

The prepublish source/QA audit is
`logs/hud-reader-prepublish-source-qa-audit-20261201.json`, SHA
`4b5e2ff4158c0ce350da1747ba01012f06b0967b06ec4e79148bfaec0b338447`.
The 144-file tool/test archive is
`qualification-tools/prepublish-v1/manifest.json` inside the candidate, SHA
`8d907fa1d64680b5190956503b8ed6387a765948bc45c5c48490b2be87f9a77a`.
Two rebuilt meshes and 20 derived additions match earlier independent art/cook
evidence; no old qualification receipt was overwritten.

Windows publication `1f76b44c-e3d8-4546-b925-15d1004187b3` passed in 13.750s.
Web publication `7fa26512-098f-485c-91a5-6bdaf8bed318` finished successfully
in 324.407s after the pause. Both publisher processes exited zero. Publication
includes package/startup verification; the new interactive chat routes remain
unrun and must pass before this UI is promoted.

## Remaining work on explicit resume

Run the prepared `--chat-reader-only` Vulkan route and two-owned-client WebGPU
social route at DPR1/2. Inspect actual default/expanded, short-history, unread,
modal, resize and sidebar captures; verify draft preservation and exact commands.
Native self-echo and two-browser delivery are separate scopes. No new game
screenshots, live UI acceptance, standalone native playtest or deployment is
claimed by this source/package record.

Only isolated QA27064 was created for this pass. Its Webroot is explicitly the
old reviewed V5 bootstrap; it is not the new UI preview. Capacity-one admission
was verified against actual OS argv/startup log and real ENet without hello or
profile creation. Wrap-up stopped only this birth-verified owned temporary host
after publication finished. Its original supervisor/world/gateway processes are
absent and its graceful save preserved all profiles. The cleanup receipt is
`logs/hud-reader-wrapup-stop-20261201.json`. Previous previews and original
player data remain untouched; the existing preview still responds on port 19002.

No commits, pushes, submodule-pin changes or new playtests were authorized by
the wrap-up request. The broader RS3-comparable goal is paused, not achieved.
