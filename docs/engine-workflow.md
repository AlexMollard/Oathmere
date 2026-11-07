# Game and engine workflow

Oathmere owns the game and standalone server. `engine/AetherCore` is a Git submodule
with its own upstream history. Each game revision should pin a published engine
commit so another developer can reproduce the same SDK and runtime.

Build the engine separately with `python tools/build.py build-engine`. Do not add
the engine through the game's root CMake: engine CMake assumes it is the source
root. Build the server with `python tools/build.py build-server`.

For reusable engine work, edit the submodule or select a developer checkout with
`--engine-dir` and its actual `--engine-build`. Keep the selected headers, managed
SDK and binaries consistent. The helper passes these paths to the gameplay pipeline.

After engine changes pass its gauntlet and game qualification, publish the engine
commit upstream, update the game pin, then publish the game revision. Keep art and
game rules here; keep reusable rendering, SDK, input and export behavior upstream.

## Published base

The submodule pins published AetherCore commit
`fd4e9071efcb414458dbed4c615caa424775f82b` on upstream `master`. It includes the 37
reviewed generic fixes used to qualify the initial Oathmere slice. Oathmere source
is published on its private repository's `master` branch.

Clone with submodules initialized to obtain the matching SDK and runtime sources.
Existing qualification selected the identical developer checkout/build explicitly;
machine paths and historical provenance remain in ignored `.temp/` and `logs/`.
See [publication](qualification/2026-11-08-publication.md) and the playable-slice
qualification record for validation scope and toolchain prerequisites.
