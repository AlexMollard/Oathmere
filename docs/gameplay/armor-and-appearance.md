# Armor and appearance

You have eight equipment slots: weapon, offhand, head, body, hands, legs, feet and
trinket. Each piece equips independently. Defeating rats, hounds and boars supplies the
leather sets, ore supplies the metal ones, and Elowen sells ranger gear for coins.

**Block** is the share of a hit your gear turns away. It adds up across every slot
to at most 75%, and a hit that lands always deals at least one damage.

| Piece | Copper | Iron | Steel | Ranger | Houndhide | Boarhide |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Head | 4% | 6% | 8% | 3% | 4% | 6%, +1 damage |
| Body | 8% | 11% | 14% | 5%, +1 damage | 8%, +2 damage | 10%, +3 damage |
| Legs | 6% | 8% | 10% | 4% | 6% | 8%, +1 damage |
| Hands | 3% | 4% | 5% | 2%, +1 damage | 3%, +1 damage | 4%, +1 damage |
| Feet | 3% | 4% | 5% | 2% | 3% | 4%, +1 damage |
| Shield | 6% | 8% | 10% | | | |
| Trinket | 2%, +1 damage | 3%, +2 damage | 3%, +3 damage | | | |

| Weapon | Copper damage | Iron damage | Steel damage | Time between swings |
| --- | ---: | ---: | ---: | ---: |
| Dagger | 7 | 15 | 23 | 1.1 s |
| Sword | 10 | 22 | 34 | 1.6 s |
| Mace | 14 | 30 | 46 | 2.2 s |

Copper and ranger gear need no Combat level. Iron and houndhide need Combat 10.
Steel and boarhide need Combat 20. Axes and pickaxes never need one. See [skills and recipes](../skills-and-unlocks.md)
for how each piece is made.

Metal plate is worn over your ordinary clothes; leather replaces them. A helm or
hood covers your hair.

## Elowen's supplies

Elowen sells a reed rod for 4 coins and the ranger set while you stand within two
metres of her: hood 8, coat 14, leggings 10, gloves 6 and boots 6. Buying grants no
experience. You need backpack space for the purchase; a refused purchase spends no
coins.

## Appearance

Appearance has six choices: body type (0–1), hair (0–5), skin (0–3), hair color
(0–3), clothing (0–1), and beard (on/off). Existing profiles start at choice zero
for each numbered choice, with the beard off. The server saves applied appearance
and equipment across reconnects and restarts. Other nearby players see your
appearance and equipped items; your backpack and progression remain private.

Each client sees its own traveller first and up to 63 other travellers within
the interest radius, chosen nearest first with player ID breaking distance ties.
The host accepts at most 128 connections and continues simulating all connected
travellers. This connection bound is not a tested load-capacity claim. The
64-traveller presentation limit keeps dense armored views within the existing
64 KiB network-message contract, including the permitted 256 visible ground drops.

The server accepts the complete six-field `appearance` object atomically and
rejects extra fields, fractions, invalid types, or out-of-range choices. Purchases
use `trade` with Elowen's ID `101` and a catalog item ID. Armor removal uses an
`unequip` command with `equipment` naming its slot and an optional numeric
backpack `slot` destination. Legacy weapon removal packets remain supported.
