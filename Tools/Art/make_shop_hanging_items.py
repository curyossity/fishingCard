"""The tackle shop's hanging stock: the items hang on nails on the shop's wooden wall, after the clickable mockup in
Docs/UIThemes/FishingShop/NewDirection/HangingMockup (index.html). Writes the game's parts to
Assets/UIThemes/TackleApparatus/Art/Shop/Hanging/, all at twice the stage's resolution (the game shows them smoothly
scaled, like the shop scene):

- item-<id>.png: each catalogue item on a square canvas (185 reference px) with the mockup's soft drop shadow baked in.
  The hooks are ChatGPT's painted renders (Source/Items, see its manifest.json). Rods and reels have no hanging art yet:
  their stand-ins are the old 40 px board icons enlarged with hard pixel edges, marked standIn in items.json until
  painted art in the hooks' style replaces them.
- outline-<id>.png: a thin white ring (OUTLINE reference px) around the item's silhouette, anti-aliased; the game tints it
  for the selected item (warm yellow) and for keyboard focus (pale cream).
- items.json: per item, its eye (the point that rests on the nail, as fractions of the sprite), its size in texels, the
  reference pixels per texel it is shown at, and whether it is a stand-in.
- nail / nail-lit: the brass nail each item hangs on (lit under the selected item).
- notch: the small gold marker above the selected item.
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
BOARD_ICONS = ROOT / "Docs/UIThemes/FishingShop/Layers/items"   # the old board icons (make_shop_ui.py), for the stand-ins
PRODUCTION = ROOT / "Assets/UIThemes/TackleApparatus/Art/Shop/Hanging"

DENSITY = 2                                  # texels per reference pixel (1920 x 1080 stage)
DISPLAY = 185                                # an item's square on the stage (the mockup's 9.65cqw)
CANVAS = DISPLAY * DENSITY
SHADOW_OFFSET, SHADOW_BLUR, SHADOW = (2.5, 4.8), 1.35, (8, 5, 3, 232)   # the mockup's drop-shadow, in reference px
OUTLINE = 1.5                                # the selection outline's width, in reference px (3 screen px at 4K)
SUPERSAMPLE = 4                              # the outline is traced at 4x the canvas and reduced, for smooth edges

# Painted items: file and the eye the nail goes through (fractions of the square; from the mockup).
PAINTED = {
    "barbed_hook": ("barbed-hook.png", (.355, .173)),
    "living_hook": ("living-hook.png", (.275, .193)),
    "twinfang_hook": ("twinfang-hook.png", (.50, .20)),
}
STAND_INS = ["driftwood_rod", "ironback_rod", "stormbent_rod", "tideglass_reel", "clockwork_reel", "pearlwind_reel"]


def with_shadow(art):
    """The item on its canvas with the mockup's soft drop shadow beneath it."""
    alpha = np.array(art)[..., 3].astype(float) / 255
    shadow = np.zeros((CANVAS, CANVAS, 4), np.uint8)
    shadow[..., :3] = SHADOW[:3]
    shadow[..., 3] = (alpha * SHADOW[3]).astype(np.uint8)
    shadow = Image.fromarray(shadow, "RGBA").filter(ImageFilter.GaussianBlur(SHADOW_BLUR * DENSITY))
    out = Image.new("RGBA", (CANVAS, CANVAS))
    out.alpha_composite(shadow, (round(SHADOW_OFFSET[0] * DENSITY), round(SHADOW_OFFSET[1] * DENSITY)))
    out.alpha_composite(art)
    return out


def outline(art):
    """A white ring OUTLINE reference px wide hugging the item's silhouette (not its shadow), traced at SUPERSAMPLE times
    the canvas and box-reduced so its edges are smooth."""
    big = CANVAS * SUPERSAMPLE
    alpha = np.array(art.getchannel("A").resize((big, big), Image.BILINEAR)) > 127
    reach = OUTLINE * DENSITY * SUPERSAMPLE
    outside = ndimage.distance_transform_edt(~alpha)
    ring = (outside > 0) & (outside <= reach)
    mask = Image.fromarray((ring * 255).astype(np.uint8), "L").resize((CANVAS, CANVAS), Image.BOX)
    out = Image.new("RGBA", (CANVAS, CANVAS), (255, 255, 255, 0))
    out.putalpha(mask)
    return out


def painted(file):
    """A ChatGPT render resized smoothly to the canvas (colour premultiplied, so edges keep no dark fringe)."""
    im = Image.open(ITEMS / file).convert("RGBa").resize((CANVAS, CANVAS), Image.LANCZOS)
    return im.convert("RGBA")


def stand_in(item_id):
    """The old board icon enlarged with hard pixel edges, centred on the canvas; its eye is the top of its silhouette."""
    icon = Image.open(BOARD_ICONS / f"{item_id.replace('_', '-')}-40.png").convert("RGBA")
    k = CANVAS * 72 // 100 // icon.width
    big = icon.resize((icon.width * k, icon.height * k), Image.NEAREST)
    art = Image.new("RGBA", (CANVAS, CANVAS))
    x, y = (CANVAS - big.width) // 2, (CANVAS - big.height) // 2
    art.alpha_composite(big, (x, y))
    a = np.array(art)[..., 3] > 128
    rows = np.where(a.any(1))[0]
    top = rows[0]
    cols = np.where(a[top + k])[0] if a[top + k].any() else np.where(a[top])[0]
    return art, ((cols.min() + cols.max()) / 2 / CANVAS, (top + k) / CANVAS)


def nail(lit):
    """A small square brass nail head with a dark rim and a contact shadow (the mockup's .nail)."""
    size, s = 12.3, DENSITY * 4                                    # drawn 4x over and reduced, for clean edges
    px = round((size + 3) * s)
    im = Image.new("RGBA", (px, px))
    d = ImageDraw.Draw(im)
    n = round(size * s)
    d.rounded_rectangle((1 * s + s, 2 * s + s, n + s, n + 2 * s), radius=n * .3, fill=(10, 6, 4, 200))
    face = np.zeros((n, n, 4), np.uint8)
    yy, xx = np.mgrid[0:n, 0:n] / n
    t = (xx + yy) / 2
    stops = ([(0, (255, 230, 174)), (.15, (255, 230, 174)), (.55, (172, 117, 62)), (1, (84, 53, 29))] if lit else
             [(0, (209, 166, 104)), (.12, (209, 166, 104)), (.41, (151, 114, 70)), (.43, (102, 72, 45)), (.72, (128, 98, 64)), (1, (73, 50, 33))])
    for c in range(3):
        face[..., c] = np.interp(t, [p for p, _ in stops], [col[c] for _, col in stops])
    face[..., 3] = 255
    mask = Image.new("L", (n, n))
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, n - 1, n - 1), radius=n * .3, fill=255)
    rim = Image.new("RGBA", (n, n), (72, 49, 34, 255))
    inner = Image.new("L", (n, n))
    ImageDraw.Draw(inner).rounded_rectangle((s, s, n - 1 - s, n - 1 - s), radius=n * .27, fill=255)
    rim.paste(Image.fromarray(face, "RGBA"), (0, 0), inner)
    im.paste(rim, (s, s), mask)
    return im.resize((px // 4, px // 4), Image.LANCZOS)


def notch():
    """The selection marker: a small downward gold triangle (the mockup's .selection-notch)."""
    w, h, s = 11.5, 9.6, DENSITY * 4
    im = Image.new("RGBA", (round(w * s), round(h * s)))
    ImageDraw.Draw(im).polygon([(0, 0), (im.width, 0), (im.width / 2, im.height)], fill=(233, 184, 111, 255))
    return im.resize((round(w * DENSITY), round(h * DENSITY)), Image.LANCZOS)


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
    for item_id, (file, eye) in PAINTED.items():
        art = painted(file)
        save(with_shadow(art), f"item-{item_id}"); save(outline(art), f"outline-{item_id}")
        entries.append({"id": item_id, "eye": list(eye), "size": CANVAS, "pixel": 1 / DENSITY, "standIn": False})
    for item_id in STAND_INS:
        art, eye = stand_in(item_id)
        save(with_shadow(art), f"item-{item_id}"); save(outline(art), f"outline-{item_id}")
        entries.append({"id": item_id, "eye": [round(eye[0], 4), round(eye[1], 4)], "size": CANVAS, "pixel": 1 / DENSITY, "standIn": True})
    save(nail(False), "nail")
    save(nail(True), "nail-lit")
    save(notch(), "notch")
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
