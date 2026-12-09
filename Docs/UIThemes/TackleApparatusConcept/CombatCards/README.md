# Landing combat cards: art source

Added 27 November 2026; the two card frames were replaced on 9 December 2026 by the owner's painted designs. The cards give the Landing machine a clear "your side, their side" read:

| File (`Assets/UIThemes/TackleApparatus/Art/Landing/Combat/`) | Size | Role |
| --- | --- | --- |
| `strike-panel.png` | 896 × 402, shown at 448 × 201 | **Strike panel**, the player's side and the card that rams: teal machine-steel frame, dark display, brass ram edge on the right. YOUR STRIKE (underlined), the hook, READY and CENTER SCORES MOST are native text and images on the display. |
| `creature-card.png` | 872 × 438, shown at 436 × 219 | **Creature card**: rust-iron frame, parchment window for the portrait, dark tag tab top right, brass-rimmed Resistance slot along the bottom. |
| `hook-icon.png` | 48 × 78 (native 16 × 26 at 3×) | Brass hook on the Strike panel. |
| `bar-fill.png` | 12 × 20, 2 px nine-slice border | Red Resistance fill. |

| `landing-machine-empty.png` | 1739 × 904 | The Landing machine with its two original painted panels erased, so the cards sit directly on the machine's own recess. |

### Empty machine interior

[`Tools/Art/make_empty_landing_machine.py`](../../../../Tools/Art/make_empty_landing_machine.py) derives `landing-machine-empty.png` from the untouched `Integrated/landing-machine.png`:

- **The fill:** the old panels sat inside the dark recess with a narrow channel of clean recess around them. The script fills the panel area, including the old panels' drop shadows, with a Coons-patch blend of that channel's colours. This keeps the recess shading, which is darker under the top bevel. It adds quiet 2×2 grain on top.
- **The corners:** the fill follows the recess's chamfered corners, so the original bevel survives.
- **Everything else:** every other pixel and every alpha value is copied byte for byte.
- **Import:** `LandingCombatCardsSetup` imports it with the original's settings and draws the machine from it. It also switches off the old collision housing, which showed a flat dark block where the painted panels were.
- **Rerun:** `.local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_empty_landing_machine.py Assets/UIThemes/TackleApparatus/Art/Landing/Integrated/landing-machine.png Assets/UIThemes/TackleApparatus/Art/Landing/Combat/landing-machine-empty.png`

## How they were made

### Card frames (9 December 2026)

- **Source:** the owner supplied both frames and a mockup of the Landing machine, generated in ChatGPT. They are kept with their hashes in [`RamCards/`](RamCards/Source.json). **They are AI-generated content.**
- **Processing:** [`Tools/Art/make_ram_cards.py`](../../../../Tools/Art/make_ram_cards.py) does the following to each frame:
  - crops it to its visible bounds;
  - makes its body fully opaque (the sources store it at alpha 250–254);
  - resamples it premultiplied to twice its display size, so the impact camera's zoom stays sharp.
- **Layout:** it writes [`Tools/Art/ram-cards-layout.json`](../../../../Tools/Art/ram-cards-layout.json) with each card's convex silhouette and live regions, which `LandingCombatCardsSetup` uses. The frames import bilinear, uncompressed and without mipmaps.
- **Rerun:** `.local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_ram_cards.py`, then **Fishing Cards → Landing Feedback → Install Combat Cards**.
- **Layout follows the mockup.** The Strike panel has no header tab or label slot. Its label sits top-left on the display, underlined, and reads YOUR STRIKE at rest. While a contributor is shown it reads that creature's name and level, and after the challenge CREATURE LANDED or NO ATTEMPTS LEFT. The legend reads CENTER SCORES MOST.
- **Not carried over:** the ruler marks on the mockup's parchment are not part of the frame and are not drawn.

### Hook and bar fill

- [`Tools/Art/make_combat_cards.py`](../../../../Tools/Art/make_combat_cards.py) draws the hook (at 3×) and the Resistance bar fill (at 2×) on their native pixel grids and scales them with nearest neighbour. The brass ramp is sampled from the existing painted assets.
- **Rerun:** `.local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_combat_cards.py <out_dir>`, copy `hook-icon.png` and `bar-fill.png` into `Combat/`, and move `layout.json` to `Tools/Art/combat-cards-layout.json`.
- **Provenance:** made with the free local Pillow/numpy script only; not AI-generated. The 27 November procedural card frames it used to draw are retired.

## Design review (27 November 2026, retired frames)

The direction was reviewed in Penpot on page **13 - Landing Combat Cards (Proposal)**:

- "B (new design)" is the chosen direction, with at-rest, hit-lands and card-state boards.
- "A (existing art)" is kept as the alternative that reused the original standalone frames.
- An earlier flat vector draft was rejected as not matching the game.

Checked with the `create-game-assets` skill's `asset_report.py`: frames have alpha, tight palettes and no oversize. The bar fill is intentionally fully opaque.
