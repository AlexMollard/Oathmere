# Reusable engine IK qualification

Status: functional/contact checks passed; release qualification remains incomplete because hardware WebGPU p95 pacing still fails. No thresholds have been relaxed.

## Ownership and integration

AetherCore owns the public C# `FootPlacementRig`, bounded eight-leg `FootPlacement` solver, `FootPlacementAnimator` sampling/submission/lifecycle and legless `SurfaceBodyPlacement`. Native and WebGPU pose paths share animation-clock semantics and procedural global corrections. Web extraction shares identical complete poses across mesh parts within one frame, with owned correction snapshots and no cross-frame cache. See the engine's `docs/animation-foot-placement.md`.

Oathmere supplies rig bindings, actual weighted footwear/creature geometry and exact terrain/floor queries. Players, residents, guide and Mire Warden use the engine controller; slime uses the engine body-support helper. Warden now has an 18-joint rig and six clips. Weighted soles replace duplicate rigid samples when available; no weighted vertices or correction passes were removed.

Engine implementation is committed as `dbad014035754892b3243f0a3e346532e32f2ee2`; Oathmere pins that published commit.

## Source and contact checks

- Full engine suite: 1,771 native cases and 252,770 assertions passed; eight GPU opt-in guards skipped. Pose-cache tests separately passed eight cases / 1,037 assertions. Cache copy/move operations are prohibited after a regression exposed unsafe borrowed-key copies. Clangd synchronization and whitespace checks passed.
- SDK: 216 tests passed in both normal and scalar modes with the real source fixture. Solver updates allocate nothing in the measured test. Actual-profile checks covered 156,600 contacts (35 micrometres maximum penetration), 81,000 stationary-turn contacts and 21,520 moving contacts (0.527 mm maximum penetration), with unchanged bone lengths.
- Avatar integration: 449,470 actual-manifest assertions passed, including independent diagnostic skinning across transform/profile changes. Removing diagnostic-cache clearing reproduced a stale-result failure before the passing run.
- Complete ClientTests passed. House-floor caching matched the original query in 125,080 independent comparisons, including actual houses, representable edge neighbors, overlaps, eviction and reload. A separate 50,000-query interval allocated zero bytes. Game compilation reported zero warnings/errors. Locality counts are synthetic CPU traces, not production measurements.
- The earlier complete game run passed 127 Python tests, seven managed suites and five server CTest suites. Rebuilt Editor/runtime smokes reached readiness and exited cleanly with zero GPU validation findings. Native terrain and independent SDK fixtures passed; final matching-package repetitions remain pending.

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

## Packages and remaining work

Latest pre-commit native publish: `ed61a355-17d9-425e-9603-c1db71a2d502`; Web publish: `83bb1350-3cf6-4602-9481-24f8912e4d52`. Both passed export checks and matched complete source/artifact inventories in `logs/oathmere/2026-11-30/foot-ik/source-and-artifacts-floor-regions.json`. They were built from the tested working tree before the engine commit; later commit-labelled publications must retain their own evidence.

Remaining: resolve the p95 gate, republish matching committed sources, rerun replacement/hill checks, refresh the independent native fixture, and repeat shipped native cadence plus three graceful lifecycle cycles. Hidden native producer cadence must not be described as displayed FPS.

The damaged main-host save remains stopped and untouched; no recovery or deployment was performed. QA worlds stay separate. Git checkpoint commits/pushes are explicitly authorized. The broader RuneScape 3 graphics, flow and cleanliness goal remains active beyond this subsystem.
