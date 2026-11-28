# Oathmere project instructions

- Address the user as Pog Champ. Follow scoped owner policies and project memory.
- This repository owns the game, dedicated server, art and hosting tools.
- Reusable engine work belongs in engine/AetherCore and its upstream repository.
  Read that submodule's AGENTS.md before modifying engine sources.
- The game pins an engine commit; do not silently update it or publish dirty pins.
- Git commits/pushes require explicit authorization. All CI remains manual-only;
  do not install hooks or automatic workflow triggers.
- Preserve player data outside published files. Stop only processes this project's
  host owns and verifies. Never make the client authoritative over game state.
- Verify both native Vulkan and hardware WebGPU gameplay after rendering/input
  changes; the same C# project must run on both.
- Use graph tools for indexed code discovery, then targeted reads for new files.
- Prefix shell commands with rtk; put machine-local output in ignored folders.
- Keep long-form documentation under docs/. Use CMake for native/server builds.
- Use [oathmere-qualification](.agents/skills/oathmere-qualification/SKILL.md)
  for matching Vulkan/WebGPU qualification and owned self-host updates.
