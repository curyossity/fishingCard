"""Draws the Landing timing-track art as true pixel art on a native grid, scaled 2x with nearest neighbour.

Outputs (transparent PNG) into Assets/UIThemes/TackleApparatus/Art/Landing/Indicators:
  track-window.png    - the timing bar: an empty glass tank set into teal-painted iron like the machine housing, with brass
                        trim at its outer edge and around the opening, worn chips exposing rusty brass, and rivets along the
                        bottom rail. Inside: dark empty glass with faint diagonal glints and a sandy floor. It covers the
                        painted trough of the machine art; its opening matches the Track Interior exactly, so the strike
                        water, zone and fish sit inside it.
  track-water.png     - the water that fills the tank as strike damage lands (drawn by LandingStrikeWater, pinned to the
                        opening and revealed up to the water level): deep water darkening with depth, a rippled surface, the
                        same sandy floor, weed fronds and bubbles. Its top native row is a uniform foam colour that the
                        moving water line samples. Exactly the opening's size.
  tank-bubbles.png    - three bubble sizes (8 x 8 native cells, smallest first) that rise out of a full tank as the
                        big-strike anticipation cue (LandingTankBubbles).
  critical-burst.png  - the critical-hit marker: an eight-ray gold starburst with a white-hot core, shown where the fish
                        struck when it reached the zone's hidden critical core.
  preview.png         - (optional, scratch) the empty window and a half-filled one, with a sunbeam zone and the fish over
                        a real capture, for review only.

The moving fish is the original generic marker (Docs/UIThemes/TackleApparatusConcept/LandingIndicator), copied by
LandingTrackSetup. The zone is drawn in Unity by LandingZoneGraphic (a smooth sunbeam) so it has no visible sections at any
assisted width; zone_preview below approximates it. Palette ramps match Tools/Art/make_combat_cards.py and the machine
housing (sampled from the painted Tackle Apparatus assets). Light from the top left. Deterministic (seeded).

Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_landing_track_art.py [preview_dir]
"""
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/UIThemes/TackleApparatus/Art/Landing/Indicators"
FISH = ROOT / "Docs/UIThemes/TackleApparatusConcept/LandingIndicator/generic-fish.png"
SCALE = 2


def hexes(*values):
    return [tuple(int(v[i:i + 2], 16) for i in (1, 3, 5)) for v in values]


BRASS = hexes("#3A2A16", "#5D4627", "#9C6A2D", "#C9A358", "#DDB969", "#F1D98C")
FIRE = hexes("#7A2E10", "#B4501A", "#E08A2A", "#F5BE45", "#FFE07A", "#FFF6C8", "#FFFFFF")
PAINT = hexes("#0E1210", "#1A221E", "#26322C", "#34443B", "#425449", "#566A5C")
RUST = hexes("#4A2C14", "#84542A", "#9C6030")
WATER = hexes("#071A20", "#0B2830", "#11373D", "#18484B", "#23605E")
GLASS = hexes("#070C0C", "#0B1313", "#101A19", "#162321")
FOAM = (126, 190, 176)
OUTLINE = (20, 12, 8)
BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.0

# Window geometry in native pixels (one native pixel = two 1080p reference pixels).
# The window covers reference (636, 600)-(1630, 720); its opening is the Track Interior (652, 614, 965 x 84).
W, H = 497, 60
OX0, OX1, OY0, OY1 = 8, 491, 7, 49
IW, IH = OX1 - OX0, OY1 - OY0
WINDOW_REF = (636, 600, W * SCALE, H * SCALE)


def save(rgba, path):
    img = Image.fromarray(rgba, "RGBA")
    img = img.resize((img.width * SCALE, img.height * SCALE), Image.NEAREST)
    img.save(path)
    return img


def _clusters(seed, h, w):
    """Low-frequency noise (a 5 x 5 box blur of seeded white noise) for clustered paint wear."""
    r = np.random.default_rng(seed).random((h + 4, w + 4))
    out = np.zeros((h, w))
    for j in range(5):
        for i in range(5):
            out += r[j:j + h, i:i + w]
    return out / 25


def _put(px, x, y, rgb):
    if 0 <= y < px.shape[0] and 0 <= x < px.shape[1]:
        px[y, x, :3] = rgb
        px[y, x, 3] = 255


def _ramp(px, colors, value):
    """Fills px with value(x, y) -> 0..len-1, ordered-dithered between ramp entries so gradients have no hard bands."""
    for y in range(px.shape[0]):
        for x in range(px.shape[1]):
            v = value(x, y)
            i = int(v)
            i = min(len(colors) - 1, i + (1 if v - i > BAYER[y % 4, x % 4] else 0))
            _put(px, x, y, colors[i])


def _sand(px):
    """The tank floor, shared by the empty tank and the water so the floor does not change as the water rises."""
    for x in range(px.shape[1]):
        h = 2 + (1 if math.sin(x * .11) > .3 else 0)
        for y in range(px.shape[0] - h, px.shape[0]):
            _put(px, x, y, (52, 46, 30) if y > px.shape[0] - h else (74, 64, 40))


def interior_empty():
    """The empty tank, opening-sized: dark glass, slightly lighter near the top, faint diagonal glints, sandy floor."""
    px = np.zeros((IH, IW, 4), np.uint8)
    _ramp(px, GLASS, lambda x, y: (1 - y / IH) * 2.6 + .2)
    for start in range(-40, IW, 46):  # faint diagonal glints on the glass
        for k in range(IH):
            x = start + k + (start // 46) % 3
            if 0 <= x < IW and (k + start) % 9 < 5:
                px[k, x, :3] = np.minimum(255, px[k, x, :3].astype(int) + 10).astype(np.uint8)
    for k in range(10):  # a soft reflection in the top-left corner
        for x in range(2 + k, 14 - k):
            if k < IH: px[k, x, :3] = np.minimum(255, px[k, x, :3].astype(int) + 14).astype(np.uint8)
    _sand(px)
    return px


def water():
    """The water revealed as the tank fills, opening-sized: depth gradient, rippled surface, sandy floor, weeds, bubbles.
    Row 0 is a uniform foam row that LandingStrikeWater samples for the moving water line."""
    px = np.zeros((IH, IW, 4), np.uint8)
    _ramp(px, WATER, lambda x, y: (1 - y / IH) * 3.6 + .2)
    for x in range(IW):  # rippled surface with occasional glints
        y = 2 + (1 if math.sin(x * .19) + .5 * math.sin(x * .07 + 1) > .6 else 0)
        _put(px, x, y, (58, 132, 126))
        if (x * 7) % 23 == 0:
            _put(px, x, y - 1, (110, 178, 164))
    _sand(px)
    for sx in (22, 67, 192, 322, 422, 462):  # weed fronds
        for k in range(10 + sx % 7):
            _put(px, sx + int(1.5 * math.sin(k * .6 + sx)), IH - 4 - k, (24, 70, 50) if k % 3 else (34, 92, 62))
    for bx, by in ((52, 23), (54, 17), (142, 29), (252, 13), (254, 7), (372, 26), (444, 19)):  # bubbles
        _put(px, bx, by, (96, 160, 150))
    px[0, :, :3] = FOAM
    px[0, :, 3] = 255
    return px


def window():
    """The bar: painted iron frame with brass trim, rivets and wear around a recessed opening showing the empty tank."""
    px = np.zeros((H, W, 4), np.uint8)
    grain = np.random.default_rng(7).random((H, W))
    wear = _clusters(11, H, W)
    chamfer = 3
    for y in range(H):
        for x in range(W):
            cx, cy = min(x, W - 1 - x), min(y, H - 1 - y)
            if cx + cy < chamfer or (OX0 <= x < OX1 and OY0 <= y < OY1):
                continue
            if cx == 0 or cy == 0 or cx + cy == chamfer or (OX0 - 1 <= x <= OX1 and OY0 - 1 <= y <= OY1):
                _put(px, x, y, OUTLINE)
                continue
            inner_trim = OX0 - 3 <= x <= OX1 + 2 and OY0 - 3 <= y <= OY1 + 2
            outer_trim = cx in (1, 2) or cy in (1, 2) or cx + cy in (chamfer + 1, chamfer + 2)
            lit = y < H / 2 and (y < OY0 or x < W / 2)
            if outer_trim or inner_trim:
                if outer_trim:
                    first = cx == 1 or cy == 1 or cx + cy == chamfer + 1
                else:
                    first = x == OX0 - 3 or y == OY0 - 3 or x == OX1 + 2 or y == OY1 + 2
                c = BRASS[4 if lit else 3] if first else BRASS[2 if lit else 1]
                if wear[y, x] < .44:
                    c = BRASS[1]
                _put(px, x, y, c)
                continue
            shade = 4 if y == 3 and x > 3 else 2 if y >= H - 5 else 3
            if grain[y, x] < .12: shade -= 1
            elif grain[y, x] > .94: shade += 1
            c = PAINT[max(0, min(5, shade))]
            near_edge = min(cx, cy, abs(y - OY0), abs(y - OY1)) <= 4
            if wear[y, x] > (.6 if near_edge else .64):
                c = RUST[2] if wear[y, x] > .66 else RUST[1]
            _put(px, x, y, c)
    for rx in (14, 128, 248, 368, W - 15):
        ry = OY1 + 6
        for dx, dy, c in ((0, 0, BRASS[3]), (-1, 0, BRASS[5]), (0, -1, BRASS[5]), (-1, -1, BRASS[4]), (1, 0, BRASS[1]),
                          (0, 1, BRASS[1]), (1, 1, OUTLINE), (-1, 1, BRASS[2]), (1, -1, BRASS[2])):
            _put(px, rx + dx, ry + dy, c)

    px[OY0:OY1, OX0:OX1] = interior_empty()
    # Recess: shadow under the top lip and down the left side, a faint light catch along the floor.
    for x in range(OX0, OX1):
        px[OY0, x, :3] = (px[OY0, x, :3] * .35).astype(np.uint8)
        px[OY0 + 1, x, :3] = (px[OY0 + 1, x, :3] * .65).astype(np.uint8)
        px[OY1 - 1, x, :3] = np.minimum(255, px[OY1 - 1, x, :3].astype(int) + 18).astype(np.uint8)
    for y in range(OY0, OY1):
        px[y, OX0, :3] = (px[y, OX0, :3] * .45).astype(np.uint8)
    return px


def bubbles():
    """Three bubble sizes in 8 x 8 native cells side by side (smallest first): a pale rim with a darker lower-right edge,
    a faint tinted body and a white highlight at the top left. Drawn by LandingTankBubbles as they rise out of the tank."""
    rim, shade, body, shine = (196, 236, 226), (112, 176, 168), (120, 190, 180), (255, 255, 255)
    px = np.zeros((8, 24, 4), np.uint8)
    for cell, radius in enumerate((1.5, 2.4, 3.1)):
        c = 3.5
        for y in range(8):
            for x in range(8):
                d = math.hypot(x - c, y - c)
                if d > radius + .5:
                    continue
                X = cell * 8 + x
                if d > radius - .6:
                    lower_right = (x - c) + (y - c) > .5
                    px[y, X] = (*(shade if lower_right else rim), 255)
                else:
                    px[y, X] = (*body, 70)
        hx, hy = int(round(c - radius * .45)), int(round(c - radius * .45))
        if radius > 2:
            px[hy, cell * 8 + hx] = (*shine, 255)
    return px


def burst():
    """23 x 23 native eight-ray star: long cardinal rays, shorter diagonals, white-hot core, gold body, ember tips, outline."""
    n = 23
    c = (n - 1) / 2
    shape = np.zeros((n, n), bool)
    level = np.zeros((n, n), float)
    for y in range(n):
        for x in range(n):
            dx, dy = x - c, y - c
            r = math.hypot(dx, dy)
            a = math.atan2(dy, dx)
            cardinal = abs(math.cos(2 * a)) ** 6
            diagonal = abs(math.sin(2 * a)) ** 6
            reach = 3.2 + 7.6 * cardinal + 4.4 * diagonal
            if r <= reach:
                shape[y, x] = True
                level[y, x] = r / max(reach, 1e-6)
    px = np.zeros((n, n, 4), np.uint8)
    for y in range(n):
        for x in range(n):
            if not shape[y, x]:
                continue
            r = math.hypot(x - c, y - c)
            if r < 1.6: idx = 6
            elif r < 2.9: idx = 5
            else:
                t = level[y, x]
                idx = 4 if t < .45 else 3 if t < .7 else 2 if t < .88 else 1
            # Top-left light: nudge the upper-left half of each ray one step brighter.
            if (x - c) + (y - c) < -1 and idx < 5 and r >= 2.9: idx += 1
            px[y, x, :3] = FIRE[idx]
            px[y, x, 3] = 255
    for y in range(n):
        for x in range(n):
            if shape[y, x]:
                continue
            if any(0 <= y + j < n and 0 <= x + i < n and shape[y + j, x + i] for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                px[y, x, :3] = OUTLINE
                px[y, x, 3] = 255
    return px


def zone_preview(width, height):
    """Approximates LandingZoneGraphic's default sunbeam at reference resolution for the review composite."""
    edge, center = np.array((104, 196, 186, 40), float), np.array((255, 228, 150, 178), float)
    img = np.zeros((height, width, 4), float)
    for x in range(width):
        t = (1 - abs(x + .5 - width / 2) / (width / 2)) ** 1.4
        col = edge + (center - edge) * t
        for y in range(height):
            img[y, x] = (*col[:3], col[3] * (1 - (1 - .42) * y / height))
    img[:, :2] = img[:, -2:] = (168, 228, 212, 150)
    return Image.fromarray(img.clip(0, 255).astype(np.uint8), "RGBA")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    window_img = save(window(), OUT / "track-window.png")
    water_img = save(water(), OUT / "track-water.png")
    burst_img = save(burst(), OUT / "critical-burst.png")
    bubble_img = save(bubbles(), OUT / "tank-bubbles.png")
    print("wrote", window_img.size, water_img.size, burst_img.size, bubble_img.size, "into", OUT)
    if len(sys.argv) > 1:
        # Compose at 1080p reference scale over the committed 4K Track capture (downscaled by two): empty, then half full.
        base = Image.open(ROOT / "Docs/Validation/PrecisionTrack/Track.png").convert("RGBA").resize((1920, 1080), Image.NEAREST)
        fish = Image.open(FISH).convert("RGBA")
        fish = fish.resize((fish.width * 2, fish.height * 2), Image.NEAREST)
        rows = []
        for fill in (0, .5):
            img = base.copy()
            img.alpha_composite(window_img, WINDOW_REF[:2])
            if fill > 0:
                h = round(84 * fill)
                body = water_img.crop((0, 84 - h, 966, 84))
                img.alpha_composite(body, (652, 614 + 84 - h))
                img.alpha_composite(water_img.crop((0, 0, 966, 2)), (652, 614 + 84 - h))
            img.alpha_composite(zone_preview(232, 84), (652 + 500, 614))
            img.alpha_composite(fish, (652 + 600, 614 + (84 - fish.height) // 2))
            rows.append(img.crop((600, 570, 1680, 760)))
        sheet = Image.new("RGBA", (rows[0].width, rows[0].height * 2), (0, 0, 0, 255))
        for i, r in enumerate(rows):
            sheet.alpha_composite(r, (0, i * r.height))
        sheet = sheet.resize((sheet.width * 2, sheet.height * 2), Image.NEAREST)
        sheet.save(Path(sys.argv[1]) / "landing-track-preview.png")
        print("preview", Path(sys.argv[1]) / "landing-track-preview.png")


if __name__ == "__main__":
    main()
