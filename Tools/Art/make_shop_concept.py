"""Art-directs the fishing-shop concept from its generated layers (room + walrus) into one coherent pixel-art scene.

Art-direction rules applied (see Docs/UIThemes/FishingShop/README.md):
- Light hierarchy: one warm focal pool from the two counter lamps, centred on the keeper and counter; the room falls off into
  cool shadow toward the edges, so the eye lands on the walrus first and the shelves read as supporting texture.
- Warm/cool contrast: lit areas shift amber, shadows shift plum-blue (complementary temperatures add depth).
- Integration: the keeper sits under the same light as the room, with a soft contact shadow on the shelves behind him and
  a warm rim where the lamps catch his edges.
- Curated palette with roles (shadow, wood, light, cream, ochre, teal, rust, walrus grey): every pixel is mapped to it by
  perceived colour (CIELAB), which removes muddy near-duplicate colours.
- Native 480 x 270, shown at 4x, matching the pixel density of the reference art.

Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_shop_concept.py <room.png> <keeper.png> <out.png> [layers_dir]
With layers_dir it also writes the animation layers (room, keeper, counter front, each with a dimmed-lamp variant) and layout.json.
"""
import json
import sys
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

NATIVE = (480, 270)

# Palette roles, dark to light within each ramp.
PALETTE = {
    "shadow": [(16, 13, 22), (26, 20, 34), (38, 28, 46), (52, 36, 56)],
    "wood": [(70, 42, 38), (94, 56, 44), (122, 76, 52), (152, 100, 64), (184, 130, 82)],
    "light": [(214, 160, 96), (236, 196, 128), (250, 226, 168), (255, 244, 212)],
    "cream": [(150, 138, 122), (190, 178, 152), (222, 210, 182)],
    "ochre": [(118, 84, 38), (156, 116, 50), (196, 152, 66), (224, 186, 92)],
    "teal": [(30, 46, 52), (44, 70, 74), (66, 102, 100), (98, 138, 128)],
    "rust": [(84, 34, 36), (118, 48, 42), (156, 72, 52)],
    "olive": [(52, 56, 40), (78, 84, 52), (110, 114, 70)],
    "grey": [(46, 42, 50), (66, 60, 66), (72, 62, 64), (90, 82, 86), (98, 86, 84), (118, 108, 108), (124, 110, 102), (146, 134, 130)],
    "accent": [(150, 100, 96), (128, 86, 120)],
}


def lab(rgb):
    c = rgb / 255.0
    c = np.where(c > .04045, ((c + .055) / 1.055) ** 2.4, c / 12.92)
    m = np.array([[.4124, .3576, .1805], [.2126, .7152, .0722], [.0193, .1192, .9505]])
    xyz = c @ m.T / np.array([.9505, 1, 1.089])
    f = np.where(xyz > .008856, np.cbrt(xyz), 7.787 * xyz + 16 / 116)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1)


def cut_out(path, crop_bottom=.86, tolerance=40):
    """Removes a plain background by flood fill from the edges; drops the generated counter strip at the bottom."""
    k = np.array(Image.open(path).convert("RGB")).astype(int)
    h, w, _ = k.shape
    k = k[:int(h * crop_bottom)]; h = k.shape[0]
    bg = k[6, 6]; mask = np.zeros((h, w), bool)
    q = deque([(0, 0), (0, w - 1), (h - 1, 0), (h - 1, w - 1), (h // 2, 0), (h // 2, w - 1)])
    while q:
        y, x = q.popleft()
        if y < 0 or x < 0 or y >= h or x >= w or mask[y, x] or np.abs(k[y, x] - bg).sum() > tolerance:
            continue
        mask[y, x] = True; q.extend([(y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)])
    return Image.fromarray(np.dstack([k, (~mask) * 255]).astype(np.uint8), "RGBA")


def light_map(size, lamps, focus):
    """0..1 warm light: the lamps' pools plus a broad focal glow; falls off to the edges."""
    w, h = size
    yy, xx = np.mgrid[0:h, 0:w].astype(float)
    light = np.zeros((h, w))
    for lx, ly, r in lamps:
        light += np.clip(1 - np.hypot((xx - lx) / r, (yy - ly) / (r * .85)), 0, 1) ** 1.6
    fx, fy, fr = focus
    light += .55 * np.clip(1 - np.hypot((xx - fx) / fr, (yy - fy) / (fr * .7)), 0, 1) ** 1.3
    vignette = np.clip(1 - np.hypot((xx - w / 2) / (w * .62), (yy - h * .48) / (h * .72)), 0, 1) ** .7
    return np.clip(light, 0, 1.2), vignette


def main(room_path, keeper_path, out_path, layers_dir=None):
    room = Image.open(room_path).convert("RGB")
    W, H = room.size
    ra = np.array(room).astype(int)
    diff = np.abs(np.diff(ra[:, int(W * .39):int(W * .64)].mean(1), axis=0)).sum(1)
    top = int(H * .58) + int(np.argmax(diff[int(H * .58):int(H * .75)]))   # counter top edge
    cx = int(W * .515)
    keeper = cut_out(keeper_path)
    kh = int(H * .46); kw = int(keeper.width * kh / keeper.height)
    keeper = keeper.resize((kw, kh), Image.LANCZOS)
    kx, ky = cx - kw // 2, top - kh + int(H * .07)

    # Contact shadow on the shelves behind the keeper.
    shadow = Image.new("L", (W, H), 0)
    shadow.paste(keeper.getchannel("A"), (kx + int(W * .012), ky + int(H * .012)))
    shadow = shadow.filter(ImageFilter.GaussianBlur(W * .012))
    shadowed = np.array(room).astype(float) * (1 - .45 * (np.array(shadow) / 255.0))[..., None]
    alpha = np.zeros((H, W)); alpha[ky:ky + kh, kx:kx + kw] = np.array(keeper.getchannel("A"))[:H - ky, :W - kx] / 255.0
    alpha[top:] = 0
    lamps = [(W * .338, top - H * .05, W * .20), (W * .697, top - H * .05, W * .20)]
    pal = np.array([c for ramp in PALETTE.values() for c in ramp], float)

    def render(with_keeper, gain=1.0):
        """The graded scene at native resolution, with or without the keeper; gain scales the lamps (flicker)."""
        comp = Image.fromarray(np.clip(shadowed, 0, 255).astype(np.uint8)).convert("RGBA")
        if with_keeper:
            comp.alpha_composite(keeper, (kx, ky))
            comp.paste(room.crop((0, top, W, H)), (0, top))
        a = np.array(comp.convert("RGB")).astype(float) / 255
        # One light: warm focal pool from the counter lamps, cool plum-blue falloff.
        light, vignette = light_map((W, H), [(x, y, r * gain) for x, y, r in lamps], (cx, top - H * .18, W * .30))
        light = light * gain
        lum = a @ [.3, .59, .11]
        sat = a * .78 + lum[..., None] * .22
        cool = sat * np.array([.70, .66, .86]) * (.55 + .45 * vignette)[..., None]
        warm = sat * np.array([1.18, 1.02, .80]) * (1 + .25 * light)[..., None]
        t = np.clip(light, 0, 1)
        graded = cool * (1 - t[..., None]) + warm * t[..., None]
        if with_keeper:
            # The keeper keeps much of his own colour, so his grey skin stays grey under the lamps; warm rim on his edge.
            keep = sat * (1 + .18 * t)[..., None]
            graded = graded * (1 - .6 * alpha[..., None]) + keep * (.6 * alpha[..., None])
            edge = np.clip(alpha - np.array(Image.fromarray((alpha * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(9))) / 255.0, 0, 1)
            xx = np.linspace(0, 1, W)[None, :]
            graded = graded + (edge * np.clip(np.abs(xx - cx / W) * 6, 0, 1))[..., None] * np.array([.30, .20, .08])
        img = Image.fromarray((np.clip(graded, 0, 1) * 255).astype(np.uint8)).resize(NATIVE, Image.BOX)
        px = np.array(img).astype(float).reshape(-1, 3)
        idx = np.argmin(((lab(px)[:, None, :] - lab(pal)[None, :, :]) ** 2).sum(-1), 1)
        return pal[idx].reshape(NATIVE[1], NATIVE[0], 3).astype(np.uint8)

    full = render(True)
    Image.fromarray(full).resize((NATIVE[0] * 4, NATIVE[1] * 4), Image.NEAREST).save(out_path)
    print("wrote", out_path, "palette", len(pal))
    if layers_dir is None:
        return
    # Animation layers: room (no keeper), keeper (RGBA, native), counter overlay (rows in front of the keeper), and a
    # dimmed lamp state of each for flicker. Native alpha comes from the downscaled cut-out mask.
    out = Path(layers_dir); out.mkdir(parents=True, exist_ok=True)
    nalpha = np.array(Image.fromarray((alpha * 255).astype(np.uint8)).resize(NATIVE, Image.BOX)) > 127
    ntop = int(np.ceil(top * NATIVE[1] / H))
    for tag, gain in (("", 1.0), ("-dim", .9)):
        bg = render(False, gain); fk = render(True, gain)
        Image.fromarray(bg).save(out / f"room{tag}.png")
        Image.fromarray(np.dstack([fk, nalpha * 255]).astype(np.uint8), "RGBA").save(out / f"keeper{tag}.png")
        front = np.zeros((NATIVE[1], NATIVE[0], 4), np.uint8); front[ntop:, :, :3] = bg[ntop:]; front[ntop:, :, 3] = 255
        Image.fromarray(front, "RGBA").save(out / f"counter{tag}.png")
    ys, xs = np.nonzero(nalpha)
    (out / "layout.json").write_text(json.dumps({"native": NATIVE, "counter_top": ntop,
        "keeper_box": [int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1],
        "lamps": [[round(x * NATIVE[0] / W), round(y * NATIVE[1] / H)] for x, y, _ in lamps]}, indent=2))
    print("layers", out)


if __name__ == "__main__":
    main(*sys.argv[1:5])
