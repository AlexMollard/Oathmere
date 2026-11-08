# Classic village overhaul implementation plan

Use subagent-driven development and parallel agents only for disjoint owned files.
Existing published base: game da8383424f0a19626f20542d9698a8aecb8948cf,
engine246c23f2eb8c13277c193b14102e54e1c20e7244. No git mutations in this new scope.

- [ ] Root: inspect baseline play/sky/map/navigation and stage isolated candidate
      publication/hosting without overwriting the live private world.
- [ ] Client worker: OathmereClient.cs, PerspectiveCameraMath and new presentation
      helpers; client/adapter tests and qualification helpers. Own motion/camera,
      readable feedback/HUD and camera-occlusion behavior. No world/art/server edits.
- [ ] World worker: generate_art.py, world.json, Village sources, Willowmere scene,
      static prefab assets if necessary and world/art tests. Own coherent layout,
      backdrop/sky configuration and art style; coordinate resource/actor contracts.
- [ ] Character worker: generate_characters.py, character sources/prefabs, owned
      character tests and provenance. Own original replacement geometry/poses.
      Keep names, units and compatible rig contract; no client/world/server edits.
- [ ] Root: authoritative navigation/corner/profile safety tests and changes;
      ProjectSettings/dependency integration, host/publish tooling only if needed.
- [ ] Independent review: correctness, art/rig appearance, resource lifetime,
      authoritative consistency and all actual backend coverage.
- [ ] Root: builds, candidate native/Web play and visuals, profile-safe final host
      handoff and qualification record. Leave the result reviewable, uncommitted.
