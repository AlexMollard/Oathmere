# Gap audit: Appearance (RsAppearance)

Game owners: `game/scripts/OathmereWardrobe.cs` (OW), `WardrobeUiLogic.cs` (WUL), `AvatarRules.cs` (AR); server `server/AvatarRules.hpp` (SAR), `appearance` command in `server/World.cpp`.
Line numbers are per file.

## Part A. Element table

| Element | Mockup detail | Category | Notes |
|---|---|---|---|
| Panel chrome, title "APPEARANCE" | Window + icon | Presentational | Game title "APPEARANCE" / "SAVING..." in Cinzel (OW:65,143). Panel is a 320x450 column on the left (WUL:34-35), not a two-column dialog. |
| "Menu" back link | Returns to the game menu | Missing | Game has no such link. Appearance opens from Gear panel > "Appearance" (OW:202) and Esc returns to the Gear panel (OW:171). Menu rail "Appearance" entry in RsMenu is a new entry point. |
| Close X | Close | Backed | Maps to Cancel (OW:178) and Esc (OW:171). |
| Preview plinth | SVG placeholder for the 3D model | Backed | Game previews on the real player entity via a render root (OW:24-35), placed beside the panel by `PreviewCenter` (WUL:25-28). Nothing to draw in the port; the plinth is a backdrop only. |
| Preview: rotate left / right | Buttons | Missing | No preview rotation input in OW. Needs camera/actor yaw control during preview (verify AetherCore API). |
| Preview: zoom to face | Button | Missing | Same. |
| Randomise | Dice button | Missing | No code. Pure client logic over valid ranges (AR:16). |
| Reset to saved | Revert button | Backed (partial) | `Cancel` discards and closes (OW:178). No revert-in-place; saved style is `localAppearance` (OW:202). |
| "Save look" / "Saved" | Dirty-aware primary button | Backed (partial) | Game has "Apply", enabled whenever connected and not saving (OW:144). No dirty comparison, no "Saved" state. Apply sends `appearance` and waits for the snapshot to match before closing (OW:182,211). |
| BODY: Broad / Lean tiles | 2 tiles with silhouettes | Backed | `BodyType` 0/1 (AR:16; OW:141 labels). Selection is a cycle button today (OW:181). |
| BEARD: On / Off | Toggle | Backed | `Beard` bool (AR:5). A hood hides it: `!hood && style.Beard` (AR:48). |
| HAIR: 6 styles | Bald, Buzzed, Parted, Buns, Long, Cropped | Backed | Same six names (OW:141), `Hair` 0..5 (AR:16, SAR). Direct pick is new; game cycles. |
| SKIN TONE: 4 swatches | Hex colours | Backed (index) | `Skin` 0..3 (AR:16). Hex values are the mockup's own (see warnings). |
| HAIR COLOUR: 4 swatches | Hex colours | Backed (index) | `HairColor` 0..3. Same caveat. |
| CLOTHING PALETTE: 2 | Two-tone swatches | Backed (index) | `Clothing` 0..1. Swatches are stand-ins for two colourway textures. |
| Info line | "Worn gear covers the base outfit. A hood hides the beard." | Backed (rule) | Hood/beard rule is real (AR:48). Game's own hint reads "Preview your base outfit. Worn gear returns when you finish." (OW:69). Copy differs. |
| Option groups layout | Tiles/swatches in one scroll column | Presentational | Game uses 6 stacked cycle buttons "Body: Broad  >" (OW:141-142; WUL:Choice 14-17). |

## Part B. In the game today, NOT in the mockup (the port would drop these)

- **Cancel button** next to Apply (`appearanceCancel`, OW:67,178). Mockup has Close and Reset but no explicit discard-and-leave.
- **Saving state**: title "SAVING...", Apply disabled, choices locked while waiting for the server (OW:143-144,179,211). On a server rejection the panel closes (OW:212).
- **Connection guard**: opener reads "Waiting for player" / "Reconnect to edit"; the panel closes itself if the player entity disappears or the connection drops (OW:124,127,166).
- **HUD swap**: the gameplay HUD canvas is hidden while Appearance is open and a separate canvas (sort bias 20) shows the panel (OW:60-61,125). The chat dock goes fullscreen-hidden (OathmereSocial.cs:55).
- **Tools hidden in preview** (`portraitVisibility.Hide(player, toolsOnly:true)`, OW:34) so held items do not clutter the preview.
- **Gear panel and Elowen's supplies** share this file and entry path (OW:56-75,131). Not part of RsAppearance but the entry (Gear tab > Appearance) must still work.
- **Compact layouts** (WUL:34-35; `WardrobeLayout.Compact`, WUL:4).
- **Escape stack**: Esc leaves Appearance, then Supplies, then Gear (OW:169-175).

## Part C. Behaviour and interaction differences

- **Entry**: mockup via Menu rail / ribbon "menu". Game via Gear panel button (OW:202). If the menu gains an Appearance row, it must open the Gear panel flow or call the same `AppearanceOpen=true` path (OW:202) guarded by `CanPreviewAppearance` (OW:17).
- **Selection**: mockup is direct (click the swatch). Game cycles forward with wrap (OW:181). The mockup needs index setters; data ranges are already validated (AR:16).
- **Preview**: game previews the live character with world rendering suspended behind the panel; mockup has a static figure. 3D preview must stay centred beside the panel (WUL:25).
- **Persistence**: Apply is a server command with acknowledgement (OW:182). Mockup's local "saved" state needs to be the server-confirmed `localAppearance`, and "Saved" must mean server-confirmed.
- **Hood/gear rule**: the preview shows the BASE outfit (gear hidden), per the game hint; the mockup copy implies gear is still worn over it.

## Part D. Sample-data warnings

- **Saved look** in the script (Lean, Parted, skin 2, hair colour 2, clothing 0, beard on) is arbitrary. Server default for a new profile is all zeros with beard off (SAR:14).
- **Colour palette hexes** (skin #dbab80 ... hair #1f160f ...) are claimed to come from `import-manifest.json`; I found no matching hex in `game/assets/vendor/quaternius/import-manifest.json` or elsewhere in game/docs. Treat as unverified; the port should read real material tints or textures.
- **Hair names**: all six match. **Counts** (2 bodies, 6 hair, 4 skin, 4 hair colours, 2 clothing, beard bool) match `AvatarRules.Valid` (AR:16) and the server (SAR:19).
- **Mockup hair silhouettes** (SVG paths) are inventions, not renders of the game's models.
- **Beard on "Lean"/"Broad"** both allowed; matches game (no body restriction).

## Tally

17 rows: Backed 11 (2 partial: reset, save; 3 index-only: skin, hair colour, clothing swatches), Presentational 2, Missing 4 (Menu link, rotate/zoom preview controls x2, randomise). Top risks: entry point and "Menu" link do not exist; HUD swap and Saving/Cancel behaviour are absent from the mockup; swatch colours unverified against game assets.
