# Skill feedback polish implementation plan

**Goal:** Fix clipped window corners and world drag-to-drop, then make skills easier to scan and earned XP visible during play.
**Architecture:** Keep the existing shared C# HUD, authoritative snapshots and
all outer panel/input geometry. Add icon/name/level cards inside existing skill
rows and one compact, timed XP receipt strip above the message panel.
**Execution:** Inline; user already chose sensible defaults and direct building.

## Expanded requirements from the user

Add authoritative run/walk with energy, real gathering/station action progress,
earned receipt feedback, a four-skill icon grid with selectable level guides,
click-to-travel minimap and expanded numbered world map, and a darker landscape.
Use the existing dedicated server/protocol, shared C# client and original assets.
Preserve collision/resource topology and all prior save state.

## Network stability follow-up

Automatic transport recovery is required for failed joins and interrupted browser
sessions. Preserve the credential and last joined name; never replay gameplay
commands or create a replacement profile silently. Retry transient failures with
bounded backoff, stop on explicit Disconnect or permanent protocol/credential
errors, and handle browser suspension without immediately expiring a newly sent
greeting. Verify actual gateway/server restart, offline/online recovery and
long browser freeze/resume against the same earned character.

## Constraints and review focus

No git mutations, engine/pin changes, economy changes or seeded player rewards.
Preserve current live data and browser origin. Reuse owned UI widgets/textures.
First/reconnected snapshots must never replay XP; repeated snapshots must not
extend notices; multiple gains coalesce; notices expire without new packets.
Text and card parts must fit at 574×323, 834×469 and desktop sizes. The XP strip
must not overlap sidebar, objective, message panel or level-up notice (level-up
takes visual priority). It is informational and never consumes world input.

- [x] Reproduce layered corner defect and add actual skin regression; test actual inventory world drop dispatch with cancellation/HUD guards.
- [x] Fix corner layering and drop exactly one physical item (whole coin stack), using the existing server drop command/source slot.
- [x] Add failing pure tests for skill-card geometry and bounded, timed XP feedback.
- [x] Implement card parts, reusable visuals and snapshot-driven feedback/reset.
- [x] Run source suite and publish Windows/Web using the owned isolated candidate.
- [x] Qualify native and hardware WebGPU real input/earned receipts, inspect skill
  and XP screenshots, reconnect/restart persistence and packaged lifecycle.
- [x] Freeze artifacts, back up the latest live save, install, verify preservation
  and live headers/ownership, then document and close memory. Leave uncommitted.
