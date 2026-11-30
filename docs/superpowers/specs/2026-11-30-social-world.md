# A social dedicated world

Alex wants Oathmere to feel like an MMO. Shared avatars alone are insufficient:
players need to communicate, find companions and benefit from helping each other.
Build directly using the existing dedicated server and public gameplay SDK.

Nearby chat reaches players within 24 metres at send time; World chat reaches
the connected world; Party chat is private to a group of at most four. The server
assigns sender identity, event IDs and time. Validate UTF-8 and reject controls,
oversized messages and excess traffic. Bound history, recipient queues and global
fanout. Social commands must not cancel gathering, travel, combat or conversations.

Four-player parties support invitation, acceptance, decline and leaving, with
20-second invites, leader transfer and 30-second disconnect grace. Membership is
ephemeral, tied to stable profile identities and restored on timely reconnect.
Expose public member location and health, never private inventory or progression.
Show true online population separately from nearby avatars.

Use the existing bottom panel for bounded chat, channel selection and Enter-to-type.
Escape cancels input. Typing must not trigger camera, map or inventory shortcuts.
Nearby speech bubbles, player context greeting/invite/mute actions and party map
markers make communication visible in the world. Keep the action/danger panel
above chat and readable at 1280x720 and 640x360. Do not fake a body-wave animation.

Helping the Warden fight must not lose quest credit to the last hitter. Track real
damage per encounter. Recent, connected contributors within 24 metres share the
existing 15-coin/100-XP pool deterministically; eligible stage-two contributors
each advance their quest. Solo rewards remain identical. Spectators, stale tags,
disconnected players and previous encounters grant no extra credit. Reuse pending
coin handling for full bags; keep settlement once-only.

Acceptance: two real Vulkan/WebGPU clients communicate and group, chat while
gathering without interruption, preserve input focus, see party markers and share
one Warden kill correctly. Check rate limits, spoofed identity, party privacy,
expiry, reconnect, reward totals and bounded traffic with synthetic peers. Preserve
the native starter-loop and slam evidence already collected. Friends lists and
player trading are outside this first social slice.
