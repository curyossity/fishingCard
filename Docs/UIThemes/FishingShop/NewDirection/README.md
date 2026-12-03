# Walrus shop: new direction

This is the tackle shop's scene: a walrus keeper, his room and a hanging lamp. Since 2 December 2026 it is the scene behind the shop board in the game. The board and its items are still the ones in the [parent folder](../README.md).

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
