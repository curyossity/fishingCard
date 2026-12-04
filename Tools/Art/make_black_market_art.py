"""Black Market concept art: true pixel art on a native grid, scaled 2x with nearest neighbour, plus review mockups.

The Black Market is designed but not implemented (Docs/Black Market Mechanic.md). These are concept assets and mockups for
review; text stays native in Unity, so the frames carry no lettering (the mockups set it in the game's two pixel fonts).

Production sprites (point-filtered, imported by Assets/Editor/TackleBlackMarketSetup.cs) go to
Assets/UIThemes/TackleApparatus/Art/BlackMarket/: contract-card, emblem-{collector,predator,shipment,armored,extremes},
wax-seal, signed-stamp, pip-full (a reached tier's mark), card-corners (9-sliced), contract-bookmark (the expedition's bookmark
ear on the right screen edge), contract-outline (the signed contract's thin outline, smooth, tinted in the game),
contract-glow (soft, the hover shadow) and back-room (soft vignette).

Concept outputs into Docs/UIThemes/BlackMarketConcept/:
  Assets/contract-card.png     - a parchment bill of sale (220 x 270 native): deckled sides, torn foot, a fold crease,
                                 aged corners, brass pins, a dark name band and two dark reward rows.
  Assets/emblem-*.png          - six buyer emblems as worn ink stamps in a ring (32 x 32 native): collector, predator,
                                 research, shipment, armored, extremes.
  Assets/wax-seal.png          - an oxblood wax seal with an embossed hook-and-key mark (36 x 36 native).
  Assets/signed-stamp.png      - a red ink SIGNED stamp, double-ruled and slightly worn, tilted (applied on signing).
  Assets/contract-tracker.png  - the in-expedition contract tab (150 x 34 native): parchment strip, seal socket, text slot
                                 and three progress pips.
  Assets/layout.json           - native-pixel rectangles of the live regions, for a future Unity setup.
  BlackMarket-1920x1080.png    - the contract choice screen after Prepare the Reels, one contract signed.
  BlackMarket-Components.png   - component sheet: offer, signed and passed-over cards, emblems, seal, stamp, tracker
                                 states and the haul receipt line.
  BlackMarket-Landing.png      - the tracker on the Landing screen, under the haul plaque.

Reuses the Tackle Apparatus painted assets (desk, plaques, console, buttons, rope, clips) and the palette ramps and helpers
of Tools/Art/make_combat_cards.py. Fonts: Press Start 2P and VT323 (OFL, Docs/UIThemes/TackleApparatusConcept/AssetLibrary/Fonts).
Deterministic. Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_black_market_art.py
"""
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True  # importing the shared helpers must not leave a __pycache__ in Tools/Art
import make_combat_cards as cc  # noqa: E402  (shared palette ramps and pixel helpers)
from make_combat_cards import BRASS, INK, OUTLINE, PARCHMENT, Canvas, edges, octagon, rect, rivet, shrink  # noqa: E402

ROOT = HERE.parents[1]
OUT = ROOT / "Docs/UIThemes/BlackMarketConcept"
PRODUCTION = ROOT / "Assets/UIThemes/TackleApparatus/Art/BlackMarket"
PRODUCTION_EMBLEMS = ("collector", "predator", "shipment", "armored", "extremes")
ASSETS = OUT / "Assets"
COMMON = ROOT / "Assets/UIThemes/TackleApparatus/Art/Common"
FONTS = ROOT / "Docs/UIThemes/TackleApparatusConcept/AssetLibrary/Fonts"
SCALE = 2
RNG = np.random.default_rng(2811)
cc.RNG = np.random.default_rng(2812)


def hexes(*values):
    return [tuple(int(v[i:i + 2], 16) for i in (1, 3, 5)) for v in values]


WAX = hexes("#240606", "#3B0A0A", "#5E1212", "#84201C", "#A8342A", "#C8503C", "#E07A5C")
STAMP_RED = (168, 44, 36)
INK_STAMP = (52, 40, 30)
CREAM = (222, 211, 165)
PAPER_INK = (58, 46, 34)
BRASS_TEXT = (238, 196, 102)
MUTED = (140, 120, 96)


def save_native(rgba, path):
    img = Image.fromarray(rgba, "RGBA")
    img = img.resize((img.width * SCALE, img.height * SCALE), Image.NEAREST)
    img.save(path)
    return img


# ----------------------------------------------------------------------------------------------------------- contract card
CARD_W, CARD_H = 220, 270
CARD_LAYOUT = {
    "name": (14, 11, 206, 35),       # dark name band
    "emblem": (94, 42, 126, 74),     # 32 x 32 stamp, centred
    "buyer": (16, 80, 204, 106),     # two short ink lines
    "wanted": (16, 114, 204, 150),   # objective
    "counting": (40, 154, 180, 166), # counting-method chip
    "partial": (14, 176, 206, 198),  # reward rows
    "full": (14, 202, 206, 224),
    "seal": (168, 222, 204, 258),    # wax seal overlaps the foot
}


def contract_card():
    c = Canvas(CARD_W, CARD_H)
    yy, xx = np.mgrid[0:CARD_H, 0:CARD_W]
    # Deckled sides and a torn foot: the edge wanders by a pixel or two along its length.
    left = 2 + (np.sin(np.arange(CARD_H) * .37) > .55).astype(int) + (RNG.random(CARD_H) > .86).astype(int)
    right = CARD_W - 3 - (np.sin(np.arange(CARD_H) * .29 + 1.3) > .6).astype(int) - (RNG.random(CARD_H) > .86).astype(int)
    foot = CARD_H - 4 - np.clip(np.round(2.2 * np.abs(np.sin(np.arange(CARD_W) * .21)) + 1.6 * (RNG.random(CARD_W) > .7)), 0, 4).astype(int)
    paper = (xx >= left[:, None]) & (xx <= right[:, None]) & (yy >= 2) & (yy <= foot[None, :])
    # Clipped top corners.
    paper &= ~((xx + yy < 6) | ((CARD_W - 1 - xx) + yy < 6))
    # Aged paper: lighter in the middle, darker toward the edges and corners.
    dist = np.minimum.reduce([xx - left[:, None], right[:, None] - xx, yy - 2, foot[None, :] - yy]).astype(float)
    level = 4.6 - np.clip(3.2 - dist * .35, 0, 3.2)
    corner = np.hypot(np.minimum(xx, CARD_W - xx), np.minimum(yy, CARD_H - yy))
    level -= np.clip(1.6 - corner * .06, 0, 1.6)
    c.put(paper, PARCHMENT, level, 0.9)
    lit, dark, ring = edges(paper)
    c.color(ring, OUTLINE)
    c.put(dark & paper, PARCHMENT, 1, 0.3)
    # Fold crease between the buyer's note and the objective: a light ridge over a dark valley.
    crease = 109
    c.put(paper & (yy == crease), PARCHMENT, 6, 0.2)
    c.put(paper & (yy == crease + 1), PARCHMENT, 2, 0.4)
    cc.wear(c, shrink(paper, 2), PARCHMENT, 220, True, (1, 3))
    # Name band and reward rows: dark ink slots for native text.
    for key in ("name", "partial", "full"):
        x0, y0, x1, y1 = CARD_LAYOUT[key]
        slot = octagon(CARD_W, CARD_H, x0, y0, x1, y1, 3 if key == "name" else 2)
        c.color(edges(slot)[2] & paper, (40, 28, 20))
        c.put(slot, INK, 3.2, 0.5)
        l2, _, _ = edges(slot)
        c.put(l2, INK, 1, 0)
    return c.rgba


def with_pins(card):
    """The concept bill with brass pins in its top corners (the game's contracts carry none)."""
    c = Canvas(CARD_W, CARD_H); c.rgba = card.copy()
    for px in (9, CARD_W - 10):
        rivet(c, px, 7, r=1.8)
    return c.rgba


# ----------------------------------------------------------------------------------------------------------- emblems
def _icon(draw_fn):
    img = Image.new("1", (24, 24), 0)
    draw_fn(ImageDraw.Draw(img))
    return np.array(img, bool)


def _collector(d):  # magnifying glass over a spiral shell
    d.ellipse((3, 3, 15, 15), outline=1, width=2)
    d.line((14, 14, 21, 21), fill=1, width=3)
    d.arc((6, 6, 12, 12), 200, 520, fill=1)
    d.point((9, 9), fill=1)


def _predator(d):  # shark fin cutting waves
    d.polygon([(6, 16), (14, 3), (13, 9), (18, 16)], fill=1)
    for x in range(1, 23):
        y = 18 + round(1.3 * math.sin(x * .9))
        d.point((x, y), fill=1)
        d.point((x, y + 1), fill=1)
    for x in range(4, 20):
        d.point((x, 22 + round(math.sin(x * .9 + 2))), fill=1)


def _research(d):  # compass rose
    d.ellipse((2, 2, 21, 21), outline=1, width=1)
    d.polygon([(12, 3), (14, 11), (12, 12), (10, 11)], fill=1)
    d.polygon([(12, 21), (10, 13), (12, 12), (14, 13)], fill=1)
    d.polygon([(3, 12), (11, 10), (12, 12), (11, 14)], fill=1)
    d.polygon([(21, 12), (13, 14), (12, 12), (13, 10)], fill=1)


def _shipment(d):  # crate with a fish stencil
    d.rectangle((2, 4, 21, 20), outline=1, width=2)
    d.line((2, 9, 21, 9), fill=1)
    d.ellipse((6, 12, 15, 17), fill=1)
    d.polygon([(15, 14), (19, 11), (19, 18)], fill=1)
    d.point((8, 14), fill=0)


def _armored(d):  # scallop shell
    d.pieslice((1, 2, 22, 23), 180, 360, fill=1)
    d.rectangle((8, 12, 15, 17), fill=1)
    d.polygon([(8, 17), (15, 17), (17, 21), (6, 21)], fill=1)
    for a in (205, 235, 270, 305, 335):
        x = 11.5 + 9 * math.cos(math.radians(a)); y = 12.5 + 9 * math.sin(math.radians(a))
        d.line((11.5, 14, x, y), fill=0)


def _extremes(d):  # balance scale
    d.line((12, 3, 12, 20), fill=1, width=2)
    d.line((3, 7, 21, 7), fill=1, width=1)
    d.rectangle((8, 20, 16, 21), fill=1)
    for cx in (5, 19):
        d.line((cx, 7, cx - 3, 13), fill=1); d.line((cx, 7, cx + 3, 13), fill=1)
        d.pieslice((cx - 4, 10, cx + 4, 17), 0, 180, fill=1)
    d.ellipse((10, 1, 14, 5), fill=1)


EMBLEMS = {"collector": _collector, "predator": _predator, "research": _research,
           "shipment": _shipment, "armored": _armored, "extremes": _extremes}


def emblem(name):
    """A worn ink stamp: a 32 x 32 ring around the 24 x 24 icon, with random ink dropouts."""
    px = np.zeros((32, 32, 4), np.uint8)
    yy, xx = np.mgrid[0:32, 0:32]
    d = np.hypot(xx - 15.5, yy - 15.5)
    ring = (d <= 15.5) & (d >= 14) | ((d <= 12.6) & (d >= 12))
    icon = np.zeros((32, 32), bool)
    icon[4:28, 4:28] = _icon(EMBLEMS[name])
    ink = ring | icon
    dropout = RNG.random((32, 32)) < .1
    px[ink & ~dropout] = (*INK_STAMP, 235)
    px[ink & dropout] = (*INK_STAMP, 90)
    return px


# ----------------------------------------------------------------------------------------------------------- seal & stamp
def wax_seal():
    n = 36
    c = Canvas(n, n)
    yy, xx = np.mgrid[0:n, 0:n]
    ang = np.arctan2(yy - 17.5, xx - 17.5)
    wobble = 15.5 + 1.2 * np.sin(ang * 7 + 1) + .6 * np.sin(ang * 13)
    d = np.hypot(xx - 17.5, yy - 17.5)
    blob = d <= wobble
    shade = 3.6 + np.clip((17.5 - yy) * .06 + (17.5 - xx) * .04, -1.2, 1.2)
    c.put(blob, WAX, shade, 0.5)
    lit, dark, ring = edges(blob)
    c.color(ring, OUTLINE)
    c.put(lit, WAX, 6, 0)
    c.put(dark, WAX, 1, 0)
    # Embossed rim and a hook-and-key mark: light upper-left edges, dark lower-right.
    rim = (d <= 11.5) & (d >= 10.5)
    c.put(rim & (yy + xx < 35), WAX, 5, 0)
    c.put(rim & (yy + xx >= 35), WAX, 1.5, 0)
    mark = Image.new("1", (n, n), 0); md = ImageDraw.Draw(mark)
    md.arc((11, 15, 21, 25), 0, 200, fill=1)          # hook bend
    md.line((21, 20, 21, 10), fill=1)                  # hook shank
    md.ellipse((19, 8, 23, 12), outline=1)             # eye / key bow
    md.line((13, 15, 13, 12), fill=1); md.point((12, 13), fill=1)  # barb
    m = np.array(mark, bool)
    shifted = np.zeros_like(m); shifted[1:, 1:] = m[:-1, :-1]
    c.put(shifted & blob & ~m, WAX, 1, 0)
    c.put(m & blob, WAX, 5.5, 0)
    return c.rgba


def signed_stamp(font_path):
    """Red SIGNED in a double-ruled box, worn, rotated a little; drawn at native scale with a pixel font."""
    w, h = 66, 22
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img); d.fontmode = "1"
    d.rectangle((0, 0, w - 1, h - 1), outline=(*STAMP_RED, 255))
    d.rectangle((2, 2, w - 3, h - 3), outline=(*STAMP_RED, 255))
    f = ImageFont.truetype(str(font_path), 8)
    d.text((w // 2, h // 2 + 1), "SIGNED", font=f, fill=(*STAMP_RED, 255), anchor="mm")
    a = np.array(img)
    drop = (RNG.random(a.shape[:2]) < .12) & (a[..., 3] > 0)
    a[drop, 3] = 70
    img = Image.fromarray(a, "RGBA").rotate(-9, resample=Image.NEAREST, expand=True)
    return np.array(img)


# ----------------------------------------------------------------------------------------------------------- tracker
TRACKER_W, TRACKER_H = 150, 34
TRACKER_LAYOUT = {"seal": (2, 2, 32, 32), "name": (36, 5, 146, 17), "pips": (36, 21, 146, 30)}


def tracker():
    c = Canvas(TRACKER_W, TRACKER_H)
    yy, xx = np.mgrid[0:TRACKER_H, 0:TRACKER_W]
    right = TRACKER_W - 3 - ((np.sin(np.arange(TRACKER_H) * .9) > .3).astype(int))
    paper = (xx >= 10) & (xx <= right[:, None]) & (yy >= 2) & (yy <= TRACKER_H - 3)
    c.put(paper, PARCHMENT, 4.2 - np.clip(2.2 - np.minimum(yy - 2, TRACKER_H - 3 - yy) * .7, 0, 2.2), 0.8)
    lit, dark, ring = edges(paper)
    c.color(ring, OUTLINE)
    c.put(dark & paper, PARCHMENT, 1, 0)
    x0, y0, x1, y1 = TRACKER_LAYOUT["name"]
    slot = octagon(TRACKER_W, TRACKER_H, x0, y0, x1, y1, 2)
    c.color(edges(slot)[2] & paper, (40, 28, 20))
    c.put(slot, INK, 3.2, 0.4)
    return c.rgba


# ----------------------------------------------------------------------------------------------------------- mockups
def common(name):
    return Image.open(COMMON / (name + ".png")).convert("RGBA")


def place(base, img, box):
    x, y, w, h = box
    base.alpha_composite(img.resize((int(w), int(h)), Image.LANCZOS), (int(x), int(y)))


def text(draw, xy, s, font, fill, anchor="mm", spacing=4):
    draw.text(xy, s, font=font, fill=fill, anchor=anchor, spacing=spacing, align="center")


class Fonts:
    def __init__(self):
        self.display = lambda size: ImageFont.truetype(str(FONTS / "PressStart2P-Regular.ttf"), size)
        self.body = lambda size: ImageFont.truetype(str(FONTS / "VT323-Regular.ttf"), size)


CONTRACTS = [
    {"name": "THE COLLECTOR", "emblem": "collector", "buyer": "A private collector of unusual\nand diverse marine life.",
     "wanted": "Creatures of many tags", "counting": "COUNTS UNIQUE SPECIES",
     "rows": [None, ("FULL", "4 tags", "+60%")]},
    {"name": "PREDATOR'S FEAST", "emblem": "predator", "buyer": "A merchant of dangerous\nmarine creatures.",
     "wanted": "Predator creatures", "counting": "COUNTS UNIQUE SPECIES",
     "rows": [("PARTIAL", "2 species", "+30%"), ("FULL", "3 species", "+70%")]},
    {"name": "SCHOOLING SHIPMENT", "emblem": "shipment", "buyer": "A merchant who buys schooling\nfish by the crate.",
     "wanted": "Schooling creatures", "counting": "COUNTS UNIQUE SPECIES",
     "rows": [("PARTIAL", "2 species", "+25%"), ("FULL", "3 species", "+60%")]},
]


def card_image(card_rgba, emblems, seal, contract, fonts, state="offer", stamp=None):
    """Renders one contract at reference size (2x native) with its native text, emblem, seal and state."""
    img = Image.fromarray(card_rgba, "RGBA").resize((CARD_W * SCALE, CARD_H * SCALE), Image.NEAREST)
    d = ImageDraw.Draw(img); d.fontmode = "1"
    L = {k: tuple(v * SCALE for v in r) for k, r in CARD_LAYOUT.items()}
    cx = img.width // 2
    x0, y0, x1, y1 = L["name"]
    name_font = fonts.display(18 if len(contract["name"]) <= 16 else 15)
    text(d, (cx, (y0 + y1) // 2 + 1), contract["name"], name_font, CREAM)
    e = Image.fromarray(emblems[contract["emblem"]], "RGBA").resize((64, 64), Image.NEAREST)
    img.alpha_composite(e, (L["emblem"][0], L["emblem"][1]))
    text(d, (cx, (L["buyer"][1] + L["buyer"][3]) // 2), contract["buyer"], fonts.body(25), PAPER_INK, spacing=0)
    text(d, (cx, L["wanted"][1] + 8), "WANTED", fonts.display(10), MUTED)
    text(d, (cx, L["wanted"][1] + 40), contract["wanted"], fonts.body(31), PAPER_INK)
    cx0, cy0, cx1, cy1 = L["counting"]
    d.rectangle((cx0, cy0, cx1, cy1), outline=PAPER_INK, width=2)
    text(d, (cx, (cy0 + cy1) // 2 + 1), contract["counting"], fonts.display(10), PAPER_INK)
    for key, row in zip(("partial", "full"), contract["rows"]):
        rx0, ry0, rx1, ry1 = L[key]
        mid = (ry0 + ry1) // 2 + 1
        if row is None:
            text(d, (cx, mid), "NO PARTIAL REWARD", fonts.display(9), (120, 108, 88))
            continue
        tier, need, reward = row
        d.rectangle((rx0 + 10, mid - 7, rx0 + 23, mid + 6), outline=CREAM, width=2)
        d.text((rx0 + 34, mid), tier, font=fonts.display(11), fill=CREAM, anchor="lm")
        d.text((rx0 + 132, mid + 1), need, font=fonts.body(27), fill=CREAM, anchor="lm")
        d.text((rx1 - 12, mid), reward, font=fonts.display(14), fill=BRASS_TEXT, anchor="rm")
    s = Image.fromarray(seal, "RGBA").resize((72, 72), Image.NEAREST)
    img.alpha_composite(s, (L["seal"][0], L["seal"][1]))
    if state == "signed" and stamp is not None:
        st = Image.fromarray(stamp, "RGBA"); st = st.resize((st.width * 3, st.height * 3), Image.NEAREST)
        img.alpha_composite(st, (34, 448))
    if state == "passed":
        a = np.array(img).astype(float)
        a[..., :3] = a[..., :3] * .58 + np.array([34, 30, 26]) * .42
        img = Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGBA")
    return img


def focus_frame(size, pad=10):
    """Brass corner marks around a selected card (the same language as the game's focus corners)."""
    w, h = size[0] + pad * 2, size[1] + pad * 2
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    arm, t = 34, 6
    for (x, y, sx, sy) in ((0, 0, 1, 1), (w - 1, 0, -1, 1), (0, h - 1, 1, -1), (w - 1, h - 1, -1, -1)):
        for k in range(2):
            col = (20, 12, 8, 255) if k == 0 else (232, 190, 98, 255)
            o = 0 if k == 0 else 2
            ex, ey = x + sx * o, y + sy * o
            d.rectangle(sorted([ex, ex + sx * (arm - o)])[:1] + sorted([ey, ey + sy * (t - o * 2)])[:1]
                        + sorted([ex, ex + sx * (arm - o)])[1:] + sorted([ey, ey + sy * (t - o * 2)])[1:], fill=col)
            d.rectangle(sorted([ex, ex + sx * (t - o * 2)])[:1] + sorted([ey, ey + sy * (arm - o)])[:1]
                        + sorted([ex, ex + sx * (t - o * 2)])[1:] + sorted([ey, ey + sy * (arm - o)])[1:], fill=col)
    return img


def back_room(base):
    """The same desk, lit like a back room: darker edges and a warm pool of lantern light behind the contracts."""
    a = np.array(base).astype(float)
    h, w = a.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    r = np.hypot((xx - w * .5) / (w * .55), (yy - h * .55) / (h * .6))
    light = np.clip(1.08 - .55 * r ** 1.6, .42, 1.08)
    a[..., :3] *= light[..., None]
    a[..., 0] *= 1.03; a[..., 2] *= .94
    return Image.fromarray(a.clip(0, 255).astype(np.uint8), "RGBA")


def selection_mockup(assets, fonts):
    base = back_room(Image.open(COMMON / "desk-background.png").convert("RGBA"))
    d = ImageDraw.Draw(base); d.fontmode = "1"
    place(base, common("title-plaque"), (430, 38, 1060, 147))
    text(d, (960, 112), "THE BLACK MARKET", fonts.display(30), CREAM)
    text(d, (960, 214), "Three buyers are waiting. Sign one contract.", fonts.body(38), CREAM)
    text(d, (960, 256), "Optional  ·  Judged on your rig when the expedition ends  ·  Paid on success or failure",
         fonts.body(27), (200, 188, 150))
    place(base, common("rope-horizontal"), (80, 300, 1760, 20))
    xs = (230, 740, 1250)
    states = ("passed", "signed", "passed")
    for x, contract, state in zip(xs, CONTRACTS, states):
        card = card_image(assets["card"], assets["emblems"], assets["seal"], contract, fonts, state, assets["stamp"])
        y = 318 if state == "signed" else 330
        if state == "signed":
            glow = Image.new("RGBA", (card.width + 60, card.height + 60), (0, 0, 0, 0))
            ImageDraw.Draw(glow).rectangle((30, 30, card.width + 30, card.height + 30), fill=(255, 196, 96, 120))
            glow = glow.filter(ImageFilter.GaussianBlur(18))
            base.alpha_composite(glow, (x - 30, y - 30))
        shadow = Image.new("RGBA", card.size, (0, 0, 0, 0))
        shadow.putalpha(Image.fromarray((np.array(card)[..., 3] > 0).astype(np.uint8) * 110))
        base.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(6)), (x + 8, y + 12))
        base.alpha_composite(card, (x, y))
        if state == "signed":
            base.alpha_composite(focus_frame(card.size), (x - 10, y - 10))
        place(base, common("card-clip"), (x + 180, 302, 80, 46))
    place(base, common("control-console"), (155, 885, 1610, 171))
    place(base, common("button-secondary"), (209, 925, 330, 94))
    text(d, (374, 972), "BACK", fonts.display(25), CREAM)
    place(base, common("readout-glass-wide"), (620, 915, 580, 113))
    text(d, (910, 950), "CONTRACT SIGNED", fonts.display(22), CREAM)
    text(d, (910, 992), "Predator's Feast  ·  up to +70% haul", fonts.body(30), (150, 226, 196))
    place(base, common("button-primary"), (1270, 925, 447, 94))
    text(d, (1493, 972), "SET SAIL", fonts.display(27), (60, 44, 20))
    return base


def tracker_image(assets, fonts, name, progress, total, note, partial_at=None):
    img = Image.fromarray(assets["tracker"], "RGBA").resize((TRACKER_W * SCALE, TRACKER_H * SCALE), Image.NEAREST)
    d = ImageDraw.Draw(img); d.fontmode = "1"
    s = Image.fromarray(assets["seal"], "RGBA").resize((60, 60), Image.NEAREST)
    img.alpha_composite(s, (4, 4))
    x0, y0, x1, y1 = (v * SCALE for v in TRACKER_LAYOUT["name"])
    text(d, ((x0 + x1) // 2, (y0 + y1) // 2 + 1), name, fonts.display(11), CREAM)
    px0, py0, px1, py1 = (v * SCALE for v in TRACKER_LAYOUT["pips"])
    for i in range(total):
        bx = px0 + 4 + i * 26
        filled = i < progress
        d.rectangle((bx, py0 + 2, bx + 14, py1 - 2), outline=PAPER_INK, width=2, fill=(184, 60, 44) if filled else None)
        if partial_at is not None and i == partial_at - 1:
            d.line((bx + 20, py0, bx + 20, py1), fill=PAPER_INK, width=2)
    d.text((px1 - 2, (py0 + py1) // 2 + 1), note, font=fonts.body(24), fill=PAPER_INK, anchor="rm")
    return img


def components_mockup(assets, fonts):
    sheet = Image.new("RGBA", (1920, 1300), (30, 24, 20, 255))
    d = ImageDraw.Draw(sheet); d.fontmode = "1"
    title = fonts.display(14); label = fonts.body(28)
    text(d, (40, 40), "BLACK MARKET  ·  CONCEPT COMPONENTS", fonts.display(20), CREAM, anchor="lm")
    text(d, (40, 78), "Pixel art at 2x (one native pixel = two 1080p reference pixels). Text is native in Unity; it is set here in Press Start 2P and VT323.",
         label, (190, 176, 140), anchor="lm")
    states = (("OFFER", "offer", CONTRACTS[0]), ("SIGNED", "signed", CONTRACTS[1]), ("PASSED OVER", "passed", CONTRACTS[2]))
    for i, (cap, state, contract) in enumerate(states):
        x = 40 + i * 480
        text(d, (x, 130), cap, title, CREAM, anchor="lm")
        card = card_image(assets["card"], assets["emblems"], assets["seal"], contract, fonts, state, assets["stamp"])
        sheet.alpha_composite(card, (x, 150))
        if state == "signed":
            sheet.alpha_composite(focus_frame(card.size), (x - 10, 140))
    ex = 1490
    text(d, (ex, 130), "BUYER EMBLEMS", title, CREAM, anchor="lm")
    names = PRODUCTION_EMBLEMS
    captions = ("Collector", "Predator's Feast", "Schooling Shipment", "Armored Collection", "Ocean's Extremes")
    for i, (n, cap) in enumerate(zip(names, captions)):
        col, row = i % 2, i // 2
        bx, by = ex + col * 200, 160 + row * 140
        paper = Image.new("RGBA", (96, 96), (*PARCHMENT[4], 255))
        paper.alpha_composite(Image.fromarray(assets["emblems"][n], "RGBA").resize((64, 64), Image.NEAREST), (16, 16))
        sheet.alpha_composite(paper, (bx, by))
        text(d, (bx + 48, by + 112), cap, fonts.body(22), (200, 188, 150))
    text(d, (ex, 600), "SEAL  ·  STAMP", title, CREAM, anchor="lm")
    sheet.alpha_composite(Image.fromarray(assets["seal"], "RGBA").resize((144, 144), Image.NEAREST), (ex, 620))
    st = Image.fromarray(assets["stamp"], "RGBA"); sheet.alpha_composite(st.resize((st.width * 3, st.height * 3), Image.NEAREST), (ex + 170, 660))
    ty = 860
    text(d, (40, ty), "IN-EXPEDITION TRACKER", title, CREAM, anchor="lm")
    rows = ((0, "0 / 3", "In progress"), (2, "2 / 3", "+30% secured"), (3, "3 / 3", "+70% secured"))
    for i, (prog, count, note) in enumerate(rows):
        t = tracker_image(assets, fonts, "PREDATOR'S FEAST", prog, 3, note if prog else "0 / 3", partial_at=2)
        sheet.alpha_composite(t, (40 + i * 340, ty + 24))
    text(d, (40, ty + 130), "Pips fill as qualifying creatures join the rig; the tick after the second pip marks the partial threshold.",
         label, (190, 176, 140), anchor="lm")
    ry = 1060
    text(d, (40, ry), "HAUL RECEIPT (EXPEDITION END)", title, CREAM, anchor="lm")
    receipt = Image.new("RGBA", (760, 150), (0, 0, 0, 0))
    place(receipt, common("readout-glass-wide"), (0, 0, 760, 150))
    rd = ImageDraw.Draw(receipt); rd.fontmode = "1"
    rd.text((48, 44), "HAUL", font=fonts.display(16), fill=CREAM, anchor="lm")
    rd.text((712, 44), "200", font=fonts.display(16), fill=CREAM, anchor="rm")
    rd.text((48, 80), "BLACK MARKET  Predator's Feast +70%", font=fonts.body(28), fill=(150, 226, 196), anchor="lm")
    rd.text((712, 80), "+140", font=fonts.display(16), fill=BRASS_TEXT, anchor="rm")
    rd.text((48, 114), "TOTAL", font=fonts.display(16), fill=CREAM, anchor="lm")
    rd.text((712, 114), "340", font=fonts.display(16), fill=BRASS_TEXT, anchor="rm")
    sheet.alpha_composite(receipt, (40, ry + 24))
    text(d, (840, ry + 74), "Paid on success or failure. An unfulfilled\ncontract pays the normal haul, no deduction.",
         label, (190, 176, 140), anchor="lm")
    return sheet


def landing_mockup(assets, fonts):
    # A clean idle Landing capture (commit 64735bc, before the empty tank); the tracker sits at the foot of the rig
    # cabinet, because the contract is judged on the rig.
    import subprocess
    png = subprocess.run(["git", "show", "64735bc:Docs/Validation/PrecisionTrack/Track.png"], cwd=ROOT, capture_output=True, check=True).stdout
    from io import BytesIO
    base = Image.open(BytesIO(png)).convert("RGBA").resize((1920, 1080), Image.LANCZOS)
    t = tracker_image(assets, fonts, "PREDATOR'S FEAST", 2, 3, "+30% secured", partial_at=2)
    base.alpha_composite(t, (60, 924))
    return base


def pip(full):
    """A 7 x 7 native progress pip: an ink box, filled with oxblood wax once a qualifying species joins the rig."""
    px = np.zeros((7, 7, 4), np.uint8)
    px[0, :] = px[-1, :] = px[:, 0] = px[:, -1] = (*PAPER_INK, 255)
    if full:
        px[1:-1, 1:-1] = (*WAX[4], 255); px[1, 1:-1] = (*WAX[5], 255); px[1:-1, 1] = (*WAX[5], 255); px[-2, 1:-1] = (*WAX[3], 255)
    return px


def card_corners():
    """16 x 16 native brass corner marks (9-sliced in Unity with a 7-pixel border so they stay crisp at any card size)."""
    n, arm, t = 16, 7, 2
    px = np.zeros((n, n, 4), np.uint8)
    mask = np.zeros((n, n), bool)
    for (x0, y0, sx, sy) in ((0, 0, 1, 1), (n - 1, 0, -1, 1), (0, n - 1, 1, -1), (n - 1, n - 1, -1, -1)):
        for k in range(arm):
            for j in range(t):
                mask[y0 + sy * j, x0 + sx * k] = True
                mask[y0 + sy * k, x0 + sx * j] = True
    lit, dark, ring = edges(mask)
    px[ring] = (*OUTLINE, 255)
    px[mask] = (*BRASS[4], 255)
    px[mask & dark] = (*BRASS[2], 255)
    px[mask & lit] = (*BRASS[5], 255)
    return px


def bookmark():
    """The contract's bookmark ear on the right screen edge (34 x 66 native): teal leather like the machine housing (so the red
    seal stands out), chamfered on the visible left end, a brass-thread seam inset along its edges, light from the top left,
    and a fold where it tucks under the screen edge."""
    w, h = 34, 66
    c = Canvas(w, h)
    yy, xx = np.mgrid[0:h, 0:w]
    body = octagon(w, h, 0, 0, w + 6, h, 4)
    level = 3.1 + np.clip((h * .5 - yy) * .02, -.6, .6) - np.clip((xx - (w - 8)) * .35, 0, 1.4)
    c.put(body, cc.STEEL, level, 0.3)
    lit, dark, ring = edges(body)
    c.color(ring & (xx < w - 1), OUTLINE)
    c.put(lit & body, cc.STEEL, 5, 0)
    c.put(dark & body, cc.STEEL, 1, 0)
    # Brass-thread seam three pixels in from the top, left and bottom edges, as two-on/one-off dashes.
    seam = np.zeros((h, w), bool)
    seam[3, 5:w - 8] = True; seam[h - 4, 5:w - 8] = True; seam[5:h - 5, 3] = True
    seam[4, 4] = seam[h - 5, 4] = True
    stitch = seam & body & (((xx + yy) % 3) != 0)
    c.put(stitch, BRASS, 4, 0)
    c.put(body & (xx == w - 7), cc.STEEL, 0.6, 0)
    c.put(body & (xx == w - 6), cc.STEEL, 4.4, 0)
    return c.rgba


def soft_glow(w, h, blur, color, alpha):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(img).rectangle((blur * 2, blur * 2, w - blur * 2, h - blur * 2), fill=(*color, alpha))
    return img.filter(ImageFilter.GaussianBlur(blur))


def back_room_overlay():
    """Soft dark vignette over the desk (drawn small and scaled smoothly in Unity): the room's edges fall into shadow."""
    w, h = 480, 270
    yy, xx = np.mgrid[0:h, 0:w]
    r = np.hypot((xx - w * .5) / (w * .55), (yy - h * .55) / (h * .6))
    a = np.clip((r - .45) * 1.25, 0, .62)
    img = np.zeros((h, w, 4), np.uint8); img[..., :3] = (10, 6, 4); img[..., 3] = (a * 255).astype(np.uint8)
    return Image.fromarray(img, "RGBA")


OUTLINE_WIDTH, OUTLINE_PAD = 1.5, 4            # the signed contract's outline, in game px, and the margin it is drawn in


def contract_outline(card_path):
    """A white ring OUTLINE_WIDTH game px wide hugging the contract's deckled silhouette, on the card's canvas grown by
    OUTLINE_PAD each side; traced at 4x and box-reduced so it is smooth. The game tints it with the shop's selection yellow,
    so a signed contract is outlined exactly like a selected item in the tackle shop."""
    from scipy import ndimage
    card = Image.open(card_path).convert("RGBA")
    w, h = card.width + 2 * OUTLINE_PAD, card.height + 2 * OUTLINE_PAD
    canvas = Image.new("RGBA", (w, h)); canvas.alpha_composite(card, (OUTLINE_PAD, OUTLINE_PAD))
    ss = 4
    solid = np.array(canvas.getchannel("A").resize((w * ss, h * ss), Image.NEAREST)) > 127
    outside = ndimage.distance_transform_edt(~solid)
    ring = (outside > 0) & (outside <= OUTLINE_WIDTH * ss)
    mask = Image.fromarray((ring * 255).astype(np.uint8), "L").resize((w, h), Image.BOX)
    out = Image.new("RGBA", (w, h), (255, 255, 255, 0)); out.putalpha(mask)
    return out


def export_production(assets):
    PRODUCTION.mkdir(parents=True, exist_ok=True)
    save_native(assets["plain card"], PRODUCTION / "contract-card.png")     # the game's contracts have no pins
    save_native(assets["seal"], PRODUCTION / "wax-seal.png")
    save_native(assets["stamp"], PRODUCTION / "signed-stamp.png")
    for n in PRODUCTION_EMBLEMS:
        save_native(assets["emblems"][n], PRODUCTION / f"emblem-{n}.png")
    save_native(pip(True), PRODUCTION / "pip-full.png")
    save_native(card_corners(), PRODUCTION / "card-corners.png")
    save_native(bookmark(), PRODUCTION / "contract-bookmark.png")
    contract_outline(PRODUCTION / "contract-card.png").save(PRODUCTION / "contract-outline.png")
    soft_glow(560, 660, 24, (255, 196, 96), 150).save(PRODUCTION / "contract-glow.png")
    back_room_overlay().save(PRODUCTION / "back-room.png")


def main():
    ASSETS.mkdir(parents=True, exist_ok=True)
    plain = contract_card()
    assets = {"card": with_pins(plain), "plain card": plain, "seal": wax_seal(), "tracker": tracker(),
              "stamp": signed_stamp(FONTS / "PressStart2P-Regular.ttf"), "emblems": {n: emblem(n) for n in EMBLEMS}}
    export_production(assets)
    save_native(assets["card"], ASSETS / "contract-card.png")
    save_native(assets["seal"], ASSETS / "wax-seal.png")
    save_native(assets["tracker"], ASSETS / "contract-tracker.png")
    save_native(assets["stamp"], ASSETS / "signed-stamp.png")
    for n, px in assets["emblems"].items():
        save_native(px, ASSETS / f"emblem-{n}.png")
    (ASSETS / "layout.json").write_text(json.dumps({"scale": SCALE, "contract-card": {"size": [CARD_W, CARD_H], **CARD_LAYOUT},
                                                     "contract-tracker": {"size": [TRACKER_W, TRACKER_H], **TRACKER_LAYOUT}}, indent=2))
    fonts = Fonts()
    selection_mockup(assets, fonts).convert("RGB").save(OUT / "BlackMarket-1920x1080.png")
    components_mockup(assets, fonts).convert("RGB").save(OUT / "BlackMarket-Components.png")
    landing_mockup(assets, fonts).convert("RGB").save(OUT / "BlackMarket-Landing.png")
    print("wrote", OUT)


if __name__ == "__main__":
    main()
