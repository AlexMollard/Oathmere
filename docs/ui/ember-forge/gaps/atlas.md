# Gap audit: World map / Atlas (RsAtlas)

Game owners: `game/scripts/WorldMapView.cs` (WMV), `OathmereMap.cs` (OM), `OathmereSocialMap.cs` (OSM), `VillageMapLayout.cs`, `OathmereJourney.cs` (OJ). Data: `game/assets/world/world.json` (`bounds`, `regions`, `landmarks`, `stations`, `resources`, `warden`).
Line numbers are per file.

## Part A. Element table

| Element | Mockup detail | Category | Notes |
|---|---|---|---|
| Window chrome, title "ATLAS" | Panel + icon + heading | Presentational | Game title is "OATHMERE / WORLD ATLAS" in Cinzel (OM:194, `Ui.SetText(minimapTitle,...)`). |
| Close X "(M)" | Button | Backed | `mapCloseButton` (created OM:106, handled OM:137), M toggles (OM:132), Esc closes (OM:132). |
| "Find a place" search box | Text input | Missing | No search. Data to feed it exists (`mapLocations` names, OM:36/52-102) but there is no input handling or result list. Client-only work. |
| Map ground, forests, hills, water, roads, grid, vignette | Hand-drawn SVG | Presentational | Game draws data-driven rectangles: water, buildings, resources, dressing (OM:61-79) plus a painted `world-paths.png` (OM:67-68). The mockup's ellipses are not world data. |
| Map extent / projection | +-105 on both axes, stretched to 812x612 | Presentational (wrong) | Real bounds are +-120 (world.json `bounds`). Game scales uniformly: `Scale = min(W/width, H/height) * zoom` (WMV:16). The mockup stretches X and Y independently (`px`, `py`). |
| Map orientation | -z at top ("Rookwood" NW at z -96) | Missing (verify) | `WorldMapView.Pixel` draws +z UP (WMV:19: `rect.Y+rect.W/2-delta.Y`), so Rookwood (z -120..-40) renders at the BOTTOM-left in game. Authored names conflict: "Greywatch Reach, northern road" sits at z -120..-40, but landmark "North gate" is at z +34.5. Confirm which way is north in-game before porting (cannot run the game from here). |
| Region labels (8) | Cinzel caps at fixed spots | Backed | `regions` in world.json: 9 regions with bounds + description (OM:56-59). Mockup omits Willowmere and uses hand-placed positions; game places labels at region centres and only when zoom < 2 (OM:214, `LayoutMapLabels`). |
| Markers (13 places) | Round/square icons, count badges | Backed (data) / Missing (kind) | Names/positions come from `landmarks` + stations + resources (OM:80-102). There is no `kind`/category field on `MapLocation` (OM:27-35 has Name, Description, Region, Target only), so Village/Boss/Mining/Woodcutting must be derived from names or target ids. |
| Marker count badges "3" | Cluster counts | Missing | Game has one pin per landmark (each willow bank / outcrop is its own pin, targets 1-23). Clustering is new logic. |
| Selected marker ring, aria-pressed | Cream ring | Backed (state) | `MapSelectionName` (OM:114-124, `SelectMapDestination`). Ring is visual. |
| Story gold ring on Willowmere | Gold ring | Missing | The "Story" filter count is hardcoded 1. The game's real notion is the tracked journey objective (OJ:26 `TryJourneyDestination`, button "Objective" OM:140). |
| Player arrow "You are here" | White arrow | Backed | `minimapPlayer` + gold halo at `MapPlayer()` (OM:109, drawn OM:199). Mockup arrow implies heading; game draws a dot with no facing. |
| Party member marker "W" | Initial in cyan disc | Backed (marker) / Missing (initial) | Markers exist for online party members (OSM:32-41, OM:208) as plain cyan squares, no initials. |
| Zoom + / - | Two buttons | Backed | `mapControls[0..1]` (OM:138); range 1x-16x (WMV:31). |
| Centre on me | Button | Backed | "Find me" (OM:139), zooms to >=3x. |
| Legend "N - Click the map to travel there" | Hint + north arrow | Backed (partial) | Game hint text differs: "Drag to pan / Wheel or +/- to zoom / Click to select" (OM:198). Mockup's claim is wrong for the game (see Part C). |
| Filters (6): Story, Services, Willows, Copper, Places, Danger | Toggle chips with counts | Missing | No category data and no filter UI. Counts in the mockup (Services 1, Willows 4, Copper 2, Places 4, Danger 1) are hand-written and not from world.json. |
| Selected card: icon, KIND, name | e.g. VILLAGE / Willowmere | Backed (name) / Missing (kind) | Name = `MapSelectionName` (OM:121). `kind` has no source (see Markers). |
| Selected card: description | One sentence | Backed | `Description` from world.json (OM:19,122 `mapSelectionDescription`). Mockup invents "Home. The village guide, smithy and bakery..." for Willowmere (real region text: "A warm hearth and a place to begin."). |
| Selected card: distance | "103 m", "You are here" | Backed | `Distance(player, destination)` rounded, live (OM:194-195). Mockup distances are static and measured from the origin, not the player. |
| Selected card: Danger tag | Red triangle | Missing | No danger flag in data. Warden has its own landmark (id 202); slime does not. |
| HERE row (up to 4 chips) | Elowen, Furnace, Anvil, Bakery, Supply... | Missing | No landmark-to-contents link. Chip labels copy landmark descriptions (e.g. Furnace "Smelt 2 ore + 1 log"). Needs a spatial query (stations/residents/resources within radius) or authored data. |
| "Set waypoint" | Button | Backed (as select) | Selecting a place sets the single destination (`MapHasDestination`, OM:114-123) and draws a marker (OM:200). There is no separate persistent waypoint. |
| "Travel here" | Button | Backed | "Travel" button sends `move` to the destination and closes the atlas (OM:141). Disabled until a place is selected ("Select place", OM:196-197). |

## Part B. In the game today, NOT in the mockup (the port would drop these)

- **Fit world** button (OM:139, `Focus(center, 1)`).
- **Objective** button: jumps to and selects the tracked story goal (OM:140, OJ:26,42).
- **Drag to pan** (>6 px threshold) and **mouse-wheel zoom** at the cursor (OM:145-147).
- **Right-click inspect** (selects without panning, OM:149) and **right-click on minimap opens the atlas on that point** (OM:155).
- **Region click -> trail waypoint**: clicking a region label travels to "<Region> trail" landmark; Willowmere goes to (0.5, -9.5) (OM:116-120).
- **Resident pins (14 residents with landmarks, plus Elowen)**, station pins (furnace, anvil, bakery, contracts), Slime meadow, Elowen, Market green, Arrival, North gate, Quarry (OM:80-102; world.json `landmarks`). The mockup has none of the lived-world pins (Rookwood Lodge, King's Rest, Briar Croft, Eastmere Office, Greywatch Wardens, Nessa's Netmaker House, Blackmere Ferry House) and drops Slime meadow.
- **Hover name** under the cursor (`MapHoverName`, OM:134) and **zoom-dependent labelling**: regions at zoom < 2, places at zoom >= 2, collision-avoiding label placement (OM:203-232, WMV:50-70).
- **Destination marker** and "N m away ... Select Travel to walk" copy (OM:194-195).
- **Compact atlas** layout and one-line legend (`layout.CompactAtlas`, OM:198).
- **Minimap mode** (non-expanded): click-to-walk, region title, M label (OM:151-153). Out of scope here but shares this code.

## Part C. Behaviour and interaction differences

- **Click**: mockup legend says "Click the map to travel there". In the atlas a click only SELECTS (OM:148); the player must press Travel (OM:141). Minimap (not atlas) clicks walk immediately (OM:151-153). Keep game behaviour or the mockup legend is a lie.
- **Static vs interactive map**: mockup has fixed 1x view; game pans (drag) and zooms 1x-16x with labels changing by zoom.
- **Selection source**: mockup selects only markers. Game selects markers, region labels, or any ground point (falls back to `RegionAt`, OM:40,123).
- **Markers**: mockup markers are buttons with focus/aria. Game picks via label rectangles (`HoverMapLocation`, OM:125-127), not per-pin buttons; pins are tiny gold squares (Feature(...Gold), OM:94).
- **Layering**: opening the atlas closes skills, backpack, wardrobe (OM:110-113 `SetMapExpanded`), hides the social dock fullscreen (OathmereSocial.cs:55 `socialDockFullscreen`).

## Part D. Sample-data warnings

- **Bounds**: mockup +-105; world is +-120. Features at x/z beyond 105 (Blackmere Ferry House 102,110; ferry keeper 102,110.5) fall off the mockup map.
- **Counts**: real willow banks are 17 in 5 clusters of 3 (village 1-3, Willowfen 6-8, Rookwood 9-11, Briar 12-14, Blackmere 15-17) and copper outcrops 8 (2 by the village at 23.5,13.5 / 27.5,17.5; 18-20 Slate Hills; 21-23 Eastmere). The mockup omits the village willow cluster and the two village outcrops, and the "Copper Scar 3 outcrops" and "Slate Hills outcrops" markers describe the same ore twice.
- **Positions**: mockup Rook Pool (-88,-66) vs real (-88,-70); Briar grove (-66,80) vs (-68,83); Blackmere shore (98,96) vs (95,94). Greywatch (-2,-87), Copper Scar (75,-71), Warden (31.5,-28.5) match. Warden is really at 31.5,-26.5; the landmark is the "approach".
- **Distances** are from (0,0). Real distance is from the live player; spawn is (0.5,-9.5), so the Warden approach is ~36 m, not 42 m.
- **Kinds** ("Mining site", "Landmark", "Boss", "Woodcutting") and **Services** grouping are invented labels.
- **Furnace/Anvil/Bakery/Supply chip text** is shortened from world.json descriptions ("Forge a blade from copper bars." not "forge blades").
- Mockup party member "Wren, at Copper Scar" would show as region "Slate Hills" via `RegionAt`; Wren is also a resident NPC name.

## Tally

24 rows: Backed 14 (4 of them partial or mixed: markers, party marker, legend, card name/kind), Presentational 3 (chrome, ground art, projection/extent), Missing 7 (search, orientation check, count badges, story ring, filters, danger tag, HERE row). Top risks: vertical orientation may be flipped vs game (+z up); filters/kind/HERE need data that does not exist; the mockup drops pan, wheel zoom, Fit, Objective, lived-world pins and trail-waypoint behaviour.
