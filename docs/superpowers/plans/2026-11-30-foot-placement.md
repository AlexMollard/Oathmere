# Grounded character animation implementation plan

**Goal:** Ground players, NPCs and legged creatures on the handcrafted landscape while preserving animated gait, equipment and both rendering backends.

**Architecture:** Sample the displayed blended skeleton once per actor on the game thread. Solve foot contacts in world space and submit a bounded batch of model-space joint transforms through the existing native global-pose override seam and the portable WebGPU evaluator. Surface queries use the game's serialized terrain triangles and continuous house floors. Add a real skeleton to the currently static Mire Warden; align the legless slime's body to its support surface.

**Constraints:** Preserve server movement authority, existing assets/licenses, modular equipment and unrelated worktree changes. No Git mutations are authorized in the current request. Never restore or deploy the damaged main host save.

- [x] Add tested CPU sampling parity and batched procedural joint pose access to the engine SDK.
- [x] Implement tested multi-leg foot placement, smooth pelvis/contact transitions and bounded ankle alignment.
- [x] Integrate player, NPC and creature presentation with exact terrain/floor sampling.
- [x] Rig and animate Mire Warden without changing its metric silhouette or material layout.
- [ ] Qualify ordinary hills, transitions, gait and equipped characters in native Vulkan and hardware WebGPU; check cadence and lifecycle.

Acceptance requires real foot/contact measurements and rendered evidence. Compilation alone does not prove grounding. Missing rigs, unsupported poses and invalid contact samples must preserve valid animation safely. The broader RuneScape 3 graphics, flow and cleanliness goal remains active beyond this subsystem.

Final hardware WebGPU pacing failed despite correct contacts. Before changing implementation, compare a source-bound copied game with only skeletal grounding bypassed against the canonical package on the same hardware, route, profile and resolution. Retain timing failures and collect CPU samples outside the pacing interval. Optimize measured hot paths while preserving all contact vertices, iteration limits, bone-length checks and unchanged pacing gates; then republish matching packages and repeat the affected checks.
