# Fishing shop: design exploration

Started 29 November 2026; design only, with no game integration and no shop rules (stock, prices and currency stay open in the GDD).

The stock in game is now the [Hanging Shop Pack](HangingShopPack/README.md) board (19 December 2026), with the [Six Reel Update](SixReelUpdate/README.md)'s six-slot board for rods and reels (20 December 2026) and the [Rod Trio](RodTrio/README.md)'s three rods (20 December 2026).

## Direction

- **Style targets:** two references supplied by the user, a crocodile-bartender curiosity bar and a forest cottage.
  - **Crisp pixels:** dark outlines and flat colour with two or three shading steps.
  - **Palette:** a warm limited palette of rust, wood brown, plum, olive, cream, dull brass and deep teal.
  - **Objects with personality:** for example, bait jars with faces.
  - **Light and composition:** warm lantern light with deep shadow, and a dense but readable layout.
- **Shopkeeper:** an old walrus with yellowed tusks, a small yellow sou'wester, a chunky cream knit sweater and a pipe between his tusks.
  - He is generated separately on a plain background and composited behind the counter, so he can become his own animated layer.
  - Planned idle animations: belly breathing, heavy-lidded blinks, whisker twitch, pipe puff, polishing a lure, a slow nod on purchase.
- **Room:** a small cluttered seaside tackle shop.
  - Lanterns, lures hanging on strings, bait jars with faces, a stuffed pufferfish, a diving helmet, nets, a porthole on a teal sea, a chalk price board.
  - A counter in the foreground where the upgrades for sale will sit.

## Files

| File | Made from |
| --- | --- |
| `Concept-A.png` | `Generated/room-b-s413.png` (shop) + `Generated/walrus-a-s423.png` (walrus, cut from its plain background), composited behind the counter, box-downscaled to 480 × 270, 128 colours, shown at 4× |
| `Concept-A-960.png` | Concept-A at 960 × 540 (2×), resolution comparison |
| `Concept-B.png` | `Generated/room-c-s433.png` (muted, no window, denser shelves) + `Generated/walrus-a-s423.png` (cut out, slightly desaturated and darkened to match the softer light), placed behind the counter between the two lamps, box-downscaled to 480 × 270, 128 colours, shown at 4× |
| `Concept-C.png` | **Art-directed.** Same layers as Concept-B, assembled by `Tools/Art/make_shop_concept.py`. The script applies: one warm focal pool from the two counter lamps on the keeper and counter; the room falls off into cool plum-blue shadow with a vignette; a soft contact shadow behind the keeper; a warm rim on his silhouette; his own colours partly kept so his grey skin stays grey; a 40-colour palette with roles (shadow, wood, light, cream, ochre, teal, rust, olive, grey, accent), mapped by perceived colour (CIELAB). The result is 480 × 270 shown at 4×. |
| `Generated/` | All explorations; each PNG has a `.json` with its exact prompt, seed, size, steps and pixel-art LoRA strength (0.6 for the `room-b` and `walrus-a` sets) |

## Provenance

- **Generation:** local only, with no paid or hosted service.
  - **Tool:** ComfyUI (`.local-tools/comfyui`, git-ignored).
  - **Model:** Z-Image Turbo (Tongyi-MAI, Apache-2.0) with the tarn59 pixel-art LoRA (Apache-2.0).
  - **Driver:** `Tools/Art/comfy_generate.py`.
- **Disclosure:** these images count as pre-generated AI content for store disclosure.
- **References:** the user's references were described in the prompts only. They were not used as inputs or copied.

## Keeper idle animation

[IdlePreview.gif](IdlePreview.gif) is a 9.6 s seamless loop at 12 fps, shown at 2×. It is built by `Tools/Art/make_keeper_idle.py` from the native layers in `Layers/`, which `make_shop_concept.py` writes when given a layers folder:
- `room.png`: the shop with no keeper.
- `keeper.png`: the walrus, RGBA.
- `counter.png`: the counter rows that sit in front of him.
- a `-dim` variant of each, for the lamp flicker.
- `layout.json`: the keeper box, the counter line and the lamp positions.

All motion moves whole native pixels, so the pixel grid never blurs:
- **Breathing:** three slow breaths per loop. On the in-breath he rises 1 pixel and his head 1 more (the collar row stretches).
- **Blinks:** the heavy lids close over the eye slits (half, closed, half) at irregular moments, once a double blink.
- **Pipe smoke:** a lazy ribbon of puffs from the pipe bowl. They swell from 3 to 7 pixels on a slow S-curl, stay pale, then fade through the palette greys.
- **Lamp flicker:** mostly steady, with short irregular dips to the dimmed state.

**For Unity later:** `Layers/keeper-idle/` holds the 115 keeper frames (native, with alpha) and `idle.json`. The file lists every frame's breath offset, blink state, lamp state and smoke puffs, so the same timing can be rebuilt as layered sprites instead of a baked loop.

## Purchase panel (ShopUI-Rods / -Reels / -Hooks.png)

This is a design mockup only and is not in the game. Cast n Chill is the reference for the layout and interaction; the look keeps Deepwater's dark nautical atmosphere. `Tools/Art/make_shop_ui.py` builds all three images.

**Screen split**
- The shop scene takes the left 60 % (288 native px) and the catalogue the right 40 %.
- The scene layers move 105 native px (420 screen px) left, which centres the walrus in the visible shop.
- The keeper's size, the idle animation layers, the counter, the lighting and the decorations are unchanged; the same offset applies to all of them.
- The catalogue is a separate UI layer.

**Catalogue: a pinned equipment board**

The board is part of the shop's pixel art. Top to bottom:
1. Category cards with Rod, Reel and Hook icons.
2. A sign plank with the category and the Gold balance.
3. The selected item's pinned sheet: large art, name, ability text and price.
4. A three-column grid of pinned item cards. Each card shows its price, or OWNED or EQUIPPED.
5. The action plank: PURCHASE, EQUIP, or a dimmed EQUIPPED.

**Look**
- **Contract paper:** the cards, tabs and sheet are drawn exactly like the Black Market contracts. They use the shared helpers in `make_combat_cards.py`, drawn on the shop's 4× grid. Each has deckled sides, a torn foot, clipped top corners, paper that ages toward the edges, a dark outline and wear specks, with no pins.
- **Ink bands:** dark bands hold the text, the way a contract does. The item name sits in the sheet's title band, and the price (or OWNED / EQUIPPED) in a reward-row band. Text uses the contracts' colours: cream in the bands, ink on the paper, brass for ownership.
- **Selection:** the selected card and the open category lift 3 px off the board with a deeper shadow. The other cards and tabs are dimmer.
- **Empty places:** bare board with a lone pin, as room for future stock.
- **Inside the frame:** everything is pinned inside the board's frame logs, in a native area of 145 × 223 px. Item art is 40 px in the sheet, 26 px on cards and 14 px on tabs, and a lifted card still clears the frame.

**Same pixel parameters as the shop**
- **Model and prompt:** the board and sign planks are generated with the same local Z-Image Turbo + pixel-art LoRA (0.6) setup and the same style prompt as the room, with 2 seeds each in `Generated/board/`. The chosen seeds are in `MATERIALS`. The generated card and sheet are kept but no longer used.
- **Grade:** the board and planks are graded like the room, in its cool plum shade.
- **Grid:** each material is box-downscaled straight to its native size on the 480 × 270 grid, shown at 4×.
- **Palette:** every pixel is mapped to the shop's 40-colour palette by CIELAB.
- **Item art:** generated with the same setup, 2 seeds per item in `Generated/items/`, with the chosen seeds in `PICK`. Each item is cut out, given the lamp-lit grade, fitted to native size (50 px preview, 30 px card, 16 px tab), palette-mapped and given a 1 px outline. The processed sprites are in `Layers/items/`.

**Text** is native UI text in the game's PressStart2P and VT323.

**Content and state**
- Names, prices and ability texts come from the current `TackleShopCatalog.asset`. Those abilities are the review inventory in `Docs/Equipment Passive Rules.md` and are not approved, so the text is a placeholder.
- The Gold balance and the owned/equipped states are illustrative.

## In the game

The shop is the Harbor's first screen in the comparison scene (see [Architecture](../../Architecture.md) and the [validation](../../Validation/FishingShop/README.md)).

**Production art.** `make_shop_ui.py` exports the board's production art to `Assets/UIThemes/TackleApparatus/Art/Shop/`:
- the board and planks;
- the paper for each tab and card position, resting and lifted, with the board shadow baked in;
- the item art at 26 and 40 px, the coin and the pin;
- `layout.json` with the native rectangles.

**Shop scene (2 December 2026).** The scene behind the board is now the [new direction](NewDirection/README.md): `make_walrus_shop_idle.py` exports it to `Art/Shop/Scene/`. The yellow-sou'wester walrus, his room, counter and idle loop described above are retired from the game; `make_keeper_idle.py` still rebuilds their preview.

**Building the screen.** **Fishing Cards → UI → Tackle Apparatus → Install Tackle Shop** (`TackleShopSetup`) imports the art point-filtered. It then builds the board at 4× from `layout.json` and the scene, smoothly scaled, from `Scene/scene.json` and binds the shop to `JournalHarborFlow`. Text is native TMP in PressStart2P and VT323.

**Behaviour.** The shop shows the real catalogue, Gold, ownership and loadout, and purchases and equips go through the controller. Space, gamepad Start or the prompt on the counter opens the Black Market.

**Not decided.** The equipment effects and prices are still the review inventory in `Docs/Equipment Passive Rules.md`. No shop-specific sounds are assigned yet.
