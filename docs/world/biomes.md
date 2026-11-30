# Oathmere biomes

The world follows the supplied latitude/coast/inland/wetland/rain-shadow/highland
chart through climate families, then local soil, exposure and drainage. Willowmere
and its surrounding countryside share a temperate regional climate at latitude
48 degrees and a base elevation of 350 metres. A 240–400 metre playable area cannot
span the equator and an ice cap. Its modest quarry hills expose mineral soil and
pine heath within that climate.

![Authored Oathmere habitats, waterways and existing tree placements](../images/oathmere-biome-plan.png)

This is a map of authored source data, not a gameplay screenshot. Habitat colours
blend across the authored region edges. Dots mark existing cuttable woodland;
the purple clearing marks the failed Warden wards. Regenerate it after changing
the world with `py -3.13 tools/render_biome_map.py --output docs/images/oathmere-biome-plan.png`.

`tools/world_biomes.py` contains a pure authoring model and fixed geographic
regions. Temperature bands, a 0.0065°C/metre cooling coefficient and normalized
moisture thresholds are gameplay authoring approximations. They provide causal
direction and consistent art guidance rather than a calibrated ecological forecast.

## Contract

- `classify(latitude,elevation,moisture,continentality=.35,rain_shadow=0,
  coast='inland',wetland=False)` accepts absolute elevation in metres, latitude
  in degrees, normalized moisture/continentality/rain shadow, and west/east/inland
  coastal influence. Nonfinite numeric inputs raise `ValueError`.
- `compose(world)` updates only `biomeClimate` and owned `oathmere:*` entries of
  `biomeRegions`. Custom region IDs survive. Composition is idempotent; existing
  actors, resources, quests, water, terrain, paths and identities remain unchanged.
- `sample(world,x,z,elevation)` receives the actual rendered terrain Y from its
  caller. It adds the climate's base elevation for cooling. It never imports or
  samples another terrain surface. The serialized terrain remains authoritative.

Queries return JSON-compatible dictionaries: `biomeId`, `baseBiomeId`, `habitatId`,
`fantasyId`, `temperature`(°C), `moisture`(0..1), `climateMoisture`, `latitude`,
absolute `elevation`, `terrainTint`(RGB multipliers), `grassDensity`(0..1),
`treeFamily`, `regionWeights`, `treeWeights`, `wetlandWeight` and `fantasyWeight`.
Tint, density and moisture blend continuously across ecotones. Discrete IDs name
the dominant family; consumers can use the normalized weights for art transitions.

| Tree family | Existing visual role |
|---|---|
| A / B | Pines; sheltered and exposed regional variants |
| C | Broadleaf woodland; existing bank willows retain their own bindings |
| D | Optional twisted mire trees inside the authored Warden polygon |
| none | Climate does not support the forest canopy |

The classifier includes tropical wet/dry forest, woodland and scrub; subtropical
forest/woodland/scrub; Mediterranean vegetation; temperate wet forest/woodland and
steppe; boreal forest; cold/polar/hot/extreme deserts; tundra and ice; and tropical,
subtropical, temperate and polar wetlands. Local exposure cannot override an ice
cap with village grass or broadleaf trees.

## Authored geography

The nine existing named regions provide habitat bounds with10metre ecotones.
Rookwood is sheltered woodland; Willowmere is cultivated; Briar is pasture and
woodland; Greywatch, the King's Road and the quarries favour exposed pine heath.
Willowfen and Blackmere contain wet woodland. Wetland requires both an authored
water-margin region and proximity to an existing water body, with ground close
enough to its local water table. A high bank stays dry. Water polygons are never
expanded or flooded by this module.

Rain shadow describes a real upstream mountain barrier supplied by the author.
Current local rain shadow is zero: a 15 metre hill does not create a desert. New
climate provinces should change authored climate data at geographic scale.

Fantasy overlays retain the underlying climate family: the western ward stone
shelters a greener margin, Greywatch's existing memorial carries an oathscar, and
the failed Warden clearing is mirebound. Their effects fade inside fixed bounds;
they create no resources, collisions, quests or additional height surface.

Background: [NASA Mission: Biomes—temperate forest](https://science.nasa.gov/kids/earth/mission-biomes/biotemperate/)
describes temperate seasons and broadleaf vegetation. [NOAA's rain-shadow glossary](https://forecast.weather.gov/glossary.php?word=rain+shadow)
explains reduced precipitation on a mountain barrier's lee side. Numeric game
thresholds and the fantasy interpretation are Oathmere authoring choices.
