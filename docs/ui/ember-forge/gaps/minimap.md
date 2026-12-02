# Minimap gap audit (Ember Forge)

Mockup: RsMinimap.dc.html, default gauges = "sockets" (forged ring map, N compass stud, world-map stud,
region plate, health gem, run-energy gem that toggles walk/run). Variants arcs/channels/vials/chips are
props of the same file and are ignored; RsMinimapFade/Gauges/Options/Plate/Rose/Shield were not audited.
Game owners (all under `game/scripts/`): OathmereMap.cs, VillageMapLayout.cs, ActivityUiLogic.cs,
OathmereActivityHud.cs, HudLayout.cs, OathmereSocialMap.cs.
Server truth: World.cpp:1439-1469 (run energy), :1541 (maxHp 100), :1607 (movement snapshot).

## 1. Element table

| Element | Mockup detail | Cat | Notes |
|---|---|---|---|
| Forged ring and circular map disc | 236x204 box, disc r79 at (144,92), clipPath | Presentational | Game panel is a rectangle: `FramedPanel` 144x162 (OathmereMap.cs:49; HudLayout.cs:32, 88px compact). Map is built from rectangular `Panel` images clipped by a rectangular `mapPathClip` (:67). A circular clip is a renderer question: not verified that `Ui.SetClip` can mask to a circle. |
| Map content (ground, roads, buildings, pond, resource dots, gold pins) | static sample art | Backed | Features from world.json bounds/water/buildings/resources/dressing (OathmereMap.cs:55-79), road texture `world-paths.png` (:63-69), gold pins from landmarks/stations/NPCs (:80-102). Mockup art is a static drawing, not data. |
| Player position marker | fixed centre | Backed | `MapPlayer()` (OathmereMap.cs:109), white dot + gold halo (:104,199). View re-centres on the player every update (:174). |
| Player facing arrow | white arrow pointing up | Missing | Game marker is a dot with no heading. `Actor.Facing` exists (OathmereClient.cs:48) but is not read by the map. |
| Objective marker (teal triangle) | quest target on disc | Missing | `TryJourneyDestination` gives the world point (OathmereJourney.cs:26) and the Atlas "Objective" button uses it (OathmereMap.cs:140), but the minimap draws only the player, a picked destination (:200) and party markers (:201). |
| Ring ticks, E/S/W letters, rivets | decorative | Presentational | Pure art. |
| N compass stud, "Click to face north" | button at top of ring | Missing | Map is fixed north-up (+Z at top, `TryWorldPoint` VillageMapLayout.cs:16), so the stud is static. Its action needs a camera API: the only reset is Home -> `DefaultYaw` 225 (OathmereClient.cs:381; PerspectiveCameraMath.cs:7), which is not north-facing. Yaw is otherwise driven by arrows and middle-drag (:382,385-402). |
| World-map stud (M) | opens atlas | Backed | `SetMapExpanded(true)` (OathmereMap.cs:110); M key already toggles it (:132). Replaces today's click-the-title-strip (:153) and "MAP [M]" caption (:49,194). |
| Region plate "WILLOWMERE" | bottom plate, Cinzel | Backed | `CurrentRegion` / `RegionAt` (OathmereMap.cs:40,173). Today it is written into the top-left `titleText`; port must retarget it. Regions: 9 in world.json. |
| Health gem number | "100" | Backed | `Health`/`MaxHealth` (OathmereClient.cs:13), combat-aware `LocalPresentedHealth` (:772). Server maxHp is 100 (World.cpp:1541). |
| Health gem fill (drains from top) | rect clip | Backed | `HudLayout.HealthFill` (HudLayout.cs:51). |
| Heart / bolt icons | small SVG | Presentational | Art only. |
| Run-energy gem number | "72" (no % on gem) | Backed | `RunEnergy` 0-100 int (OathmereActivityHud.cs:9,77); server stores units/20 (World.cpp:1607). |
| Run-energy gem fill | clip by energy | Backed | Same data; game has no gem, only text (OathmereActivityHud.cs:123). |
| Run gem click toggles RUN/WALK | local `running` state | Backed | `SendRunCommand(!RunEnabled)` (OathmereActivityHud.cs:66,69-73); packet `RunPacket` (ActivityUiLogic.cs:23); server honours it (World.cpp:1441). |
| RUN / WALK / LOW label | label under bolt | Backed | `MovementText` (ActivityUiLogic.cs:22); skin text "Run 72%" / "Walk 72%" (OathmereActivityHud.cs:123). |
| Run teal vs grey, bolt fill | `runColor`, `boltFill` | Presentational | Game uses `StyleTab(runToggle,RunEnabled)` (:125). |
| Gauge style variants arcs/channels/vials/chips | `gauges` prop | Presentational | Not needed once "sockets" is fixed; do not port the prop. |
| Footprint 236x204, stud/gem overhang | gems left of ring, stud top | Presentational | Replaces map 144x162 + vitals 212x80 (HudLayout.cs:31-32). Needs new layout tiers for Compact (88px map) and Tiny. |
| aria labels, hover titles, focus ring | role=img, aria-pressed | Presentational | Game has no accessibility tree; keyboard focus is Tab-driven `keyboardUiMode` (OathmereClient.cs:374). |

Tally (20 rows): Backed 10, Presentational 7, Missing 3 (facing arrow, objective marker, N-stud action).

## 2. In the game today, NOT in the mockup (port would drop them)

1. **Click-to-walk on the minimap**: left click inside the map viewport sends a `move` command and drops the ground marker (OathmereMap.cs:153). A circular hit area must keep this.
2. **Right-click preview**: right click opens the Atlas focused on that point and selects it as destination (OathmereMap.cs:155).
3. **Party member markers** on the map, up to 4 (OathmereSocialMap.cs:7,34; OathmereMap.cs:201,208).
4. **Picked-destination marker** shown on minimap and atlas (OathmereMap.cs:105,200).
5. **Resident/NPC pins** and per-pin hover names (OathmereMap.cs:89-102,125-128; labels only drawn in Atlas, :214).
6. **Player name and equipped-weapon socket** beside the map in the vitals panel (HudLayout.cs:27,31; OathmereHudTheme.cs:96,100).
7. **Exact health text** "hp / max HP" and low-health red state at <=25% (OathmereClient.cs:791-792; OathmereHudTheme.cs:99) plus the LOW HEALTH banner (OathmereActivityHud.cs:104). Gem shows only the current number, so max is lost, and the mockup defines no low-health colour.
8. **Connection line** "N online / M nearby" / "Reconnecting..." / "Offline / progress saved" under the map (OathmereClient.cs:788; HudLayout.cs:33).
9. **Atlas controls** (zoom -/+, Fit world, Find me, Objective, Travel) reachable via the title strip; the stud must open the same expanded view (OathmereMap.cs:136-149; VillageMapLayout.cs:27-30).
10. **Minimap suppression** while a compact overlay is open (OathmereMap.cs:171) and compact 88px map size (HudLayout.cs:32).
11. **Social label obstacle rect** uses `hud.Map` and `hud.Vitals` (OathmereSocialLabels.cs:42); both must be replaced by the new footprint or names will draw under the ring.

## 3. Behaviour and interaction differences

- **Run toggle authority**: mockup flips local state instantly. Game is server-authoritative: it sends a packet and `RunEnabled` changes only on the next snapshot (OathmereActivityHud.cs:77). Expect one-snapshot latency; do not animate the gem optimistically without a revert path.
- **Disconnected**: `SendRunCommand` returns early when not connected (OathmereActivityHud.cs:71) and the toggle is hidden in compact overlays (:66,93). Offline state resets to `RunEnabled=false, RunEnergy=100` (:78), so the gem would read "100 WALK" offline.
- **RUN vs actual running**: label follows `RunEnabled` (preference), not `Running` (actually sprinting, :77). Mockup also conflates them.
- **LOW semantics**: mockup shows LOW only when not running and energy < 5. Game: `enabled && energy<5` -> "Low energy: walk" (ActivityUiLogic.cs:22) while the toggle is still ON. Server has hysteresis: forced walk when units < 20 (1%) until units >= 100 (5%) (World.cpp:1439-1441), so the label threshold (5) and server exhaustion (1%) differ.
- **Drain/regen**: server drains 5 units/tick while running and regens 3 units/tick (World.cpp:1466-1469); gem fill will visibly step. Display precision is whole percent (units/20).
- **Orientation**: mockup text says "facing north"; map never rotates in game, and camera default yaw is 225, so "N" is always screen-up only by map convention.
- **Hit targets**: mockup gem button is a 40px circle at left:43/top:116; N stud 28px and map stud 30px overlap the ring. Game input arbitration is rect-based (`Contains`, OathmereMap.cs:151); stud/gem hits must be excluded from the click-to-walk path or each click both toggles and walks.
- **Atlas open**: M key and stud both open it; Esc closes it (OathmereMap.cs:132). Clicking the title strip opens it today and will stop doing so if the strip disappears.
- **Pointer blocking**: minimap is not in `PointerOnHud()` (OathmereClient.cs:767) because `HandleMapInput` consumes clicks itself; a new circular widget needs its own consumption or camera/world clicks leak through.

## 4. Sample-data warnings

- Health 100/100 and energy 72 are plausible: server maxHp is 100 (World.cpp:1541), energy is an integer 0-100.
- "WILLOWMERE" is a real region; the other 8 regions (Rookwood, Greywatch Reach, Slate Hills, Willowfen, Eastmere Quarry, Briar Downs, Old King's Road, Blackmere) must fit the plate width (104px at Cinzel 10px). "Old King's Road" and "Greywatch Reach" are 15-16 characters and may not fit.
- Aria text "you are near the square, facing north" is invented; there is no square/heading data (nearest landmark is "Market green", world.json landmarks).
- Map art (building boxes, two roads, one pond, three yellow pins, teal marker) does not match the Willowmere layout; real data has many buildings, a path texture, resources and dressing (OathmereMap.cs:55-79). Do not treat the drawing as a spec for density, scale or colour. Game minimap zoom is world span / 80 (OathmereMap.cs:174); the visible window per pixel was not measured, and the game viewport is 132x136 (VillageMapLayout.cs:25 on a 144x162 panel), so a larger disc changes it.
