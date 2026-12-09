"""Prepares the supplied Landing combat card frames: the player's Strike panel (the card that rams) and the creature card.

Inputs:  Docs/UIThemes/TackleApparatusConcept/CombatCards/RamCards/strike-panel-source.png
         Docs/UIThemes/TackleApparatusConcept/CombatCards/RamCards/creature-card-source.png
Outputs: Assets/UIThemes/TackleApparatus/Art/Landing/Combat/strike-panel.png and creature-card.png (replaced in place, so their
         Unity GUIDs survive), and Tools/Art/ram-cards-layout.json: each card's display size, its convex silhouette (normalized,
         y down) and its live regions in display pixels, which LandingCombatCardsSetup uses.

Each frame is cropped to its visible bounds, its nearly opaque body (the sources store it at alpha 250-254) is made fully opaque,
and it is resampled premultiplied to twice its display size so the impact camera's zoom stays sharp.
Run with the local venv: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_ram_cards.py
"""
import json
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SOURCES = ROOT / "Docs/UIThemes/TackleApparatusConcept/CombatCards/RamCards"
OUT = ROOT / "Assets/UIThemes/TackleApparatus/Art/Landing/Combat"
LAYOUT = ROOT / "Tools/Art/ram-cards-layout.json"
CUTOFF, OPAQUE = 30, 245
TEXTURE_SCALE = 2

# Display size in stage pixels and live regions in source pixels (x0, y0, x1, y1), measured on the supplied art.
CARDS = {
    "strike-panel": {"source": "strike-panel-source.png", "display": (448, 201),
                     "regions": {"display": (149, 128, 1622, 716)}},
    "creature-card": {"source": "creature-card-source.png", "display": (436, 219),
                      "regions": {"tag": (1160, 102, 1520, 168), "window": (244, 127, 1534, 604),
                                  "trough": (305, 658, 1470, 718)}},
}


def hull(points):
    """Andrew's monotone chain: the convex hull, counter-clockwise in image space."""
    points = sorted(set(points))
    def cross(o, a, b): return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
    lower, upper = [], []
    for p in points:
        while len(lower) >= 2 and cross(lower[-2], lower[-1], p) <= 0: lower.pop()
        lower.append(p)
    for p in reversed(points):
        while len(upper) >= 2 and cross(upper[-2], upper[-1], p) <= 0: upper.pop()
        upper.append(p)
    return lower[:-1] + upper[:-1]


def simplify(polygon, tolerance):
    """Drops hull corners that sit within tolerance of the line through their neighbours (the hull stays convex)."""
    changed = True
    while changed and len(polygon) > 8:
        changed = False
        best, index = None, None
        for i in range(len(polygon)):
            a, p, b = polygon[i - 1], polygon[i], polygon[(i + 1) % len(polygon)]
            length = np.hypot(b[0] - a[0], b[1] - a[1])
            distance = abs((b[0] - a[0]) * (a[1] - p[1]) - (a[0] - p[0]) * (b[1] - a[1])) / max(length, 1e-9)
            if distance < tolerance and (best is None or distance < best): best, index = distance, i
        if index is not None: polygon.pop(index); changed = True
    return polygon


def prepare(name, card):
    image = Image.open(SOURCES / card["source"]).convert("RGBA")
    rgba = np.array(image).astype(np.int32)
    alpha = rgba[..., 3]
    alpha[alpha <= CUTOFF] = 0
    alpha[alpha >= OPAQUE] = 255
    ys, xs = np.nonzero(alpha)
    x0, y0, x1, y1 = xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
    crop = rgba[y0:y1, x0:x1]
    premultiplied = crop.copy()
    premultiplied[..., :3] = crop[..., :3] * crop[..., 3:4] // 255
    w, h = card["display"]
    size = (w * TEXTURE_SCALE, h * TEXTURE_SCALE)
    small = np.array(Image.fromarray(premultiplied.astype(np.uint8), "RGBA").resize(size, Image.LANCZOS)).astype(np.int32)
    a = small[..., 3:4]
    small[..., :3] = np.where(a > 0, np.minimum(255, small[..., :3] * 255 // np.maximum(a, 1)), 0)
    small[small[..., 3] < 8] = 0
    small[small[..., 3] >= 250, 3] = 255
    Image.fromarray(small.astype(np.uint8), "RGBA").save(OUT / (name + ".png"))

    # Silhouette: convex hull of the visible pixels (with a one-pixel margin), normalized to the cropped frame.
    mask = crop[..., 3] > 0
    edge = []
    for row in range(mask.shape[0]):
        cols = np.nonzero(mask[row])[0]
        if len(cols): edge += [(cols[0] - 1, row - 1), (cols[-1] + 2, row - 1), (cols[0] - 1, row + 2), (cols[-1] + 2, row + 2)]
    polygon = simplify(hull(edge), tolerance=2.5)
    cw, ch = x1 - x0, y1 - y0
    silhouette = [[round(min(max(px / cw, 0), 1), 5), round(min(max(py / ch, 0), 1), 5)] for px, py in polygon]
    sx, sy = w / cw, h / ch
    regions = {key: [round((r[0] - x0) * sx, 1), round((r[1] - y0) * sy, 1), round((r[2] - x0) * sx, 1), round((r[3] - y0) * sy, 1)]
               for key, r in card["regions"].items()}
    return {"display": [w, h], "texture": list(size), "crop": [int(x0), int(y0), int(x1), int(y1)], "silhouette": silhouette, "regions": regions}


def main():
    layout = {name: prepare(name, card) for name, card in CARDS.items()}
    LAYOUT.write_text(json.dumps(layout, indent=2))
    print(json.dumps(layout))


if __name__ == "__main__":
    main()
