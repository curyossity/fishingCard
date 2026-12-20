# Hanging Shop Pack

The source of the tackle shop's board: the hanging stock on the wall beside the walrus, supplied by the project owner as a
complete art pack (19 December 2026).

- `Preview/Approved.png` is the approved concept and `Preview/Rebuilt.png` the board reassembled from the pack's PNGs.
- `Layout.json` places every layer in the board's 1060 x 1484 pixels (top-left origin), with shadows, the hooks' eyes and
  pivots, the slot and tab centres, and the resizable parts' borders. `Unity Handoff.txt` explains placement and interaction.
- `Sample Text/` shows the reference lettering for the live fields; it is never drawn in game.
- The layered `Hanging Shop.psd` and the optional cursor sprite stay outside the repository.

The game copies the sprites (Wall, Header, Tabs, Lettering, Hardware, Hooks, States, Tooltip, Money, Action) unchanged into
`Assets/UIThemes/TackleApparatus/Art/Shop/Board/`, with `Layout.json` as `layout.json`. `TackleShopSetup` builds the board
from it. `Tools/Art/make_shop_board_stock.py` writes `Board/stock.json`, which says how each catalogue item hangs: the
three hooks from the pack, the rods and reels on their older hanging art (`Art/Shop/Hanging/`, marked `interim`) until their
board art is supplied.

The game does not draw the pack's `Wall/wood-and-float`: at the owner's request (20 December 2026) the board hangs on the
shop room's own wooden wall behind it.

The pack covers one row of three items, which the hooks still use. Six-item categories (rods and reels) use the six-slot
board from the [Six Reel Update](../SixReelUpdate/README.md) (`Board/layout.six.json`), which replaced the game's earlier
two-row layout (430 px pitch, flipped tooltip).
