# Black Market: painted title and buyer footer

Supplied by the project owner (20 December 2026) as a changes-only pack over the existing Black Market screen.

- `01 Choose a buyer.png` and `02 Ghost Catch selected.png` are the approved previews, before and after a buyer is chosen.
- `Layout.json` gives each new sprite's stage rectangle and shadow; `Unity Handoff.txt` explains the changes.

The six sprites (`market-title`, `market-title-flourishes`, `market-title-divider`, `market-back-arrow`, `market-back-label`,
`market-set-sail-active`) are copied unchanged into `Assets/UIThemes/TackleApparatus/Art/BlackMarket/`. `TackleBlackMarketSetup`
places them; the title and Back are point-filtered, the lit Set Sail face bilinear like its resting plate.

Not followed from the previews: in game the offers stay dimmed until one is chosen, and the unchosen ones stay dimmed after.
