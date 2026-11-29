# An inhabited frontier implementation plan

> Execute with the existing qualification workflow; root owns production edits.

**Goal:** Make every region part of a visible, inhabited economy with local stories
the player can follow and affect through persistent personal progress.

**Architecture:** Author homes, work sites, clues, residents, routines and stories
in canonical world data. The dedicated server owns motion and transactional story
progress. Both clients share interpolation, dialogue and journal presentation.

**Direction:** Mara's inn has lost its bread carrier, Wren's timber feeds unsafe
quarry work, and Edda tends a memorial to the people the trade road left behind.
The same people refer to one another. Seven additional houses have continuous
furnished interiors, graded foundations and paths connecting them to work.
Populate existing sites with distinct work, resting and conversation spaces;
leave deliberate wilderness and walking aisles rather than scattering filler.

## Tasks

- [x] Author stable residents 103–116, homes 310–316, graded pads, short paths,
      furnishings and environmental clues; preserve original IDs and geometry.
- [x] Add bounded deterministic server routines with precomputed paths; pursue
      moving Talk targets safely and replicate motion to both clients.
- [x] Add three finite local stories with stable step IDs and explicit acceptance
      and turn-ins. Validate proximity, expected step and required items. Exchange
      on a replacement profile; pay once, preserve existing adventure progress.
- [x] Version and validate additive saved progress transactionally. Keep private
      story state at snapshot root and verify packet size at maximum density.
- [x] Add readable modal conversations, local story journal selection, live NPC
      Track targets and snapshot-driven resident animation. Block camera/world
      input while talking; previews and About text never issue world commands.
- [ ] Prove wrong-step/replay/insufficient-items/full-reward failures, legacy and
      new save reloads, shared resident positions with independent player stories,
      terrain/doorway/path safety, compact UI and ordinary Vulkan/WebGPU play.
- [ ] Publish matching packages, capture actual inhabited sites, qualify isolated
      host and commit each complete milestone. No main-world restore or push.

## Acceptance examples

Mara can explain the missing carrier, explicitly offer help, and direct the player
to Oren. Oren accepts two loaves only at the correct step and distance; Mara then
remembers the completed delivery and the reward cannot be repeated.

A sawyer leaves a furnished lodge to work at a timber stack. Both players see the
same movement; Talk catches up safely. One player's quarry errand never appears
in another player's private progress.

A new house has a flat foundation, a clear entrance and a furnished interior in
the same world. Its bed, stores, tools and nearby path explain its resident's life.
