# Six Reel Update

The project owner supplied this update to the [Hanging Shop Pack](../HangingShopPack/README.md) on 20 December 2026. It
adds the six reels' board art and a six-slot arrangement of the board for six-item categories.

- `Preview.png` is the approved preview, put together from the new cutouts and the existing board sprites. Its sample
  states, prices, name and description are reference only.
- `layout.six.json` describes the six-slot board in board pixels (1060 x 1484, top-left origin), with shadows as right,
  down, opacity:
  - the compact header, rail and tabs;
  - the nails at x 204, 523 and 849, on rows y 274 and 639;
  - fixed hit rectangles;
  - each slot's status centre and the parts of the price, OWNED and EQUIPPED statuses;
  - the selection triangles and the three-light selection group;
  - the fixed details panel and the button's text rectangles;
  - the reels' swing tuning: 2.15 degrees, 0.35 sway and 0.016 pop.
- `stock.reels.json` says how each reel hangs: the eye at (150, 24) of its 324 x 280 canvas, 28 px under the nail.
- `Unity Handoff.txt` gives the placement and interaction notes.

## In the game

- **Sprites.** The game copies the 13 sprites unchanged into `Assets/UIThemes/TackleApparatus/Art/Shop/Board/`, imported
  with the board's settings:
  - `Reels/`: the six reels;
  - `Hardware/reel-peg`;
  - `Money/slot-coin`;
  - `States/`: owned, check-mint, equipped-mint, select-left and select-right.

  `layout.six.json` is copied beside `layout.json`.
- **Stock data.** `Tools/Art/make_shop_board_stock.py` merges `stock.reels.json` into `Board/stock.json`. The rods'
  board art arrived later with the [Rod Trio](../RodTrio/README.md).
- **Which board a category uses.** `TackleShopSetup` builds both arrangements. `TackleShopView` uses the six-slot board
  for rods and reels (`sixSlotCategories`) and for any category of more than three items; the three rods fill its top row. The hooks keep the pack's one-row board, so the header moves
  between the two boards when switching to and from the Hooks tab.
- **Selection.** At the owner's request (20 December 2026) the selected item has no glow behind it on either board: the
  update's three-light group and the pack's single selection light are not drawn. The gold triangles bob 3 board px up and
  down over 1.1 s instead, and hold still with reduced motion.
- **Nails.** Also at the owner's request (20 December 2026), rods and reels hang from the same nail as the hooks (the
  pack's `Hardware/nail-head` and its 22 px stem, kept 32 px long); the update's `Hardware/reel-peg` is imported but not
  drawn.
- **Details panel.** The highlight in the six-slot details is dark teal (17, 74, 62). As on the one-row board, it picks out
  only amounts and percentages, so it does not highlight words such as "Unknown" the way the preview does.

Validation: [FishingShop](../../../Validation/FishingShop/README.md#six-slot-board-20-december-2026).
