"""Draws the Landing timing-track indicators as true pixel art on a native grid, scaled 2x with nearest neighbour.

Outputs (transparent PNG) into Assets/UIThemes/TackleApparatus/Art/Landing/Indicators:
  strike-needle.png   - the moving needle: a one-pixel ivory line in a dark outline with brass pointer caps top and bottom.
                        Scoring uses its center line; its narrow body replaces the old fish marker.
  critical-burst.png  - the critical-hit marker: an eight-ray gold starburst with a white-hot core, shown where the needle
                        struck when it landed in the zone's hidden critical core.
  preview.png         - (scratch) the needle, burst and a stepped zone over the real track crop, for review only.

The zone itself is drawn in Unity by LandingZoneGraphic (stepped bands, brass end brackets) so it stays pixel-crisp at every
assisted width; ZONE_BANDS below mirrors its default palette for the preview.
Palette ramps match Tools/Art/make_combat_cards.py (sampled from the painted Tackle Apparatus assets). Light from the top left.

Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_landing_track_art.py [preview_dir]
"""
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/UIThemes/TackleApparatus/Art/Landing/Indicators"
SCALE = 2


def hexes(*values):
    return [tuple(int(v[i:i + 2], 16) for i in (1, 3, 5)) for v in values]


BRASS = hexes("#3A2A16", "#5D4627", "#9C6A2D", "#C9A358", "#DDB969", "#F1D98C")
IVORY = hexes("#B9A77E", "#E4D3A8", "#F6ECCB", "#FFF9E6")
FIRE = hexes("#7A2E10", "#B4501A", "#E08A2A", "#F5BE45", "#FFE07A", "#FFF6C8", "#FFFFFF")
OUTLINE = (20, 12, 8)


def save(rgba, path):
    img = Image.fromarray(rgba, "RGBA")
    img = img.resize((img.width * SCALE, img.height * SCALE), Image.NEAREST)
    img.save(path)
    return img


def needle():
    """7 x 42 native: brass pointer caps (pointing at the water line) joined by an outlined ivory core."""
    w, h = 7, 42
    px = np.zeros((h, w, 4), np.uint8)

    def put(x, y, rgb):
        px[y, x, :3] = rgb
        px[y, x, 3] = 255

    # Core line with a dark outline either side; a slightly warmer lower half reads as depth in the water.
    for y in range(4, h - 4):
        put(2, y, OUTLINE); put(4, y, OUTLINE)
        put(3, y, IVORY[3] if y < h // 2 else IVORY[2])
    for top in (True, False):
        rows = range(0, 5)
        for i in rows:
            y = i if top else h - 1 - i
            if i == 0:
                for x in range(0, 7): put(x, y, OUTLINE)
            elif i == 1:
                put(0, y, OUTLINE); put(6, y, OUTLINE)
                for x in range(1, 6): put(x, y, BRASS[5] if (top and x <= 2) else BRASS[4])
            elif i == 2:
                put(1, y, OUTLINE); put(5, y, OUTLINE)
                for x in range(2, 5): put(x, y, BRASS[4] if x == 2 else BRASS[3])
            elif i == 3:
                put(2, y, OUTLINE); put(4, y, OUTLINE); put(3, y, BRASS[3] if top else BRASS[2])
            else:
                put(2, y, OUTLINE); put(4, y, OUTLINE); put(3, y, IVORY[3])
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


# Stepped zone palette (edge -> center), mirrored by LandingZoneGraphic's serialized defaults.
ZONE_BANDS = 9
ZONE_EDGE, ZONE_CENTER = (74, 168, 160, 46), (255, 226, 150, 150)


def zone_preview(width, height):
    """Renders the stepped zone as LandingZoneGraphic draws it (bands, rims, brass brackets) for the review composite."""
    img = np.zeros((height, width, 4), np.uint8)
    half = width / 2
    for x in range(width):
        d = abs(x + .5 - half) / half
        band = min(ZONE_BANDS - 1, int((1 - d) * ZONE_BANDS))
        t = band / (ZONE_BANDS - 1)
        col = [round(ZONE_EDGE[i] + (ZONE_CENTER[i] - ZONE_EDGE[i]) * t) for i in range(4)]
        img[:, x] = col
        rim = [min(255, round(v * 1.15)) for v in col[:3]] + [min(255, col[3] + 70)]
        img[0:4, x] = rim; img[height - 4:height, x] = rim
    for side in (0, width - 8):
        img[:, side:side + 8] = (*OUTLINE, 255)
        img[2:height - 2, side + 2:side + 6] = (*BRASS[3], 255)
        img[2:height - 2, side + 2:side + 3] = (*BRASS[5], 255)
    return Image.fromarray(img, "RGBA")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    needle_img = save(needle(), OUT / "strike-needle.png")
    burst_img = save(burst(), OUT / "critical-burst.png")
    print("wrote", OUT / "strike-needle.png", needle_img.size, OUT / "critical-burst.png", burst_img.size)
    if len(sys.argv) > 1:
        preview_dir = Path(sys.argv[1])
        track = Image.open(ROOT / "Docs/Validation/DamageFeedback/Strike-1.png").convert("RGBA").crop((1220, 1180, 3320, 1460))
        # The capture is 4K (2x the 1080p reference), so every reference pixel is two capture pixels.
        track = track.copy()
        # Hide the old zone/fish by sampling clean water from the left of the track over them.
        clean = track.crop((300, 40, 640, 210)).resize((460, 170))
        track.paste(clean, (870, 40))
        zone_w, zone_h = 2 * 232, 2 * 84 - 8
        zone = zone_preview(zone_w // 2, zone_h // 2).resize((zone_w, zone_h), Image.NEAREST)
        track.alpha_composite(zone, (880, 44))
        n = needle_img.resize((needle_img.width * 2, needle_img.height * 2), Image.NEAREST)
        track.alpha_composite(n, (880 + zone_w // 2 + 40, 44 + (zone_h - n.height) // 2))
        b = burst_img.resize((burst_img.width * 3, burst_img.height * 3), Image.NEAREST)
        track.alpha_composite(b, (1600, 140 - b.height // 2))
        big = Image.new("RGBA", (track.width, track.height + 260), (20, 24, 26, 255))
        big.alpha_composite(track, (0, 0))
        big.alpha_composite(needle_img.resize((needle_img.width * 6, needle_img.height * 6), Image.NEAREST), (80, track.height + 10))
        big.alpha_composite(burst_img.resize((burst_img.width * 5, burst_img.height * 5), Image.NEAREST), (260, track.height + 15))
        big.save(preview_dir / "landing-track-preview.png")
        print("preview", preview_dir / "landing-track-preview.png")


if __name__ == "__main__":
    main()
