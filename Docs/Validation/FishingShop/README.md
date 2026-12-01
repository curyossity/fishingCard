# Fishing shop validation

29 November 2026. Validation of the walrus's tackle shop as the Harbor's first screen (`TackleShopView`, `ShopKeeperIdle`, `TackleShopSetup`). The design and art sources are in [UIThemes/FishingShop](../../UIThemes/FishingShop/README.md).

## Checks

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
