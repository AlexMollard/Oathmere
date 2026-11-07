# Initial publication

The user explicitly authorized engine and game publication on `master` on
8 November 2026 (Australia/Sydney).

- Engine: https://github.com/AlexMollard/AetherCore/commit/fd4e9071efcb414458dbed4c615caa424775f82b
- Game: https://github.com/AlexMollard/Oathmere/tree/master (private).
- Submodule: `engine/AetherCore`, published upstream commit above, clean checkout.

Only the 37 reviewed generic engine files from the qualified source overlay were
included. Existing TestingProject changes and the old Willowmere rollback copy
were preserved outside that commit. The fresh prepublication Debug gauntlet passed
all four CTest suites, 1,727 native cases, the GPU abstraction guard and clean
Editor/runtime Vulkan validation smokes. Oathmere's five server test groups and
296 client assertions passed again before publication.

The initial game source, original assets, dedicated server, local host tools and
qualification documentation are included. Builds, bake receipts, agent state,
credentials and private world data are ignored. CI remains manual-only.

Historical packages were built from the identical source overlay before its
commit existed; their retained manifests keep the historical build revision.
New packages use the published engine revision. Toolchain installation/builds
are still required after cloning with submodules initialized.
