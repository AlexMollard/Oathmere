Cinzel is used for Oathmere interface headings.
Source: https://github.com/google/fonts/tree/main/ofl/cinzel
Copyright 2020 The Cinzel Project Authors (https://github.com/NDISCOVER/Cinzel)
License: SIL Open Font License 1.1; see Cinzel-OFL.txt.

Cinzel.ttf is the original Google Fonts variable font, renamed only at the file
level for the engine family lookup. Cinzel.fontcurves is produced by:
AssetPacker bake-font game/assets/fonts/Cinzel.ttf game/assets/fonts

Metamorphous is used for Ember forge interface headings
(docs/ui/2026-12-02-ember-forge.md).
Source: https://github.com/google/fonts/tree/main/ofl/metamorphous
Copyright (c) 2011-2012 by Sorkin Type Co (www.sorkintype.com),
with Reserved Font Name "Metamorphous".
License: SIL Open Font License 1.1; see Metamorphous-OFL.txt.

Metamorphous.ttf is the original Google Fonts Metamorphous-Regular.ttf, renamed
only at the file level for the engine family lookup. Metamorphous.fontcurves is
produced by:
AssetPacker bake-font game/assets/fonts/Metamorphous.ttf game/assets/fonts

OathmereIcons is the Ember forge UI icon set (docs/ui/2026-12-02-ember-forge.md).
Source: Oathmere's own mockup art; every glyph is an SVG icon copied verbatim from
docs/ui/ember-forge/mockups/*.dc.html, cited per icon in tools/build_icon_font.py.
License: Oathmere project art, same terms as the rest of the game's original assets;
no third-party glyphs or fonts are included.

The stroked SVGs are expanded to filled outlines and mapped to private-use codepoints
U+E000 onward; game/scripts/OathmereIcons.cs names each codepoint. Both
OathmereIcons.ttf and OathmereIcons.fontcurves are produced by:
python tools/build_icon_font.py --packer <AssetPacker.exe>
(it runs AssetPacker bake-font game/assets/fonts/OathmereIcons.ttf game/assets/fonts).

Roboto remains the body/control font supplied by AetherCore under Apache 2.0.
