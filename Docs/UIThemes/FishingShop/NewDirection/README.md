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
- **Rods and reels have no hanging art yet.** In the game, their stand-ins are the old board icons (`../Layers/items/<id>-40.png`), enlarged with hard pixel edges, and `items.json` marks them `standIn`. They should be replaced by painted art in the hooks' style.

**Game parts:** [`Tools/Art/make_shop_hanging_items.py`](../../../../Tools/Art/make_shop_hanging_items.py) writes them to `Assets/UIThemes/TackleApparatus/Art/Shop/Hanging/`, at twice the stage's resolution. The game shows them smoothly scaled.
- `item-<id>`: each item on a square canvas (185 reference px in the game), with the mockup's soft drop shadow baked in.
- `outline-<id>`: a thin white ring around the item's silhouette (not its shadow), 1.5 reference px wide, which is 3 screen px at 4K. It is traced at four times the canvas and reduced, so its edges are smooth.
  - **Selected:** the game tints it a warm brass yellow (244, 198, 90), which stands off the dark walnut wall.
  - **Keyboard focus:** the focus outline uses the title's pale cream (244, 223, 181), so focus and selection read apart.
  - **Replaces:** this outline replaces the mockup's glow behind the item.
- `items.json`: each item's eye (the point that rests on the nail), its size in texels, its reference px per texel, and whether it is a stand-in. The hooks' eyes come from the mockup.
- `nail` / `nail-lit`: the brass nail. It is lit under the selected item.
- `notch`: the gold marker above the selected item.
- `tip-paper`: the inspection card's paper, cut from the Black Market contract and given a deckled 4 px edge. The game 9-slices it, so the card grows with its text.
- `tip-point`: the card's pointer.
- `buy-plank`: the purchase button, a strip of the wall's planks under the mockup's warm tint. The mockup's own crop of the concept fell on the walrus at the game's button size, so the strip comes from the wall instead.

**Differences from the mockup:**
- **Ability text:** the card shows the catalogue's ability text, not the mockup's flavour lines.
- **Role line:** the role line names the phase each category shapes, as the GDD settles it: LAND for rods, NAVIGATE for reels, BUILD for hooks. The pixel font has no middle dot, so a dash separates the phase from its short description.

