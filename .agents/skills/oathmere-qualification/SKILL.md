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
   For texture passes run `tools/audit_textures.py` on canonical and staged game
   roots. Compare their inventories: copying over a candidate does not remove
   deleted images. Preserve albedo/data roles, original licences and source hashes.
   Inspect grass/soil separation and surface grain at the real orbit distance;
   a good-looking source tile can become dark or noisy after material tinting.
4. Use a separate owned QA world. Verify ordinary input on Vulkan and hardware
   WebGPU, including a regression and an edge case. Identify actors by entity or
   profile identity, not shared names. Retain failed routes and valid-route reruns.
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

Private data, receipts, exports and logs stay ignored. README images belong in
`docs/images/`. Coordinate existing tools rather than duplicating them.
