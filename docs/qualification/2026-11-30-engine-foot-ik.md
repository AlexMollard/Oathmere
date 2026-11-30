# Reusable engine IK qualification

Status: functional/contact checks passed; release qualification remains incomplete because hardware WebGPU p95 pacing still fails. No thresholds have been relaxed.

## Ownership and integration

AetherCore owns the public C# `FootPlacementRig`, bounded eight-leg `FootPlacement` solver, `FootPlacementAnimator` sampling/submission/lifecycle and legless `SurfaceBodyPlacement`. Native and WebGPU pose paths share animation-clock semantics and procedural global corrections. Web extraction shares identical complete poses across mesh parts within one frame, with owned correction snapshots and no cross-frame cache. See the engine's `docs/animation-foot-placement.md`.

Oathmere supplies rig bindings, actual weighted footwear/creature geometry and exact terrain/floor queries. Players, residents, guide and Mire Warden use the engine controller; slime uses the engine body-support helper. Warden now has an 18-joint rig and six clips. Weighted soles replace duplicate rigid samples when available; no weighted vertices or correction passes were removed.

Engine IK implementation is committed as `dbad014035754892b3243f0a3e346532e32f2ee2`; Oathmere pins the published engine history containing that implementation.

## Source and contact checks

- Full engine suite: the latest run passed 1,773 native cases and 252,792 assertions; eight GPU opt-in guards skipped. Pose-cache tests separately passed eight cases / 1,037 assertions. Cache copy/move operations are prohibited after a regression exposed unsafe borrowed-key copies. Clangd synchronization and whitespace checks passed.
- SDK: 216 tests passed in both normal and scalar modes with the real source fixture. Solver updates allocate nothing in the measured test. Actual-profile checks covered 156,600 contacts (35 micrometres maximum penetration), 81,000 stationary-turn contacts and 21,520 moving contacts (0.527 mm maximum penetration), with unchanged bone lengths.
- Avatar integration: 449,470 actual-manifest assertions passed, including independent diagnostic skinning across transform/profile changes. Removing diagnostic-cache clearing reproduced a stale-result failure before the passing run.
- Complete ClientTests passed. House-floor caching matched the original query in 125,080 independent comparisons, including actual houses, representable edge neighbors, overlaps, eviction and reload. A separate 50,000-query interval allocated zero bytes. Game compilation reported zero warnings/errors. Locality counts are synthetic CPU traces, not production measurements.
- The earlier complete game run passed 127 Python tests, seven managed suites and five server CTest suites. Rebuilt Editor/runtime smokes reached readiness and exited cleanly with zero GPU validation findings. Native terrain and independent SDK fixtures passed; final matching-package repetitions remain pending.
- Refreshed independent native fixture: three real rigs, all four motion phases, eight captures and 341,722 weighted contact checks passed. Maximum stance penetration was 0.160 mm; bone-length error was 0.0114 mm. SDK/source/artifact binding and clean owned-Editor shutdown are recorded in `foot-ik-independent/native-floor-regions/{result,binding}.json`. An initial capture-save observer race is preserved separately from the passing bounded-wait rerun.
- The refreshed independent native fixture passed against the latest published SDK, current terrain provider and actual ten house bounds: 2,365 ticks, 341,722 weighted contact checks, 0.160 mm worst stance penetration and 0.0115 mm bone-length error across three rigs and four motion phases. Eight captures were retained and the owned Editor shut down cleanly. The initial asynchronous capture-save wait failure is preserved separately; the bounded-wait helper reran the same candidate. Evidence: `foot-ik-independent/native-floor-regions/result.json`.

Source logs are under engine `logs/qualification/2026-11-30-*`; floor logs are `logs/oathmere/2026-11-30/foot-ik-house-floor-{client-tests,game-build}.log`.

## Actual hardware WebGPU evidence

The independent public-API fixture passed all four motion phases with three visible rigs on hardware AMD RDNA 4: 169,879 weighted contacts, worst stance penetration 0.684 mm, bone-length error 0.0066 mm and 211,514 affine checks with zero errors. Browser/server closed cleanly. The initial camera-pitch failure is preserved separately; the corrected fixture used the game's actual camera convention.

Evidence: `logs/oathmere/2026-11-30/foot-ik-independent/web-shared-poses-owned-camera-fixed/browser-report.json`. Subsequent readout profiling retained the three numerical fixtures and passed their checks against the updated SDK.

Ordinary game checks exercised all four body/footwear combinations, uphill walk/run, downhill and cross-slope routes, guide idle, Warden and slime. Maximum observed terrain height was 5.153 m and grade 0.379. Appearance, equipment and economy were restored exactly. A later compact regression also passed with empty diagnostics. Final replacement/hill repetition is held until pacing passes. Browser contact evidence combines rendered pixels and authoritative movement; it does not expose native submitted-sole diagnostics.

## Performance investigation

A source-bound copied game bypassing only skeletal grounding passed the original pacing gates. Matched profiles, commands, arrivals, assets, resolution and hardware isolated village median 97.405 ms with grounding versus 13.865 ms without it; forest was 104.185 versus 13.88 ms. Reports and post-timing CPU profiles remain under `foot-ik/no-grounding-ab/`.

Optimizations include model-binding indexing, per-frame shared poses, consumed-joint validation, invariant skin/rig metadata caching, exact vertical normals, terrain-cell reuse, diagnostic transform reuse and exact house-floor region caching. Readout profiling found numerical/ground-query work dominant; `string.Create` was slower than `FormattableString.Invariant` on this interpreter, so formatting was retained.

Latest unchanged 1280 x 720 hardware pacing still fails:

| Interval | Rendered median | p95 | p99 | Maximum |
| --- | ---: | ---: | ---: | ---: |
| Village 6 s | 13.795 ms | 27.700 ms | 34.745 ms | 34.925 ms |
| Village 30 s | 13.765 ms | 27.775 ms | 34.810 ms | 34.925 ms |
| Forest 30 s | 13.895 ms | 27.900 ms | 34.855 ms | 48.630 ms |

All intervals had zero frames above 100 ms. Evidence: `logs/oathmere/2026-11-30/foot-ik/browser-floor-regions-performance/harvest-final-browser.json`. The median improved substantially, but these results do not qualify at the existing tail limits.

A subsequent full-game repetition reproduced 27.79 ms village and 27.87 ms forest p95, then captured a separate ten-second CPU profile after timing. Numeric Wasm function IDs do not identify individual managed solver methods. Source inspection confirms three completion-guarded in-flight GPU frames already overlap CPU work; the loop does not await GPU completion every frame. Existing observer counters cannot distinguish CPU deadline misses from a full submission queue. Evidence: `foot-ik/browser-committed-cpu-profile/harvest-final-browser.json` and `cpu-profile.json` (the package was the earlier floor-region publication).

Opt-in bounded engine timing then measured the actual game's ten-second interval: 981 callbacks, 707 accepted submissions and 274 full-slot rejections, with no other submission outcomes. CPU callback spans occupied 93.4% of the interval. Simulation consumed 6,474 ms across 601 ticks (about 10.8 ms/tick); extraction averaged 0.61 ms and draw encoding/submission 2.12 ms per callback, including rejected callbacks. Accepted timestamp p95 was 25.69 ms. This is instrumented CPU/submission evidence, not a displayed-frame qualification result. Ring counts, accepted frame indices and fixed ticks reconciled with the public counters. Evidence: `foot-ik/browser-frame-ring/frame-timings{,-summary}.json`.

The diagnostic Web publication `0dcc0510-220d-4078-a09b-98a862d764e3` passed ordinary export checks. The full engine suite with timing-history tests passed 1,773 cases / 252,792 assertions, with eight opt-in GPU guards skipped. The new history tests passed two cases / 22 assertions. Timing is opt-in and does not change scheduling or resource retirement.

The diagnostic implementation is published in engine commit `79282287990e7c9daa89483f3dd32caef082e887`. A separate ordinary-play browser run confirmed `enabled: false`, zero history and continued frame progress without the URL opt-in (`browser-frame-ring-disabled-fixed/`). The preceding helper failure retained a contradictory opt-in assertion; it was corrected without changing the game or engine.

The opt-in ten-second full-game trace reconciled 981 callbacks, 601 fixed ticks, 707 accepted frames and 274 backpressure outcomes. Recorded callback CPU time occupied 93.4% of the interval. Simulation averaged 10.77 ms per tick; extraction and draw CPU time averaged 0.611 and 2.116 ms per callback, including rejected opportunities. Actual accepted-time p95 was 25.69 ms. These diagnostic measurements explain contention; they do not replace the ordinary pacing gate. Evidence: `browser-frame-ring/frame-timings{,-summary}.json`.

A separate SDK phase fixture retained all three numerical rigs and the fourth actual game adapter. The three rigs again passed 169,879 weighted contacts and 211,514 affine checks. Per-update total / ground callback / solver excluding ground time was 622.3 / 99.6 / 476.1 microseconds for Broad, 489.7 / 72.2 / 380.8 for Lean, and 161.2 / 17.7 / 125.4 for Warden. Those three providers sample terrain only. The fourth adapter deliberately retains the earlier raw ten-house provider for comparison; its timing is not the current cached production provider. Callback timer overhead remains included: the browser's timestamp-pair floor quantized to zero and does not prove zero overhead. Evidence: `foot-ik-independent/web-sdk-phase-profile/browser-report.json`.

## AOT candidate

Engine commit `81a33c650a6826c3060c371eeb7cbfe441960645` keeps interpreter exports as the default and provides internal `AETHER_WEB_MANAGED_AOT=1` qualification builds. The matching .NET workload's LLVM 19 compiles managed AOT bitcode, then engine LLVM 24 compiles/links native WebGPU code. Feeding that bitcode directly to LLVM 24 reproduced the exact DataLayout mismatch; no layout rewriting or renderer downgrade is used.

Thirteen focused tests and 49 publisher tests passed, plus actual cold and warm ABI probes importing the production shared target. Fresh stage receipts and linked Wasm objects validate execution mode; the warm run reused five unchanged objects and passed in 2.485 seconds. These probes cover callbacks, reflection, managed exceptions and 60 updates. They do not establish full-game rendering, contact or pacing qualification. Evidence: engine `logs/oathmere/2026-11-30/foot-ik/aot-isolation/canonical-target{,-warm}/`.

## Packages and remaining work

The paired floor-region baseline used native publish `ed61a355-17d9-425e-9603-c1db71a2d502` and Web publish `83bb1350-3cf6-4602-9481-24f8912e4d52`. Both passed export checks and matched complete source/artifact inventories in `logs/oathmere/2026-11-30/foot-ik/source-and-artifacts-floor-regions.json`.

The current canonical Web package is diagnostic publish `0dcc0510-220d-4078-a09b-98a862d764e3`; native remains the baseline above. The Web export passed its hardware checks and was bound in `source-and-artifacts-frame-timing-fixed.json` before a documentation-only addition. Its engine metadata predates the diagnostic commit. This mixed qualification state is not a matching committed release; later commit-labelled publications must retain their own evidence. SDK profiling publish `9ffffd03-ac06-43e9-8815-ff1c9064368d` belongs only to the isolated fixture and did not replace either canonical package.

Remaining: resolve the p95 gate, republish matching committed sources, rerun replacement/hill checks and repeat shipped native cadence plus three graceful lifecycle cycles. Hidden native producer cadence must not be described as displayed FPS.

The damaged main-host save remains stopped and untouched; no recovery or deployment was performed. QA worlds stay separate. Git checkpoint commits/pushes are explicitly authorized. The broader RuneScape 3 graphics, flow and cleanliness goal remains active beyond this subsystem.
