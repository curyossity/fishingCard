"""The tackle shop's hanging stock: the items hang on nails on the shop's wooden wall, after the clickable mockup in
Docs/UIThemes/FishingShop/NewDirection/HangingMockup (index.html). Writes the game's parts to
Assets/UIThemes/TackleApparatus/Art/Shop/Hanging/, all at twice the stage's resolution (the game shows them smoothly
scaled, like the shop scene):

- item-<id>.png: each catalogue item with the mockup's soft drop shadow baked in, at 185 reference px per 1254 source px.
  All are ChatGPT's painted renders: the hooks in Source/Items (manifest.json), the rods and reels in
  Source/Items/RodsAndReels and its Set2 (manifest.json in each, with each item's eye). The faint alpha haze around the renders is cleared.
  The rods are drawn diagonally with their eye at the tip; hung by that eye they are turned so their weight hangs straight
  under the nail (HANG_RODS), as a rod hung by its tip would.
- outline-<id>.png: a thin white ring (OUTLINE reference px) around the item's silhouette, anti-aliased; the game tints it
  for the selected item (warm yellow) and for keyboard focus (pale cream).
- items.json: per item, its eye (the point that rests on the nail, as fractions of the sprite), its size in texels and
  the reference pixels per texel it is shown at.
- nail / nail-lit: the round, domed brass nail head each item hangs on (lit under the selected item).
- ribbon-owned / ribbon-equipped: the cloth bow tied on an owned item's eye: red when owned, gold when equipped.
- coin-burst / sparkle / ring: a painted gold coin, a white glint and a soft ring for the purchase and equip effects
  (the glint and ring are tinted by the game).
- tip-paper / tip-point: the inspection card's deckled paper (9-sliced by the game) and its pointer.
- buy-plank: the purchase button's wood, a strip of the room's wall planks under the mockup's warm tint.

Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_shop_hanging_items.py
"""
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
NEW_DIRECTION = ROOT / "Docs/UIThemes/FishingShop/NewDirection"
ITEMS = NEW_DIRECTION / "Source/Items"
ROOM = NEW_DIRECTION / "Source/FullResolution/room-source.png"
PLANK_SOURCE = (1060, 600, 460)               # the wall strip behind the purchase button (room px: x, y, width)
PLANK_LIFT = 1.5                              # the strip is brightened so the button stands off the wall
PAPER = ROOT / "Docs/UIThemes/BlackMarketConcept/Assets/contract-card.png"
RODS_AND_REELS = ITEMS / "RodsAndReels"
PRODUCTION = ROOT / "Assets/UIThemes/TackleApparatus/Art/Shop/Hanging"

DENSITY = 2                                  # texels per reference pixel (1920 x 1080 stage)
DISPLAY = 185                                # an item's 1254 px render on the stage (the mockup's 9.65cqw)
SOURCE = 1254                                # the renders' square size
SCALE = DISPLAY * DENSITY / SOURCE           # texels per source px
SHADOW_OFFSET, SHADOW_BLUR, SHADOW = (2.5, 4.8), 1.35, (8, 5, 3, 232)   # the mockup's drop-shadow, in reference px
OUTLINE = 1.5                                # the selection outline's width, in reference px (3 screen px at 4K)
SUPERSAMPLE = 4                              # the outline is traced at 4x the sprite and reduced, for smooth edges
HAZE = 12                                    # alpha below this is the renders' faint haze, cleared
HANG_RODS = True                             # turn the rods so they hang straight down from their tip eye
MARGIN = 48                                  # source px kept around a turned rod, for its shadow and outline

# The hooks and the eye each hangs from (fractions of the square; from the mockup).
HOOKS = {
    "barbed_hook": ("barbed-hook.png", (.355, .173)),
    "living_hook": ("living-hook.png", (.275, .193)),
    "twinfang_hook": ("twinfang-hook.png", (.50, .20)),
}


def load(path):
    """A render as RGBA with its faint alpha haze cleared."""
    a = np.array(Image.open(path).convert("RGBA"))
    a[a[..., 3] < HAZE] = 0
    return Image.fromarray(a, "RGBA")


def hang(im, eye):
    """Turns an item about its eye until its weight (the alpha centroid) hangs straight below it, then crops it with a
    margin. Returns the turned image and its eye in pixels."""
    a = np.array(im)[..., 3].astype(float)
    yy, xx = np.mgrid[0:a.shape[0], 0:a.shape[1]]
    ex, ey = eye[0] * im.width, eye[1] * im.height
    dx, dy = (xx * a).sum() / a.sum() - ex, (yy * a).sum() / a.sum() - ey
    turn = -np.degrees(np.arctan2(dx, dy))                     # counter-clockwise on screen
    reach = int(np.ceil(np.hypot(max(ex, im.width - ex), max(ey, im.height - ey)))) + 2
    pad = Image.new("RGBa", (2 * reach, 2 * reach))
    pad.paste(im.convert("RGBa"), (round(reach - ex), round(reach - ey)))
    turned = pad.rotate(turn, Image.BICUBIC, center=(reach, reach)).convert("RGBA")
    x0, y0, x1, y1 = Image.fromarray((np.array(turned)[..., 3] >= HAZE).astype(np.uint8) * 255).getbbox()
    box = (x0 - MARGIN, y0 - MARGIN, x1 + MARGIN, y1 + MARGIN)
    return turned.crop(box), (reach - box[0], reach - box[1])


def item(path, eye, turn):
    """An item render, turned to hang when asked, reduced smoothly to the stage's texels; returns it and its eye as fractions."""
    im = load(path)
    if turn:
        im, (ex, ey) = hang(im, eye)
        eye = (ex / im.width, ey / im.height)
    size = (round(im.width * SCALE), round(im.height * SCALE))
    return im.convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA"), eye


def with_shadow(art):
    """The item with the mockup's soft drop shadow beneath it."""
    w, h = art.size
    alpha = np.array(art)[..., 3].astype(float) / 255
    shadow = np.zeros((h, w, 4), np.uint8)
    shadow[..., :3] = SHADOW[:3]
    shadow[..., 3] = (alpha * SHADOW[3]).astype(np.uint8)
    shadow = Image.fromarray(shadow, "RGBA").filter(ImageFilter.GaussianBlur(SHADOW_BLUR * DENSITY))
    out = Image.new("RGBA", (w, h))
    out.alpha_composite(shadow, (round(SHADOW_OFFSET[0] * DENSITY), round(SHADOW_OFFSET[1] * DENSITY)))
    out.alpha_composite(art)
    return out


def outline(art):
    """A white ring OUTLINE reference px wide hugging the item's silhouette (not its shadow), traced at SUPERSAMPLE times
    the sprite and box-reduced so its edges are smooth."""
    w, h = art.size
    alpha = np.array(art.getchannel("A").resize((w * SUPERSAMPLE, h * SUPERSAMPLE), Image.BILINEAR)) > 127
    reach = OUTLINE * DENSITY * SUPERSAMPLE
    outside = ndimage.distance_transform_edt(~alpha)
    ring = (outside > 0) & (outside <= reach)
    mask = Image.fromarray((ring * 255).astype(np.uint8), "L").resize((w, h), Image.BOX)
    out = Image.new("RGBA", (w, h), (255, 255, 255, 0))
    out.putalpha(mask)
    return out


NAIL_BOX, NAIL_HEAD = 15.3, 11.6              # the nail sprite's square and its round head's diameter (reference px)


def nail(lit):
    """A round, domed brass nail head centred in its square: shaded as a low dome lit from the upper left (like the shop's
    lamp light on the stock), with a small specular glint, a dark rim where it meets the wood and a soft contact shadow
    down and to the right. The lit nail (under the selected item) is warmer and brighter."""
    ss = 8
    n = round(NAIL_BOX * DENSITY * ss)
    c = (n - 1) / 2
    r = NAIL_HEAD * DENSITY * ss / 2
    yy, xx = np.mgrid[0:n, 0:n].astype(float)
    dx, dy = (xx - c) / r, (yy - c) / r
    d2 = dx * dx + dy * dy
    inside = d2 <= 1
    # A low dome: the normal leans out towards the rim.
    nz = np.sqrt(np.clip(1 - d2, 0, 1)) * .8 + .2
    nx, ny = dx * .75, dy * .75
    norm = np.sqrt(nx * nx + ny * ny + nz * nz)
    light = np.array([-.55, -.6, .58]); light /= np.linalg.norm(light)
    lambert = np.clip((nx * light[0] + ny * light[1] + nz * light[2]) / norm, 0, 1)
    half = light + np.array([0, 0, 1.]); half /= np.linalg.norm(half)
    spec = np.clip((nx * half[0] + ny * half[1] + nz * half[2]) / norm, 0, 1) ** 36
    shade, mid, bright = (np.array([92, 52, 18.]), np.array([196, 128, 42.]), np.array([255, 206, 110.])) if lit else                          (np.array([46, 28, 14.]), np.array([118, 78, 36.]), np.array([196, 142, 72.]))
    t = (lambert[..., None] ** 1.6)                                          # most of the dome in the brass midtones
    rgb = np.where(t < .55, shade + (mid - shade) * (t / .55), mid + (bright - mid) * ((t - .55) / .45))
    rgb = rgb + spec[..., None] * (np.array([255, 246, 220.]) - rgb) * (.95 if lit else .75)
    rim = np.clip((np.sqrt(d2) - .8) / .2, 0, 1)[..., None]                    # darkening into the rim
    rgb = rgb * (1 - .55 * rim) + np.array([40, 26, 16.]) * .55 * rim
    head_alpha = np.clip((1 - np.sqrt(d2)) * r / ss + .5, 0, 1)                  # anti-aliased edge (1 texel)
    # The contact shadow: a soft disc offset down-right under the head.
    sx, sy = (xx - c - .9 * DENSITY * ss) / (r * 1.05), (yy - c - 1.3 * DENSITY * ss) / (r * 1.05)
    shadow = np.clip(1 - np.sqrt(sx * sx + sy * sy), 0, 1) ** .6 * .7
    alpha = head_alpha + shadow * (1 - head_alpha)
    color = (rgb * head_alpha[..., None] + np.array([12, 7, 4.]) * (shadow * (1 - head_alpha))[..., None]) / np.maximum(alpha, 1e-6)[..., None]
    out = np.dstack([color.clip(0, 255), (alpha * 255).clip(0, 255)]).astype(np.uint8)
    big = Image.fromarray(out, "RGBA").convert("RGBa")
    size = round(NAIL_BOX * DENSITY)
    return big.resize((size, size), Image.BOX).convert("RGBA")


RIBBON_BOX = 46                              # the ribbon sprite's square (reference px); its knot sits at RIBBON_KNOT
RIBBON_KNOT = (.5, .32)
RIBBONS = {                                   # shadow, base, highlight
    "ribbon-owned": ((74, 16, 16), (148, 38, 32), (214, 96, 72)),
    "ribbon-equipped": ((104, 66, 22), (204, 150, 58), (255, 224, 140)),
}


def ribbon(shadow, base, highlight):
    """A small cloth bow tied on an item's eye, marking it as owned (red) or equipped (gold): two loops, a knot and two
    notched tails, shaded as folded cloth lit from the upper left, with a dark outline so it reads on the wood. White
    shading is mapped onto the three tones; drawn 8x over and reduced."""
    ss = 8
    n = RIBBON_BOX * DENSITY * ss
    kx, ky = RIBBON_KNOT[0] * n, RIBBON_KNOT[1] * n
    u = n / RIBBON_BOX * 1.25                                     # the bow is drawn 1.25x on its own unit
    shape = Image.new("L", (n, n)); tone = Image.new("L", (n, n), 0)
    ds, dt = ImageDraw.Draw(shape), ImageDraw.Draw(tone)

    def poly(points, level):
        ds.polygon(points, fill=255); dt.polygon(points, fill=level)

    for side in (-1, 1):
        # A tail: from under the knot, down and outwards, ending in a V notch.
        t0 = (kx + side * 1.5 * u, ky + 1 * u); t1 = (kx + side * 7 * u, ky + 17 * u)
        w = 2.6 * u
        poly([(t0[0] - w, t0[1]), (t0[0] + w, t0[1]), (t1[0] + w, t1[1]), (t1[0], t1[1] - 2.4 * u), (t1[0] - w, t1[1])],
             120 if side < 0 else 90)
        # A loop: a rounded lobe out to the side, slightly raised, folded at the knot.
        cx, cy = kx + side * 7.5 * u, ky - 1.2 * u
        lobe = [(kx, ky - 2.2 * u), (cx - side * 1 * u, cy - 5.2 * u), (cx + side * 4.5 * u, cy - 3.8 * u),
                (cx + side * 6 * u, cy + .5 * u), (cx + side * 4 * u, cy + 4.6 * u), (cx - side * 1 * u, cy + 4.2 * u), (kx, ky + 2.2 * u)]
        poly(lobe, 200 if side < 0 else 150)
        # The fold inside the loop, darker.
        poly([(kx + side * 1.5 * u, ky - 1 * u), (cx + side * 2.5 * u, cy - 1.5 * u), (cx + side * 2.5 * u, cy + 1.8 * u),
              (kx + side * 1.5 * u, ky + 1.2 * u)], 70)
    ds.ellipse((kx - 2.6 * u, ky - 2.8 * u, kx + 2.6 * u, ky + 2.8 * u), fill=255)
    dt.ellipse((kx - 2.6 * u, ky - 2.8 * u, kx + 2.6 * u, ky + 2.8 * u), fill=215)
    dt.ellipse((kx - 1.6 * u, ky - 2 * u, kx + .2 * u, ky - .4 * u), fill=255)                      # the knot's glint
    mask = np.array(shape).astype(float) / 255
    level = np.array(tone).astype(float) / 255
    lo, mid, hi = (np.array(c, float) for c in (shadow, base, highlight))
    rgb = np.where(level[..., None] < .5, lo + (mid - lo) * (level[..., None] / .5), mid + (hi - mid) * ((level[..., None] - .5) / .5))
    # A dark outline one reference px wide around the whole bow.
    grown = ndimage.binary_dilation(mask > .5, iterations=int(u))
    edge = grown & ~(mask > .5)
    out = np.zeros((n, n, 4))
    out[..., :3] = np.where(edge[..., None], np.array([30, 14, 10.]), rgb)
    out[..., 3] = np.where(edge, 230, mask * 255)
    big = Image.fromarray(out.clip(0, 255).astype(np.uint8), "RGBA").convert("RGBa")
    size = RIBBON_BOX * DENSITY
    return big.resize((size, size), Image.BOX).convert("RGBA")


def coin():
    """A small round gold coin for the purchase burst, painted to match the stock: a face lit from the upper left, a
    raised rim ring and a glint (8x over and reduced)."""
    ss, size = 8, 16 * DENSITY
    n = size * ss
    c = (n - 1) / 2
    yy, xx = np.mgrid[0:n, 0:n].astype(float)
    r = np.hypot(xx - c, yy - c) / (n / 2 - ss)
    light = np.clip(.55 - ((xx - c) + (yy - c)) / n * .9, 0, 1)                 # brighter towards the upper left
    shade, mid, bright = np.array([110, 70, 20.]), np.array([214, 160, 56.]), np.array([255, 232, 150.])
    t = light[..., None]
    rgb = np.where(t < .5, shade + (mid - shade) * (t / .5), mid + (bright - mid) * ((t - .5) / .5))
    groove = np.exp(-((r - .74) / .05) ** 2)[..., None]                       # the rim's inner groove
    rgb = rgb * (1 - .45 * groove)
    rim = np.clip((r - .9) / .1, 0, 1)[..., None]
    rgb = rgb * (1 - .5 * rim) + np.array([70, 40, 12.]) * .5 * rim
    glint = np.exp(-(((xx - c * .72) ** 2 + (yy - c * .68) ** 2) / (n * .06) ** 2))[..., None]
    rgb = rgb + glint * (np.array([255, 250, 225.]) - rgb) * .8
    alpha = np.clip((1 - r) * (n / 2) / ss + .5, 0, 1)
    out = np.dstack([rgb.clip(0, 255), alpha * 255]).astype(np.uint8)
    return Image.fromarray(out, "RGBA").convert("RGBa").resize((size, size), Image.BOX).convert("RGBA")


def sparkle():
    """A white four-pointed glint with a soft core, for the purchase and equip effects (tinted by the game)."""
    n = 64
    yy, xx = np.mgrid[0:n, 0:n].astype(float)
    dx, dy = (xx + .5 - n / 2) / (n / 2), (yy + .5 - n / 2) / (n / 2)
    star = np.clip(1 - (np.abs(dx) ** .5 + np.abs(dy) ** .5), 0, 1) ** 1.5
    core = np.exp(-(dx * dx + dy * dy) / .02)
    a = np.clip(star * 1.4 + core, 0, 1)
    out = np.zeros((n, n, 4), np.uint8); out[..., :3] = 255; out[..., 3] = (a * 255).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def ring():
    """A soft white ring, for the equip pulse and the purchase flash (tinted and scaled by the game)."""
    n = 128
    yy, xx = np.mgrid[0:n, 0:n].astype(float)
    r = np.hypot(xx + .5 - n / 2, yy + .5 - n / 2) / (n / 2)
    a = np.exp(-((r - .86) / .07) ** 2)
    out = np.zeros((n, n, 4), np.uint8); out[..., :3] = 255; out[..., 3] = (a * 255).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def tip_paper():
    """The inspection card's paper: the Black Market contract's paper (as the mockup crops it), with a deckled, darker-rimmed
    edge drawn on a 4 px grid like the mockup's card. The game 9-slices it with a 16 px border."""
    card = Image.open(PAPER).convert("RGBA")
    w, h = card.size
    texture = card.crop((round(w * .2245), round(h * .196), round(w * .8306), round(h * .40)))
    nw, nh, grid = 80, 40, 4                                     # native cells; the sprite is 320 x 160 reference px
    paper = np.array(texture.resize((nw, nh), Image.BOX)).astype(float)
    rng = np.random.default_rng(7)
    top, bottom = rng.integers(0, 2, nw), rng.integers(0, 2, nw)
    left, right = rng.integers(0, 2, nh), rng.integers(0, 2, nh)
    for e in (top, bottom, left, right):                         # keep the 4-cell corners of the slice regular
        e[:4] = e[-4:] = 0
    alpha = np.ones((nh, nw), bool)
    rim = np.zeros((nh, nw), bool)
    for x in range(nw):
        alpha[:top[x], x] = False; alpha[nh - bottom[x]:, x] = False
        rim[top[x], x] = True; rim[nh - 1 - bottom[x], x] = True
    for y in range(nh):
        alpha[y, :left[y]] = False; alpha[y, nw - right[y]:] = False
        rim[y, left[y]] = True; rim[y, nw - 1 - right[y]] = True
    for x, y in ((0, 0), (nw - 1, 0), (0, nh - 1), (nw - 1, nh - 1)):
        alpha[y, x] = False                                      # clipped corners
    rim &= alpha
    paper[rim, :3] *= .78
    paper[..., 3] = np.where(alpha, 255, 0)
    native = Image.fromarray(paper.clip(0, 255).astype(np.uint8), "RGBA")
    return native.resize((nw * grid * DENSITY // 2, nh * grid * DENSITY // 2), Image.NEAREST)


def tip_point():
    """The card's pointer: an upward triangle in the paper's edge tone, on the 4 px grid."""
    rows = ["...##...", "..####..", ".######.", "########"]
    im = np.zeros((len(rows), len(rows[0]), 4), np.uint8)
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch == "#":
                im[j, i] = (228, 193, 151, 255)
    native = Image.fromarray(im, "RGBA")
    return native.resize((native.width * 3 * DENSITY, native.height * 3 * DENSITY), Image.NEAREST)


def buy_plank():
    """The purchase button's face, 267 x 55 reference px: a strip of the shop wall's dark planks (the room plate, right of the
    shelves) under the mockup's warm top-to-bottom tint."""
    bw, bh = 267 * DENSITY, 55 * DENSITY
    room = Image.open(ROOM).convert("RGB")
    x0, y0, w = PLANK_SOURCE
    wood = np.array(room.crop((x0, y0, x0 + w, y0 + round(w * bh / bw))).resize((bw, bh), Image.LANCZOS)).astype(float)
    t = np.linspace(0, 1, bh)[:, None, None]
    top, bottom = np.array([209, 148, 94.]), np.array([111, 64, 29.])
    tint = top * (1 - t) + bottom * t
    a = (.314 * (1 - t) + .082 * t)
    wood = (wood * PLANK_LIFT) * (1 - a) + tint * a
    wood[:, :DENSITY] = wood[:, -DENSITY:] = wood[:DENSITY] = wood[-DENSITY:] = (34, 22, 14)      # a dark 1 px edge
    wood[DENSITY:2 * DENSITY, DENSITY:-DENSITY] = wood[DENSITY:2 * DENSITY, DENSITY:-DENSITY] * 1.25  # a lit top lip
    out = np.dstack([wood.clip(0, 255).astype(np.uint8), np.full((bh, bw), 255, np.uint8)])
    return Image.fromarray(out, "RGBA")


def main():
    PRODUCTION.mkdir(parents=True, exist_ok=True)
    keep = set()

    def save(img, name):
        img.save(PRODUCTION / f"{name}.png")
        keep.add(f"{name}.png")

    entries = []
    sources = [(item_id, ITEMS / file, eye) for item_id, (file, eye) in HOOKS.items()]
    for folder in (RODS_AND_REELS, RODS_AND_REELS / "Set2"):
        manifest = json.loads((folder / "manifest.json").read_text(encoding="utf-8"))
        sources += [(e["file"].removesuffix(".png").replace("-", "_"), folder / e["file"], tuple(e["eye"])) for e in manifest["items"]]
    for item_id, path, eye in sources:
        art, eye = item(path, eye, HANG_RODS and item_id.endswith("_rod"))
        save(with_shadow(art), f"item-{item_id}"); save(outline(art), f"outline-{item_id}")
        entries.append({"id": item_id, "eye": [round(eye[0], 4), round(eye[1], 4)], "size": list(art.size), "pixel": 1 / DENSITY})
    save(nail(False), "nail")
    save(nail(True), "nail-lit")
    for name, tones in RIBBONS.items():
        save(ribbon(*tones), name)
    save(coin(), "coin-burst")
    save(sparkle(), "sparkle")
    save(ring(), "ring")
    save(tip_paper(), "tip-paper")
    save(tip_point(), "tip-point")
    save(buy_plank(), "buy-plank")
    (PRODUCTION / "items.json").write_text(json.dumps({"items": entries}, indent=2) + "\n", encoding="utf-8")
    for stale in PRODUCTION.glob("*.png"):
        if stale.name not in keep:
            stale.unlink()
            meta = stale.with_suffix(".png.meta")
            if meta.exists():
                meta.unlink()
    print("wrote", len(keep), "sprites to", PRODUCTION.relative_to(ROOT))


if __name__ == "__main__":
    main()
