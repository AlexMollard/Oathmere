# Readable persistent HUD and chat reader

Continue Alex's approved slate/bronze/ivory UI, including his request for a
more useful chat box and smaller persistent elements. Standing authorization
allows sensible defaults and implementation without another design question.
This is a normal client UI change. Preserve current server behavior, profiles,
published station evidence and all inventory actions.

## Verified problems

The four equal sidebar tabs leave Journal only 41 normal / 38 compact units
inside its label. The shipped Roboto text needs 44.27 / 40.86 units at the
existing 13 / 12 font sizes. Seven default and twelve expanded chat rows
already exist, but duplicate initial welcomes consume history, and More/Less
becomes a different action when unread messages arrive. Default reference
framed HUD area is already 29.85%; widening chat requires reclaiming space.

## Design

Allocate tab width according to the actual four labels, within the same dock
width and height. Keep fonts and all 28 square inventory slots. Test actual
shipped glyph advances with six units reserved for the existing label inset.

Shorten the two-line objective card and its unused width, then modestly widen
normal chat. Starting geometry: 260-unit region/objective width, 60-unit normal
objective height, 568-unit maximum chat width; refine only against measured
text and the existing <=30% normal persistent-area gate. Reclaim eight units
of chat framing before reducing text: header/log top 32, four-unit log/input
gap, 30-unit input and eight-unit lower margin. Preserve at least 7/12 default/
expanded normal rows and compact minimum three rows at existing 14/12 fonts.

More/Less always toggles history size, even while reading older messages.
Expanded chat exposes clearly labelled Older/Newer page controls in a reserved
right rail. The controls use ordinary local history navigation and never send
gameplay or social commands. Default chat retains its full useful text width.
A separate Latest control appears while scrolled; unread arrivals update its
count without changing the meaning of More/Less. Keep the draft and exact
history anchor through arrivals, expansion, resize and modal restoration.
Controls obey existing modal visibility, focus ownership and clipping.

Remove the redundant local preconnection welcome at its source; the server's
joined feedback remains authoritative. Do not deduplicate arbitrary identical
notices or change the existing bounded history/visual-row identities.

## Acceptance examples

- Every Bag/Skills/Journal/Gear glyph fits at normal, intermediate, compact and
  tiny layout widths and both display densities, without shrinking fonts.
- The default normal HUD remains <=30% framed area. The objective's actual
  main/local story tracker copy fits its two-line region. All slots and actions
  remain usable and separated from map, chat and footer controls.
- A reader pages back, receives another owned player's message, and keeps the
  same top visual row. More expands without jumping to latest; Latest then
  shows the new message, clears unread and leaves the expanded size unchanged.
- When history is shorter than the expanded capacity, Older must still reach
  rows above a pinned page. If a narrow wrapped tail becomes one line after
  widening, keep the logical anchor even when its encoded offset becomes zero.
- Older/Newer work with ordinary clicks in expanded desktop and compact chat,
  stop at their bounds, retain the draft and emit zero world/social commands.
- A modal hides history controls. Enter resumes the draft, and typing shortcuts
  never moves the player or camera. Closing restores the correct chat size.
- Actual joined Vulkan and hardware WebGPU DPR1/2 captures show readable default,
  expanded, scrolled/unread, compact and tab states. Two owned clients verify
  delivery; refuse sample chat if any unowned participant is online.

The QA host forwards the server's existing `--max-peers` option, with its same
default 64 and range 1..128. Native self-echo qualification uses one admitted
peer; the two-browser route uses two. Recorded OS argv and a real ENet admission
probe prove exclusivity; snapshot audience checks alone cannot prevent a join
between the last observation and submission. This adds no server gameplay or
protocol feature and changes only the intended isolated host's capacity.

No Git/index/pin/remote operations are authorized by this continuation. The
current modified working trees remain in place; immutable candidates isolate
published qualification. Alex's own visual playtest remains separate from agent
review and must not be claimed as performed.
