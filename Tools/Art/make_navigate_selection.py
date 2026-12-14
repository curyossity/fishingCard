"""Navigate selection glow: the warm lamp light that shows which map node is chosen.

Original art drawn by this script (no source images, no generation services):
  selection-glow.png   128 x 128 soft radial glow, warm amber at the centre fading smoothly to nothing at the edge. It is drawn
                       with the additive Deepwater/UI Light shader, so it lights the teal water around the chosen stone like a
                       lantern instead of covering it. Smoothly filtered.

Output: Assets/UIThemes/TackleApparatus/Art/Navigate/Selection/. Deterministic.
Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_navigate_selection.py
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/UIThemes/TackleApparatus/Art/Navigate/Selection"

GLOW_SIZE = 128
GLOW = (255, 178, 82)


def fail(message):
    sys.exit("make_navigate_selection: " + message)


def glow():
    axis = (np.arange(GLOW_SIZE) + .5) / GLOW_SIZE * 2 - 1
    distance = np.sqrt(axis[None, :] ** 2 + axis[:, None] ** 2)
    # A smooth falloff that reaches exactly zero at the edge, so the sprite's square never shows.
    strength = np.clip(1 - distance, 0, 1) ** 1.8
    pixels = np.zeros((GLOW_SIZE, GLOW_SIZE, 4), np.uint8)
    pixels[..., 0], pixels[..., 1], pixels[..., 2] = GLOW
    pixels[..., 3] = np.round(strength * 255).astype(np.uint8)
    if pixels[0, :, 3].any() or pixels[:, 0, 3].any():
        fail("the glow does not fade out before the sprite's edge")
    return Image.fromarray(pixels, "RGBA")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    glow().save(OUT / "selection-glow.png")
    print("make_navigate_selection: wrote selection-glow.png")


if __name__ == "__main__":
    main()
