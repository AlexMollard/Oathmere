---
name: oathmere-qualification
description: Qualify matching Oathmere Vulkan/WebGPU builds and update the owned self-host without replacing player data. Use for Oathmere release qualification or local host updates.
---

# Oathmere qualification and host update

## Inputs

- Game and engine paths, target commits and publish configuration.
- Dated evidence directory under `logs/oathmere/`.
- Separate QA data/runtime directories and UDP/gateway/HTTP ports.
- Owned live-host receipt and private live data directory; deployment authorization.

## Procedure

1. Recover scoped memory and policy. Inspect both Git states; preserve unrelated
   work and confirm the engine pin is published. Define acceptance criteria first.
2. Inspect tool argument definitions. Use existing build, host and measurement
   helpers. Build server targets in their own CMake tree and run source tests.
   Strict modular-avatar reproduction uses the canonical Python 3.13.3,
   numpy 2.3.5 and Pillow 12.3.0 environment. Another Python can change exported
   BIN/glTF bytes and numeric receipt fields; select the recorded environment
   rather than weakening strict equality.
   On Windows, verify the agent environment includes `OS=Windows_NT` before
   invoking the managed Web toolchain. Its MSBuild targets otherwise join PATH
   with Unix colons and can select the workload's older Emscripten despite the
   correct explicit SDK paths. Set the missing value for that process only.
3. Publish both platforms from frozen game sources. Record publish IDs, source
   hashes and Web manifest/pak/managed-WASM hashes. Never save QA overrides into
   canonical sources from an Editor session.
   Native configuration comes from the publisher's compiled configuration and
   adjacent runtime. Rebuild and run the Release publisher for a Release export;
   substituting an executable into a Debug export does not create a Release package.
   Rebuild the actual Editor/runtime executable used by a route after SDK ABI
   changes; a rebuilt managed SDK or publisher alone does not update its exports.
   Separate frozen authored inputs from derived caches. Preserve the original
   inventory, prove any rebuilt/new outputs through content receipts or independent
   cooks, and bind actual PAK/ZIP bytes instead of overwriting the frozen manifest.
   For texture passes run `tools/audit_textures.py` on canonical and staged game
   roots. Compare their inventories: copying over a candidate does not remove
   deleted images. Preserve albedo/data roles, original licences and source hashes.
   Inspect grass/soil separation and surface grain at the real orbit distance;
   a good-looking source tile can become dark or noisy after material tinting.
4. Use a separate owned QA world. Verify ordinary input on Vulkan and hardware
   WebGPU, including a regression and an edge case. Identify actors by entity or
   profile identity, not shared names. Retain failed routes and valid-route reruns.
   A successful WebSocket upgrade and publisher startup verifier do not prove a
   gameplay join. Observe welcome/state packets and the joined HUD. When an
   isolated server uses another UDP port, configure both `network.gatewayUrl`
   and `network.serverPort`; the gateway correctly checks alias plus port.
   The owned host already supplies both through its deployment configuration.
   Have the intended gateway listening before the Web publisher's startup verifier;
   a missing QA gateway is a setup failure, not a game-join regression.
   Browser pixel routes use `tools/hud-layout/` to compile the actual pure C#
   layouts; do not copy layout formulas into JavaScript. Set
   `OATHMERE_LAYOUT_SCRIPTS` to the frozen package's scripts directory and record
   its canvas scale. Retain a failed stale-coordinate route before rerunning.
   Keep Screen/physical pointer coordinates separate from logical Hud coordinates.
   Use measured display density for camera drags and the actual HUD transform for
   widget hits; applying HUD scale twice can send native clicks away from controls.
   Scope the checks to changed behavior and retain valid unchanged evidence.
   During a gameplay/graphics pass, do not restart unrelated pacing investigations.
   For social changes, use two real clients and observe the wire as well as the UI:
   verify Nearby range, World delivery, Party privacy, stable-ID mute and party
   reconnect. Chat must preserve gathering, combat and pending conversations, even
   when a social command is rejected. Keep social errors separate from generic
   gameplay rejection handling. Confirm each visible channel selects its actual
   wire audience and that accepted long messages remain readable through scrolling.
   Test Menu and Stop with chat both focused and unfocused: a blank-panel input
   sink must not swallow existing controls. `Ui.ClearFocus` clears selectable focus;
   textbox editing can survive until the next UI tick, so test the complete input
   capture chain. Verify typing M/J/I/arrows and submitting/cancelling chat cannot
   trigger game shortcuts or leave camera navigation trapped.
   For overhead speech, put two speakers at the same projected point and test both
   viewport sizes. Lay out names/messages after the camera update and before picking;
   right-click the final displaced rectangles. Move text and every outline together
   through WorldLabel's screen offset. Reserve wrapped glyph bounds and active HUD
   controls, including the separate Party toggle. Check stationary hover does not
   reorder labels beneath the pointer, and crowded speech falls back to names/chat.
   For names, retain authoritative identity and progress through rename/reconnect.
   A snapshot is processed before input handlers: an accepted older name must not
   replace a newer draft on its submission, Apply-click or focus-loss frame.
   Check cooperative Warden credit with real contributors, spectators and an old
   completed profile; total coins/XP must equal the original pool, with no replay.
   For interface changes capture every screen at normal and compact sizes. Inspect
   real text wrapping, action hierarchy, paging footers and modal restoration.
   Include a tiny viewport when paging changes. Open a world-owned panel before
   shrinking if the tiny HUD covers its world target. Native size checks must
   resize the receipt-owned OS window and verify exact Win32 client and render
   texture integer extents; a projection override is not a resize. Public script
   float dimensions may differ by a float ULP: retain raw observations and allow
   only a subpixel precision tolerance, never a logical/physical size mismatch.
   Keep the window hidden and unactivated and verify its ownership throughout.
   Check native input-name support before choosing a gesture: the control endpoint
   accepts Home/arrows but currently rejects End. Select the actual received
   context action by index; never bypass unknown-input assertions or send a
   gameplay command directly. Preserve failed receipts and rerun into new paths.
   For station views, opening/selecting/paging/closing must send no work or Stop.
   Earn an unlock ordinarily, verify the exact transaction and request-correlated
   private acceptance, then inspect the postcraft shortage. Check invalid craft
   preflight preserves an existing activity and pending private conversation.
   A last-charge gather must show a complete initial work interval before reward,
   XP or depletion; test cancellation and existing-cooldown overlap as well.
   Use public context header/row dimensions rather than old hard-coded offsets.
   Name editing consumes Escape before its drawer closes. Verify character preview
   face/framing and exact camera restoration; inspect both screenshots and state.
   Separate canvases can isolate modal controls; own the modal canvas before its
   widgets, and restore the original canvas on every exit path. Font assets need
   their license and baked curves on both native and browser, not a desktop fallback.
   Set overlay priorities with `Ui.SetCanvasSortBias`; recycled entity IDs do not
   guarantee creation order. Generic component setters are not linked in Web.
   Remove replaced calls completely, then publish Web to catch linker omissions.
   Verify tooltip/HUD/modal canvas activity and ordering in actual play.
   For inhabited-world changes, check a resident after it moves during reading:
   acceptance/turn-in must approach and validate at arrival, and Escape must cancel
   a pending exchange without a late acknowledgement reopening the modal. Check
   story progress and rewards after reconnect. Atlas tracking must follow live NPC
   positions while the player and view remain stationary; journal controls must
   disappear beneath the atlas. Ordinary atlas clicks can select a place label
   instead of an exact coordinate: retain that evidence and use visible clear
   world waypoints when a test requires an exact approach.
   Before treating a qualification planner's unreachable result as a game defect,
   bind its world, collision clearance and interaction reach to the server source.
   Older scatter helpers can inflate clearance and incorrectly reject real doorways.
   Preserve that failed attempt, then verify an ordinary input route with the exact
   authoritative bounds; never enlarge the interaction range to make a test pass.
   For distant destinations, choose Fit world before projecting an Atlas point;
   verify it lies inside the map viewport and that the transmitted destination
   matches. Do not grade an intermediate arrival capture as the requested region.
   Enter new rooms at the normal orbit, then rotate the camera to inspect their
   furniture. Mesh/collision assertions alone do not establish visible furnishing.
   Compare boots to terrain plus the authored interior floor offset, not raw
   ground alone. Keep the real slope threshold when grading new foundations.
   For ground cover, inspect the engine's existing Grass component before adding
   model scatter. Use a separate non-rendered terrain source when the visible
   model also contains props: match the actual triangle diagonal and use mask
   channels as growth data. Exclude paths, water, interiors and work spaces.
   Check surface/exclusion asset closure in both packages and inspect anchored
   roots, wind, LOD fading and dense traversal on both renderers. Preserve clear
   trunk collision while hiding only foreground canopy geometry. Regenerate
   from empty and populated scenery inputs to catch derived-state dependencies.
   Require a named interaction or Examine identity for every visible prop and
   authoritative gathering for every playable standing tree. Derive selection
   bounds from actual geometry independently of collision, including overhangs,
   tall furniture and low shore plants. Check competing rays as well as geometry
   enclosure: a water selection box must not form a lid above floating plants.
   For depletion, inspect actual mesh children; an empty prefab parent cannot
   shrink children whose transforms are world-space. Test exact restoration on
   regrowth and detach, plus owner/observer rewards and private state isolation.
   For mesh LOD, cross a real camera-distance threshold and verify near/far
   silhouettes, shadows and depletion/regrowth in every representation. Keep
   the player inside the server's resource interest radius while moving the
   camera farther away; absent snapshot fields do not establish failed rendering.
   Separate per-tree geometry evidence from changing whole-scene/grass totals.
   Triangle diagnostics must include skinned and custom meshes that bypass
   conservative bounds culling; test an isolated character preview explicitly.
   For imported tree reductions, verify actual near/mid/far silhouettes as well as
   triangle counts. Coincident split bark seams can collapse into holes: weld bark
   positions while retaining corner UV/color data, then reject new boundary or
   nonmanifold growth. Preserve leaf-card coverage when reduction thins the crown.
   Check vertex shading itself: Blender's MATERIAL color-export mode can synthesize
   white COLOR_0 despite dark source AO; explicitly export the retained active layer
   and preserve normalized accessor semantics. Reproduce derivatives twice, hash
   curated originals/derivatives, and keep creator license bytes. Test per-part
   material roles on every level, including foliage lighting only on leaves.
   Verify wind in actual cooked UV2 data, including all production LODs: metre-scale
   grass fixtures can pass while fixed contact tolerances pin tiny normalized leaves.
   Lit leaves need size-relative rigid attachments; neighbouring leaves are not rigid
   supports. Preserve legacy prelit cards and independently animated characters.
   Check native/Web visibility margins and caster-bias policies as well as shared
   deformation math. Advance the existing model-bake behavior revision when importer
   output semantics change, and verify legacy receipt rejection without losing
   authored material/UID ownership.
   For equipment grips, derive placement from the target palm anatomy rather than
   copying another rig's wrist offset. Fill only missing finger channels from an
   authored grip; compare nonfinger motion and existing channels across phases.
   For procedural grounding, keep reusable solving, pose sampling and override
   lifecycle in the engine; game code supplies rig bindings and contact surfaces.
   Verify exact animation endpoints and outgoing fade clocks on both renderers.
   Build the contact oracle from all low weighted sole vertices, including interior
   points; a boundary hull or four extrema can hide penetration after skinning.
   Record independent source FK, source hashes, bone lengths, stance turns and
   moving slope contacts. Test multiple rigs through the public engine API in an
   isolated scene as well as through ordinary game movement and equipment changes.
   Run affine-matrix regressions with scalar .NET math as well as hardware SIMD.
   Validate joint inputs and computed outputs before canonicalizing affine rows;
   keep strict GPU
   rejection of projective and non-finite matrices. A successful export smoke is
   insufficient: watch sustained joined gameplay and inspect runtime terminal state
   and engine diagnostics, which may fail without a JavaScript console error.
5. Check automatic recovery across three owned host restarts. Compare complete
   profiles, appearance, gear, inventory and position; assert no command replay.
   Test browser freeze/resume and manual-disconnect quiet behavior. Filter only
   diagnostics caused by the exact intentional outage.
6. Close competing rendering clients before pacing measurements. Record observed
   resolution, adapter, warmup, samples and real timing. Hidden native producer
   cadence is not displayed FPS. Confirm the benchmark joined its isolated server.
   Keep failures and diagnose differences; never silently relax thresholds.
   Isolate a suspected subsystem with a source-bound copied project whose only
   behavior difference is the bypass. Match ordinary commands, camera/arrivals,
   default profile fields excluding identity, assets, resolution and hardware.
   Keep both full reports; collect CPU profiles after the timing interval so
   profiling does not contaminate pacing. Unsymbolicated stacks do not identify
   individual managed methods.
   When observer cadence is ambiguous, use a separate `?frameTimings=1` run and
   read `aetherRuntime.readFrameTimings()` outside its measurement interval.
   Reconcile cumulative outcomes, accepted frame indices and fixed ticks before
   attributing delays. Compare simulation/extraction/draw CPU spans and exact
   gate backpressure; three pending submissions do not imply a per-frame GPU
   completion wait. Accepted timestamps are submissions, not presentation or GPU
   duration. Keep the ordinary, diagnostics-disabled pacing gate unchanged.
7. Exercise three owned native startups and graceful shutdowns. Check readiness,
   exit codes, runtime errors and unchanged package hashes. Capture genuine game
   screenshots and preserve imported art provenance.
   Show Alex images for each visual pass. Include before/after views when useful;
   clearly label source previews and diagnostics separately from gameplay captures.
   For Appearance, reproduce beneath actual foreground geometry at normal and
   compact sizes. Isolate the actor hierarchy through the camera render root;
   preserve simulation visibility and restore the exact previous root on exits.
   Check Apply without an intervening synchronous texture capture: control
   handlers run on the game thread and an eight-second capture wait can starve
   network service. Reassert connection and modal state before ordinary clicks;
   never count a capture-interrupted helper route as an acknowledged Apply.
8. Parse and preserve the live save before writes. If damaged, preserve its exact
   original, validate backups on copies and obtain explicit recovery approval for
   possible progress loss. Never substitute QA data. Verify PID plus OS birth
   before stopping processes; a stale receipt cannot authorize stopping a reused PID.
9. After required gates and recovery approval, archive old packages and data for
   rollback, install matching qualified packages and start the owned host. Compare
   all original profile fields and ground stacks after a real save cycle. Verify
   served hashes and an ordinary join on the actual host.
10. Record exact results, limitations and host status in a tracked report. Commit
    intended files, push authorized master changes and verify remote heads. Keep
    CI manual-only. Update scoped memory and checkpoint unfinished work.

## Combat qualification

- Freeze and record the exact QA server executable, world/input files and served
  native/Web package hashes, in addition to game/engine source hashes. A build-tree
  path or matching base commit does not identify a running server or dirty package.
- Keep the authoritative start/impact/recovery ledger separate from rendered
  presentation time. A packet's impact tick proves damage timing; the client may
  deliberately render several ticks behind it. Capture windup/contact/recovery
  around the actual displayed clock and inspect the tool/body pose, facing, HP,
  splat and death together. Source CPU sheets are asset evidence only.
- Require native actual clip/time assertions and unobscured hardware WebGPU
  screenshots through ordinary input. Record game CSS/backing/logical canvas sizes
  separately from browser viewport and DPR. Compile the exact package HUD geometry;
  reject clicks hidden by visible UI while ignoring collapsed panels. Preserve
  failed screenshots and distinguish functional-pass from visual-reject explicitly.
- Exercise re-click, stop-before-impact, reserved recovery, moving during recovery,
  weapon style, unarmed, hit overlap, death/respawn and omitted-enemy re-entry.
  Initial dead interest must not replay a historical corpse or hit. Never infer
  another player's private equipment/progress to drive public combat presentation.
- Test the crowded active snapshot with both resolved cycle records and per-victim
  hit aggregates populated. Measure actual serialized UTF8 bytes against the wire
  limit; idle-crowd counts do not bound active packets. Preserve self/party while
  trimming remote interest and verify omission lifecycle on re-entry.
- Run an ordinary Warden route with two purchased bread, real travel/equipment and
  visible dodge input. Grade windup warning, leaving the marked area, impact miss/
  hit, opening/recovery, one-shot reward and corpse hold on both renderers. Do not
  replace supply access or dodge evidence with QA inventory/server mutations.
- After any accepted visual repair, refreeze, republish and repeat the affected
  actual route. Package success, mechanics assertions and source geometry tests
  cannot replace final screenshot review. Leave final acceptance pending until the
  matching receipts exist; keep known unsupported viewports and fixture failures.
- For instant recovery, floor that actor's presentation at the carrying SNAPSHOT
  tick, not the earlier death/event tick. Reset its position/animation even for a
  short warp; suppress only that victim's stale pending/active badges. Preserve
  other victims, later hits, ordinary delayed damage and first-interest suppression.
- Work screenshots wait at least eight active ticks and stay stationary in the
  same authoritative cycle; capture full HUD plus changing actor frames. Send the
  actual dodge before waiting for a late-windup body photo, so evidence collection
  cannot consume the warning window. Distinguish transitions from settled tools.
- Derive pick endpoints from the actual prototype vertices and rigid placement on
  slopes. Semantic coverage may extend below centre-ground; keep visual selection
  bounds separate from authoritative collision rather than enlarging collision.
- Budget actual visible exclusive LODs, not all authored levels or hidden stumps.
  Check paired transforms, min-inclusive/max-exclusive bands and a conservative
  local occupancy bound before changing an approved budget.
- Regenerate world/art twice in seeded scratch; missing vendor manifests can omit
  scene dressing. Compare all outputs and promote only reviewed dependency deltas,
  preserving IDs, terrain, unrelated bytes and prior immutable candidates.

Private data, receipts, exports and logs stay ignored. README images belong in
`docs/images/`. Coordinate existing tools rather than duplicating them.
