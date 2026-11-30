# Final compact-Party package binding

The CPU-only final V2 derived/package audit passes. It binds the published
compact-Party candidate to the retained independent workshop cooks without
recooking, changing product files or replacing earlier receipts. Actual native
and WebGPU journey/visual acceptance remains separate.

Candidate: `.temp/workshop-flow-candidate-20261201-compact-party/game`.
The immutable 759-entry source snapshot SHA256 is
`a933660f038f1d8e51d005ba77e47d3739cd9087fdb42c15dfc17b29b79368cf`.
All 759 original canonical inputs match it. All 430 protected staged inputs
match, under the existing policy excluding model caches and generated model
materials. Exactly three frozen inputs differ from the first workshop stage:
`scripts/PartyPanelLayout.cs`, `scripts/OathmereSocial.cs` and
`scripts/OathmereSocialUi.cs`. No model, world or other source changed.

The stage still has the same two source-correct rebuilt caches and 20 derived
additions established by the [first audit](2026-12-01-workshop-derived-output-audit.md).
For all six affected models, V2 glTF/buffer/image hashes, absent material
overrides and full AssetPacker content receipts match the retained proof. All
33 staged mesh/material outputs byte-match the original independent scratch
cooks. The generated texture-properties file and all its frozen inputs match
the previous independent importer proof. The AssetPacker binary, decoder and
inspected engine contracts are unchanged.

Both final packages were independently decoded again. Their 33 relevant PAK
payloads match the proven cook bytes and XXH3 receipt values. Native closure
contains 215 files; Web closure contains 49 files. All 47 Web manifest entries
match SHA256/size and all recorded gameplay inputs match the final frozen
scripts. The Web ZIP contains exactly the 48 published non-ZIP files with equal
bytes.

Final publishers:

- Native `8dec5745-78b5-4359-9873-61e7d67e31c0`: passed in 12.512s.
- Web `96baf092-8b07-4c5f-b04d-3e5a040e5751`: passed in 307.842s.

The asset PAK hashes correctly remain identical to the first workshop package,
because this revision changes only managed UI code:

- Native `data/project.pak`:
  `84eea72ec51228f2bce4d5f72b32e0e6767e50fd2ffc6003813af6855e41b982`.
- Web `game.pak`:
  `8d44722908153a33506d65b8e8d20eb5e9d348952dd36faa982743772fd1a862`.
- Final Web ZIP:
  `c7fbe33b951a6302defc99c6301ab4215a2dfa4a52d5705c2d2c48b5c03389d7`.
- Final Web manifest:
  `a2c3732a11798d51c30e8fdec357f60dda2063b83c505d3c83ab31eab9121fd0`.

The native directory differs from the first workshop package only in the game
managed assembly. The Web directory contains the new managed/AOT framework
payload and corresponding manifest/ZIP; complete hashes are in the receipt.
Final native `AetherGame.dll` SHA256 is
`e25dfbe6e8d419baa4848322da50a0be32310355fd6a010f9fedbfa8be50614e`;
Web `_framework/AetherGame.avcuhhsic4.wasm` SHA256 is
`5a8e8fa9ca014cca82ef3dc666f47f225e8613bd05723a3e0d2627a1707ff983`.

Machine-readable audit: `logs/workshop-derived-output-audit-v2-20261201.json`,
SHA256 `2020a9da4e36dfe5f26bf13a77d50bb7bf6f380717804b12cf45844f67597558`.
Ignored helper: `.temp/audit-workshop-derived-v2.py`. The original audit remains
unchanged at `a2e23c0c21d10bf307ff360949825bbd16710d9bc008d7ed548bc34f34635142`.
Publisher reports are retained in
`.temp/workshop-flow-compact-party-requests-20261201/`.
Their SHA256 values are native
`a905282e0221dcb707dd8752e18e496d8942c06eaccbc0f2dcafa79394383f6e`
and Web `3da089dc3a705a1d3f3f76ea70696e19602c3f3e2dd7c7b952a482010485c900`.

No canonical assets, staged inputs, old/final snapshots, previous audit,
candidate contents or host state were modified. No app or GPU was launched.
