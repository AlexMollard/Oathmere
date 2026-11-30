# Lived world and Warden implementation

Prioritize gameplay readability and authored world composition before further
frame-pacing optimization. Design: ../specs/2026-11-30-lived-world-and-warden.md.

- [x] Add authoritative Warden windup, fixed-area impact and recovery without
  changing existing progression, reward or save policies.
- [x] Add terrain-following attack sigils, synchronized animation, local threat
  guidance and journal instructions through existing engine APIs.
- [x] Dress working areas, water banks and landmarks with compatible existing
  assets; preserve historical identities, terrain and navigation access.
- [x] Run focused server, client, animation and world-generation checks.
- [ ] Review integrated encounter correctness and resolve findings.
- [ ] Build and play the encounter on Vulkan and WebGPU; inspect normal and
  compact HUD, village, banks, Greywatch and Warden arena.
- [ ] Commit and push verified milestones and the latest engine pin to master.

Acceptance: moving clear avoids the slam, remaining inside takes one hit,
death/reconnect clears stale presentation, recovery offers a readable opening,
and new scenery has Examine without obstructing travel or interactions.
