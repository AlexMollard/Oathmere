# Crowded social label layout

The two-player reunion capture shows speech and player names covering each other.
Each speaker needs a readable name/message group and a right-click target matching
its final position. This is a normal UI behavior change; networking, rewards and
world content are unchanged.

The engine owns the reusable `WorldLabel.Track(world, text, screenOffset)` overload.
Oathmere owns label priority, HUD exclusions and bounded crowd layout. All text and
outline copies move together. Layout runs after the camera updates and before
world picking. The local character takes priority, followed by party members
and other speakers; equal priorities use stable player identity. Hover can reveal
a name but does not reorder it, avoiding pointer-induced swaps between crowded names.
Groups move at most 180 pixels (less in compact views). If speech cannot fit,
retain the name when possible and leave the message in chat. At most 16 groups
appear, and labels never originate from behind-camera or invalid projections.

| Scenario | Acceptance and current evidence |
| --- | --- |
| Two coincident speakers | Name/speech groups do not overlap; reversing input order preserves placement. Client checks pass. |
| Compact view and HUD | Groups avoid map, region, objective, bag, chat, activity and Party controls; excess speech falls back to names. Client checks and source review pass. |
| Right-click displaced text | Picking uses final name and speech rectangles. Geometry checks and source review pass; rendered interaction pending. |
| Wide wrapped text | Bounds reserve word wrapping and leading. Actual pinned Roboto glyph advances and line spacing fit those bounds. Client checks pass. |
| Lifetime and mute | Expired/muted speech is destroyed; disconnected placements clear; absent actors hide speech until bounded expiry. Source review complete; new rendered regression pending. |
| SDK displacement | Every outline/text copy follows the offset, repeated positions cache, two-argument calls reset offset, and behind/nonfinite positions remain hidden. Engine `c3ef7e78`: 218 SDK tests pass; four unrelated optional rig fixtures skip. |

Client regression proof: disabling collision rejection fails the coincident-speaker
assertion; restoring it passes the complete client suite. Logs:
`logs/social-labels-revert-proof.log`, `logs/social-labels-client.log`, and the peer
engine's `logs/social-label-sdk-tests.log`. Release gameplay builds with zero
warnings/errors against the peer SDK.

- [x] Reproduce from actual reunion capture and trace labels, outlines and picking.
- [x] Implement SDK displacement and bounded game layout with regression checks.
- [x] Review layout/input ordering, multiline bounds and cleanup; exclude Party button.
- [ ] Publish matching candidates and inspect actual Vulkan/WebGPU crowd rendering,
  displaced right-click targeting, modal restoration and resize behavior.
- [ ] Finish the separately pending shipped-Windows chat/rejoin/lifecycle checks.

Desktop control stopped on physical Escape during the previous package smoke.
The new source has not replaced that open package; no post-fix rendered pass is
claimed. The earlier package evidence remains bound to its original commits in
the [social qualification report](../../qualification/2026-11-30-social-world-and-warden.md).
