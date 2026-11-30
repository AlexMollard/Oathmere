# Browser qualification geometry

This test-only CLI compiles the game's actual pure C# layout types. Browser
routes consume its physical hit rectangles instead of maintaining a second set
of layout formulas. It is not shipped or exposed through the game runtime.

`qualify_browser.mjs` builds it once before opening Chromium. When testing an
isolated package, set `OATHMERE_LAYOUT_SCRIPTS` to that package snapshot's
`game/scripts` directory so the coordinates match the source being tested.
`OATHMERE_HUD_SCALE` defaults to one for constant-pixel packages. Set it to
`reference` for the new reference-scaled packages: the helper compiles their
actual `HudViewport` policy and resolves scale independently after each resize.
An explicit positive scale is also accepted. An older source snapshot rejects
`reference` instead of guessing its policy.

The helper accepts physical width, physical height and canvas scale, then
calculates authored layouts in logical units and returns physical rectangles.
No production input or UI state is modified. Its output is cached per size and
scale for the duration of the browser test.

Set `OATHMERE_DEVICE_SCALE_FACTOR=2` in the browser qualifier to test physical
backing pixels at browser DPR 2. This is independent of the authored HUD scale;
the real canvas size still determines layout and CSS-to-backing input mapping.
The browser supplies the actual backing-to-CSS ratio to the source-linked
`HudViewport` policy, including fractional CSS extents and the backing-size cap.
Reference-mode snapshots must include the density-aware `HudViewport` API.
