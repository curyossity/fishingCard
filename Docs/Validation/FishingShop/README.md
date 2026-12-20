# Fishing shop validation

29 November 2026. Validation of the walrus's tackle shop as the Harbor's first screen (`TackleShopView`, `ShopKeeperIdle`, `TackleShopSetup`). The design and art sources are in [UIThemes/FishingShop](../../UIThemes/FishingShop/README.md).

## Rod Trio (20 December 2026)

The [Rod Trio](../../UIThemes/FishingShop/RodTrio/README.md) art replaces the three rods. The three placeholder rods have been removed, so the catalogue has 12 items. Rods always use the six-slot board, which shows them in one row of three.
- **`ValidateAssets`:** passed 356 assertions. The rod sprites come from `Board/Rods/`.
- **`Begin` (live):**
  - Passed 105 assertions. There are fewer than before because the Rods tab now has 3 slots instead of 6.
  - Nothing was bought: the save still holds 116 Gold from the earlier leak.
  - Rods.png matched the supplier's `On the nails.png`. The capture was not kept.
- **`TackleShopChecks.ValidateRules`:**
  - The catalogue assertions pass: 12 items, their prices, and that only the three TBD reels have no passives.
  - The run still stops later, at the known failure "Pearlwind drew before the Bait's own effect finished".
- **`RodEffectChecks.ValidateRules`:** passed 26 assertions.

## On the room's own wall (20 December 2026)

The board no longer draws the pack's painted wall over the shop room's wooden wall.
- **`ValidateAssets`:** passed 356 assertions; no `wood-and-float` image is drawn.
- **`Begin` (live):** passed 117 assertions (bought nothing: the save still holds the earlier leak, see below).

## Hooks' nails on every board (20 December 2026)

Rods and reels went back to the hooks' nail (the pack's head and stem) instead of the update's reel peg.
- **`ValidateAssets`:** passed 359 assertions; the six-slot arrangement uses `Hardware/nail-head`.
- **`Begin` (live):** passed 117 assertions. Each reel's nail head is 40 x 42 with the 3, 4, 0.6 shadow, over a fixed 22 x 32 stem. The run bought nothing, so the save leak below was not reproduced; the save read the same before, during and after the run.

## No selection glow, bobbing triangles (20 December 2026)

The glow behind the selected item was removed from both boards, and the six-slot selection triangles now bob gently.
- **`ValidateAssets`:** passed 359 assertions. No selection-light sprite is drawn and the view has no light fields.
- **`Begin` (live):** passed 117 assertions. The triangles bob together within 3 board px of their resting height, other slots' triangles stay at rest, and with reduced motion they hold still. The run bought nothing ("none available"; short of Gold for oakspool_reel) because the progression save held the first run's purchase (see below).

**Open issue:** after the first six-slot run, the progression save kept that run's purchase (116 Gold, Tideglass owned and equipped) although the check restores its backup when it finishes. The cause has not been found yet.

## Six-slot board (20 December 2026)

Six-item categories moved to the six-slot board of the Six Reel Update ([source](../../UIThemes/FishingShop/SixReelUpdate/README.md)); the hooks keep the one-row board. Both checks were extended:
- **`ValidateAssets`:** passed 366 assertions.
  - The prefab rests in the one-row arrangement and still matches every fixed layer of `layout.json`.
  - Every header, footer and priced-action layer of `layout.six.json`, and its balance, name, description, button caption and amount rectangles, is where the six-slot placements put it, with that board's shadows; the caption spans are `buttonPriced` and `buttonAlone`.
  - Both arrangements carry their layout's tabs, slots, nails, pitch, reach, hit height, reel peg and swing tuning (2.15 degrees, 0.35 sway, 0.016 pop).
  - The light group is three additive lights at the layout's offsets, right after the wall, hidden by default.
  - Each slot's status (OWNED, mint check and EQUIPPED, slot coin and price, selection triangles) is bound, hidden by default, outside the swing, never catches the pointer, casts the 2, 3, 0.76 shadow and draws each part at the layout's offset. Reels use the update's cutouts; board art is imported clamped with alpha transparency.
- **`Begin` (live):** passed 125 assertions in a fresh comparison Play session (bought and equipped tideglass_reel; short of Gold for oakspool_reel).
  - Rods and reels are on the six-slot board and hooks on the one-row board, with the active tab, rail, details paper and button where each arrangement puts them.
  - Every reel hangs by its eye 28 px under its peg, inside its fixed hit rectangle, with the fixed stem, the 6, 8, 0.63 shadow and the reel tuning; each status sits at its centre and shows the price (coin and digits centred together), OWNED or EQUIPPED.
  - Hooks: selecting moves the one-row marker and light; hovering opens the pointer tooltip at the item and leaving closes it.
  - Reels: selecting pops the reel by at most 1.6% and settles; the triangles frame the status and the light group moves to the selected nail. The details fall back to the selected reel in the fixed panel (no pointer, no price). Inspecting another reel shows its details while the button stays on the selected one. A brushed reel swings within 2.15 degrees.
  - Keyboard navigation inspects a reel; navigation runs between the two rows and down to the button.
  - Selecting the equipped reel keeps EQUIPPED framed by the wider triangles, and the button reads EQUIPPED.
  - Buying turns the status OWNED and offers EQUIP with the caption at `buttonAlone`; equipping fades in the mint EQUIPPED with the flourish (never the one-row cloth), and only one reel shows EQUIPPED. Buying on until a reel is out of reach shows NEED MORE GOLD, keeps its price and buys nothing.
  - With reduced motion, reels neither pop, sway nor swing, and EQUIPPED shows at once without a flourish. The preference is restored afterwards.
  - Switching to the hooks restores the one-row tuning. The Black Market hand-off, Back and setting sail behave as before.

`TackleTopBarChecks.Validate` passed 33. This run's captures were not kept.

## Hanging shop board (19 December 2026)

The stock became the hanging shop board from the Hanging Shop Pack ([source](../../UIThemes/FishingShop/HangingShopPack/README.md)). Both screen checks were rewritten for it:
- **`ValidateAssets`:** passed 276 assertions.
  - The board is the pack's 1060 x 1484 board, scaled uniformly to 720 x 1008 at stage (1192, 36).
  - Every fixed layer of `layout.json` is drawn at its rectangle, with the layout's shadow, 9-sliced exactly where the pack gives a border, and never catches the pointer. No sample text or cursor is drawn.
  - The selection light is additive; the EQUIPPED cloth, marker, light and tooltip start hidden, and the cloth and tooltip never block the pointer.
  - Each of the six slots swings its item under its nail stem and head, casts the item's shadow, and draws no focus frame of its own (the tooltip marks focus).
  - Every catalogue item has board art, a size and an eye pivot; the hooks use the pack's cutouts. Board art is imported bilinear, uncompressed, without mipmaps, with the pack's borders.
- **`Begin` (live):** passed 75 assertions in a fresh comparison Play session (bought and equipped living_hook).
  - Each category opens with nothing selected, the active tab over it, and CHOOSE A ROD / REEL / HOOK on the disabled button; three-item categories hang in one row, six-item ones in two.
  - Every item hangs by its eye under its nail within its row's reach; the three hooks hang exactly at the pack's eyes and sizes.
  - Selecting pops the item and moves the light and marker under it; the button offers BUY with the item's name.
  - Hovering opens the tooltip (name, ability without its colour tags) with its pointer at the item; a second-row item's tooltip opens above it with the pointer flipped, clear of the button. Keyboard navigation opens it too.
  - Buying spends Gold with the purchase flourish and offers EQUIP without a price; the Gold count settles on the balance. Equipping moves the cloth under the item (the marker hides, the light stays) with the equip flourish, and the cloth settles fully shown. Inspecting the equipped item drops the tooltip 26 board px and shows EQUIPPED.
  - The Black Market hand-off, Back and setting sail behave as before.

This run's captures were not kept; the captures below still show the earlier hanging stock. `BlackMarketChecks.ValidateAssets` (76) and `ValidateRules` (27) passed after the change. `TackleShopChecks.ValidateRules` still stops at the known "Pearlwind drew before the Bait's own effect finished".

## Hanging stock (4 December 2026)

The pinned paper board was replaced by stock hanging on nails on the wall ([design](../../UIThemes/FishingShop/NewDirection/README.md#hanging-stock)). Both checks were rewritten for it:
- **`ValidateAssets`:** passed 174 assertions. It was re-run after the ownership bows gave way to the locked shade and the red equipped outline.
  - It passed 176 assertions with the bows.
  - It passed 170 assertions after the shop grew to six rods and six reels on two rows of nails.
  - Earlier on the same day it passed 137 assertions. It was re-run after the selection glow became a thin outline and the items began swinging on their nails.
  - The view's fields, the three tabs and the six nails (two rows of three) are bound.
  - Each nail marks keyboard focus with its own outline, not the shared corners.
  - Each catalogue item has hanging art, a matching outline ring, its size and an eye inside its sprite.
  - Each item swings on a transform pivoted on its nail, with the nail drawn over it. A press does not move it down, and the old selection arrow is gone.
  - The inspection card is hidden, 9-sliced and never blocks the pointer.
  - The scene and hanging art are imported bilinear, and the coin point-filtered.
- **`Begin` (live):** passed 65 assertions.
  - Each category opens with nothing selected and the button idle.
  - Each item hangs by its eye on its nail, its corner on whole reference pixels.
  - Selecting an item pops it (then settles to rest), outlines it, lights only its nail, and buys nothing.
  - Hovering an item opens its card with its name, phase, ability and price, pointing at it. Leaving closes the card, and a click alone draws no frame.
  - A brushed item starts swinging.
  - Switching category starts the new items still.
  - Down from the first row reaches the second.
  - A second-row item's card opens above it, pointing down, clear of the Purchase rail. The capture is `SecondRow.png`.
  - Keyboard navigation frames the item and opens its card.
  - After a purchase, the Gold count rolls down and settles exactly on the balance.
  - An unowned item hangs in the darker locked shade, which is not black.
  - Buying unlocks it to its own colours with the purchase flourish, which finishes cleanly.
  - Equipping rings only that item in its category in deep red and plays the equip flourish.
  - The captures are `Bought.png` and `Equipped.png`.
  - Hiding the shop leaves every item hanging straight.
  - Purchase, equip, the disabled NEED MORE GOLD, the Black Market hand-off and setting sail behave as before.

The captures now show the hanging stock: FirstScreen, Reels, Purchase and BlackMarket, plus a new Inspected.png (a hovered reel's card). The 29 November captures of the board described below remain in the git history (up to commit 5d32e06).

**Catalogue checks (scratch output, 4 December 2026, after the six TBD items were added):**
- **`TackleShopChecks.ValidateRules`:** the catalogue assertions pass. They cover the 15 prices, that only the six TBD items lack passives, and whole-catalogue ownership with its Gold. The run still stops later at the known "Pearlwind drew before the Bait's own effect finished".
- **`EquipmentControllerChecks.Validate`:** passed.
- **`EquipmentPassiveChecks.Validate`:** fails with the same known Pearlwind failure.

## Checks (29 November 2026, pinned board)

**`TackleShopScreenChecks.ValidateAssets`** (Fishing Cards → Validation → Tackle Shop (Assets)) ran in edit mode and passed 206 assertions. It covers:
- The prefab is hidden by default, and its canvas sits between the Harbor (80) and the transition and preparation layers.
- Every view field is bound, with three tabs and six item places.
- Every catalogue item has card and preview art.
- Every shop sprite is imported point-filtered, uncompressed and without mipmaps.
- The 115 keeper frames each have a lamp state.
- The comparison scene's Harbor is bound to the shop instance.

**`TackleShopScreenChecks.Begin`** (Fishing Cards → Validation → Tackle Shop (Live)) ran in a fresh Play session of the comparison scene and passed 34 assertions. Result: [LiveVerification.json](LiveVerification.json).
- The shop is the first screen, over the Harbor hub, with the controller's Gold.
- Each category shows the catalogue's items, selects the equipped item or the first, and shows lone pins in empty places.
- Selecting a card changes only the inspection; nothing is bought or equipped.
- Hovering or clicking a card draws no focus frame. Navigating to it with the keyboard (arrow key held) does.
- The cheapest unowned item was purchased (Gold spent, EQUIP offered), then equipped (EQUIPPED, plank disabled). When the item is unaffordable, the check instead requires the disabled NEED n MORE plank.
- A real Space key press through the Input System opens the Black Market over the shop (re-run 1 December 2026 for the [Branching Descent](../../Branching%20Descent%20Mechanic.md), which has no tag preparation). A second press stacks nothing.
- Backing out of the Black Market returns to the shop. The on-screen prompt (now "Press Space to set out") opens the Black Market again.
- Setting sail starts the expedition on the first biome's map and closes the shop.

The live check backs up the progression save before it starts and restores it afterwards, whether it passes or fails. After the run, the saved document matched its starting state: the same Gold and ownership, with no test purchase.

## Captures

| File | Shows |
| --- | --- |
| [FirstScreen.png](FirstScreen.png) | The shop on entering the game: Rods, the first rod selected |
| [Reels.png](Reels.png) | The Reels category with the second reel selected (lifted card) |
| [Purchase.png](Purchase.png) | After buying and equipping the cheapest unowned item (the Barbed Hook in this run): EQUIPPED on the card and sheet, the plank dimmed |
| [BlackMarket.png](BlackMarket.png) | Space opened the Black Market over the shop |

## Regression checks

These checks ran with the change:

| Check | Result |
| --- | --- |
| `TackleTagPreparationChecks.ValidateAssets` | Passed (116) |
| `BlackMarketChecks.ValidateRules` | Passed (16) |
| `BlackMarketChecks.ValidateAssets` | Passed (28) |
| `TackleShopChecks.ValidateRules` | Fails: "Pearlwind drew before the Bait's own effect finished" |

`TackleShopChecks.ValidateRules` was pointed at a scratch folder. The failure comes from the equipment passive timing in `EquipmentPassiveRuntime`, which this change does not touch.

## Not covered

- **Human checks:** the idle animation's feel, the sound of the shop's controls, and gamepad-only navigation have not been checked by a person.
- **`SampleScene`:** the scene in Build Settings is not bound to the shop.
