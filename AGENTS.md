# Oathmere project instructions

## Layout

- This repository owns the game (`game/`, one C# project for native Vulkan and
  hardware WebGPU), the dedicated server (`server/`), art and hosting tools.
- Reusable engine work belongs in `engine/AetherCore` and its upstream repository;
  read that submodule's `AGENTS.md` first. The game pins an engine commit: never
  update the pin silently or publish a dirty one.
- Build and run: [README](README.md#build-and-run). Client behaviour: [CLIENT.md](CLIENT.md).
  Long-form docs live under `docs/`. Native and server builds use CMake.

## Rules

- Commits and pushes need explicit authorization. CI is manual-only: no git hooks,
  no automatic workflow triggers.
- The server is authoritative over game state; never move that to the client.
- Preserve player data outside published files. Stop only processes this
  project's host owns and verifies.
- Follow scoped owner policies and project memory.
- Discover indexed code with graph tools, then make targeted reads.
- Prefix shell commands with `rtk`; write machine-local output to ignored folders.

## Verification

- After rendering or input changes, verify gameplay on both native Vulkan and
  hardware WebGPU.
- Qualification and self-host updates: [oathmere-qualification](.agents/skills/oathmere-qualification/SKILL.md).
