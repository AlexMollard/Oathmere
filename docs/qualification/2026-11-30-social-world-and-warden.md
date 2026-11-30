# Social world, landmarks and Warden qualification — November 30, 2026

Source, build and package checks passed. Actual Vulkan Editor/hardware WebGPU
checks verified social exchange, earned starter progression, a cooperative
Warden reward pool and persisted rejoin on these packages. The remaining live
cases, visual issues and shipped Windows EXE checks below are not signed off.

## Frozen inputs and packages

The complete source and package inventories are retained in
`logs/oathmere/2026-11-30/foot-ik/source-and-artifacts-social-names.json`:

| Input | Identity |
| --- | --- |
| Oathmere | `b97024e8924ff2f4b39e3057b528371691339fb5` |
| AetherCore and submodule pin | `a4b942dd244129840b12e9a75ade87d7fd91d3f8` |
| World SHA256 | `4e46c7383a7b9ef74672dbd05bc8a06390fa062e07f991e2c8b7391d0d172013` |
| Native publish job | `0fedc4fd-ab4c-492d-bac5-169d2dfdd7e4` — passed |
| Windows EXE SHA256 | `e1d51dc2e2e9a4ebc1d03dc1761870289f217d6de8323094e5bacc3d9daac442` |
| Web publish job | `51984892-65fc-4e25-b0ee-07bfd522ce6b` — passed |
| Web manifest SHA256 | `ab36ae69422deb4ce05b96e21d84b7e9861cf60223b148eb395eb91e1e465b33` |

The freeze records 618 game inputs, 2,854 engine inputs and complete package-file
hashes. Native publishing passed its script build, asset bake/pack and package
verification. Web publishing passed preflight, compilation/import audit and the
relocated ZIP/iframe check. These export checks establish package readiness;
they do not replace the pending joined-gameplay checks below. The Web package
reports the existing `split-aot-candidate` managed mode.

Publish reports are under the peer engine's `logs/gameplay-jobs/<job-id>/`.
Local invocation logs are `logs/social-names-native-publish.log` and
`logs/social-names-web-publish.log`.

## Verified source and mechanical checks

- The final server tests passed authority, actions, privacy, bounds and restart
  checks. Social tests cover sender authority, channel/party privacy, invitation
  lifecycle, bounded traffic, reconnect and deterministic cooperative reward
  settlement. Rename tests reject forged targets, blank/control/bidi/malformed
  Unicode names, preserve gameplay intent, and retain accepted names on rejoin
  and restart.
- Client checks and the Release gameplay build passed with zero warnings/errors.
  They include channel-label/audience agreement, UTF-8 bounds, bounded history,
  stable-ID mute, 64-bit social event/invite parsing, party presence, normal and
  compact layout, wrapped history and input/focus behavior. Display-name cases
  preserve active, submitted, applying and blurred dirty drafts while updating
  accepted identity independently.
- Source review closed the visible-nameplate/resource priority issue, sticky
  camera focus after mouse-entered chat, swallowed Menu/Stop header actions,
  false mute-cap success, overwritten save warnings and departed-player cache
  retention. Menu/Stop bypass both social input consumption and the root
  `SocialKeyboardCaptured` short circuit.

Final evidence: `logs/oathmere/2026-11-30/social-names-validation.log`,
`social-names-validation-build.log`, `social-names-validation-client.log` and
`social-names-validation-game.log`. These are source checks; the separate actual
mixed-client observations and their limits are recorded below.

## World and asset closure

The authored pass added examined working-village/bank props, terrain roles and
matching grass wear. The landmark pass adds the Greywatch beacon and two Warden
ward pillars, using four pinned CC0 Kenney sources and the existing weathered
Poly Haven masonry texture. Source notices, metric derivation and reproduction
are documented in `third_party/kenney_castle/README.md`; shipped credits and the
import manifest are under `game/assets/vendor/kenney_castle/`.

All 1,886 pre-landmark scenery records and previous Atlas entries are unchanged;
the world now has 1,889 scenery identities. Other prior world fields, including
resources, terrain heights, water, buildings, stations and resident routines,
remain identical. The new fixed IDs are 99200–99202. Atlas entries point to clear
approaches rather than blocked monument centres. No trees were added or removed.

Fifty-nine relevant world/terrain/grass/tree/LOD/interaction/presentation checks
are covered: 57 passed the complete run, and the two exact generated-file
allowlists passed their focused rerun after listing the reviewed new outputs.
The original failures are retained rather than rewritten. Deterministic world
generation passed. The refreshed texture audit reports 52 images and no missing,
escaping or malformed static references; no new bitmap was introduced.

Actual Release AssetPacker runs baked all three canonical models and hash-matched
copies. Their baked mesh hashes agree. Both desktop and `webgpu-3d-v1` isolated
packages passed without warnings. Evidence:

- `logs/landmark-integration-generated.json` and
  `logs/landmark-integration-identity-audit.json`.
- `logs/landmark-integration-final-tests.log` and
  `logs/landmark-integration-output-contract-tests.log`.
- `logs/landmark-packer/report.json` and its eight command logs.
- `docs/art/texture-inventory.json` and
  `docs/art/2026-11-29-texture-theme.md`.

These checks validate authored assets and invariants. Actual latest-package
beacon and western-ward captures exist; complete normal/compact review of both
wards, examine targets and approaches remains pending.

## Retained attempts and limits

Earlier mixed runs remain under
`logs/oathmere/2026-11-30/social-mixed-attempt1/`, `social-mixed-attempt2/`,
`social-mixed-attempt2-menu-block/` and `social-mixed-browser/`. They include a
party-message visibility timeout and native qualification-helper exceptions;
none is counted as an overall pass. Their raw reports/captures remain available.
The current isolated host logs are under `social-names-playtest/`; native
captures are under `social-mixed-native-name-fix/`. The final resumed browser
quest report passed and closed its browser. This does not change earlier failed
attempts into passes. One genuine resize-phase reconnect interruption remains
recorded; the later deliberate native disconnect/rejoin passed.

Historical Warden and world captures remain under `warden-native-gameplay/`,
`worldpass-graphics/` and `worldpass-graphics-remaining/`. The retained native
Warden `result.json` is failed, so it is not cited as a complete native pass here.
Earlier screenshots and source tests do not establish the final mixed cooperative
encounter; its actual evidence is recorded separately below. Earlier graphics
also showed rectangular banks and weak landmark composition. The latest social
capture still shows speech/name overlap; a future fix requires new evidence and
is outside this frozen package's acceptance.

Qualification uses owned isolated test worlds. This report does not claim a
production-world deployment, main-save migration or new frame-pacing result.

## Latest mixed-client observations

The latest packages completed the social portion recorded in
`social-mixed-attempt4/worldpass-browser.json`: authenticated names Rowan and
Mara, focused-chat Menu/Stop, typing shortcuts and arrows, Nearby exchange,
invitation/acceptance, private Party delivery, mute/unmute and greeting. Captures
show the normal and compact layouts. Far Nearby speech was withheld while World
speech arrived; the native character's deliberate Menu disconnect/reconnect
restored party membership without replaying chat. These are completed portions
of a run that later failed in its qualification helper, not an overall run pass.

The helper had inherited a 0.55-metre collision clearance from an older scatter
test; the server uses 0.22 metres. Independent routing from the reported position
reached the furnace through its doorway in 41 half-metre steps, ending 1.458 metres
away within the actual 1.6-metre interaction reach. The retained failure occurred
before an interaction command. The quest retake uses those exact authoritative
bounds, without increasing interaction reach. A separate depleted-tree animation
window failure is also retained; the tree correctly awarded its final log and
stopped gathering. Previously captured same-build chop/mine animation evidence
is retained rather than repeating that unrelated timing assertion.

The ordinary-input quest retake uses the same persistent browser character
(1009): repaired the village, gathered materials, smelted bars, forged and
equipped a copper sword, prepared bread and accepted the Warden quest. Its solo
slam proof observed sequence 1 from tick 123131 to impact 123155. Movement cleared
the locked 1.8-metre area and health stayed 76 through impact and recovery; the
windup and recovery screenshots are in `social-mixed-browser-quest/`.

That first kill advanced the browser character from stage 2 to 3 and awarded the
normal solo 15 coins/100 XP. Rowan arrived too late to contribute damage, so this
kill is explicitly **not** cooperative evidence. On the natural respawn, the
browser landed a hit and stopped; observed enemy health then decreased from
Rowan's attacks before both resumed. Both survived the cooperative kill. Rowan
received 8 coins/55 XP and Mara 7 coins/45 XP: exactly 15 coins/100 aggregate and
Combat XP. Stages 4 and 3 remained unchanged, with no repeated quest credit.
The final `mixed-cooperative-warden` capture records Mara's 7-coin/45-XP receipt.
Live prepared-character advancement was observed on the solo kill; advancing
multiple prepared contributors is covered by server tests rather than this
cooperative run.

The earned character then turned in to Elowen, advancing stage 3 to 4. A normal
same-profile reload/rejoin preserved identity, inventory, equipment, skills, XP
and bag contents. The final resumed `social-mixed-browser-quest/worldpass-browser.json`
is passed with `browserClosed=true`, bound to manifest `ab36ae69422deb4ce05b96e21d84b7e9861cf60223b148eb395eb91e1e465b33`.
It records character 1009 at stage 4 with 34 HP, 525 XP and 45 coins. The unchanged
supply contract was deliberately omitted; no contract reward is claimed.

The compact evidence index is
`logs/oathmere/2026-11-30/social-mixed-qualification-summary.json`. All relative
attempt/capture paths in this section are beneath `logs/oathmere/2026-11-30/`:

| Evidence | Observed result |
| --- | --- |
| `social-mixed-attempt4/worldpass-browser.json` | Social observations completed; overall failed on the later navigation helper. |
| `social-quest-solo-dodge-reward/worldpass-browser.json` | Solo dodge/reward observations retained; overall failed attempt, not a complete pass. |
| `social-mixed-browser-quest/mixed-cooperative-warden.png` | Actual mixed contribution and 7-coin/45-XP browser receipt; pooled totals verified against both clients. |
| `social-mixed-browser-quest/worldpass-browser.json` | Final resumed earned-loop/rejoin report passed; browser closed. |
| `social-mixed-browser-quest/willowmere-protectors-social-hero.png` | Earned village reunion/social view. |
| `social-mixed-native-name-fix/greywatch-broken-beacon-latest.png` | Latest beacon rendered view. |
| `social-mixed-native-name-fix/western-ward-pillar-latest.png` | Latest western ward rendered view. |
| `social-mixed-native-name-fix/teardown.json` | Vulkan Editor closed gracefully; both qualification GPU clients closed. |

After that cleanup, the actual published `AetherGame.exe` was launched at
16:45:44 local time as PID 8476 with `--project .temp/social-mixed-native-name-fix/game`.
Rowan (1003) appeared with 50 HP, 36 coins, copper sword, quest stage 4 and party
1 retained. Physical Escape stopped desktop control before chat/input testing.
This establishes startup and observed retained state only; shipped-EXE UI,
rejoin and clean lifecycle checks remain pending. Editor teardown above does
not establish shipped-EXE teardown.

## Actual acceptance status

- [x] Mixed Nearby/World/private Party exchange, context invite/accept, mute/unmute,
  Greet and deliberate native reconnect retaining party without chat replay.
- [x] Actual name acknowledgement, focused-chat Menu/Stop, Enter/Escape and native
  M/J/I/arrow suppression; normal and compact social captures.
- [x] Ordinary earned starter loop, solo Warden dodge and stage 2→3, Elowen stage
  3→4 turn-in and same-profile reload preserving progress and possessions.
- [x] Actual mixed Warden contribution with exactly 15 coins/100 XP/100 Combat XP
  shared once; already-completed quest stages remain unchanged.
- [ ] Real UI chat while gathering without cancelling that action. Server intent
  preservation passed; this particular live case was not exercised.
- [ ] Multiple prepared cooperative contributors advancing stage 2→3 live.
  Only the solo advancement was live; the multi-prepared branch has server tests.
- [ ] Complete final beacon/both-ward normal and compact views, actual examine and
  approach checks, and resolve/requalify the observed speech/name overlap.
- [ ] Full display-name draft/cancel/remote-update interaction matrix live; the
  source regressions cover it, while observed live naming/rejoin is narrower.
- [ ] Latest shipped Windows EXE gameplay/rejoin and clean lifecycle observation,
  separately identified from Editor-hosted Vulkan testing.

No new performance/pacing claim is made. Further source changes or republishing
need their own package binding and focused actual checks.
