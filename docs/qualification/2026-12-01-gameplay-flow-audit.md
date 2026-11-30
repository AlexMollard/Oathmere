# Gameplay-flow audit after qualified melee/recovery UI

Scope: read-only audit of the approved melee/recovery presentation and current gameplay/UI source, followed by root-authorized fixes for the two proven defects below. Workshop geometry/cutaway work remains owned by the models worker. No GPU/browser jobs or Git operations were started by this audit/fix task.

Discovery used the live codebase-memory graph for Oathmere symbols and source snippets, then current world data and targeted source reads. The latest recovery-arena normal combat/reward image and the previously qualified Skills/Journal panels were inspected. Older panel images are context for unchanged features, not new candidate acceptance receipts. The brief GAINED/recovery activity card now avoids the previously redundant card; preserving the approved chat rows is preferable to another cosmetic shrink pass.

## 1. Slime supply objective silently fails to navigate — verified source defect, fixed

Scenario: a stage2 player owns/equips a valid blade, consumes both bread bought from the initial5coins, and recovers with0bread/1coin. Away from the Warden, MainJourney displays Earn supply coins, directing the player to meadow slimes. Journal Show on map silently does nothing.

Evidence: AdventureUiLogic.NextStep selects destination `slime` for this state. OathmereJourney.TryJourneyDestination requires MapLocation.Target==slimeId201; ShowJourneyOnMap returns silently when no matching location exists. OathmereMap.BuildMinimap created the Slime meadow fallback pin without its target argument, leaving0. Current world.json's authored Slime meadow landmark also has no target. Consequently the named map label exists while the objective resolver cannot use it.

Narrow correction: fallback Slime meadow pin now carries target201 and is omitted when the authored world already provides target201. Authored approach coordinates remain authoritative. No objective, reward, combat or economy rule changed.

Root review extended the same identity fix to the existing guide, station and Warden fallback calls. Tests remove those authored targets and prove the corresponding guide/furnace/anvil/bakery/board/Warden objectives still resolve to their actual fallback positions and ordinary Travel. Exact same-name/same-position nonregion pins merge only when their identities are compatible (same target or one targetless), preserving an existing nonzero target and later explicit authored description. Distinct nonzero targets remain separate selectable pins, even with the same name/position. Different names, positions and semantic regions also stay separate. Absent authored copy remains empty during merge, preserving useful fallback descriptions; generic copy is assigned only to a new otherwise-undescribed pin. Tests-first failures reproduced missing fallback identity, duplicate Slime meadow icon/label and the rejected legitimate coincident-target case before correction.

Regression: actual BuildMinimap, MainJourney, TryJourneyDestination, ShowJourneyOnMap, SetMapExpanded, SelectMapDestination and HandleMapInput execute with the current authored world and recording UI/network boundaries. The pre-fix test failed because no target201pin existed. The fixed test proves one unambiguous fallback/authored target, Atlas destination selection and ordinary Travel sending exactly one move command, never an attack. An in-memory authored201override at a different approach point proves it is honored without duplicate target identity.

Sources: game/scripts/AdventureUiLogic.cs NextStep; game/scripts/OathmereJourney.cs MainJourney/TryJourneyDestination/ShowJourneyOnMap; game/scripts/OathmereMap.cs BuildMinimap; tools/tests/test_journey_navigation_dispatch.py and fixtures/JourneyNavigationHarness.cs.

## 2. Upgrade crafting is advertised but hidden behind context actions — design judgment, deferred

Scenario: the first copper sword raises Smithing to level2 and Skills advertises tempered swords. Ordinary anvil interaction continues the base copper-sword action; the upgrade recipe/materials are discoverable only through right-click. After the main story, the visible supply goal remains the basic log/ore contract while the higher Smithing artisan order is another context-only choice.

Evidence: OathmereClientSkills.AddSpecialtyActions builds the existing world-catalog recipe entries, skill/stage status and owned/required materials. Its sole runtime caller is OathmereInventory.OpenWorldMenu. Ordinary world picking binds a station's primary action to base interact/StationAction. The Skills panel lists unlock labels and next benefit but provides no recipe/station action. Functionality exists, so this is discoverability friction rather than an inaccessible recipe or economy bug.

Recommended next pass: normal station interaction presents the existing authored recipes/material requirements and allows the default recipe explicitly. Connect the Skills unlock to its station/recipe, retaining all server checks, catalog contents, resource costs, timings and rewards. This needs a focused product decision/qualification pass, not an incidental change while fixing navigation. Root recorded the next design at docs/superpowers/specs/2026-12-01-station-recipe-flow.md; it is not implemented by this task.

Sources: game/scripts/OathmereClientSkills.cs AddSpecialtyActions/UpdateSkillsHud; game/scripts/OathmereInventory.cs OpenWorldMenu; game/scripts/OathmereClient.cs Pick station candidate; game/scripts/SkillPanelLayout.cs NextBenefit; game/assets/world/world.json progression/recipes.

## 3. Empty Party button cannot remain open — verified source defect, fixed

Scenario: a fresh solo player clicks the visible Party0/4button to learn how grouping works. HandleSocialInput opens PartyRosterOpen, then UpdatePartyUi immediately closes it because members and invitations are empty. The click appears to do nothing, leaving right-clicking a traveller as an undisclosed entry path.

Narrow correction: the empty roster remains open until the existing toggle/dismissal rules close it. Its copy is intentionally two short explicit lines: `PARTY 0/4 (* leader)` and `Right-click player: Invite`. No party is created and no network command is sent just for help. Existing member, leave, invitation, accept/decline and modal behavior remain.

Regression: linked actual HandleSocialInput/UpdateSocial/UpdatePartyUi failed pre-fix because the empty panel closed in the same frame. It now verifies first-click open, second-click close, empty help without commands and unavailable controls hidden. Actual PartyPanelLayout bounds and the authored Roboto-Regular.fontcurves glyph advances prove both lines fit at14px across416,574,640,834and1280widths with normal/expanded chat. Existing populated Leave and invitation Accept paths retain exact wire identities. Existing history, unread, modal resume and Menu/Stop tests remain intact, with explicit no-social-command assertions in their recording boundary.

Sources: game/scripts/OathmereSocialUi.cs HandleSocialInput/UpdatePartyUi; game/scripts/OathmereInventory.cs OpenWorldMenu player actions; game/scripts/PartyPanelLayout.cs; client-tests/social-ui/Program.cs.

## Validation status

Full shared ClientTests, actual SocialUiTests, all8source-extracted dispatch tests and the actual SDK AetherGame build pass. SDK build reports zero warnings/errors. The concurrent workshop dependency is now represented by an agreed no-wall recording boundary in client-tests/inventory-dispatch/WorkshopRecordingBoundary.cs; actual InventoryDispatch passes, while the real workshop helper/picking dispatch remains independently tested by test_workshop_dispatch.py. No runtime acceptance is claimed for these later fixes until root stages and qualifies the combined candidate.

Final focused freeze logs: logs/gameplay-flow-map-final.log, logs/gameplay-flow-social-final.log and logs/gameplay-flow-sdk-final.log. These record the actual production map route, social open/help/close and authored font/bounds checks, and SDK build0warnings/0errors. Production hashes at corrected freeze: OathmereMap.cs `433558a0e97018d51eed3823914d891017eb0ff68fc6c300d4ed73f67158da1a`; OathmereSocialUi.cs `4a5af081202d23d54e660324758774d4fdeb1a6f40a130ad5a2e932648f5d3d3`. No source modifications follow this freeze.
