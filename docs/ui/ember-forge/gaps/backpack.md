# Gap audit: Backpack (RsInventory, RsBag) and Supplies shop (RsShop)

Game owners: `OathmereInventory.cs` (OI), `InventoryUiLogic.cs` (IUL), `OathmereInventoryGestures.cs` (OIG), `InventoryGesture.cs`, `OathmereWardrobe.cs` (OW), `OathmereClient.cs` (OC), `OathmereAvatars.cs` (OA), server `World.cpp`. Abbreviations: OklClient = OC.
Categories: Backed / Presentational / Missing.

## Part A. Backpack (RsInventory 640x470 window, RsBag 240x422 dock)

| Element | Mockup detail | Category | Notes |
|---|---|---|---|
| Title | "BACKPACK", close X "(B)" | Presentational | Game title text `BACKPACK` OI:194. No `B` key exists anywhere in game/scripts; only K, J, M, Esc, Tab. Hotkey hint is invented. |
| Slot grid | 4x7 = 28 slots | Backed | 28 slots OI:122, server `SlotIndex < 28` World.cpp:53. |
| Slot contents | One slot per physical item | Backed | `InventoryUiLogic.Slots` IUL:48-61; only coin stacks (IUL:42-47). |
| Coin count badge | "248", "K" suffix over 1000 | Backed | `CompactCount` OI:469 (k/m/b, 10k threshold; mockup uses K at 1000). Count label OI:187. |
| Capacity meter | bar + "used / 28", amber at 24, red at 28 | Backed (text) / Presentational (bar) | Game shows text `Bag n/28` OklClient.cs:793 using `slotsUsed` from server (World.cpp:1551). Bar and colour thresholds are new. |
| Sort button | "Sort by type" | **Missing** | No sort command in client or server (only `reorder` swap, World.cpp:1102). `ItemOrder` (IUL:37) exists as client order, but the server owns slot placement, so sort needs N reorder packets or a new `sort` command. |
| Worn strip | 5 slots weapon/head/body/legs/feet above grid | Backed (data), Presentational (placement) | Equipment known: `EquipmentAt` OavAvatars.cs:15, 5 slots `AvatarRules.Slots` AvatarRules.cs:10. Today the backpack panel shows ONLY the weapon socket (OI:158, 197, hidden in compact overlay OI:299); head/body/legs/feet are in the Gear panel (OW:132-139). |
| Worn slot click selects | shows detail, Unequip action | Backed | Unequip packet OI:473, OW:206 context menu. |
| Empty worn ghost | greyed silhouette | Presentational | Game already shows 24% alpha icons in Gear (OW:136-137). |
| Selected-item card | Icon, kind label, name, where (Worn/In backpack) | Presentational | Game has no persistent selection card; it has a hover tooltip (OI:228-262). Kind labels (MATERIAL/TOOL . WEAPON/FOOD/ARMOUR . HEAD/CURRENCY) are derived: `equipmentSlot`, `tool`, `IsFood`, name; no `kind` field in world.json. |
| Stat chips | Value, +attack, +defense, Combat req, coin Amount | Backed | `Value, Damage, Defense, RequiredCombatLevel` OI:28-29, 72-75; examine text OI:65. |
| Weight chip | **absent in mockup** | see below | Game prints Weight in examine text (OI:65). |
| Description | italic quote | Backed | `Description` OI:72. |
| Action buttons | Equip, Eat, Use, Drop one, Drop stack (coin>1), Examine, Unequip | Backed | Same verbs as `OpenInventoryMenu` OI:312-323 (Equip/Eat/Use/Drop one/Drop stack/Examine/Unequip). Order matches. Server: equip/eat/drop World.cpp:1116-1190. |
| "Right-click a slot..." hint | static caption | Presentational | Game hover hint "Equip X / right-click for more" OI:233. |
| Use-mode banner | top-centre pill "Use X on a world target" + "Esc cancel" button | Backed (state) / Presentational (UI) | Game only rewrites the hover line OI:202 and cancels on Esc OI:274. No cancel button today. |
| Toast | "Equipped/Eat/Dropped/Full" pill | Backed | `commandNotice.Show` OI:455-457 and server `message`. Texts differ (game: "Use X on a world target."). "Your backpack is full." is server text (World.cpp:1111 region). |
| Empty state | "Pick an item to see what it does." | Presentational | |
| RsBag dock | 240px, 4x7, coin + "8 / 28" footer, tab ribbon | Backed | Matches current docked backpack: panel from `HudLayout.Sidebar` IUL:12, footer inventoryText + coinsText OI:156-157, ribbon is the Bag/Skills/Journal/Gear tabs (OathmereClientSkills.cs:47). |
| Ribbon (Party P, Menu Esc, B/K/G/J keys) | 6 tabs with key caps | Backed (4 of 6) / Missing (keys) | Game tabs: Bag, Skills, Journal, Gear (+ Session). Keys K and J exist (Skills.cs:140-141); B, G, P do not. |

## Part B. Game backpack UI absent from the mockup (port would drop these)

- **Pagination** (`<` `>` and "n/m", "/ no drag" on pages > 1) OI:182, 199-200, IUL:62-77. Overflow beyond 28 exists for legacy/pending bags. Mockup hard-caps at 28.
- **Pending coins** "+N pending" / "held" label (OI:201, OathmereHudTheme.cs:102). Needed for the claim-rewards flow (server World.cpp:532 "Claim pending rewards").
- **Drag and drop**: reorder slot-to-slot (OIG:88, server reorder), drag from backpack onto a worn socket to equip (OIG:89), drag a worn item to an empty slot to unequip (OIG:88), drag outside HUD to drop ("Release to drop X", OIG:82, 90, 130), ghost icon + drop highlight (OIG:121-131). Mockup has no drag.
- **Context menu**: titled popup with scroll, hint rows, keyboard Up/Down/Home/End/Enter, Cancel row (OI:374-441). Also the world menu (Walk here, Examine, Talk-to, Use X -> target).
- **Hover tooltip** (0.3 s delay, wraps, mouse-wheel scroll for long text, clamped to viewport; OI:228-262).
- **Selected-item state shared with world** (`SelectedItem` used by "Use X -> target" menu entry, OI:366).
- **Ground items** icons/labels (OI:203-209), not UI-window but depends on shared tooltip/hover plumbing.
- **Item order key**: slot placement is server-authoritative (`bagSlots` snapshot, OIG:25-35). Mockup `sort`, `removeAt`, `splice` mutate local arrays: must become packets.

## Part C. Behaviour differences

- **Click**: mockup click = select + show actions. Game click = immediate default action: Equip if equipment, Eat if bread, else arm Use (OIG:107-115). Right-click = menu (OI:300-306). Porting the card means choosing: either keep game click semantics and use the card as hover/preview, or change input and tests (`client-tests/inventory-dispatch`).
- **Drag threshold** 6 px (InventoryGesture.cs:18); click must release on source slot.
- **Esc cascade**: context menu, then armed Use item, then panels (OI:271-276).
- **Equip into occupied slot** puts old item in the clicked bag slot (server World.cpp:1153), same as mockup `splice`.
- **Hotkeys**: `B` (inventory), `G` (gear), `P` (party) do not exist.
- **Compact HUD**: backpack hides under full modals and uses `BackpackOpen` (OI:15). Mockup is desktop-only.
- **Eat**: server consumes one bread (heal 25 per station text, world.json). Mockup toast "+25 health" is consistent; game message comes from server.

## Part D. Sample-data warnings

- **RsBag stacks logs/ore/bars/bread** ("12", "7", "2", "4") in single slots. `stackable:false` for all but coin in world.json; real bag shows one slot per log. That sample would use 12+7+2+4+3+1 = 29 slots (> 28, impossible; footer says "8 / 28"). Redo sample with individual items.
- **RsBag labels** "Willow logs": item name is `Logs` (world.json). RsInventory uses `Logs`, so the two mockups disagree. Skills/Journal/Quests mockups also say "Willow logs".
- **RsInventory sample**: 22 slots, coins 248 = 1 slot (correct). Weapons/armour stats copied correctly (verified against world.json: copper 10, tempered 14 req 2, hood 1, body 2, legs 1, boots 1).
- **Weight**: not shown in RsInventory, but shop shows constant "1 kg". world.json weights vary (axe 1.0, pickaxe 1.2, sword 1.3, ore 2.0, log 1.5, bread 0.5). No unit in game ("Weight 1").
- Bronze sword is in RsBag sample but not in any other screen; fine (valid item).

## Part E. Is "Supplies" a shop? Yes. Comparison with RsShop

Evidence: `SuppliesOpen` panel titled "ELOWEN'S SUPPLIES" (OW:72), stock read from `world.json` `shop.stock` (OW:49-52: ranger hood 8, body 14, legs 10, boots 6), Buy sends `trade` with target = shop NPC (OW:195, OI:475), server `trade` checks NPC id, stock, distance <= 2, coins, bag room, atomic (World.cpp:1080-1093). Opened by context action "Trade" on Elowen (OI:346, 454) or the Gear panel button (OW:59, 203). **Buy only; there is no sell, no stack quantity, no wear-after-buy.**

| Element | Mockup detail | Category | Notes |
|---|---|---|---|
| Header: Elowen name, subtitle | "Village guide and supply shop" | Backed (name) / Presentational (subtitle) | Guide is `Guide Elowen` (world.json); no role text. |
| Portrait | "E" glyph | Presentational | No NPC portrait asset. |
| Coin pill | player coins | Backed | `Coins` OklClient.cs:13; game shows it in status text OW:157. |
| 4 stock tiles with price | hood/body/legs/boots | Backed | `shopStock` capped at 4 (OW:52). world.json lists exactly these 4. |
| Price tint red if unaffordable | | Presentational | Backed rule `Coins<Price` OW:152. |
| "x N owned" badge | counts per item | Missing | Client keeps `inventory` counts, so derivable; equipped copies not counted. Game does not show it. |
| Slot icon on tile | head/body/legs/feet glyph | Backed (derivable) | `EquipmentSlot` in catalog OI:73. Glyphs presentational. |
| Detail panel: name, +def, slot, weight, description | | Backed | OI:72-75 catalog. |
| Compare "none -> +N defense" | worn-slot compare | Backed (derivable) | `EquipmentAt(slot)` + `Defense`. Mockup always shows "none"; must compute real delta. |
| Buy button states | Buy / Need coins / Bag full | Backed | Exact labels OW:152. |
| "Too far" state, "Walk to Elowen" button | **not in mockup** | game-only | OW:145, 152, 189. Distance <= 2 enforced client (OW:160) and server (World.cpp:1086). |
| "Buy and wear" shield-check button | second button | **Missing** | No combined command. Would be `trade` then `equip` with a slot hint after the snapshot arrives (race), or a new server verb. |
| Footer "Bread is sold at the bakery for 2 coins" | | Backed (text) | Bakery is a separate station 603 ("Buy bread", AdventureUiLogic.cs:33), not part of this shop. |
| Close X | | Backed | OW:188; Esc returns to Gear panel (OW:172), not the world. |
| Docked backpack at right | RsBag | Backed | In wide layout backpack stays visible but slots non-interactive while SuppliesOpen (OI:219). |

Game shop elements not in the mockup: feedback line (`ShopFeedback`, OW:157, 192-195), status text "N coins available / Speak with Elowen to trade", "Too far", "Walk to Elowen", Esc returns to Gear, Gear/Appearance/Supplies toggle row.

Shop sample warnings: `FREE_SLOTS = 20` is invented (real cap 28 minus `slotsUsed`; coin-purchase freeing one slot rule OW:161). Weight "1 kg" for all (real 1.0, unit absent). `owned` map is local only.

## Counts

Backpack/Bag/shop table rows: Backed 22, Presentational 11, Missing 3 (sort, owned badge, buy-and-wear).

## Top risks

1. Click semantics clash: mockup select-then-act vs game act-on-click plus drag; tests in `client-tests/inventory-dispatch` encode the game behaviour.
2. Mockup stacking sample and 28 cap hide pagination, pending-coin and drag/drop UI that the port must retain.
3. Missing verbs: Sort, Buy-and-wear, B/G/P hotkeys; each needs server or input work, or must be cut from the mockup.
