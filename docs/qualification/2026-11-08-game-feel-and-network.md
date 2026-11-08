# Game feel, skills, map and network recovery — 8 November 2026

The shared C# client now has an icon-based skill grid, current levels and XP bars.
Selecting a skill opens a paged level guide covering all 20 levels, with earned,
current and locked rows. Chopping, mining and station work have clear activity
names, approach states, real server-timed progress and item/XP receipt feedback.
Joining/reconnecting never replays old reward notices.

Run/walk and energy belong to the dedicated server. Running is 1.6 times the
2.6 m/s walking speed; energy drains 5 per second only while actually running and
recovers 3 per second while walking or idle. Exhaustion walks until 5 energy is
available. The run preference and bounded energy persist; legacy saves default
to walking with full energy. Locomotion currently uses the existing clip at a
velocity-matched cadence; this pass does not add new sprint mocap.

Backpack drags released over the world now drop one physical item, or the coin
stack, at the traveller's feet through the existing validated server command.
The ghost says Drop before release. Escape/right-click, invalid HUD areas and
off-canvas releases cancel. No item counts, positions or XP are predicted locally.
Framed windows have transparent backing and concentric 6/5-pixel contours;
inventory cells use 4/3-pixel contours, fixing square backing and mismatched inset
corners. Skill labels have enough line height for their glyphs.

The darker landscape uses deeper greens, brown lanes, teal water, damp shores
and softer afternoon lighting. Collision geometry and world resource locations
are unchanged. See [art evidence](../art/2026-11-08-subdued-landscape.md).
The north-up minimap supports click-to-travel; M opens a larger map with numbered
landmarks and a separate key. Map travel uses ordinary server pathfinding.

## Connection recovery

Previously a failed join, timeout or lost transport permanently left the client
offline until Reconnect was clicked. Transient failures now retry after
1/2/4/8/16 seconds, capped at 20 seconds. Each retry disposes the old transport,
retains the saved credential and last joined nickname, and sends only a greeting.
Gameplay intents are never replayed. Explicit Disconnect and permanent protocol
or credential rejections stop retries; temporary profile-busy responses retry.
A bounded resume grace prevents a greeting first sent after a long browser pause
from timing out before its reply, while a genuinely silent connection still expires.
The engine's transport queue limits remain intact.

## Verification

- Standard source suite passed: five server CTest suites; pure client checks;
  369 animation assertions; actual inventory/run/guide dispatch, HUD skin and
  connection-recovery tests; 27 Python world/art tests. SDK build: no warnings/errors.
- Final native Vulkan route: 26 steps passed, including real gathering,
  smelting, running/drain/recovery, world drop/pickup, all-level guides, map travel,
  captured keyboard input and reconnect continuity.
- Hardware WebGPU on AMD RDNA 4: 66 steps and 4120 observed
  snapshots passed. Screenshots cover 1440×1000, 900×800 and 640×600 browser sizes;
  no gameplay page/script errors. Expected transport diagnostics during injected
  outages are recorded separately from unexpected console errors.
- Three real owned server/gateway restarts automatically resumed the same browser
  character with exact inventory, placement, equipment and XP and no command replay.
  The same outages verified native automatic recovery (3 recorded cycles).
- A 75-second frozen browser page returned to healthy gameplay automatically.
  Manual Disconnect remained disconnected for 25 seconds, then explicit Reconnect
  restored the same character. A separate server restart preserved the earned
  native mining/smelting progress through automatic recovery.
- Actual render review caught and fixed inverted landmark clamp bounds on small
  canvases, crowded map labels and tight skill-label rectangles before delivery.
- All 143 existing live profiles and
  7 ground stacks survived handoff, with
  0 relocated profiles. Latest live data, old exports and the
  old server executable were backed up after stopping the verified owned host.
  No qualification save was copied live.
- Three delivered Windows package launch/shutdown cycles passed with bundled
  .NET and Vulkan validation, exit 0, clean shutdown and immutable bundle files.
  Final live process ownership, source hashes, WASM MIME and isolation headers passed.

Final Windows publish: `a59e48c5-2112-4877-aae6-2b4dd41334ab`. Final Web publish: `d7374b64-fb4c-4999-98eb-a4ecfc17d1f3`.
Canonical/candidate game sources match across 93 files; the complete
source freeze contains 153 files. Machine-local reports/screenshots
are under `logs/oathmere/feedback-polish/`.

## Scope

This is local Windows Vulkan/hardware WebGPU game and failure-recovery
qualification, not a new Linux run, full engine GPU parity audit, Internet outage
guarantee or MMO capacity claim. Native physical-wheel injection remains outside
the control endpoint's capabilities. Engine feature ranges retain the export
ledger's bounded qualification. All changes remain uncommitted; no new engine
code, submodule pin, automatic CI or git hook was added.
