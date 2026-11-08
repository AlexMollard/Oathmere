# Armor and appearance

Elowen sells ranger equipment for earned coins while you stand within two metres
of her. Buying supplies grants no experience. You need backpack space for the
purchase; a refused purchase spends no coins.

| Supply | Equipment slot | Price | Defense |
| --- | --- | ---: | ---: |
| Ranger hood | Head | 8 | 1 |
| Ranger body | Body | 14 | 2 |
| Ranger legs | Legs | 10 | 1 |
| Ranger boots | Feet | 6 | 1 |

Each piece equips independently alongside your weapon. Defense subtracts from
incoming hits, with at least one damage per hit. Empty armor slots use ordinary
clothing. Existing profiles keep every item and receive no free ranger armor.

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
