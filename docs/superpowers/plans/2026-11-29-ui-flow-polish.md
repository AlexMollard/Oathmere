# UI flow polish implementation plan

**Goal:** Improve the existing village RPG's complete UI flow while retaining
compact bronze/stone styling, physical inventory and authoritative game rules.

**Architecture:** Reuse the shared C# retained HUD and existing layout/presentation
helpers. Keep changes in Oathmere; native Vulkan and browser WebGPU consume the
same sources. No new dependencies, wire contracts, persistence or game economy.

Alex already requested direct implementation with sensible defaults. This pass
uses that authorization; recovery of the damaged live save remains unapproved.

## Acceptance checks

| Scenario | Required result |
| --- | --- |
| Healthy session | Connection administration is tucked away; drawer opening sends no command |
| Offline/retrying | Clear recovery status and explicit reconnect/disconnect remain reachable |
| Low health | Danger color plus a food hint only when food is present; no automatic consumption |
| Escape with stacked UI | Dismiss the topmost interaction; do not move, drop or send an intent |
| Bag, Gear, Appearance | Related panels stay adjacent; preview has clear Apply/Cancel/back path |
| Right-click item/station | Readable primary actions and local requirement hints; server remains authoritative |
| Skills | Selected skill/progress and attained/current/locked unlocks are distinct; all 20 levels reachable |
| Map/dialogue | Readable headings; long dialogue wraps; close/header clicks never travel |
| Resize/drag/context | No stuck ghost, stale menu, overlap or command from a canceled release |
| Both backends | Ordinary input and screenshots validate the same updated sources |

## Tasks

- [x] Add failing checks for modal dismissal ordering and adjacent layout; implement
  session drawer, coherent Escape handling and safe navigation in the client.
- [x] Improve existing theme hierarchy, health feedback, backpack affordances and
  action/dialogue footer. Keep existing item art and input gestures.
- [x] Improve skill guide state/progress, contextual recipe material/level previews,
  and map heading/landmark inspection without changing server rules.
- [x] Run source/dispatch/asset suites, publish matching native Release and Web
  candidates, exercise changed flows at normal and compact sizes, and review images.
- [x] Record exact verification and limitations. Leave live saves untouched; this
  message does not request new commits or a push.

Root is the sole code writer; the independent usability reviewer is read-only.
