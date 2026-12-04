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

Source Sans 3 is the body/control font (HudTheme.BodyFont), as the Ember forge
mockups use it, in Regular (400), SemiBold (600) and Bold (700).
Source: https://github.com/google/fonts/tree/main/ofl/sourcesans3 (SourceSans3[wght].ttf)
Copyright 2010-2020 Adobe (http://www.adobe.com/), with Reserved Font Name 'Source'.
License: SIL Open Font License 1.1; see SourceSans3-OFL.txt.

source/SourceSans3-VF.ttf is the original Google Fonts variable font, renamed only at
the file level. It sits in source/ so the editor's automatic font bake and the web
publish (both read this folder only, not subfolders) never bake or ship its default
instance, which is ExtraLight (wght 200). Each weight is a named instance baked by:
AssetPacker bake-font game/assets/fonts/source/SourceSans3-VF.ttf game/assets/fonts --axis wght=400 --name SourceSans3-Regular
AssetPacker bake-font game/assets/fonts/source/SourceSans3-VF.ttf game/assets/fonts --axis wght=600 --name SourceSans3-SemiBold
AssetPacker bake-font game/assets/fonts/source/SourceSans3-VF.ttf game/assets/fonts --axis wght=700 --name SourceSans3-Bold
Scripts name the weight files exactly (SourceSans3-Regular, -SemiBold, -Bold).

Roboto is still supplied by AetherCore under Apache 2.0 as the engine default; the
game no longer draws with it.
