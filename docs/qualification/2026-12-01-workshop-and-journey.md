# Workshop and ordinary journey qualification

**Current status: final compact-Party native Vulkan workshop and hardware WebGPU
DPR1/DPR2 workshop/journey routes passed, with named screenshots reviewed and
accepted. The final aggregate binding remains pending.**

This working-tree pass makes Willowmere's furnace readable inside its continuous
workshop, keeps the empty Party help open/readable and fixes the real Slime
Journal destination. It is isolated private QA. It does not establish complete
RuneScape 3 graphics quality, MMO scale, a public deployment or a main-world
update. Earlier November 30 recovery/arena receipts remain immutable.

## Final source and packages

Final candidate:
`.temp/workshop-flow-candidate-20261201-compact-party/game`.
Its original 759-entry snapshot SHA256 is
`a933660f038f1d8e51d005ba77e47d3739cd9087fdb42c15dfc17b29b79368cf`.
Only `PartyPanelLayout.cs`, `OathmereSocial.cs` and `OathmereSocialUi.cs` differ
from the first workshop 759 stage; the compact help uses its measured 64px
content height. Models, world, actor positions, IDs, navigation and collision
are unchanged between those two workshop candidates.

| Receipt | Result |
| --- | --- |
| Native publisher `8dec5745-78b5-4359-9873-61e7d67e31c0` | Passed, 12.512s |
| Web publisher `96baf092-8b07-4c5f-b04d-3e5a040e5751` | Passed, 307.842s |
| Final DPR2 ordinary workshop/journey | Passed; reviewed screenshots accepted |
| Final DPR1 ordinary workshop/journey | Passed; reviewed screenshots accepted |
| Final V2 native workshop/game-only captures | Passed; seven reviewed views accepted |

[V2 derived/package binding](2026-12-01-workshop-derived-output-audit-v2.md)
verifies all 759 original canonical files and 430 protected staged inputs,
preserving the original inventory's 329 derived entries. Exactly two caches
were rebuilt and 20 derived files added. All six model source/dependency
receipts match the retained independent CPU cooks; all 33 cooked mesh/material
outputs match actual decoded native and Web PAK entries. Native closure has 215
files; Web closure has 49. All 47 Web manifest entries and 48 ZIP payload files
match their recorded bytes. No stale canonical cache was promoted.

The native/Web asset PAK hashes remain respectively
`84eea72ec51228f2bce4d5f72b32e0e6767e50fd2ffc6003813af6855e41b982` and
`8d44722908153a33506d65b8e8d20eb5e9d348952dd36faa982743772fd1a862`.
Final Web ZIP SHA256 is
`c7fbe33b951a6302defc99c6301ab4215a2dfa4a52d5705c2d2c48b5c03389d7`.
See that audit for final managed assembly/WASM and publisher-report hashes.
The separate first 759 source/derived audits have not been overwritten.

## Accepted final DPR2 route

Evidence: `logs/workshop-flow-compact-party-webgpu-dpr2/browser-gameplay.json`,
SHA256 `2219db731bf5a63a20d222a403198fd714eaf2b5e8bea50eccb040e927669aa8`.
The completed route used Chrome 157.0.8103.38, DPR2, AMD RDNA4 hardware with
`isFallbackAdapter=false`. Both `errors` and `consoleErrors` are empty. The game
canvas was 2748×1546 backing pixels and 1374×772.875 CSS pixels; browser window
size, backing resolution and authored HUD coordinates are separate contracts.

Ordinary controls opened/closed empty Party help without gameplay packets,
gathered supplies, entered workshop303, smelted, rotated the camera 180 degrees,
selected a remaining lower wall's Examine menu and left to restore the exterior.
The source-bound lower-wall point was (15,0.3,-3), producing the house's Examine
context with zero command delta. The visible furnace601 and anvil602 were used
through ordinary station interactions.

Chop, Mine, Work-smelt and Hammer animation evidence waits eight active ticks
and stays in the same cycle for an eight-tick capture window. Actual changed
actor pixels were 4881, 999, 1397 and 798 respectively; these are rendered motion
checks, not access to a private browser clip bridge. Smelting consumed one log
and two ore, produced one bar and raised total XP 140→160 in its recorded cycle.

The following journey earned its actual stage 2 supply objective through ordinary
gathering, crafting, purchases and food use. Its recorded earned state has
HP 100, XP 250, Combat XP 0, one coin, no bread, `lastDeathTick=0`, and a copper sword
equipped. This route does not claim a Warden kill. Activating the Slime Journal
objective opened/selected the Atlas with **zero packets**. Only explicit Travel
sent the single `move` destination (24.5,-16.5), rather than an attack.

The raw capture records retain their original `visualReview: pending` fields;
subsequent review accepted these six named views. The receipt is preserved
rather than rewritten to conflate machine checks with visual review.

## Accepted final DPR1 route

Evidence: `logs/workshop-flow-compact-party-webgpu-dpr1/browser-gameplay.json`,
SHA256 `3f4fe595fbcb8b3c9bb92a5f03f1a5cd3b3a35f6ad68bdc6e83c9ed9be1473cb`.
The same final V2 package passed on Chrome 157.0.8103.38, DPR1, AMD RDNA4
hardware, with `isFallbackAdapter=false`, empty `errors`/`consoleErrors`, and
ordinary workshop plus journey checks passed. Its backing canvas is 1374×773;
CSS remains 1374×772.875.

The earned state again has stage 2, HP 100, XP 250, Combat XP 0, one coin,
no bread, no death and a copper sword equipped. Journal opening sent no
packets; explicit Atlas Travel sent one `move` to (24.5,-16.5). The deterministic
Eat helper waited for actual reserved player recovery: the first recovery end
60930 became ready at 60931, and the second end 61066 became ready at 61066.
Each ordinary `eat` consumed one bread and restored HP 92→100, leaving two
recorded damage/food exchanges and no kill or death. These are route timing
checks rather than a change to the game's combat or food rules.

Visual review accepted the default and opposite workshop views, earned-supply
Journal, lower-wall Examine menu and restored exterior. The near shell clears
the hearth and actor; the opposite orbit restores the prior wall/doorway; the
outside view restores the roof, walls and windows. The surviving low wall
selects **Village Store / Examine**, and the Journal text remains readable
without obscured controls. Separate review accepted DPR1 empty Party help,
settled Work-smelt and the Slime objective Atlas. No new confirmed material,
geometry or HUD overlap defect was found in those views. The existing DPR2
gallery copies remain unchanged.

## Current gallery

These are unchanged JPEG copies of the accepted final DPR2 captures; byte
identity/source hashes are recorded in `logs/workshop-gallery-copy-20261201.json`.

![Full-HUD settled smelting with a visible hearth and working hands](../images/oathmere-workshop-smelting-webgpu-20261201.jpg)

The furnace, hands and recipe progress remain clear after the near upper walls
cut away. The far shell, floor and furnishings preserve the workshop's shape.

![The workshop from the opposite orbit, with the previous walls restored](../images/oathmere-workshop-opposite-webgpu-20261201.jpg)

The [default interior](../images/oathmere-workshop-default-webgpu-20261201.jpg)
and opposite view establish readability in both camera directions. See also
[empty Party help](../images/oathmere-empty-party-webgpu-20261201.jpg),
[naturally earned supplies](../images/oathmere-supply-journey-webgpu-20261201.jpg)
and [the Slime objective in the Atlas](../images/oathmere-slime-atlas-webgpu-20261201.jpg).
The earlier occluded workshop screenshot remains in the historical gallery files.
A [native settled-smelt PNG](../images/oathmere-workshop-smelting-native-20261201.png)
is retained as an unchanged original gallery copy. The README keeps the lighter
Web JPEG; all browser gallery copies remain unchanged.

## Accepted final native Vulkan workshop

Evidence: `logs/workshop-flow-compact-party-native/native-gameplay.json`,
SHA256 `dcf11ade38ada70af0b2eb905a6030adf3b3aa3c34c1dfae8031e1637faac9a8`.
The actual V2 route reached terminal `status=passed`, `workshop.status=passed`
in the qualified working-SDK Release Editor on Vulkan. Its final step is
`workshop-exterior-restored`. This native receipt covers workshop/Party behavior;
the separate ordinary supply/Journal journeys above are browser evidence.

All seven PNGs were actually viewed: empty-party, exterior-before,
interior-default, settled-smelt, interior-opposite, lower-wall-examine-menu and
exterior-restored. The authored 64px logical Party card fits both text lines and
stays separated from chat. The hearth, opening/glow, tray and working hands are
clear. Opposite orbit restores the previous shell sides/doorway, and exit
restores the roof, walls and windows. The low-wall context is visibly **Village
Store / Walk here / Examine / Cancel**, with command sequence 97 unchanged
through opening, Examine and closure. No confirmed new geometry/material defect
or unintended HUD overlap was found in these captures.

The recorded station cycle consumes one log and two ore, produces one bar,
raises XP 140→160, and preserves coins 5/HP 100. The settled capture retains Work,
clip 7, target601 and the same stationary cycle beginning 74112. Its before/after
clock advances 0.2434387→0.8339844 with progress 8→20 ticks and unchanged
animation transition count 183. This is actual clip/time evidence, paired with
the unobscured picture rather than inferred from an equipped tool icon.

Each original PNG is 2560×1421, captured directly through
`render.capture_texture` from `PostProcess.FinalColor`, format 4. They are
game-only with complete game HUD and no Editor chrome. Large PNGs were viewed
using lossless in-memory recompression with decoded RGBA pixel identity checked;
no crop, resize or source-image alteration occurred. Original hashes and the
bounded review are retained in `logs/workshop-native-visual-review-20261201.json`.

The first 15-second `scene.scripts` startup probe timed out during cold OnAttach
loading. Its failure remains in
`logs/workshop-final-native-startup-failed-stderr.log`. The same owned app 17344
stayed live; readiness/info and Connected were confirmed before the valid rerun,
without a restart. Launch/cleanup ownership is recorded separately in
`logs/workshop-flow-compact-party-native/editor-launch.json`; this report does
not authorize an app/host lifecycle action.

## Source checks and retained attempts

- Full local checks with the canonical Python 3.13 environment passed 6/6 CTest,
  164 world/asset tests in 315.775s and 8 extracted dispatch tests in 8.628s, plus
  the shared client/animation/avatar/inventory/social/HUD/connection/harvest/slime
  checks. See `logs/workshop-complete-checks-pinned.log` and its stderr companion.
- Post-compact-Party dispatch passed 9 tests in 15.547s. The native/source route
  tests passed 9 in 0.539s, and the final browser-route test receipt records 8/8.
  See `logs/workshop-final-dispatch-stderr.log`,
  `logs/workshop-final-route-tests-stderr.log` and
  `logs/workshop-final-browser-route-tests.log`. Later cooldown-helper tests are
  retained in `logs/workshop-journey-cooldown-tests.log`.
- The first default-Python sweep is retained in
  `logs/workshop-complete-checks{,-stderr}.log`: two exact output inventories
  omitted the eight new303 cutaway glTF/bin files, and Python 3.11 produced
  different avatar BIN/glTF bytes as well as tiny numerical receipt differences.
  No tolerance was added to the strict asset comparison. The expected closure was repaired
  without weakening preservation/determinism checks, and the strict reproduction
  ran in its canonical Python 3.13.3/numpy 2.3.5/Pillow 12.3.0 environment. The two
  affected regeneration tests separately passed in 121.566s.
- Initial Web publisher `696eb3fb-4d1a-4119-958f-bcb7b36f1656` failed its startup
  verifier before the intended QA gateway was available. The failure is retained
  as `.temp/workshop-flow-requests-20261201/web-publish-first-failed-report.json`.
  First 759 native/Web publishers later passed; final V2 publisher IDs are above.
- Native setup/movement attempts are retained under `logs/workshop-flow-native/`
  and `logs/workshop-flow-native-rerun/`. They failed connection setup or route
  movement before completion; rebuilding the actual Editor for the working SDK
  ABI and correcting Screen/Hud coordinate handling were qualification fixes.
- The first 759 native screen route reached settled smelting and the opposite
  orbit but failed its final wall selection by choosing the nearer anvil. Keep
  `logs/workshop-native-screen-route{,-stderr}.log` and
  `logs/workshop-flow-native-screen-rerun/`. Its three workshop views passed the
  [bounded native visual review](2026-12-01-workshop-native-visual-review.md);
  that review never converted the failed route into an overall pass. The saved
  game-only FinalColor image has an open anvil menu and is not a workshop hero.
- The post-publish strict all-input comparison initially rejected legitimate
  cache/material generation. Both [original](2026-12-01-workshop-derived-output-audit.md)
  and [V2](2026-12-01-workshop-derived-output-audit-v2.md) independent audits now
  separate authored inputs and proven derived output without overwriting the
  original manifests or modifying canonical assets.

## Remaining gates

The final aggregate binding still requires its final receipt. Existing private
QA ownership/reload evidence is separate from public hosting authorization.
No Git mutation, public deployment or main-player-data replacement is part of
this report. Detailed faces/fingers, broader renderer parity and the complete
RS3-quality goal remain unproven.
