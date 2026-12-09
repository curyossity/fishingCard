"""Draws the Landing combat cards' pixel-art details on a native grid, then scales them up with nearest neighbour.

The two card frames themselves are supplied painted art prepared by Tools/Art/make_ram_cards.py.
Outputs (transparent PNG):
  hook-icon.png       - brass hook glyph for the Strike panel, at 3x.
  bar-fill.png        - Resistance fill segment (9-slice), red with a highlight row, at 2x.
  layout.json         - sizes, for the record.

The brass ramp is sampled from the existing painted assets (portrait-frame.png, score-readout.png).
Light comes from the top left. Run with the local venv: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_combat_cards.py <out_dir>
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image

SCALE = 2
RNG = np.random.default_rng(1127)

def hexes(*values):
    return [tuple(int(v[i:i + 2], 16) for i in (1, 3, 5)) for v in values]

# Ramps run dark -> light.
BRASS = hexes("#3A2A16", "#5D4627", "#9C6A2D", "#C9A358", "#DDB969", "#F1D98C")
OUTLINE = (20, 12, 8)


class Canvas:
    def __init__(self, width, height):
        self.w, self.h = width, height
        self.rgba = np.zeros((height, width, 4), np.uint8)
        self.regions = {}

    def put(self, mask, ramp, level, jitter=0.0, alpha=255):
        """Fills a mask with one ramp, offset per pixel by level (0..len-1 float) plus clustered noise."""
        if not mask.any():
            return
        noise = cluster_noise(self.w, self.h) * jitter
        lv = np.clip(np.rint((level if np.ndim(level) else np.full((self.h, self.w), level)) + noise), 0, len(ramp) - 1).astype(int)
        colors = np.array(ramp, np.uint8)[lv]
        self.rgba[mask, :3] = colors[mask]
        self.rgba[mask, 3] = alpha

    def color(self, mask, rgb, alpha=255):
        self.rgba[mask, :3] = rgb
        self.rgba[mask, 3] = alpha

    def save(self, path, scale=SCALE):
        img = Image.fromarray(self.rgba, "RGBA")
        img.resize((self.w * scale, self.h * scale), Image.NEAREST).save(path)


def cluster_noise(w, h):
    """Blocky value noise: 2x2 clusters read as hand-placed pixels rather than per-pixel static."""
    base = RNG.normal(0, 1, ((h + 1) // 2, (w + 1) // 2))
    return np.kron(base, np.ones((2, 2)))[:h, :w] * 0.45 + RNG.normal(0, 1, (h, w)) * 0.2


def rect(w, h, x0, y0, x1, y1):
    yy, xx = np.mgrid[0:h, 0:w]
    return (xx >= x0) & (xx < x1) & (yy >= y0) & (yy < y1)


def edges(mask):
    """Top-left lit edge, bottom-right shaded edge and the outer outline ring of a mask."""
    up = np.zeros_like(mask); up[1:] = mask[:-1]
    down = np.zeros_like(mask); down[:-1] = mask[1:]
    left = np.zeros_like(mask); left[:, 1:] = mask[:, :-1]
    right = np.zeros_like(mask); right[:, :-1] = mask[:, 1:]
    top_lit = mask & (~up | ~left)
    bottom_dark = mask & (~down | ~right)
    grown = mask | up | down | left | right
    return top_lit & ~bottom_dark, bottom_dark, grown & ~mask


def hook_icon(out):
    W, H = 16, 26
    c = Canvas(W, H)
    pts = set()
    yy, xx = np.mgrid[0:H, 0:W]
    eye = (np.hypot(xx - 10, yy - 3.2) < 2.8) & (np.hypot(xx - 10, yy - 3.2) > 1.2)
    shank = rect(W, H, 9, 6, 11, 18)
    bend = (np.hypot(xx - 6, yy - 18) < 5.0) & (np.hypot(xx - 6, yy - 18) > 2.8) & (yy >= 18)
    point = rect(W, H, 1, 13, 3, 19)
    barb = (xx - 1 == (yy - 13) // 1) & (yy >= 13) & (yy <= 15) & (xx <= 4)
    mask = eye | shank | bend | point | barb
    c.color(edges(mask)[2], OUTLINE)
    c.put(mask, BRASS, 3, 0.2)
    lit, dark, _ = edges(mask)
    c.put(lit, BRASS, 5, 0); c.put(dark, BRASS, 1, 0)
    c.save(out / "hook-icon.png", 3)
    return {"size": [W, H], "scale": 3}


def bar_fill(out):
    W, H = 6, 10
    c = Canvas(W, H)
    red = hexes("#4A140A", "#7C2414", "#A8371F", "#C8482C", "#E06A4A", "#F29A7E")
    for y in range(H):
        level = [5, 4, 3, 3, 3, 2, 2, 2, 1, 0][y]
        c.put(rect(W, H, 0, y, W, y + 1), red, level, 0)
    c.save(out / "bar-fill.png")
    return {"size": [W, H], "slice": [1, 1, 1, 1]}


def main():
    out = Path(sys.argv[1] if len(sys.argv) > 1 else "Temp/CombatCards")
    out.mkdir(parents=True, exist_ok=True)
    layout = {"scale": SCALE, "hook-icon": hook_icon(out), "bar-fill": bar_fill(out)}
    (out / "layout.json").write_text(json.dumps(layout, indent=2))
    print(json.dumps(layout))


if __name__ == "__main__":
    main()
