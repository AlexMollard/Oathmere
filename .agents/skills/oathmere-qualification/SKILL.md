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
3. Publish both platforms from frozen game sources. Record publish IDs, source
   hashes and Web manifest/pak/managed-WASM hashes. Never save QA overrides into
   canonical sources from an Editor session.
   Native configuration comes from the publisher's compiled configuration and
   adjacent runtime. Rebuild and run the Release publisher for a Release export;
   substituting an executable into a Debug export does not create a Release package.
4. Use a separate owned QA world. Verify ordinary input on Vulkan and hardware
   WebGPU, including a regression and an edge case. Identify actors by entity or
   profile identity, not shared names. Retain failed routes and valid-route reruns.
5. Check automatic recovery across three owned host restarts. Compare complete
   profiles, appearance, gear, inventory and position; assert no command replay.
   Test browser freeze/resume and manual-disconnect quiet behavior. Filter only
   diagnostics caused by the exact intentional outage.
6. Close competing rendering clients before pacing measurements. Record observed
   resolution, adapter, warmup, samples and real timing. Hidden native producer
   cadence is not displayed FPS. Confirm the benchmark joined its isolated server.
   Keep failures and diagnose differences; never silently relax thresholds.
7. Exercise three owned native startups and graceful shutdowns. Check readiness,
   exit codes, runtime errors and unchanged package hashes. Capture genuine game
   screenshots and preserve imported art provenance.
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
