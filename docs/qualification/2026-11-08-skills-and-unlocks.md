# Skills and unlocks qualification — 2026-11-08

Status: passed on this Windows workstation with native Vulkan and hardware WebGPU.
The local world serves the qualified exports at http://127.0.0.1:18991/.
Source remains uncommitted over Oathmere master `da838342`; the engine pin remains
`246c23f2`. This pass adds game/server content and no engine API or source changes.

## Delivered behavior

Four persistent skills, level1–20, activity XP, progress bars, selected-skill details,
level-up notices, faster gathering, level5 double yields, stronger weapon recipes
and wield gates, and artisan orders. Bag/Skills tabs share the right panel; K
respects text editing. Server-owned transactions and private snapshots are common
to both renderers. See [player guide](../skills-and-unlocks.md) and
[design](../superpowers/specs/2026-11-08-skills-and-unlocks-design.md).

## Evidence

Machine-local artifacts are under `logs/oathmere/skills/` (ignored, not repository
source). `final-summary.json` verifies nine passing reports, source hashes,
live process ownership/readiness, correct WASM MIME/isolation headers and QA cleanup.

| Check | Result and artifact |
| --- | --- |
| Source suites | Five CTest suites, shared client checks, 369 animation assertions, actual linked input/menu dispatch and 24 Python art/world tests; `source-tests.json` / `.log` |
| Native earned journey | Actual clicks/menus earned Woodcutting130,Mining180,Smithing275,Combat160 XP; early tempered wield rejected then unlocked, Warden story and artisan order completed; `native/native-gameplay.json` |
| Hardware WebGPU journey | Fresh character completed the same route through ordinary canvas input and WebSocket observations; 8,511 snapshots, zero page/console errors, exact profile restored after reload; `browser/browser-gameplay.json` |
| Native UI | Real earned level-up notices, Smithing275 details/next unlock, local-only tab/selection, reconnect notification suppression; `native-ui.json` |
| Browser UI | Hardware AMD RDNA4; actual canvas1136×639,834×469,574×323, readable skills/details, no gameplay packets from tabs/selection, remote progress private; `browser-ui/browser-gameplay.json` and PNGs |
| Restart | Graceful dedicated-server stop/start and ordinary client reconnect preserve exact inventory, equipment, four skill counters, legacy XP, total XP, coins, health and story; `server-restart-persistence.json` |
| Save handoff | All125 pre-upgrade profiles and2 ground stacks preserved, zero relocations; old skill fields migrate additively, legacyXp=previousXP; `profile-safe-handoff.json` |
| Windows lifecycle | Three fresh delivered-package runs, bundled .NET, Vulkan validation, verified owned hidden-window WM_CLOSE, exit0 and complete shutdown, no error/VUID/OOM diagnostics; all214 package files unchanged; `native-package-lifecycle.json` |
| Artifact/source identity |81 canonical game files match candidate and122 source hashes remain fixed; delivered exports match candidate; `source-freeze.json` |

Both earned characters finished with895 aggregateXP,55 coins,28HP and protector
stage4. Supply-contract count remains0 because the new artisan order is separate.
The native character1002 and Web character1004 used private QA data; none was copied
into the live save. The three package lifecycle runs subsequently create their own
fresh local profiles on the delivered host.

The native journey continued the same earned character after a qualifier attempted
food before the completed station's one-second shared cooldown elapsed. Its report
retains the preceding earned steps and explicitly references that failed segment.
No skill values, inventory, position or saves were injected or edited. WebGPU then
completed a fresh uninterrupted route with the corrected input timing.

Earlier native projected-ground clicks could select foliage while waiting for an
impossible movement arrival. The qualifier now selects the actual Walk here menu
action. That exposed a real scenery-menu omission: decorative objects lacked Walk
here. A failing actual-dispatch test reproduced it, then passed after the action
was added once following object identification. Browser movement fallback also
accounts for specialty recipe rows. Honest failure artifacts remain in
`native-approach-input-failed/`, `native-scenery-menu-failed/`,
`native-food-cooldown-failed/` and `browser-station-menu-geometry-failed/`.

## Bounds and recovery

Level thresholds/caps, level5/10 perks, full-bag atomicity, final-hit-only rewards,
work cancellation/replay, independent XP saturation and malformed/partial legacy
saves are server/client test coverage. Runtime journeys earn early levels and use
the tempered sword/artisan unlock; they do not grind to level20 or live-test every
high-level perk. This is local gameplay qualification, not Linux, clean-machine,
global renderer parity or MMO capacity qualification.

Final publish jobs: native `f2d88330-5b59-442f-b57d-9ed8987a872a`, Web
`0ddd8fe0-fa63-4f93-bba7-c69bc3fd5bc6`. The current private pre-upgrade save and previous
exports are backed up under `.temp/skills-live-backup/`; retain earlier adventure
and classic backups. Never restore an earlier QA or migration save over newer live
progress. Browser origin/storage keys, private save location and owned host ports
remain unchanged. Existing browser tabs need a hard refresh for the new UI.
