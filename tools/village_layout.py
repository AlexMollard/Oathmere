"""Authored Willowmere dressing: (kind, x, z, yaw[, scale]) in metres, +Z north.

Append new rows at the end: a record's ID is FIRST_ID plus its row number, so
reordering renumbers saved identities. Scale is a number or an (x, y, z) triple.
Points that collide with lanes, rooms, residents or resources are reported and
omitted by village_props.compose, never relocated.
"""

PLACEMENTS=(
 # Market green: extra stalls, benches around the well, goods waiting to be sorted.
 ('stall_blue',-3.6,4.9,180),('stall_ember',6.0,-0.2,90,.95),
 ('bench',-5.5,0.6,90),('bench',3.9,3.4,200),
 ('barrels',6.6,5.3,20),('crates',-5.3,-0.3,0),('sacks',6.7,1.6,15),
 ('lantern',-5.9,5.5,0),('lantern',6.6,5.6,0),('lantern',3.4,-5.5,0),('lantern',-5.9,-5.0,0),
 # Copper Kettle frontage and yard.
 ('woodpile',-16.7,-2.6,90),('block',-16.4,-5.0,40),('bench',-12.0,0.8,0),('barrels',-16.4,-0.4,0),
 ('handcart',-12.4,-7.9,10),('lantern',-8.5,-6.3,0),('trough',-9.3,-8.4,0),('sacks',-16.3,-7.4,60),
 # Village Store and forge frontage.
 ('crates',16.3,-3.2,0),('hay_bales',16.7,-0.7,0),('handcart',12.0,-8.0,200),('barrels',16.5,-5.9,0),
 ('timber',12.3,-10.2,5),('lantern',8.5,-6.4,0),('sacks',9.2,-8.8,30),
 # Willow Cottage: kitchen beds, hives and the washing line.
 ('garden',-5.7,12.0,0),('garden',-5.7,13.7,0),('garden',7.7,12.0,0),('garden',7.7,13.7,0),
 ('beehives',-5.9,16.4,90),('scarecrow',-5.7,15.4,0),('washing',-4.2,19.6,0),('woodpile',4.2,17.6,90),
 ('bench',2.0,8.6,0),('lantern',-2.4,9.4,0),('lantern',2.4,9.4,0),
 # Willow Mere bank: a pulled-up boat, fishers' goods and seats facing the water.
 ('rowboat',-9.0,19.2,90),('bench',-9.4,12.6,270),('barrels',-9.6,9.7,0),('timber',-9.0,22.0,90),
 ('bench',-19.0,26.4,180),('rock_cluster',-29.6,12.0,20,1.2),('rock_slab',-8.6,24.6,0),('block',-10.2,25.6,0),
 # Western paddock and garden strip.
 ('haystack',-26.0,-6.0,0),('hay_bales',-28.5,-6.5,0),('trough',-23.0,-8.5,0),('scarecrow',-26.0,4.0,0),
 ('garden',-30.0,4.0,0),('garden',-30.0,5.7,0),('garden',-27.5,-1.5,0),('garden',-27.5,0.2,0),
 ('fence',-31.0,-11.0,0),('fence',-29.0,-11.0,0),('fence',-27.0,-11.0,0),('fence',-25.0,-11.0,0),('gate',-23.0,-11.0,0),
 ('fence',-32.0,-9.0,90),('fence',-32.0,-7.0,90),('fence',-32.0,-5.0,90),('fence',-32.0,-3.0,90),
 ('woodshed',-31.0,-16.0,0),('washing',-22.0,-13.5,0),('rock_boulder',-34.5,-5.0,60,1.3),
 # Eastern meadow, south-east yard and the road to the quarry.
 ('haystack',23.0,-8.5,0),('hay_bales',26.0,-9.5,0),('rock_cluster',31.0,-8.0,200,1.15),('block',21.0,-5.0,10),
 ('woodshed',30.5,-3.0,90),('woodpile',33.0,-12.0,0),('barrels',20.5,-11.0,0),('signpost',17.6,-1.0,30),
 # Quarry workings.
 ('timber',22.6,9.4,0),('handcart',29.8,11.6,95),('toolrack',19.0,17.8,90),('barrels',21.6,20.8,0),
 ('sacks',26.0,11.3,0),('crates',30.8,15.6,0),('rock_boulder',27.0,22.0,10,1.4),('rock_cluster',20.5,22.5,0,1.1),
 # South road: lanterns for arrival at dusk, wayside rocks, a cart in the verge.
 ('lantern',3.0,-16.0,0),('lantern',-3.0,-16.0,180),('lantern',3.0,-24.0,0),('lantern',-3.0,-24.0,180),
 ('lantern',3.0,-32.0,0),('lantern',-3.0,-32.0,180),('rock_cairn',3.6,-37.0,0),('handcart',5.6,-27.5,70),
 ('haystack',-6.0,-30.0,0),('rock_slab',-5.0,-20.0,40),('rock_boulder',6.0,-19.0,90,1.1),('bench',-3.2,-12.2,90),
 # North lane.
 ('lantern',2.8,22.0,0),('lantern',-2.8,30.0,180),('woodpile',4.0,29.0,90),('rock_cairn',3.4,36.0,0),
 ('rock_slab',-4.0,34.0,10),('rock_boulder',5.5,33.0,200,1.2),
 # Scattered stone for variety: different sizes and silhouettes across the meadows.
 ('rock_cluster',-17.0,-17.0,10,1.0),('rock_slab',-13.0,-12.5,100),('rock_boulder',-24.0,-19.0,230,1.0),
 ('rock_cluster',-36.0,15.0,90,1.3),('rock_slab',-33.0,22.0,40,1.1),('rock_boulder',-15.0,31.0,160,1.2),
 ('rock_cairn',-34.0,33.0,0),('rock_cluster',14.0,31.0,300,1.0),('rock_boulder',22.0,30.0,70,1.5),
 ('rock_slab',30.5,32.5,15,1.2),('rock_boulder',36.0,-18.0,200,1.3),('rock_slab',14.0,-18.0,10),
 ('rock_cluster',9.5,-24.0,170,1.1),('rock_boulder',-11.0,-26.0,0,1.0),('rock_cairn',-20.0,-28.0,0),
 ('rock_slab',24.0,-26.0,100,1.2),('rock_cluster',-30.0,-30.0,150,1.4),('rock_boulder',34.0,-34.0,40,1.2),
 ('rock_slab',-28.0,33.0,260,1.0),('rock_boulder',28.0,36.0,120,1.1),('rock_cluster',-8.0,-36.0,45,1.0),
 # The Scar: a stepped quarry face with a mine mouth, rails, a crane and the crew's yard (face looks west, yaw 270).
 ('quarry_cliff',37.2,10.3,270),('mine_adit',37.2,18.2,270),('quarry_cliff',37.2,26.1,270),('ore_cart',33.2,13.0,270),
 ('scaffold',34.2,10.2,270),('crane',28.4,20.8,0),('rubble',33.6,20.6,0),('rubble',31.0,6.0,40),
 ('stone_blocks',25.0,21.0,10),('stone_blocks',23.8,17.4,0),('quarry_hut',18.0,26.0,90),('lime_kiln',33.5,3.4,0),
 ('rock_cluster',41.0,12.0,100,1.8),('rock_cluster',41.0,21.0,60,1.9),('rock_boulder',39.0,5.0,10,1.6),('rock_boulder',44.0,27.0,200,1.7),
 ('lantern',25.0,12.8,0),('lantern',31.4,18.4,180),('lantern',24.6,20.2,0),('barrels',31.0,23.6,0),('crates',34.0,8.4,0),
 # New village houses and a chapel; doors face the lanes (yaw 0 faces +z, 90 faces +x, 270 faces -x).
 ('chapel',-18.0,-23.0,90),('cottage_timber',12.0,14.0,270),('cottage_tall',15.0,22.0,90),('cottage_tall',24.0,-33.0,0),
 ('cottage_timber',-21.0,-33.0,90),('cottage_plain',18.0,-21.0,180),('cottage_plain',-34.0,1.0,0),
 ('granary',-13.0,-19.0,90),('granary',10.0,-19.0,90),
)

# (variant, x, z, scale). Tree IDs are FIRST_ID(98800) plus the row number; append only.
TREES=(
 # Birch groves soften the south approach and the northern meadow.
 ('birch',-14.0,-30.0,1.0),('birch',-17.0,-32.0,1.15),('birch',-12.0,-33.5,.9),('birch',14.0,-33.0,1.1),
 ('birch',17.0,-30.0,.95),('birch',12.0,-35.5,1.2),('birch',-24.0,33.0,1.0),('birch',-26.5,31.0,1.1),
 ('birch',22.0,33.0,1.05),('birch',25.0,31.0,.9),('birch',-33.0,18.0,1.0),('birch',-35.0,12.0,1.15),
 # Old orchard in the western field.
 ('apple',-36.0,9.0,1.0),('apple',-33.0,9.0,1.1),('apple',-36.0,13.0,.95),('apple',-33.0,13.0,1.0),
 ('apple',-36.0,17.0,1.05),('apple',-33.0,21.5,.9),('apple',-36.0,21.5,1.1),
 # Windbreak firs along the far north and south edges.
 ('fir',-20.0,37.0,1.1),('fir',-14.0,38.0,1.25),('fir',-7.0,37.5,1.0),('fir',7.0,38.0,1.2),
 ('fir',14.0,37.0,1.05),('fir',22.0,38.0,1.3),('fir',-24.0,-37.0,1.2),('fir',-18.0,-38.0,1.0),
 ('fir',18.0,-37.0,1.15),('fir',24.0,-38.0,1.3),('fir',30.0,-37.0,1.0),
 # Ash along the water and the quarry track.
 ('ash',-30.0,16.0,1.1),('ash',-30.0,24.0,1.0),('ash',33.0,10.0,1.15),('ash',34.0,17.0,1.0),('ash',27.0,-3.0,1.1),
 # Extra oak shapes fill the gaps between the old oaks.
 ('oak_broad',-19.0,-5.0,1.0),('oak_old',-21.0,2.0,.95),('oak_broad',22.0,-1.0,1.0),('oak_tall',24.0,4.5,1.05),
 ('oak_old',-6.0,-26.0,1.0),('oak_tall',8.0,-28.0,1.1),('oak_broad',-13.0,-15.0,.9),('oak_old',16.0,-13.0,1.0),
)
