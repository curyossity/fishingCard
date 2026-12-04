# Fishing shop validation

29 November 2026. Validation of the walrus's tackle shop as the Harbor's first screen (`TackleShopView`, `ShopKeeperIdle`, `TackleShopSetup`). The design and art sources are in [UIThemes/FishingShop](../../UIThemes/FishingShop/README.md).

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
