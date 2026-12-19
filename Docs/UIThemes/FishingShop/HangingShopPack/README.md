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

The pack covers one row of three items. Six-item categories (rods and reels) hang in a second row, a layout the game adds:
the second row hangs 430 board px below the first, items reach at most 250 px below their eyes, the badges, marker and tooltip
rise 89 px, and a second-row item's tooltip opens above it with its pointer flipped.
