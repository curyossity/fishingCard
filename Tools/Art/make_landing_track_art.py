"""Draws the Landing timing-track art as true pixel art on a native grid, scaled 2x with nearest neighbour.

Outputs (transparent PNG) into Assets/UIThemes/TackleApparatus/Art/Landing/Indicators:
  track-window.png    - the timing bar: an underwater window set into teal-painted iron like the machine housing, with
                        brass trim at its outer edge and around the opening, worn chips exposing rusty brass, and rivets
                        along the bottom rail. Inside: deep water darkening with depth, a rippled surface, a sandy floor,
                        a few weed fronds and bubbles. It covers the painted trough of the machine art; its opening matches
                        the Track Interior exactly, so the zone, fish and strike water sit inside it.
  critical-burst.png  - the critical-hit marker: an eight-ray gold starburst with a white-hot core, shown where the fish
                        struck when it reached the zone's hidden critical core.
  preview.png         - (optional, scratch) the window, a sunbeam zone and the fish over a real capture, for review only.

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
OUTLINE = (20, 12, 8)
BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.0

# Window geometry in native pixels (one native pixel = two 1080p reference pixels).
# The window covers reference (636, 600)-(1630, 720); its opening is the Track Interior (652, 614, 965 x 84).
W, H = 497, 60
OX0, OX1, OY0, OY1 = 8, 491, 7, 49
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


def window():
    """The underwater window: painted iron frame with brass trim, rivets and wear around a recessed pane of deep water."""
    px = np.zeros((H, W, 4), np.uint8)
    grain = np.random.default_rng(7).random((H, W))
    wear = _clusters(11, H, W)

    def put(x, y, rgb):
        if 0 <= x < W and 0 <= y < H:
            px[y, x, :3] = rgb
            px[y, x, 3] = 255

    chamfer = 3
    for y in range(H):
        for x in range(W):
            cx, cy = min(x, W - 1 - x), min(y, H - 1 - y)
            if cx + cy < chamfer or (OX0 <= x < OX1 and OY0 <= y < OY1):
                continue
            if cx == 0 or cy == 0 or cx + cy == chamfer or (OX0 - 1 <= x <= OX1 and OY0 - 1 <= y <= OY1):
                put(x, y, OUTLINE)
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
                put(x, y, c)
                continue
            shade = 4 if y == 3 and x > 3 else 2 if y >= H - 5 else 3
            if grain[y, x] < .12: shade -= 1
            elif grain[y, x] > .94: shade += 1
            c = PAINT[max(0, min(5, shade))]
            near_edge = min(cx, cy, abs(y - OY0), abs(y - OY1)) <= 4
            if wear[y, x] > (.6 if near_edge else .64):
                c = RUST[2] if wear[y, x] > .66 else RUST[1]
            put(x, y, c)
    for rx in (14, 128, 248, 368, W - 15):
        ry = OY1 + 6
        for dx, dy, c in ((0, 0, BRASS[3]), (-1, 0, BRASS[5]), (0, -1, BRASS[5]), (-1, -1, BRASS[4]), (1, 0, BRASS[1]),
                          (0, 1, BRASS[1]), (1, 1, OUTLINE), (-1, 1, BRASS[2]), (1, -1, BRASS[2])):
            put(rx + dx, ry + dy, c)

    # Water: lighter near the surface, ordered-dithered between ramp steps so depth reads without hard bands.
    depth = OY1 - OY0
    for y in range(OY0, OY1):
        for x in range(OX0, OX1):
            v = (1 - (y - OY0) / depth) * 3.6 + .2
            i = int(v)
            i = min(len(WATER) - 1, i + (1 if v - i > BAYER[y % 4, x % 4] else 0))
            put(x, y, WATER[i])
    for x in range(OX0, OX1):  # rippled surface with occasional glints
        y = OY0 + 2 + (1 if math.sin(x * .19) + .5 * math.sin(x * .07 + 1) > .6 else 0)
        put(x, y, (58, 132, 126)); put(x, OY0, (16, 40, 42))
        if (x * 7) % 23 == 0:
            put(x, y - 1, (110, 178, 164))
    for x in range(OX0, OX1):  # sandy floor
        h = 2 + (1 if math.sin(x * .11) > .3 else 0)
        for y in range(OY1 - h, OY1):
            put(x, y, (52, 46, 30) if y > OY1 - h else (74, 64, 40))
    for sx in (30, 75, 200, 330, 430, 470):  # weed fronds
        for k in range(10 + sx % 7):
            put(sx + int(1.5 * math.sin(k * .6 + sx)), OY1 - 3 - k, (24, 70, 50) if k % 3 else (34, 92, 62))
    for bx, by in ((60, 30), (62, 24), (150, 36), (260, 20), (262, 14), (380, 33), (452, 26)):  # bubbles
        put(bx, by, (96, 160, 150))

    # Recess: shadow under the top lip and down the left side, a faint light catch along the floor.
    for x in range(OX0, OX1):
        px[OY0, x, :3] = (px[OY0, x, :3] * .35).astype(np.uint8)
        px[OY0 + 1, x, :3] = (px[OY0 + 1, x, :3] * .65).astype(np.uint8)
        px[OY1 - 1, x, :3] = np.minimum(255, px[OY1 - 1, x, :3].astype(int) + 18).astype(np.uint8)
    for y in range(OY0, OY1):
        px[y, OX0, :3] = (px[y, OX0, :3] * .45).astype(np.uint8)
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
    burst_img = save(burst(), OUT / "critical-burst.png")
    print("wrote", OUT / "track-window.png", window_img.size, OUT / "critical-burst.png", burst_img.size)
    if len(sys.argv) > 1:
        # Compose at 1080p reference scale over the committed 4K Track capture (downscaled by two).
        base = Image.open(ROOT / "Docs/Validation/PrecisionTrack/Track.png").convert("RGBA").resize((1920, 1080), Image.NEAREST)
        base.alpha_composite(window_img, WINDOW_REF[:2])
        base.alpha_composite(zone_preview(232, 84), (652 + 500, 614))
        fish = Image.open(FISH).convert("RGBA")
        fish = fish.resize((fish.width * 2, fish.height * 2), Image.NEAREST)
        base.alpha_composite(fish, (652 + 600, 614 + (84 - fish.height) // 2))
        crop = base.crop((600, 570, 1680, 760))
        crop = crop.resize((crop.width * 2, crop.height * 2), Image.NEAREST)
        crop.save(Path(sys.argv[1]) / "landing-track-preview.png")
        print("preview", Path(sys.argv[1]) / "landing-track-preview.png")


if __name__ == "__main__":
    main()
