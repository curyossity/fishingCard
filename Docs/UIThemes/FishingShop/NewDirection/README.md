# Walrus shop: new direction

This is the tackle shop's scene: a walrus keeper, his room and a hanging lamp. It has been the game's shop scene since 2 December 2026. Since 4 December 2026 the stock hangs on nails on the room's wooden wall (see [Hanging stock](#hanging-stock)), replacing the pinned paper board from the [parent folder](../README.md).

## Sources

All images were generated with ChatGPT's built-in image generation. For store disclosure, they count as pre-generated AI content.

- **`Source/FullResolution/`** is what the game uses: ChatGPT's original renders, delivered on 3 December 2026.
  - `room-source.png`: the room plate, 1672 × 941.
  - `keeper-source.png`: the walrus as a raw cutout, with partial alpha.
  - `lamp-unlit-new-transparent.png`: the lamp in use, a clean cutout on a 1268 × 1240 canvas.
  - `lamp-fire/`: its flame, a 40-frame loop at 20 fps made in the local PixelFX painter. `lamp-fire.json` places it on the lamp's canvas. The PixelFX licence and notices are alongside.
  - `lamp-unlit-source.png`: the first lamp, on a faint fake checkerboard. It is replaced and kept as a record.
  - `shop-concept-source.png`: the assembled concept, used for lighting and placement.
- **`Source/` (top level)** holds the first delivery, with `manifest.json`. Those images had already been reduced to 640 × 360 and enlarged 3× with hard pixel edges, which discarded most of the painted detail. The first in-game version used them and looked far more pixelated than the originals. They are kept as a record only.

## How the scene is built

[`Tools/Art/make_walrus_shop_idle.py`](../../../../Tools/Art/make_walrus_shop_idle.py) writes the game's parts to `Assets/UIThemes/TackleApparatus/Art/Shop/Scene/`. The game shows them smoothly scaled to 1920 × 1080, like the Black Market background. No image model is involved: the animation moves, overlays and relights the delivered pixels.

**Clean-up:**
- **Keeper:** its alpha is stretched, so the body, which arrived nearly opaque, becomes solid and the edges stay soft.
- **Lamp:**
  - **Size and place:** the lamp is scaled so its shade rim matches the concept lamp's rim: 216 source px wide, centred at x 504.5. Its chain then reaches the ceiling. The flame frames are scaled the same way. Both are written at twice the stage's resolution, so they stay sharp on 4K screens.
  - **Relit:** the lamp arrived unlit, so it is relit by its own flame. The chimney glass glows a deep amber, brightest around the flame. The brass, the bars and the shade's underside catch warm light that falls off from the flame. The top of the shade, which faces away, stays dim.

**Parts:**
- **Room:** `room` is the plate as delivered.
- **Keeper:** `keeper-upper` and `keeper-lower` split the walrus at the forearms, sharing a few rows. On the in-breath the upper part rises smoothly by up to 1.8 source px (about 2 screen pixels). Its lowest 9 rows fade into the forearms' copy of the same rows, so the join stays soft. The flippers and the lure stay on the counter.
- **Blinks:** `lids-half` and `lids-closed` are overlays for both eyes. Each eye is an almond. The thin band of lid skin above it is stretched down over it, column by column, and ends in a soft lash line. The blinks come at irregular moments, once as a double blink.
- **Lamp:**
  - `lamp` swings ±0.7° about its chain top, twice per loop;
  - `flame-00`…`flame-39` play on the wick at 20 fps, riding on the swinging lamp. Frame 0 is the reduced-motion pose.
- **Light and dust:** the warm light is the Black Market candle's edgeless glow, drawn with the additive `Deepwater/UI Light` material and kept small and gentle. It is drawn in front of the lamp, so the lamp is lit along with the room. A smaller glow on the chimney glass rides on the swinging lamp and flickers a little more strongly. A few dust motes drift through the light.
- **`scene.json`:** holds the rectangles and a seamless 9.6 s loop at 12 fps: the per-frame breath, lid and flicker values, the sway, and the dust motes.

`TackleShopSetup` builds the scene behind the board and imports `Scene/` with smooth (bilinear) filtering. `ShopKeeperIdle` plays the loop on the unscaled clock. With reduced motion preferred, it holds the rest pose.

## Hanging stock

The shop's stock hangs on nails on the room's wooden wall, right of the shelves. The layout and interaction follow the user's clickable mockup, kept in [`HangingMockup/`](HangingMockup/) (`index.html`, with its two captures).

**Sources:**
- **`Source/Items/`:** the three hooks (Barbed, Living, Twinfang), painted, at 1254 × 1254 with real alpha. They were generated with ChatGPT's built-in image generation, and `manifest.json` records each prompt. For store disclosure, they count as pre-generated AI content.
- **`Source/Items/PixelArt/`:** a pixel-art redraw of the same hooks (72 × 72 art pixels at 4×, with its own manifest and preview). It was tried on 4 December 2026 and set aside in favour of the painted hooks. It is kept as a record.
- **`Source/Items/RodsAndReels/`:** the three rods and three reels, painted in the hooks' style.
  - **Format:** 1254 × 1254, with `manifest.json` recording each prompt and eye. `tackle-preview.png` is ChatGPT's preview.
  - **Provenance:** they were generated with ChatGPT's built-in image generation as redraws of the old board items, using a hook as the style reference. For store disclosure, they count as pre-generated AI content.
- **`Source/Items/RodsAndReels/Set2/`:** three more rods (Bonecarve, Vermilion, Brassbound) and three more reels (Oakspool, Silverwake, Emberline), in the same style. Like the first set, they come with a manifest (prompts and eyes) and a preview.
  - **Status:** the three rods were removed from the shop on 20 December 2026, when the [Rod Trio](../RodTrio/README.md) replaced the rods. The reels are in the shop since 4 December 2026, each at 300 Gold with the description "TBD". Their abilities are not designed yet, so they have no passive effects: buying and equipping one changes nothing in play.

**Game parts:** [`Tools/Art/make_shop_hanging_items.py`](../../../../Tools/Art/make_shop_hanging_items.py) writes them to `Assets/UIThemes/TackleApparatus/Art/Shop/Hanging/`, at twice the stage's resolution. The game shows them smoothly scaled.
- `item-<id>`: each item at 185 reference px per 1254 source px, with the mockup's soft drop shadow baked in. The renders' faint alpha haze is cleared.
  - **Rods:** they are drawn diagonally, with their eye at the tip. Hung by that eye, each is turned until its weight (the alpha centroid) hangs straight under the nail, as a rod hung by its tip would. That keeps them inside their column, not reaching into the room's beam. `HANG_RODS` turns this off.
- `outline-<id>`: a thin white ring around the item's silhouette (not its shadow), 1.5 reference px wide, which is 3 screen px at 4K. It is traced at four times the canvas and reduced, so its edges are smooth.
  - **Selected:** the game tints it a warm brass yellow (244, 198, 90), which stands off the dark walnut wall.
  - **Keyboard focus:** the focus outline uses the title's pale cream (244, 223, 181), so focus and selection read apart.
  - **Replaces:** this outline replaces the mockup's glow behind the item.
- `items.json`: each item's eye (the point that rests on the nail), its size in texels and its reference px per texel. The hooks' eyes come from the mockup, and the rods' and reels' eyes come from their manifest.
- `nail` / `nail-lit`: a round, domed brass nail head (11.6 reference px across). It is lit from the upper left like the stock, with a small glint, a dark rim and a soft contact shadow. Under the selected item it turns a warmer, brighter gold.
- `tip-paper`: the inspection card's paper, cut from the Black Market contract and given a deckled 4 px edge. The game 9-slices it, so the card grows with its text.
- `tip-point`: the card's pointer.
- `buy-plank`: the purchase button, a strip of the wall's planks under the mockup's warm tint. The mockup's own crop of the concept fell on the walrus at the game's button size, so the strip comes from the wall instead.

**Two rows:** rods and reels now have six items each, so the wall holds two rows of three nails. The nails sit at y 268 and 586 on the 1080p layout grid. A category with three items (hooks) uses the first row only.
- **Inspection card:** for a first-row item, the card opens below the row. For a second-row item, it opens above, pointing down at it, so it never meets the Purchase rail. Either way it may cover the other row while it is open.
- **Navigation:** keyboard and gamepad move over the grid. Up and down move between rows; down from the last row reaches the Purchase button.

**Differences from the mockup:**
- **Ability text:** the card shows the catalogue's ability text, not the mockup's flavour lines.
- **Role line:** the role line names the phase each category shapes, as the GDD settles it: LAND for rods, NAVIGATE for reels, BUILD for hooks. The pixel font has no middle dot, so a dash separates the phase from its short description.

**Motion:** `HangingItemSwing` lets each item swing on its nail. The item and its outlines sit on a swing transform pivoted on the nail, so the nail stays still.
- **Brush:** a pointer passing over an item pushes its foot the way the pointer travels, harder for a faster pass. Leaving drags it a little after.
- **Pendulum:** the item rocks as a damped pendulum and settles in a few seconds. A hook (150 px below its nail) swings 1.25 times per second, with damping 0.1, at most 11°. Longer items swing slower, by the square root of their reach, so a rod swings at about 0.9 per second.
- **Independent motion:** each item's motion is its own. Switching category hangs the new items still; they never take over the swing of the item that hung on that nail before.
- **Selection pop:** selecting an item pops it. It swells 10% in 0.06 s, then springs back with a small overshoot in 0.2 s. The pop scales from the nail, so the eye stays on it. The item does not move down on a press, and there is no arrow above it (the mockup's notch was dropped).
- **Purchases:** a purchase swings the item hard and an equip moderately. Neighbouring nails swing opposite ways.
- **Draught:** a faint idle sway (±0.35° over 5.2 s, out of step between nails) keeps the stock drifting, like the lamp.
- **Gold:** on a purchase, the Gold count rolls down to the new balance over 0.6 s.
- **Reduced motion:** all of it rests under reduced motion and when the shop is hidden.

**Ownership marks and flourishes** (no text):
- **Not bought:** the item hangs in a darker, slightly cool shade (about 40% brightness), as if locked, but never black.
- **Bought:** the item shows its own colours.
- **Equipped:** the item is ringed by a thin outline like the selection one, in deep red (176, 30, 36). The selection's yellow is drawn over it while the item is selected.
- **Buying:** the item unlocks, brightening from the locked shade to its own colours, while a gold flash ring and a burst of flipping coins and glints fly up from it and tumble away. The item also swings hard and the Gold count rolls down.
- **Equipping:** the red outline fades in while two gold rings pulse out from the item and glints rise around it.
- **Implementation:** `ShopStockEffects` draws the flourishes from a pool of 48 images on a layer above the stock. It runs on the unscaled clock with its own random source, so it never touches gameplay randomness. It finishes every fade when the shop is hidden.
- **Reduced motion:** the item simply shows its new state.
- **Art:** `coin-burst`, `sparkle` and `ring` come from `make_shop_hanging_items.py`.
- **History:** a red or gold cloth bow on the item's eye was tried first and dropped on 4 December 2026.
