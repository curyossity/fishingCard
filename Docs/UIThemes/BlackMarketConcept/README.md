# Black Market concept art

28 November 2026. Concept artwork for the [Black Market](../../Black%20Market%20Mechanic.md), now implemented. The same script exports the production sprites to `Assets/UIThemes/TackleApparatus/Art/BlackMarket/` (see the [validation captures](../../Validation/BlackMarket/README.md) for the screens in Unity). The mockups show prototype contract values counted in unique species, not final content.

## Direction

The contract choice opens from the Harbor before setting sail, so it uses the same Tackle Apparatus scene: the desk, title plaque, rope with brass clips, control console, buttons and pixel fonts. Two things set the Black Market apart:
- **The room:** the same desk lit like a back room, with darker edges and a warm pool of lantern light behind the contracts.
- **The contracts:** aged bills of sale. Each has a buyer's ink stamp, an oxblood wax seal with a hook-and-key mark, and a red SIGNED stamp once accepted.

Each contract shows, top to bottom:
1. Its name.
2. The buyer's emblem and description.
3. What the buyer wants.
4. Its counting method, which the supplement requires every contract to state.
5. Its partial and full rewards.

The selected contract lifts, gains brass focus corners and a warm glow, and is stamped SIGNED. The two passed-over contracts dim. The console readout confirms the signed contract and its best reward.

During the expedition, the concept placed a slim contract tab at the foot of the YOUR RIG cabinet (superseded in the game by a bookmark ear on the right screen edge that slides the contract out; see the validation captures). Its pips fill as qualifying creatures join the rig. A tick marks the partial threshold, and the note shows the share secured so far. At expedition end, the haul receipt lists the normal haul, the Black Market line and the total.

## Files

| File | Content |
| --- | --- |
| [BlackMarket-1920x1080.png](BlackMarket-1920x1080.png) | Contract choice screen, Predator's Feast signed |
| [BlackMarket-Components.png](BlackMarket-Components.png) | Offer, signed and passed-over cards; five buyer emblems; seal and stamp; tracker at 0/3, partial and full; haul receipt |
| [BlackMarket-Landing.png](BlackMarket-Landing.png) | Tracker on the Landing screen, in the rig cabinet. The base capture (commit `64735bc`) predates the empty tank. |
| `Assets/contract-card.png` | Contract frame, 220 x 270 native at 2x, without text |
| `Assets/emblem-*.png` | Buyer stamps (32 x 32 native): collector, predator, shipment, armored, extremes |
| `Assets/wax-seal.png`, `Assets/signed-stamp.png` | Concept seal (36 x 36 native; the game now uses the supplied seal, below) and SIGNED stamp |
| `Assets/contract-tracker.png` | In-expedition tab (150 x 34 native) |
| `Assets/layout.json` | Native rectangles of the text slots, emblem, seal and pips for a future Unity setup |

## Provenance

- **Generated:** every new asset and mockup is drawn procedurally by [`Tools/Art/make_black_market_art.py`](../../../Tools/Art/make_black_market_art.py). It is deterministic (fixed seeds) and uses no image-generation service.
- **Palette and helpers:** the palette ramps and pixel helpers come from `Tools/Art/make_combat_cards.py`, sampled from the painted Tackle Apparatus assets.
- **Reused art:** the reused painted pieces (desk, plaques, console, buttons, rope, clips, readout) are the existing Tackle Apparatus assets under `Assets/UIThemes/TackleApparatus/Art/Common`. Their provenance is in [TackleApparatusConcept](../TackleApparatusConcept/README.md).
- **Back-room background (30 November 2026):** `Backgrounds/chatgpt-back-room.png` was generated with ChatGPT's built-in image generation. It used the [preserved prompt](Backgrounds/ChatGPTPrompt.txt), with the phases' desk and the screen's layout as attached references (`ChatGPTReferences/`), the same way the phases' own art was made. It came back at 1672 × 941, the size of the desk's source, and is scaled to 1920 × 1080 as `Assets/UIThemes/TackleApparatus/Art/BlackMarket/market-back-room.png`.
- **Candle animation (1 December 2026):** the candle's flame is a separate animated layer, also generated with ChatGPT's built-in image generation from the background and the candle close-up (`ChatGPTReferences/3-candle-closeup.png`):
  - `Backgrounds/chatgpt-back-room-no-flame.png` is the same background with the flame painted out. Only the flame's own pixels, slightly grown and feathered, are taken from it, so the painted candle light on the wall and table and the rest of the approved background stay unchanged.
  - `Backgrounds/chatgpt-candle-flame-sheet.png` is an 8-frame flame loop (4 × 2 cells of 384 × 512). Both prompts are preserved in [ChatGPTCandlePrompts.txt](Backgrounds/ChatGPTCandlePrompts.txt).
  - [`Tools/Art/make_black_market_candle.py`](../../../Tools/Art/make_black_market_candle.py) patches the background, cuts the frames, removes the sheet's faint painted halo, scales the frames to the painted flame's height, and grades their colour to the painted flame (saturation and brightness scaled by the ratio of the two flames' medians; the shading and dark outline are kept) (62 px canvases, each flame's foot on the same point over the wick). It also draws `candle-glow.png`, an edgeless warm light used twice in game (a wide light over the corner and a small core at the flame, both drawn additively with the `Deepwater/UI Light` shader so they brighten the painting instead of hazing it), and writes `candle-layout.json`, which `TackleBlackMarketSetup` uses to place the layer.
  - Two other images ChatGPT returned are kept for reference only and are not used: `chatgpt-back-room-1920x1080.png` and `chatgpt-back-room-pistol-coins-alternative.png`.
- **Fonts:** Press Start 2P and VT323, both OFL, from `TackleApparatusConcept/AssetLibrary/Fonts`.
- **Emblems:** original icons (magnifier, shark fin, fish crate, scallop, balance scale); no game artwork was copied.

Seven later emblems (reef coral, ghost fish, hunter and prey, ledger, rosette, cut gem, packed school) are drawn in the same stamp style by `Tools/Art/make_contract_emblems.py` (18 December 2026). They are original icons, and they go straight to the production folder without concept mockups. `make_black_market_art.py` no longer runs, because `make_combat_cards.py` was rewritten for the new combat cards and dropped the helpers it imports.

### Painted bills (18 December 2026)

The project owner generated painted contract bills with an AI image generator and supplied them as `Bills/<contract id>.png`: 1136 × 1385, the torn paper cut out on transparency, all with the same paper outline. All twelve contracts have one: ten arrived first, then Rare Haul and Tight School. The native bill remains only as the fallback for a contract added without a painted bill. Each bill letters its name, an illustration, a buyer's quote, the requirement, the bonus on a teal ribbon, and the wax seal. The game draws only the live progress (in the empty strip below the ribbon), the SIGNED stamp, the selection outline and the dimming.

- [`Tools/Art/make_contract_bills.py`](../../../Tools/Art/make_contract_bills.py) crops each bill to the paper and scales it to 880 × 1080, twice its screen size, as `Assets/UIThemes/TackleApparatus/Art/BlackMarket/Bills/bill-<id>.png`. It stops if a bill's outline differs from the others. The supplied cut-out runs outside the torn edge, which left the generator's black backdrop between the paper's teeth as a thick dark border. The script re-cuts it: near-black pixels connected to the outside become transparent, and a thin ink line is kept along the torn edge. The re-cut edge is identical on all twelve bills, so the script also traces one selection ring on it (`bill-outline.png`, white, tinted yellow in game). The signed painted bill uses that ring in place of the native bill's `contract-outline.png`.
- The bills' quotes and buyers differ from the contracts' native buyer text. Only the native bill shows that text.
- **The numbers are baked in.** `TackleBlackMarketSetup.PaintedBills` records the requirement number and bonus read off each bill. If a contract's threshold or bonus changes, `BlackMarketChecks.ValidateAssets` fails and names the bill to regenerate.
- **Supplied file name:** `the-collector.png` was supplied under that name and saved as `collector.png`, to match the contract id.

### Wax seal (18 December 2026)

The project owner generated a red wax seal with a hook mark to match the painted bills, and supplied it as `Seal/wax-seal-source.png` (1254 × 1254, transparent). [`Tools/Art/make_wax_seal.py`](../../../Tools/Art/make_wax_seal.py) does the following:
- crops it tight to the wax;
- makes the slightly translucent wax opaque;
- scales it to 144 × 144, twice its largest screen size.

The result is written over the game's earlier pixel `wax-seal.png`, so every use keeps its reference and shows the new seal: the Set Sail plate, the contract drawer's ear, the native bill's seal and the HAUL PAID contract line. It is now filtered smoothly. The concept's own `Assets/wax-seal.png` is unchanged. `make_black_market_art.py` would overwrite the game seal if it ran again, but it no longer runs.

Ocean's Extremes uses the balance-scale emblem with no final tag pair; the supplement keeps the pair open.

## Not yet decided

- **Reduced motion:** the selected card's lift and glow need a reduced-motion behaviour.
- **Final content:** contract names, buyers and values are prototype placeholders.

## In the game

The game's contract screen now differs from the concept in a few ways (30 November 2026):
- **No rope or clips:** the contracts no longer hang from a rope with brass clips; they lie directly on the desk.
- **No pins:** the game's contracts have no brass pins in their top corners. The concept bill keeps them; `make_black_market_art.py` exports the game's card without them.
- **No signed frame:** the signed contract no longer gets brass corner marks. It keeps its lift, warm glow and SIGNED stamp.
- **Hover:** hovering a contract raises it slightly over a soft shadow.
- **Keyboard and gamepad focus:** the corner marks appear only for keyboard or gamepad focus, as everywhere in the Tackle UI.
- **A back room and HUD plaques instead of the machine:** the screen is set one room further back in the phases' world. The background is a smuggler's back-room table painted in the same style as the phases' desk: dark planks with a coin pouch, a candle, a dagger, a wax seal stamp and a tied scroll in the corners. It keeps the phases' header plaque, and no longer uses the machine's control console or its gold and teal buttons. The bottom row is three standalone plaques from the HUD family:
  - BACK on a dark screwed plate;
  - the status on a wider plate of the same kind;
  - SET SAIL on the brass haul plaque with the Black Market's wax seal, dimmed until a contract is signed.
