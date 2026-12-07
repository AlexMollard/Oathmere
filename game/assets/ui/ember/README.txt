hammered_iron.png is the Ember forge panel grain (docs/ui/2026-12-02-ember-forge.md).
Source: generated, no third-party art. It stands in for the mockup's feTurbulence overlay in
docs/ui/ember-forge/RsTheme.dc.html ([data-theme=ember] 170deg rule).
Produced by: python tools/build_iron_texture.py (stdlib only, seed 7, 256x256, wraps on both axes).
Verify with: python tools/build_iron_texture.py --check
sha256: 8b2aaf893c9014186a05feb9d2ab6f1f66636fe136265d134c482e3e06aa7f65
License: Oathmere project art, same terms as the rest of the game's original assets.

portrait_bust.png is the conversation portrait's generic bust until a live NPC render replaces it.
Source: the placeholder SVG in docs/ui/ember-forge/mockups/RsDialogue.dc.html in its Ember colours,
bottom-centred in the 140 unit inner octagon and cut to it on a transparent ground, at 3x (420x420).
Produced by: node tools/build_portrait_bust.mjs (needs AETHER_PLAYWRIGHT_MODULE; headless Chrome).
sha256: f0786b1ccb20b322d41d56daeba023ecb49a61ae9f120fab96dffd6c992f0e4c
License: Oathmere project art, same terms as the rest of the game's original assets.
