# Remote player body picking follow-up

Source-only correction following the independent review of station picking. Prior candidate drafts and accepted receipts are unchanged; no rendered acceptance is claimed.

The extracted production regression reproduced a visible remote torso in front of an opaque prop losing hover/context selection to the prop. The earlier context fallback only searched player bodies when no scenery was selected, and hover did not include player bodies.

`OathmereSocialMap.TrySocialPlayer` now returns the nearest body ray distance from its existing authored body AABB (0.7 metres wide/deep, 2 metres high). `Pick` compares that distance with the nearest opaque world hit. Strictly nearer bodies win; nearer or equal opaque hits retain priority. Explicit player labels keep their existing priority before world/body resolution. The context menu uses the resolved hover identity, preventing an independent unoccluded body lookup from borrowing a target behind a wall. Water remains a nonblocking surface.

The actual SocialMap helper, Pick and OpenWorldMenu are extracted together for regression tests. At DPR1 and DPR2 they verify a visible torso before a prop, one Greet and Invite action each, a nearer wall hiding that torso, no social actions for the hidden body, and explicit-label priority. These twelve checks bring the production picking suite from 89 to 101 checks. Existing alias, asymmetric-bound, resource, opaque obstruction, canopy/depletion and workshop wall checks remain.

Verification: both production picking/workshop dispatch tests passed (3.141 seconds); shared InventoryDispatch passed; actual SDK build using the original AetherCoreRoot passed with zero warnings and zero errors. The workshop recording harness now extracts the same production body helper rather than substituting a second picking implementation. No world metadata or model geometry changed.

Frozen production source SHA-256:

| File | SHA-256 |
| --- | --- |
| game/scripts/OathmereSocialMap.cs | fd3bf4f6ca3f6030cb073c2d504858e0bf2a822f96fab100cbfdc21d3506c703 |
| game/scripts/OathmereClient.cs | d3ac35c2be64bef3c7cb88beee946cfd21d2cb63f8949c38bc460a95585dabe2 |
| game/scripts/OathmereInventory.cs | 75a11bbc2ed903acb852ab4546f3d6ea90c51c8f538e2015b43fcffdd59c5b1d |

The two shared client files may contain separately owned frozen changes. These fingerprints describe the complete files at this follow-up's freeze, while this change owns only Pick and the context player-target branch.
