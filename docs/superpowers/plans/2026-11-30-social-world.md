# Social world implementation

Design: ../specs/2026-11-30-social-world.md. Use the existing dedicated transport;
no engine P2P or new engine feature is needed.

- [x] Inspect present player presence, UI focus and final-hit reward policies.
- [x] Agree a bounded server/client command, event and snapshot contract.
- [x] Implement authoritative chat, parties, presence and cooperative rewards.
- [x] Implement chat UI, speech bubbles, context actions and party markers.
- [x] Integrate focus/layout/lifecycle hooks; review trust and privacy boundaries.
- [x] Run focused protocol, reward, lifecycle, input and layout tests.
- [x] Publish matching Vulkan/WebGPU packages (Native `0fedc4fd`, Web `51984892`;
  frozen inputs and complete inventories verified).
- [x] Play mixed Nearby/World/Party exchange, invite, mute, greeting and native
  disconnect/rejoin on that exact package pair.
- [x] Verify actual names/header/focus controls and normal/compact social captures.
- [x] Complete the ordinary earned starter loop, solo dodge, mixed pooled Warden
  rewards, Elowen turn-in and persistent browser rejoin.
- [ ] Exercise real UI chat during gathering and live multi-prepared cooperative
  stage 2→3 advancement; current coverage for these branches is server tests.
- [ ] Finish all landmark normal/compact/examine/approach checks and requalify
  the visible speech/name overlap after its fix.
- [ ] Complete the full live display-name draft/cancel/remote-update matrix.
- [ ] Finish actual shipped Windows EXE input, rejoin and clean lifecycle checks;
  startup/retained state was observed, but physical Escape stopped desktop input.
- [ ] Record evidence, update gameplay instructions, commit and push milestones.

Source/build/export evidence and remaining actual acceptance are tracked in
`../../qualification/2026-11-30-social-world-and-warden.md`. Earlier failed
attempts are retained alongside the final passed resumed quest report. Mixed
social and earned-loop outcomes are verified; the unchecked live/visual/EXE
cases above remain pending. No frame-pacing result is claimed.
