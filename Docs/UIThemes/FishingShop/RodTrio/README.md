# Rod Trio

The project owner supplied this art on 20 December 2026 to replace the shop's rods. It is board art for the
[Six Reel Update](../SixReelUpdate/README.md)'s six-slot board, and the shop now sells only these three rods.

- **Rods, left to right:**
  - Driftwood: warm wood.
  - Ironback: blue steel.
  - Stormbent: jade and gold.

  Each is a two-section travel rod with its own suspension ring.
- `stock.rods.json` says how each rod hangs:
  - Its canvas is 320 x 1024 RGBA, with the eye at (160, 96), so the Unity pivot is (0.5, 0.90625).
  - It is drawn 87.5 x 280 on the 1060 x 1484 board, with the eye 28 board px under the nail.
- `Unity Handoff.txt` is the supplier's placement note.
- `On the nails.png` is the supplier's composition preview on the current board, hardware, prices and coin. It is for
  reference only.
- **Provenance:**
  - The art was generated together for this shop, then split and checked at board scale.
  - No text, price, nail, shadow or background is baked into the rod PNGs.
  - The source is the owner's `output/Tackle Shop UI/Rod Trio/` delivery.

## In the game

- **Sprites.** The game copies `Board/Rods/{driftwood,ironback,stormbent}.png` unchanged into
  `Assets/UIThemes/TackleApparatus/Art/Shop/Board/Rods/`. `TackleShopSetup` imports them with the board's settings.
- **Stock data.**
  - `Tools/Art/make_shop_board_stock.py` merges `stock.rods.json` and the Six Reel Update's `stock.reels.json` into
    `Board/stock.json`.
  - It keeps only items in the catalogue (`EquipmentDefinitions.json`).
  - Every catalogue item now has board art, so no item uses the interim `Art/Shop/Hanging/` art.
- **Catalogue.** The three placeholder rods (Bonecarve, Vermilion and Brassbound, each "TBD") are removed from
  `EquipmentDefinitions.json`, the generated catalogue and their card definition assets. The shop now sells 12 items:
  - 3 rods;
  - 6 reels, 3 of them still "TBD";
  - 3 hooks.
- **Board.** Rods always use the six-slot board, like the reels (`TackleShopView.sixSlotCategories`). With three rods,
  only the top row is filled. The handoff says to keep the current six-slot layout and hardware.
- **Rod hardware.** The rods hang from the hooks' nail, as the reels do. Like the reels, they use the six-slot swing
  tuning.

Validation: [FishingShop](../../../Validation/FishingShop/README.md#rod-trio-20-december-2026).
