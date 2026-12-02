# Gap audit: Guest login (RsLogin, guest path only)

Scope: Guest tab only (traveller name, connecting, failed, reconnect). The Account tab is deferred (docs/ui/2026-12-02-ember-forge-later.md).
Game owners: `game/scripts/OathmereUiFlow.cs` (UF), `OathmereConnection.cs` (OC), `ConnectionRecovery.cs` (CR), `OathmereSocial.cs` (OS), `DisplayNameState.cs` (DNS), `OathmereClient.cs` (OklC; name box at :705), `VillageProtocol.cs` (VP; `TryNickname` :50-61).
Line numbers are per file.

## Part A. Element table

| Element | Mockup detail | Category | Notes |
|---|---|---|---|
| Dusk wash over world | Gradient overlay | Presentational | World is already rendering behind the HUD at connect. |
| Crest + "OATHMERE" heading | Hex crest, big title | Missing | There is no pre-join screen. The only title is a "WILLOWMERE" label in the HUD top panel (OklC:693). New screen needed. |
| Mode tabs Account / Guest | Two tabs | Presentational (guest only) | Port shows only the guest form; Account deferred. |
| Label "TRAVELLER NAME" | Field label | Backed | Label exists on the menu panel (`sessionNameLabel`, UF:18). |
| Byte counter "n / 32" | UTF-8 bytes of trimmed name | Missing | Game box caps by characters (`SetMaxLength(nameBox,32)`, OklC:705) but validates UTF-8 bytes (VP:56). A 32-character multibyte name passes the box and fails validation. Counter needs `Utf8.GetByteCount` of the trimmed text. |
| Name input | Placeholder "Traveller", default "Traveller" | Backed | `nameBox` (OklC:705), default via `DisplayNameState.Preferred` -> "Traveller" (DNS:6; `RestorePreferredName` called at OS:41, defined OS:157-161). Saved name persists (`oathmere_name`, OS:169). |
| Validation: empty | "Please enter a traveller name." | Backed | VP:53, identical text. |
| Validation: over 32 bytes | "Nickname must fit in 32 UTF-8 bytes. Please use a shorter name." | Backed | VP:56, identical. |
| Validation: control/bidi chars | "Nickname cannot contain control or text-direction characters." | Backed | VP:57 (`char.IsControl`, U+2028-202E, U+2066-2069). Mockup's JS matches; it also tests the untrimmed input as the game does. |
| Validation: lone surrogate | not shown | Missing (mockup) | VP:59 "Nickname contains an incomplete Unicode character. Please re-enter it." Mockup would let it through. |
| Error display | Inline red text under the field | Backed (rule) / Presentational | Game shows the error via `Status` (OC:20) or `commandNotice` (OS:173); no inline field error. Later errors overwrite earlier ones in VP:53-59, mockup shows the first. |
| Hint "Other players see this name above your head..." | Info row | Backed (copy) | True: name is the world label. Server may adjust names on `hello`/`rename`; the mockup does not mention a rejection path. |
| Submit "Enter as guest" + Enter | Primary button | Backed (partial) | Game: Enter in the box or "Reconnect" button runs `Join()` (UF:50, OC:17-22) but only when the menu is open and offline. At startup the game joins immediately with no prompt (OklC:150). |
| Connecting: spinner + "Connecting..." | Status panel | Backed (state) | `joining` / `Status="Joining Willowmere..."` (OC:28). Spinner is presentational. |
| Connecting detail "Joining Willowmere as <name>" | Text | Backed | `pendingName` (OC:21) and `Status`. |
| Connecting: Cancel | Button | Missing | No cancel while joining. The Disconnect button shows only when `Connected || AutoReconnectPending` (UF:57), so the first attempt cannot be cancelled. `Leave()` (OC:43) exists to back it. |
| Failed: icon, "Couldn't reach the server" | Error card | Backed (state) | Failure reasons are specific strings: "Join failed: <err>" (OC:28), "Join transport failed: <err>" (OC:97), "Join timed out. Retrying the village connection." (OC:98), "Connection lost..." (OC:92), server rejections (OC:52-55; "Profile already connected" is retried, CR:34). One generic title would lose them. |
| Failed body "Your name and settings are kept." | Text | Backed | Name is stored (OS:169) and restored (OS:157-161). "Settings" do not exist (see menu audit). |
| Failed: Back | Returns to idle form | Missing | No idle form to return to. |
| Failed: Reconnect | Button | Backed | `Join()` / auto-retry (OC:17,60-65). |
| Auto-retry countdown | Not in mockup | n/a | See Part B. |
| Server status "Willowmere" + dot | Bottom-left pill | Missing | No server-status element; `statusText` shows online/nearby or "Reconnecting..." (OklC:788). Only one world exists. |
| Latency "38 ms" + bars | Ping readout | Missing | No ping/RTT measurement in game/scripts or the connection class. Needs a measured round trip (new client work; server already sends snapshots). |
| Settings corner icon | Link to RsSettings | Missing | Settings deferred. |
| Quit to desktop | Icon button | Missing | No quit call in game/scripts (and none on a web/WebGPU build). |
| Mockup helpers "connect"/"fail" links | Test-only | Presentational | Not product UI. |

## Part B. In the game today, NOT in the mockup (the port would drop these)

- **Automatic reconnect with backoff**: after a loss or join failure the client retries after 1, 2, 4, 8, 16 then 20 s (CR:13-17) and shows "<reason> Retrying in Ns." (OC:50,64). `RetryAttempts`, `AutoReconnectPending`, `ReconnectIn` are public (OC:8-10). The mockup has manual Reconnect only and no countdown.
- **Disconnect to stop retries** (UF:51; copy "Disconnect to stop retries." UF:61).
- **Resume credential**: a successful welcome stores `willowmere_resume` and the next join sends it (OklC:142,448; OC:72), so a "guest" is a persistent profile bound to this device, not a throwaway session. Mockup says "Guests have one traveller" but has no copy about device-bound resume or what happens when the credential is lost.
- **Welcome handshake and watchdogs**: 15 s join timeout, 12 s snapshot watchdog (OC:92,98).
- **`worldReady` gate**: `Join()` silently returns until the world data is loaded (OC:19). A login screen must show something while that is false (RsLoading is a later screen).
- **Save-failure warnings**: "This device could not read its preferred name." and the resume-credential write warning (OS:160, OklC:449-450).
- **Name apply while connected** (rename command) is the same text box in the menu (UF:49), not a login concern but shares the validation.

## Part C. Behaviour and interaction differences

- **There is no login step today**: the client calls `Join()` once at startup (OklC:150) using the restored/default name. The mockup requires a gate that waits for the player to confirm a name, which changes the start-up sequence and the automated qualification (which assumes immediate join).
- **Validation timing**: mockup validates live per keystroke with a persistent error line. Game validates on submit only (OC:20, OS:173).
- **Cancel / Back**: mockup has both; game has neither before connection succeeds.
- **Failed state**: game keeps retrying by itself and shows a countdown; mockup waits for the user. The two models conflict, so decide: keep auto-retry and show the countdown in the Failed/Connecting card, or switch to manual.
- **Rename later**: mockup says the name can be changed "in the game menu". Today it can (UF:49), but the menu mockup removed the field (see menu audit).
- **Connecting a second time** while a transport exists replaces it (`BeginConnectionAttempt` releases the previous connection, OC:26).

## Part D. Sample-data warnings

- Default guest name "Traveller" matches `DisplayNameState.Preferred` (DNS:6). The mockup Account tab sample "ashlin.vale" is out of scope.
- "Willowmere" server and "38 ms" are invented values; there is a single world, no server list.
- The 32-byte rule is real, but the mockup counter shows bytes while the game's box allows 32 characters; sample names (ASCII) hide the mismatch.
- "Couldn't reach the server" is the only failure copy in the mockup; real reasons include a rejected profile ("Profile already connected"), timeouts, and protocol errors that call `Leave` (non-retrying, OC:82).

## Tally

26 rows: Backed 13 (3 partial or mixed: error display, submit, spinner state), Presentational 3, Missing 9 (crest/title screen, byte counter, lone-surrogate rule, Cancel, Back, server status, ping, settings, quit), 1 n/a (auto-retry row, see Part B). Top risks: the game has no login step, it auto-joins at startup; auto-retry/backoff and the device-bound resume credential are absent from the mockup; no cancel during first connect.
