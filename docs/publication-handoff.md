# Publication handoff

The playable local slice is published on private GitHub `AlexMollard/Oathmere`,
branch `master`. The engine fixes were published first on AetherCore `master` as
`246c23f2eb8c13277c193b14102e54e1c20e7244`; the game pins that published commit.

The user explicitly authorized this publication on 8 November 2026. For later
engine work, follow the same order: publish reviewed generic engine changes first,
update the Oathmere submodule, then publish the game. Do not publish a parent commit
that relies on an unpublished pin or dirty engine files.

The exact reviewed engine source overlay and game-source hashes are listed in
`logs/oathmere/qualification-summary.json` (historical prepublication snapshot).
The private remote is https://github.com/AlexMollard/Oathmere.

Preserve unrelated existing AetherCore changes, including TestingProject assets.
The original `projects/Willowmere` and old qualification records remain as rollback
history; game-specific sources now belong in Oathmere and should not be folded back
into a generic engine commit. Use an explicit reviewed file list when staging.
Do not include ignored build products, tool state, bake receipts, credentials or
private save data. Keep CI manual-only and install no hooks.

Before publication, verify the submodule's reviewed changes match the qualified
engine checkout, restore the portable solution SDK path after any developer-engine
editor run, and refresh provenance/docs with the published engine commit. See
[qualification](qualification/2026-11-08-oathmere-vertical-slice.md) for results,
limitations, evidence locations and the live self-host handoff.
The [terrain/animation qualification](qualification/2026-11-08-terrain-animation.md)
records the current visual update, building overlap correction and browser menu fix.
