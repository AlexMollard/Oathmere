# Texture audit and frontier material pass

Alex authorized direct implementation and commits as milestones finish.

Use a wet frontier palette: olive/pine greens, umber earth and wood, cool worn
stone, smoked roofs, warm brass and ivory UI. Maintain broad retro silhouettes
and readable items, with restrained surface detail rather than noisy highlights.

1. Commit the previously qualified engine and game work, including the engine pin.
2. Audit every canonical image, its source, material role, references and decoded
   memory. Treat normal maps as data and distinguish references from runtime use.
3. Add licensed, hash-pinned grass and roof diffuse originals from Poly Haven.
   Match world-space scale across grass, paving, roofs, plaster and timber.
   Apply palette and roughness in shared material generation, including scenery.
   Preserve character customisation, item silhouettes, transparent icons, atlas
   route semantics, terrain heights and server data. Existing source importers
   remain the reproduction path; original images and licences remain intact.
4. Reproduce the authored assets, test source integrity and material contracts,
   publish matching native and Web builds, then inspect real terrain, houses,
   foliage, props, characters, inventory and UI at normal and compact sizes.
5. Record before/after inventory and screenshots, commit the verified art pass.

Acceptance: no missing/escaping image references; role-correct material exports;
continuous terrain blends and unchanged heights/interaction geometry; coherent
world texture scale and palette; legible icons/UI; both renderers load the same
content without errors. Keep the separate QA host and main save boundary.
