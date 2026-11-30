# A lived-in route and readable Mire Warden

Alex's direction is gameplay and graphics first; further optimization is deferred.
The existing gather, smelt, forge, prepare, fight and return adventure remains the
backbone. Improve its encounter, visual destinations and guidance together.

## Encounter

The Warden retains ordinary strikes. Every third eligible retaliation starts a
Mire Slam: a fixed amber ground sigil warns for 1.2 seconds, the marked area is
hit once, then the Warden recovers for one second. The 1.8 m danger radius lets a
walking player escape. Impact applies 18 base damage through existing defense
rules to connected players inside the area, independently of their current action.
Stopping alone gives no immunity. The server owns timing, targets and damage.

Snapshots expose a sequenced attack phase, marked point/radius and authoritative
start, impact and recovery ticks at 20 Hz. Clients render a terrain-following
shape, readable warning/countdown, animation anticipation and impact/recovery.
Death, despawn and unload clear the effect. Reconnect never reapplies an impact.
Teach moving clear through the existing journal/objective and activity HUD.
Preserve quest stages, rewards, skills, food and inventory policies.

## World presentation

Reuse the coordinated licensed environment kit. Compose working arrangements
around Willowmere residents/stations, broken-up planted banks with access gaps,
visible Greywatch road landmarks and a purposeful Warden approach/clearing.
Give damp banks, worked ground, quarry shoulders and meadow distinct material
roles without globally darkening the scene. Keep all existing identities,
terrain heights, doors, station reach and resident routes. Every new visible
prop needs an interaction or Examine identity; every new tree must be cuttable.

## Acceptance

- Complete the existing starter adventure with preparation, readable slam dodge
  and unchanged rewards; show injury and recovery clearly.
- Verify impact tick boundaries, inside/outside players, Stop, death, respawn and
  reconnect against authoritative server state, with no duplicate damage.
- Inspect normal-camera warning/impact on both Vulkan and WebGPU, including
  uneven ground and effect cleanup; use shape/text as well as color.
- Capture the square, bank, Greywatch approach and Warden clearing on both
  backends. Each needs a recognizable destination and a clear walking route.
- Keep world identity, clearance, tree depletion/regrowth and interaction checks
  passing. Fix the observed overlapping location/status text at both UI sizes.

Work is split between authoritative combat, client presentation, world authoring
and HUD guidance. Commit and push verified milestones to both `master` branches;
the damaged main-host save remains stopped and untouched.
