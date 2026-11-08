# HUD visual polish — 8 November 2026

The shared Vulkan/WebGPU client now uses a stone, bronze, olive and parchment
theme with framed controls, square 4-by-7 backpack slots, an equipment socket and
health bar. Bag, Skills and Journal share the sidebar. K/J shortcuts respect text
editing; the small objective opens the full Journal. Hover-only world labels,
framed menus/tooltips and a compact message area leave more of the world visible.
The self-hosted page has Oathmere branding and collapsed help/technical sections.
Runtime controls, loading/error status and security headers remain available.

## Verification

- Standard source suite passed: server CTest, client layout/protocol/skills,
  actual inventory input dispatch, actual HUD skin ownership/placement, animation
  adapter and Python host/world/art checks.
- Native Vulkan: 14 ordinary-input route steps passed, covering slot swaps/holes,
  cancellation, equipment, earned gathering receipts, reconnect, tabs, objective,
  hidden-slot protection, nickname J/K capture, tooltip and context menu.
- Hardware WebGPU (AMD RDNA 4): 28 steps and 762 observed snapshots passed with no
  page or console errors. Screenshots cover Bag/Skills/Journal at browser sizes
  1440×1000, 900×800 and 640×600. Browser closed cleanly.
- Screenshots were inspected after fixing a real canvas-versus-parent placement
  defect. Skin widgets use the owning canvas and absolute resolved control
  rectangles, cover default button backgrounds, and synchronize visibility.
  A linked regression test exercises the actual skin code.
- A real server restart preserved the earned log, 10 Woodcutting XP, equipment,
  physical bag positions and the rest of the native character state exactly.
- Delivery preserved all 136 existing profiles and both ground stacks, with no
  profile relocation. The live save was backed up after stopping the owned host;
  qualification saves were never copied into the live world.

Windows publish job: `e587a775-662b-46da-8d41-33d3d8d05b28`.
Web publish job: `c5b535c5-5165-4b99-bc1a-947aa9efd88a`.
Frozen canonical/candidate game sources match across 86 files; the complete
game/server/tool/test freeze covers 138 files. Export files remain immutable;
the host styles HTML responses and injects network configuration in memory.

Machine-local reports and screenshots are in `logs/oathmere/ui-polish/`.
The three delivered Windows lifecycle runs and final live/source/header checks
are recorded in `native-package-lifecycle.json` and `final-summary.json` there.
No new engine changes, commits, pushes or submodule pin updates are part of this pass.

## Scope

This qualifies the HUD, inventory input and persistence changes on the recorded
Windows Vulkan and hardware WebGPU configuration. It is not a new full adventure,
Linux or engine-wide GPU parity run. Native physical wheel input remains outside
the control endpoint's injection capabilities. Web rendering features retain the
engine export ledger's bounded qualification scope.
