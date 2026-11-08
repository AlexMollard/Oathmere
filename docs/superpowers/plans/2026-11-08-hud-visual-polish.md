# HUD Visual Polish Implementation Plan

**Goal:** Cohesive, readable RPG UI with more world visible and polished interactions.
**Spec:** ../specs/2026-11-08-hud-visual-polish-design.md
**Architecture:** Shared C# layout/theme/reused widgets; separate host-only browser
shell styling. Existing authoritative server and item/skill data stay unchanged.
**Execution:** dispatching-parallel-agents for independent HUD/shell/QA domains;
root source/artifact/host integration. User opted direct current-master build.

## Global constraints and review focus

No git/pin/engine writes; preserve prior dirty work, slots/XP/profiles, origin and
storage keys, capture-safe control input, private state and manual CI. Watch compact
text clipping, panel/hit-box overlaps, hidden-slot actions in Journal, K/J while
typing, default blue engine widget colours, destroyed UI children and response
styling changing MIME/security/routing. Read the exact spec before edits.

### Task1: Shared HUD — game/scripts/** +client-tests/**

- [x] Red layout/behavior tests for square slots, bounded coherent panels,3tabs,
  objective, focus, hidden hits, label clutter and ownership.
- [x] Shared HudTheme/HudLayout helpers, reusable framed widgets and styled controls,
  compact header/HP/equipment, square grid,3tabs, objective/Journal, message area,
  minimap/frame, hover-only labels and themed context/tooltips/notices.
- [x] Pass pure/actual dispatch/animation and SDK build; report exact geometry and
  freeze before publication. Review shell integration read-only.

### Task2: Self-hosted shell — tools/host_world.py,tools/web/**,host tests

- [x] Red HTTP tests for branded compact response while preserving DOM controls,
  project.js injection, MIME/COOP/COEP and traversal/private-path guards.
- [x] Add host CSS/response styling, no export/engine modifications. Verify host
  suites and report URL/canvas sizing changes; review HUD screenshots later.

### Task3: Qualification — new UI native/browser route modules

- [x] Adapt ordinary-input geometry to pinned pure layout, validate3tabs/J/K and
  text capture, drag/menu/no-intent, screenshots at supported sizes. No direct data
  mutation or browser test bridge. Root integrates generic qualifier helpers.

### Task4: Root delivery

- [x] Archive previous candidate source, stage into owned cached candidate, run all
  source suites, publish native/Web and inspect real screenshots.
- [x] Run gesture/earned receipt/reconnect/reload/server restart/UI/shell checks;
  resolve concrete defects and freeze final source/artifact hashes.
- [x] Latest-data-safe handoff and3Windows cycles; verify live host, document scope,
  preserve uncommitted work and update memory.
