"""Fishing-shop purchase screen mockup (design only, no game integration), laid out after Cast n Chill's shop: the animated
walrus scene on the left 60 % of the screen and the merchant's pinned equipment board on the right 40 %.

The board is part of the shop's pixel art, made the same way as the room:
- Materials (the wooden notice board, a pinned price card, a wide pinned sheet, a sign plank) and the item art are generated
  with the same local Z-Image Turbo + pixel-art LoRA (0.6) setup and the same style prompt as the room.
- Each is graded like the room (muted; cool plum shade away from the lamps, warm where lit), box-downscaled straight to its
  native size on the 480 x 270 grid (shown at 4x) and mapped to the shop's 40-colour palette by CIELAB, so pixel density,
  texture and colour match the scene as if drawn together.

Scene: the native layers (room, keeper, counter) shift left so the walrus is centred in the visible 288 native px; size,
counter, lighting and decorations are unchanged, so the idle animation layers still apply with the same offset.

Board, top to bottom: category cards (rod / reel / hook), a sign plank (category, Gold), the selected item's pinned sheet
(large art, name, ability, price), a 3-column grid of pinned item cards (price, or owned / equipped) and the action plank
(Purchase / Equip). The selection is a brighter, lamp-lit card with a gold border; empty grid places are bare board with a
lone pin. Text is native UI in Unity (PressStart2P / VT323, the game's fonts); here it is set at display scale.

Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_shop_ui.py
Writes Docs/UIThemes/FishingShop/ShopUI-<Category>.png (1920 x 1080) and the processed item sprites in Layers/items.
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.dont_write_bytecode = True  # importing the shared art helpers must not leave a __pycache__ in Tools/Art
from make_shop_concept import PALETTE, cut_out, lab  # noqa: E402
import make_combat_cards as cc  # noqa: E402  (the contracts' parchment ramps and pixel helpers)

ROOT = Path(__file__).resolve().parents[2]
SHOP = ROOT / "Docs/UIThemes/FishingShop"
LAYERS = SHOP / "Layers"
GENERATED = SHOP / "Generated/items"
MAT = SHOP / "Generated/board"
FONTS = ROOT / "Assets/UIThemes/TackleApparatus/Fonts"
W, H, S = 480, 270, 4
SCENE_W = 288                                   # 60 % of the screen
PAL = np.array([c for ramp in PALETTE.values() for c in ramp], float)

SH, CREAM, OCHRE = PALETTE["shadow"], PALETTE["cream"], PALETTE["ochre"]
INK = SH[0]
GOLD = OCHRE[2]
TEXT, TEXT_DIM = CREAM[2], CREAM[0]
PAPER_INK, PAPER_CREAM, BRASS_TEXT = (58, 46, 34), (222, 211, 165), (238, 196, 102)   # the contracts' ink, band text, brass text

# Current catalogue (Assets/UIThemes/MidnightFieldJournal/Harbor/TackleShop/TackleShopCatalog.asset). The ability texts are
# the catalogue's review inventory (Docs/Equipment Passive Rules.md), shown as placeholders.
CATALOG = {
    "Rods": [("driftwood-rod", "Driftwood Rod", 100, "Your first 2 creature attachments weigh 1 less while attached. Applies to Catch and Bait."),
             ("ironback-rod", "Ironback Rod", 250, "Your heaviest attached creature weighs 2 less. Original weight decides; earliest attachment breaks ties."),
             ("stormbent-rod", "Stormbent Rod", 350, "While attached weight exceeds Line Capacity, every creature Catch gains +1 sale value.")],
    "Reels": [("tideglass-reel", "Tideglass Reel", 150, "Draw 1 additional Technique at the start of each biome, including the first."),
              ("clockwork-reel", "Clockwork Reel", 300, "After a Technique and its reactions finish, draw 1 Technique if your hand is empty. Once per encounter."),
              ("pearlwind-reel", "Pearlwind Reel", 250, "After a new creature Bait's effect resolves, draw 1 Technique, then choose 1 Technique to discard.")],
    "Hooks": [("barbed-hook", "Barbed Hook", 100, "Every 3rd new creature Catch gains +2 sale value until it leaves the chain."),
              ("living-hook", "Living Hook", 250, "While at least 2 creature Baits are attached, all creature Baits weigh 1 less."),
              ("twinfang-hook", "Twinfang Hook", 300, "While at least 1 creature Bait is attached, every creature Catch gains +1 sale value.")],
}
# The chosen generation seed per item (Generated/items/<id>-s<seed>.png; the other seed is kept as the alternative).
PICK = {"driftwood-rod": 31, "ironback-rod": 22, "stormbent-rod": 33, "tideglass-reel": 34, "clockwork-reel": 25,
        "pearlwind-reel": 36, "barbed-hook": 27, "living-hook": 28, "twinfang-hook": 29}
# The chosen generation seed per board material (Generated/board/<name>-s<seed>.png).
MATERIALS = {"board": 52, "card": 54, "sheet": 56, "plank": 58}
BOARD_CROP = (52, 45, 690, 973)                 # the board's outer frame inside its generated image (wall cropped off)
TAB_ITEM = {"Rods": "driftwood-rod", "Reels": "clockwork-reel", "Hooks": "barbed-hook"}
GOLD_BALANCE = 640
# Mock ownership for the three captures: (selected index, owned ids, equipped ids).
STATES = {"Rods": (1, {"driftwood-rod"}, {"driftwood-rod"}),
          "Reels": (0, {"tideglass-reel"}, set()),
          "Hooks": (2, set(), set())}

# Native layout on the right 40 % (x0, y0, x1, y1).
BOARD = (290, 2, 478, 268)
# Everything sits inside the board's frame (inner area x 309..460, y 20..250), so nothing overlaps the frame logs; a lifted
# card (3 px up and left) still clears it.
INNER = (312, 23, 457, 246)
TABS_Y, TAB_W, TAB_GAP = (23, 42), 45, 5
ICON_TAB, ICON_CARD, ICON_PREVIEW = 14, 26, 40
HEADER = (312, 45, 457, 59)
SHEET = (312, 62, 457, 117)
PREVIEW_ART = (316, 70, ICON_PREVIEW)           # x, y, size of the large item art on the sheet
TEXT_X0 = 359
GRID = (312, 121)                               # top-left of the card grid
CELL_W, CELL_H, GAP_X, GAP_Y = 45, 42, 5, 4
BUTTON = (312, 219, 457, 243)


# ------------------------------------------------------------------------------------------------------------------- pixels
def to_palette(rgb):
    """Maps an (h, w, 3) float RGB array to the shop palette by perceived colour."""
    flat = rgb.reshape(-1, 3)
    idx = np.argmin(((lab(flat)[:, None, :] - lab(PAL)[None, :, :]) ** 2).sum(-1), 1)
    return PAL[idx].reshape(rgb.shape).astype(np.uint8)


def grade(rgb, light, warm_only=False):
    """The room's grade: muted colour, cool plum shade (light 0) blending to the warm lamp-lit tone (light 1). Paper keeps
    the warm tone and only dims (warm_only), so dim cards stay aged cream instead of turning grey."""
    lum = rgb @ [.3, .59, .11]
    sat = rgb * .78 + lum[..., None] * .22
    warm = sat * np.array([1.18, 1.02, .80])
    if warm_only:
        return np.clip(warm * (.62 + .45 * light), 0, 1)
    cool = sat * np.array([.70, .66, .86]) * .9
    return np.clip(cool * (1 - light) + warm * 1.1 * light, 0, 1)


def to_native(img, size, light, warm_only=False):
    """Grades an RGBA source, box-downscales it to size (w, h) and maps it to the palette with hard alpha."""
    a = np.array(img).astype(float) / 255
    rgb, alpha = grade(a[..., :3], light, warm_only), a[..., 3]
    premul = np.dstack([rgb * alpha[..., None], alpha])
    small = np.array(Image.fromarray((premul * 255).astype(np.uint8), "RGBA").resize(size, Image.BOX)).astype(float) / 255
    keep = small[..., 3] > .5
    colour = np.where(keep[..., None], small[..., :3] / np.maximum(small[..., 3:], 1e-3), 0)
    out = np.zeros((size[1], size[0], 4), np.uint8)
    out[..., :3] = to_palette(np.clip(colour, 0, 1) * 255); out[..., 3] = keep * 255
    return out


def outline(a):
    """Adds a 1 px dark outline around the opaque pixels of an RGBA array."""
    m = a[..., 3] > 0
    g = m.copy(); g[1:] |= m[:-1]; g[:-1] |= m[1:]; g[:, 1:] |= m[:, :-1]; g[:, :-1] |= m[:, 1:]
    a[g & ~m, :3] = INK; a[g & ~m, 3] = 255
    return a


def item_sprite(item_id, box):
    """The generated item, cut out, graded like a lamp-lit object in the shop, fitted into box x box native pixels,
    palette-mapped and outlined. Saved under Layers/items."""
    src = cut_out(GENERATED / f"{item_id}-s{PICK[item_id]}.png", crop_bottom=1.0, tolerance=60)
    src = src.crop(src.getbbox())
    scale = (box - 2) / max(src.size)
    size = (max(1, round(src.width * scale)), max(1, round(src.height * scale)))
    small = to_native(src, size, .75)
    sprite = np.zeros((box, box, 4), np.uint8)
    ox, oy = (box - size[0]) // 2, (box - size[1]) // 2
    sprite[oy:oy + size[1], ox:ox + size[0]] = small
    sprite = outline(sprite)
    out = LAYERS / "items" / f"{item_id}-{box}.png"
    out.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(sprite, "RGBA").save(out)
    return Image.fromarray(sprite, "RGBA")


def material(name, size, light, cut=True):
    """A generated board material, cut out from its plain background (or used whole), graded with the given light and
    box-downscaled straight to its native size."""
    src = MAT / f"{name}-s{MATERIALS[name]}.png"
    img = cut_out(src, crop_bottom=1.0, tolerance=50) if cut else Image.open(src).convert("RGBA").crop(BOARD_CROP)
    img = img.crop(img.getbbox())
    return Image.fromarray(to_native(img, size, light, warm_only=name in ("card", "sheet")), "RGBA")


# ------------------------------------------------------------------------------------------------------------ contract paper
def contract_paper(w, h, seed, pins, bands, dim=1.0):
    """Parchment drawn like the Black Market contracts (Tools/Art/make_black_market_art.contract_card), on the shop's native
    grid: deckled sides, a torn foot, clipped top corners, paper aging toward the edges, a dark outline, wear specks, brass
    pins and dark ink bands for native text. bands are (x0, y0, x1, y1) slots; dim < 1 darkens a resting card."""
    cc.RNG = np.random.default_rng(seed)
    rng = np.random.default_rng(seed + 1)
    c = cc.Canvas(w, h)
    yy, xx = np.mgrid[0:h, 0:w]
    left = 1 + (np.sin(np.arange(h) * .37 + seed) > .6).astype(int) + (rng.random(h) > .9).astype(int)
    right = w - 2 - (np.sin(np.arange(h) * .29 + 1.3 + seed) > .65).astype(int) - (rng.random(h) > .9).astype(int)
    foot = h - 2 - np.clip(np.round(1.4 * np.abs(np.sin(np.arange(w) * .21 + seed)) + 1.0 * (rng.random(w) > .75)), 0, 2).astype(int)
    paper = (xx >= left[:, None]) & (xx <= right[:, None]) & (yy >= 1) & (yy <= foot[None, :])
    paper &= ~((xx + yy < 4) | ((w - 1 - xx) + yy < 4))
    dist = np.minimum.reduce([xx - left[:, None], right[:, None] - xx, yy - 1, foot[None, :] - yy]).astype(float)
    level = 4.6 - np.clip(2.6 - dist * .45, 0, 2.6)
    corner = np.hypot(np.minimum(xx, w - xx), np.minimum(yy, h - yy))
    level -= np.clip(1.2 - corner * .08, 0, 1.2)
    level = level - (1 - dim) * 4.5
    c.put(paper, cc.PARCHMENT, level, 0.9)
    lit, dark, ring = cc.edges(paper)
    c.color(ring, cc.OUTLINE)
    c.put(dark & paper, cc.PARCHMENT, max(0.0, 1 - (1 - dim) * 2), 0.3)
    cc.wear(c, cc.shrink(paper, 2), cc.PARCHMENT, max(4, w * h // 260), True, (1, 2))
    for x0, y0, x1, y1 in bands:
        slot = cc.octagon(w, h, x0, y0, x1, y1, 2)
        c.color(cc.edges(slot)[2] & paper, (40, 28, 20))
        c.put(slot, cc.INK, 3.2, 0.5)
        c.put(cc.edges(slot)[0], cc.INK, 1, 0)
    for px, py in pins:
        cc.rivet(c, px, py, r=1.2)
    return Image.fromarray(c.rgba, "RGBA")


# ------------------------------------------------------------------------------------------------------------------ the board
def pinned(img, layer, pos, lifted=False):
    """Places a sprite on the board with a drop shadow (down-right). A lifted card sits 3 px up and left of its place with a
    deeper, softer shadow, as if pulled off the board for a closer look."""
    a = np.array(layer)
    m = a[..., 3] > 0
    x, y = pos
    if lifted:
        for off, alpha in ((4, 90), (3, 140), (2, 190)):
            shadow = np.zeros_like(a); shadow[off:, off:][m[:-off, :-off]] = (*SH[0], alpha)
            img.alpha_composite(Image.fromarray(shadow, "RGBA"), (x - 1, y - 1))
        x, y = x - 3, y - 3
    else:
        shadow = np.zeros_like(a); shadow[1:, 1:][m[:-1, :-1]] = (*SH[0], 200)
        img.alpha_composite(Image.fromarray(shadow, "RGBA"), pos)
    img.alpha_composite(layer, (x, y))
    return x, y


def lone_pin(img, x, y):
    """A brass pin left in the board where no card hangs."""
    a = np.array(img)
    for dx, dy, c in ((0, 0, OCHRE[3]), (1, 0, OCHRE[1]), (0, 1, OCHRE[1]), (1, 1, OCHRE[0]), (2, 2, SH[0]), (1, 2, SH[0]), (2, 1, SH[0])):
        a[y + dy, x + dx, :3] = c; a[y + dy, x + dx, 3] = 255
    img.paste(Image.fromarray(a, "RGBA"))


def cells():
    """Grid card positions: three columns, two rows, each card nudged a pixel so they read as pinned by hand."""
    return [(GRID[0] + c * (CELL_W + GAP_X) + (r * 2 + c) % 3 - 1, GRID[1] + r * (CELL_H + GAP_Y) + (c + r) % 2)
            for r in range(2) for c in range(3)]


def tabs():
    return [(cat, INNER[0] + i * (TAB_W + TAB_GAP)) for i, cat in enumerate(CATALOG)]


def action_for(category):
    selected, owned, equipped = STATES[category]
    item_id = CATALOG[category][selected][0]
    return "EQUIPPED" if item_id in equipped else "EQUIP" if item_id in owned else "PURCHASE"


def panel(category):
    """The pinned equipment board for one category, at native resolution."""
    selected, owned, equipped = STATES[category]
    items = CATALOG[category]
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    bx0, by0, bx1, by1 = BOARD
    img.alpha_composite(material("board", (bx1 - bx0, by1 - by0), .3, cut=False), (bx0, by0))
    tab_h = TABS_Y[1] - TABS_Y[0]
    for i, (cat, tx) in enumerate(tabs()):                            # category cards: the open one bright, the others dimmed
        active = cat == category
        paper = contract_paper(TAB_W, tab_h, 60 + i, [], [], 1.0 if active else .55)
        x, y = pinned(img, paper, (tx, TABS_Y[0]), lifted=active)
        icon = item_sprite(TAB_ITEM[cat], ICON_TAB)
        if not active:
            a = np.array(icon); a[..., :3] = to_palette(a[..., :3].astype(float) * .7); icon = Image.fromarray(a, "RGBA")
        img.alpha_composite(icon, (x + (TAB_W - ICON_TAB) // 2, y + 4))
    hx0, hy0, hx1, hy1 = HEADER
    pinned(img, material("plank", (hx1 - hx0, hy1 - hy0), .35), (hx0, hy0))
    sx0, sy0, sx1, sy1 = SHEET
    sw, shh = sx1 - sx0, sy1 - sy0
    name_band = (TEXT_X0 - sx0 - 2, 4, sw - 5, 14)
    price_band = (TEXT_X0 - sx0 - 2, shh - 12, TEXT_X0 - sx0 + 52, shh - 3)
    pinned(img, contract_paper(sw, shh, 70, [], [name_band, price_band]), (sx0, sy0))
    ax, ay, asz = PREVIEW_ART
    img.alpha_composite(item_sprite(items[selected][0], asz), (ax, ay))
    placed = []
    for i, (x, y) in enumerate(cells()):
        if i < len(items):
            sel = i == selected
            paper = contract_paper(CELL_W, CELL_H, 80 + i, [], [(3, CELL_H - 11, CELL_W - 3, CELL_H - 3)],
                                   1.0 if sel else .8)
            x, y = pinned(img, paper, (x, y), lifted=sel)
            img.alpha_composite(item_sprite(items[i][0], ICON_CARD), (x + (CELL_W - ICON_CARD) // 2, y + 4))
            placed.append((x, y))
        else:
            lone_pin(img, x + CELL_W // 2 - 1, y + 4)
    kx0, ky0, kx1, ky1 = BUTTON
    pinned(img, material("plank", (kx1 - kx0, ky1 - ky0), .65 if action_for(category) != "EQUIPPED" else .15), (kx0, ky0))
    return img, {"cards": placed, "name_band": name_band, "price_band": price_band}


def scene():
    """The shop layers composited and shifted so the walrus is centred in the visible 60 %."""
    layout = json.loads((LAYERS / "layout.json").read_text())
    kx0, _, kx1, _ = layout["keeper_box"]
    shift = (kx0 + kx1) // 2 - SCENE_W // 2
    s = Image.open(LAYERS / "room.png").convert("RGBA")
    s.alpha_composite(Image.open(LAYERS / "keeper.png").convert("RGBA"))
    s.alpha_composite(Image.open(LAYERS / "counter.png").convert("RGBA"))
    out = Image.new("RGBA", (W, H), INK + (255,))
    out.alpha_composite(s.crop((shift, 0, shift + SCENE_W + 6, H)), (0, 0))
    return out, shift


def coin(d, cx, cy):
    """A 6 x 6 native-pixel coin (rounded by cut corners, lit top row, dark lower rows) on the 4x grid."""
    x0, y0 = cx - 12, cy - 12
    shape = [" #### ", "######", "######", "######", "######", " #### "]
    for j, row in enumerate(shape):
        for i, ch in enumerate(row):
            if ch == "#":
                c = OCHRE[3] if j == 0 or (i == 0 and j < 5) else OCHRE[1] if j >= 4 else GOLD
                d.rectangle((x0 + i * 4, y0 + j * 4, x0 + i * 4 + 3, y0 + j * 4 + 3), fill=c)


def render(category):
    base, shift = scene()
    board, where = panel(category)
    base.alpha_composite(board)
    big = base.resize((W * S, H * S), Image.NEAREST)
    d = ImageDraw.Draw(big); d.fontmode = "1"
    disp = lambda n: ImageFont.truetype(str(FONTS / "PressStart2P-Regular.ttf"), n)
    body = lambda n: ImageFont.truetype(str(FONTS / "VT323-Regular.ttf"), n)
    X = lambda v: int(v * S)
    selected, owned, equipped = STATES[category]
    items = CATALOG[category]
    hy = X((HEADER[1] + HEADER[3]) / 2)
    d.text((X(HEADER[0] + 6), hy), category.upper(), font=disp(20), fill=GOLD, anchor="lm")
    coin(d, X(HEADER[2] - 10), hy)
    d.text((X(HEADER[2] - 15), hy + 2), f"{GOLD_BALANCE}", font=body(36), fill=TEXT, anchor="rm")
    item_id, name, price, ability = items[selected]
    # Sheet: the name in the dark band (like a contract title), the ability in ink, the price in the dark reward row.
    nx0, ny0, nx1, ny1 = where["name_band"]
    d.text((X(SHEET[0] + (nx0 + nx1) / 2), X(SHEET[1] + (ny0 + ny1) / 2) + 2), name.upper(), font=disp(16), fill=PAPER_CREAM, anchor="mm")
    words, line, lines = ability.split(), "", []
    for w in words:
        t = (line + " " + w).strip()
        if d.textlength(t, font=body(26)) > X(SHEET[2] - TEXT_X0 - 5): lines.append(line); line = w
        else: line = t
    lines.append(line)
    for i, ln in enumerate(lines[:4]):
        d.text((X(TEXT_X0), X(SHEET[1] + 16) + i * 22), ln, font=body(26), fill=PAPER_INK, anchor="lt")
    px0, py0, px1, py1 = where["price_band"]
    pcx, pcy = X(SHEET[0] + (px0 + px1) / 2), X(SHEET[1] + (py0 + py1) / 2)
    if item_id in owned:
        d.text((pcx, pcy + 2), "EQUIPPED" if item_id in equipped else "OWNED", font=disp(12), fill=BRASS_TEXT, anchor="mm")
    else:
        tw = d.textlength(str(price), font=body(32))
        coin(d, int(pcx - tw / 2 - 10), pcy)
        d.text((int(pcx - tw / 2 + 6), pcy + 2), str(price), font=body(32), fill=PAPER_CREAM, anchor="lm")
    # Cards: the price, or the ownership mark, in each card's dark row.
    for i, (x, y) in enumerate(where["cards"]):
        iid, _, p, _ = items[i]
        ly, cx = X(y + CELL_H - 7) + 2, X(x + CELL_W / 2)
        if iid in equipped:
            d.text((cx, ly), "EQUIPPED", font=disp(10), fill=BRASS_TEXT, anchor="mm")
        elif iid in owned:
            d.text((cx, ly), "OWNED", font=disp(10), fill=PAPER_CREAM, anchor="mm")
        else:
            tw = d.textlength(str(p), font=body(30))
            coin(d, int(cx - tw / 2 - 8), ly - 2)
            d.text((int(cx - tw / 2 + 8), ly), str(p), font=body(30), fill=PAPER_CREAM, anchor="lm")
    action = action_for(category)
    d.text((X((BUTTON[0] + BUTTON[2]) / 2), X((BUTTON[1] + BUTTON[3]) / 2) + 2), action, font=disp(24),
           fill=TEXT if action != "EQUIPPED" else TEXT_DIM, anchor="mm")
    return big.convert("RGB"), shift


# --------------------------------------------------------------------------------------------------------------- production
PRODUCTION = ROOT / "Assets/UIThemes/TackleApparatus/Art/Shop"
COIN_SHAPE = [" #### ", "######", "######", "######", "######", " #### "]


def shadow_baked(layer, lifted):
    """A pinned sprite with its board shadow baked in, and the offset of the sprite's top-left from the item's rest place:
    resting cards cast a 1 px shadow; a lifted card sits 3 px up-left with a deeper shadow (see pinned)."""
    probe = Image.new("RGBA", (layer.width + 10, layer.height + 10), (0, 0, 0, 0))
    x, y = pinned(probe, layer, (3, 3), lifted=lifted)
    box = probe.getbbox()
    return probe.crop(box), (box[0] - 3, box[1] - 3)


def export_production():
    """Writes the game's shop sprites (native pixels; the Unity setup shows them at 4x, point-filtered) and layout.json, the
    native rectangles the setup builds the screen from. Item and paper sprites are stable per catalogue position."""
    PRODUCTION.mkdir(parents=True, exist_ok=True)
    out = {}
    save = lambda img, name: img.save(PRODUCTION / f"{name}.png")
    # Scene: the visible crop of the room and counter (lit and dimmed lamps); the keeper frames come from make_keeper_idle.py.
    kl = json.loads((LAYERS / "layout.json").read_text())
    shift = (kl["keeper_box"][0] + kl["keeper_box"][2]) // 2 - SCENE_W // 2
    crop = (shift, 0, shift + SCENE_W + 6, H)
    for tag in ("", "-dim"):
        save(Image.open(LAYERS / f"room{tag}.png").convert("RGBA").crop(crop), f"shop-room{tag}")
        save(Image.open(LAYERS / f"counter{tag}.png").convert("RGBA").crop(crop), f"shop-counter{tag}")
    out["scene"] = [0, 0, crop[2] - crop[0], H]
    out["sceneShift"] = shift
    bx0, by0, bx1, by1 = BOARD
    save(material("board", (bx1 - bx0, by1 - by0), .3, cut=False), "board"); out["board"] = list(BOARD)
    for name, rect, light in (("plank-header", HEADER, .35), ("plank-action", BUTTON, .65), ("plank-action-dim", BUTTON, .15)):
        sprite, off = shadow_baked(material("plank", (rect[2] - rect[0], rect[3] - rect[1]), light), False)
        save(sprite, name); out[{"plank-header": "plankHeader", "plank-action": "plankAction", "plank-action-dim": "plankActionDim"}[name]] = [rect[0] + off[0], rect[1] + off[1], sprite.width, sprite.height]
    out["header"], out["button"] = list(HEADER), list(BUTTON)
    tab_h = TABS_Y[1] - TABS_Y[0]
    out["tabs"] = []
    for i, (cat, tx) in enumerate(tabs()):
        entry = {"rect": [tx, TABS_Y[0], TAB_W, tab_h]}
        for state, dim, lifted in (("rest", .55, False), ("open", 1.0, True)):
            sprite, off = shadow_baked(contract_paper(TAB_W, tab_h, 60 + i, [], [], dim), lifted)
            save(sprite, f"tab-{i}-{state}"); entry[state] = [off[0], off[1], sprite.width, sprite.height]
        icon = item_sprite(TAB_ITEM[cat], ICON_TAB); save(icon, f"tab-{i}-icon")
        a = np.array(icon); a[..., :3] = to_palette(a[..., :3].astype(float) * .7); save(Image.fromarray(a, "RGBA"), f"tab-{i}-icon-dim")
        entry["icon"] = [(TAB_W - ICON_TAB) // 2, 4, ICON_TAB]
        out["tabs"].append(entry)
    sx0, sy0, sx1, sy1 = SHEET
    sw, shh = sx1 - sx0, sy1 - sy0
    name_band = (TEXT_X0 - sx0 - 2, 4, sw - 5, 14)
    price_band = (TEXT_X0 - sx0 - 2, shh - 12, TEXT_X0 - sx0 + 52, shh - 3)
    sprite, off = shadow_baked(contract_paper(sw, shh, 70, [], [name_band, price_band]), False)
    save(sprite, "sheet")
    out["sheet"] = {"rect": list(SHEET), "sprite": [sx0 + off[0], sy0 + off[1], sprite.width, sprite.height],
                    "art": list(PREVIEW_ART), "textX": TEXT_X0, "nameBand": [sx0 + name_band[0], sy0 + name_band[1], sx0 + name_band[2], sy0 + name_band[3]],
                    "priceBand": [sx0 + price_band[0], sy0 + price_band[1], sx0 + price_band[2], sy0 + price_band[3]]}
    out["cells"] = []
    for i, (x, y) in enumerate(cells()):
        entry = {"rect": [x, y, CELL_W, CELL_H], "icon": [(CELL_W - ICON_CARD) // 2, 4, ICON_CARD], "band": [3, CELL_H - 11, CELL_W - 3, CELL_H - 3],
                 "pin": [CELL_W // 2 - 1, 4]}
        for state, dim, lifted in (("rest", .8, False), ("lifted", 1.0, True)):
            sprite, off = shadow_baked(contract_paper(CELL_W, CELL_H, 80 + i, [], [(3, CELL_H - 11, CELL_W - 3, CELL_H - 3)], dim), lifted)
            save(sprite, f"card-{i}-{state}"); entry[state] = [off[0], off[1], sprite.width, sprite.height]
        out["cells"].append(entry)
    out["lift"] = 3
    for cat, items in CATALOG.items():
        for item_id, *_ in items:
            for size in (ICON_CARD, ICON_PREVIEW):
                save(item_sprite(item_id, size), f"item-{item_id.replace('-', '_')}-{size}")
    coin = np.zeros((6, 6, 4), np.uint8)
    for j, row in enumerate(COIN_SHAPE):
        for i, ch in enumerate(row):
            if ch == "#":
                coin[j, i, :3] = OCHRE[3] if j == 0 or (i == 0 and j < 5) else OCHRE[1] if j >= 4 else GOLD; coin[j, i, 3] = 255
    save(Image.fromarray(coin, "RGBA"), "coin")
    pin = Image.new("RGBA", (3, 3), (0, 0, 0, 0)); lone_pin(pin, 0, 0); save(pin, "pin")
    (PRODUCTION / "layout.json").write_text(json.dumps(out, indent=1))
    print("production sprites", PRODUCTION)


def main():
    export_production()
    for cat in CATALOG:
        img, shift = render(cat)
        out = SHOP / f"ShopUI-{cat}.png"
        img.save(out)
        print("wrote", out, "scene shift", shift, "native px")


if __name__ == "__main__":
    main()
