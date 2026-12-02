# Oathmere UI: Ember forge

Status: approved visual direction (Alex, 2 December 2026). Supersedes
`docs/ui/2026-11-30-ui-mockups.md` (slate, bronze and ivory).

## Source of truth

- The Oathmere UI Redesign canvas: a private claude.ai artifact (Version 38). It holds every screen at 1280×720, its 1440p (125% scale) copy, the theme sample rows and the minimap studies.
- Mockup sources in this repo: `docs/ui/ember-forge/mockups/`. These are the Runestone originals written with Runestone colours.
- `docs/ui/ember-forge/themes.js` turns those colours into theme tokens. The Ember forge result is `docs/ui/ember-forge/RsTheme.dc.html`, and the colour mapping is listed in `docs/ui/ember-forge/ember-forge-tokens.md`.

## Look

- **Materials:** blackened iron panels with a hammered texture, an ember-orange accent glow (`#fa8c42` in place of Runestone's `#7fe3d4`) and ash-white text.
- **Fonts:** Metamorphous for headings; a readable sans serif for body text.
- **Layout:** layouts and flows match the Runestone mockups exactly. Only the colours, heading font and panel texture change.
- **Icons over text:** icons and textures carry meaning wherever possible, and the game name is not on screen all the time.
- **Minimap:** a round forged ring with compass ticks and an N stud. Health and run energy are gems set in sockets on the ring's left side, and they drain from the top. Clicking the run gem switches between walking and running. A world map stud sits on the lower right, with a region plate underneath.
- **Gear:** the gear panel has a stats column (hit, defense, health, combat) using the server's combat rules, an incoming-hit table, and a try-from-backpack strip.

## Screens in the first port

HUD shell (quest tracker, ribbon, chat), minimap, backpack, gear, skills, journal and quests, party, dialogue, world map, crafting stations, appearance, menu, guest login. Possibly the shop, if Supplies is that screen.

The implementation plan is `docs/superpowers/plans/2026-12-02-ember-forge-ui-port.md`. Screens that need new systems are listed in `docs/ui/2026-12-02-ember-forge-later.md`.
