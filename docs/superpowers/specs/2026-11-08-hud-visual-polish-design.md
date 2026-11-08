# Oathmere HUD visual polish

User says the UI still looks rough. Standing authorization: choose sensible defaults,
build directly, no questions. This pass must visibly redesign presentation, preserving
the qualified authoritative backpack/skills/adventure controls and player data.

## Visual direction

Original old-school RPG presentation: charcoal/olive stone surfaces, thin bronze
bevels, parchment text, muted secondary copy and restrained green health/progress.
Palette targets: outer#111713, body#252820, inset#1a1e18, trim#786b49,
accent#c7ab6b, text#e3d8b8, muted#a99d7d, health#688153, error#b8614d.
Keep existing item art and fonts; use code-native reusable image/text geometry.
No generic blue buttons, flat giant brown rectangles, decorative noise or new art
dependencies. All widgets owned/reused; no per-frame entity/texture allocation.

## Layout and behavior

A deliberate framed right sidebar contains player identity, a health bar with HP,
equipment socket/name, compact status/XP, tabs and the selected content. Inventory
is a centred4x7 grid of square recessed slots, not wide pills. Selected tab,
hover/pressed/disabled controls, drag target and source dim must be clearly distinct.
Coins/capacity must fit cleanly rather than share an overflowing line.

Use three sidebar tabs: Bag, Skills, Journal. Existing K toggles Skills; J toggles
Journal only outside text entry. Selecting one clears the other mode and cancels
gestures/Use/context cleanly. Bag alone enables slot hit targets. Journal shows full
existing quest instructions in readable sections. The upper-left objective card is
small, concise and can open Journal locally. Keep full JournalObjective observation.

Sizing guidance (builder may refine as one coherent pure layout): normal639px canvas
uses~208–224px sidebar, 40px square slots/44px pitch, ~170px header and <=520px total.
Medium469px uses~208px sidebar/34–36px slots. Small323px canvas condenses header to
~100–112px, >=22px square slots when feasible, ~25px pitch, <=height-16 total. No
panel extends past the canvas or intersects bottom-left controls. Don't scale item
icons into tiny wide rectangles. Support actual1136x639,834x469,574x323 canvases and
native larger viewports; gracefully bound smaller fixtures. Pin exact geometry in
shared pure helpers and report it to root before runtime qualification.

Keep a compact minimap/region identity upper-left, reduce duplicated OATHMERE branding
and excessive empty heading height. Objective card below/adjacent map must avoid the
centre aiming/interaction area and fit its concise text. A quieter bottom-left
framed message area holds authoritative feedback, action hint and a compact row of
name/Reconnect/Disconnect/Stop controls. Controls retain keyboard/text-focus safety,
visible focus/disabled styling and public geometry observations. Keep health,
coins, equipment and errors readable; don't hide important state as visual cleanup.

World labels must stop stacking nearby station/action names. Show props/resources/
NPC names on actual hover; show enemy health while targeted/active combat. Remote
player names are bounded/kept useful; don't remove real interaction targets. The
context menu is framed with a highlighted hovered row and clear heading/separators.
Tooltip and level-up notice share the new visual language and don't obscure item
targets or errors. Preserve explicit Drop, release-only clicks, drag/equipment,
outside/Escape/right-click/resize/disconnect/source-change cancellation and saves.

## Self-hosted browser shell

Style the Oathmere self-hosted HTML response with a restrained game-first header,
compact controls, a larger useful canvas and warm colours matching the HUD. Remove
the generic AetherCore browser-player marketing eyebrow/oversized title/orange
accents from the main flow. Retain attribution where unobtrusive, launch/audio/
restart/fullscreen controls, loading/error/status accessibility and technical
details behind their existing disclosure. Do not change runtime DOM IDs/events,
WASM/JS endpoints, network injection, origin, COOP/COEP, MIME or private-path guards.
Host-owned CSS/HTML response adaptation may be used; document that standalone engine
ZIP retains its generic shell. No engine-template change or direct export edits.

## Verification and delivery

Tests must cover layout bounds/square slots, text/content fit at supported sizes,
no overlapping hit rectangles, Journal/Skills/Bag and keyboard text-capture safety,
hidden slots, local-only tab/objective/context actions, HP fills, concise objective
copy, hover labels and resource ownership. Add meaningful red tests before behavior.
Server protocol/economic state stays unchanged. Full existing source suites must pass.

Publish final native/Web from isolated owned candidate. Reusing the previous owned
backpack candidate/cache is allowed after archiving its83-file game source; it is
separate from live/canonical data. Root owns this choice to avoid recompiling the
unchanged Web engine. Qualify actual backpack gestures/earned receipt/persistence
plus all3tabs/context/hover/HP rendering and screenshots at3 browser sizes and native.
Inspect final screenshots and fix concrete visual defects; do not just call the old
layout polished. Keep browser production bridge absent. Preserve latest live profiles
with owned-stop backup; freeze source hashes, install exports, three Windows lifecycle
cycles and final live owner/header checks. No git writes, new engine code, pin changes,
automatic CI or copying QA saves live. Leave the hosted game running.
