"""Navigate (Branching Descent) encounter icons: the supplied "Reef Rune" node icons, prepared for the map.

Sources (supplied by the project owner, Docs/UIThemes/TackleApparatusConcept/NavigateNodes/Sources):
  Schooling - Reef Rune.png, Armored - Reef Rune.png   512 x 512 transparent icons: a carved reef stone with a glowing glyph
  Schooling and Armored - Node Comparison.png          the owner's study sheet (reference only)

Outputs (Assets/UIThemes/TackleApparatus/Art/Navigate/Nodes/):
  node-<tag>.png   192 x 192, about twice the icon's on-screen size so it stays crisp without mipmaps

Processing: the icons' bodies are painted at alpha 251-254, so alpha at or above OPAQUE_ALPHA becomes fully opaque, and stray
near-transparent specks (alpha at or below SPECK_ALPHA) become fully transparent; colour is premultiplied for the downscale
(so no dark fringe bleeds in from transparent pixels) and the result is written straight-alpha.
Deterministic. Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_navigate_node_icons.py
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SOURCES = ROOT / "Docs/UIThemes/TackleApparatusConcept/NavigateNodes/Sources"
OUT = ROOT / "Assets/UIThemes/TackleApparatus/Art/Navigate/Nodes"
ICONS = {"schooling": "Schooling - Reef Rune.png", "armored": "Armored - Reef Rune.png"}
SOURCE_SIZE, SIZE = (512, 512), 192
OPAQUE_ALPHA, SPECK_ALPHA = 250, 2


def fail(message):
    sys.exit("make_navigate_node_icons: " + message)


def prepare(path):
    """The icon with clean alpha, downscaled in premultiplied colour."""
    image = Image.open(path)
    if image.size != SOURCE_SIZE or image.mode != "RGBA":
        fail(f"{path.name} is {image.size} {image.mode}, expected {SOURCE_SIZE} RGBA")
    pixels = np.asarray(image).astype(np.float64)
    alpha = pixels[..., 3]
    alpha = np.where(alpha >= OPAQUE_ALPHA, 255, np.where(alpha <= SPECK_ALPHA, 0, alpha))
    if not (alpha == 0).any() or not (alpha == 255).any():
        fail(f"{path.name} has no transparent surround or no opaque body")
    premultiplied = np.dstack([pixels[..., :3] * (alpha[..., None] / 255), alpha])
    channels = [Image.fromarray(premultiplied[..., i].astype(np.float32), "F").resize((SIZE, SIZE), Image.LANCZOS) for i in range(4)]
    rgb = np.stack([np.asarray(c) for c in channels[:3]], -1); a = np.clip(np.asarray(channels[3]), 0, 255)
    straight = np.where(a[..., None] > 0, rgb * 255 / np.maximum(a[..., None], 1e-6), 0)
    out = np.dstack([np.clip(straight, 0, 255), a]).round().astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for tag, name in ICONS.items():
        prepare(SOURCES / name).save(OUT / f"node-{tag}.png", optimize=True)
        print(f"wrote node-{tag}.png from {name}")


if __name__ == "__main__":
    main()
