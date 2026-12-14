"""Navigate selection marker: the brass reticle and warm lamp glow that show which map node is chosen.

Original art drawn by this script (no source images, no generation services):
  selection-brackets.png   48 x 48 pixel art, nine-sliced (16 px border): four brass corner brackets, each arm 14 px long and
                           4 px thick (a 1 px dark outline, a lit top/left edge, a brass body and a shaded bottom/right edge) with
                           a rivet at the corner. The outline keeps the brackets readable over the bright water, the kelp and the
                           dark rock alike. Point-filtered and drawn at two content units per pixel.
  selection-glow.png       128 x 128 soft radial glow, warm amber at the centre fading smoothly to nothing at the edge. It is
                           drawn with the additive Deepwater/UI Light shader, so it lights the teal water around the chosen
                           stone like a lantern instead of covering it. Smoothly filtered.

Outputs: Assets/UIThemes/TackleApparatus/Art/Navigate/Selection/. Deterministic.
Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_navigate_selection.py
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/UIThemes/TackleApparatus/Art/Navigate/Selection"

BRACKET_SIZE, ARM, THICK = 48, 14, 4
OUTLINE = (28, 20, 14, 255)
LIGHT = (255, 226, 140, 255)
BRASS = (226, 168, 72, 255)
SHADE = (150, 98, 38, 255)
RIVET = (255, 244, 200, 255)

GLOW_SIZE = 128
GLOW = (255, 178, 82)


def fail(message):
    sys.exit("make_navigate_selection: " + message)


def corner(pixels, flip_x, flip_y):
    """Draws the top-left bracket into a 48 x 48 canvas, mirrored into the wanted corner."""
    size = BRACKET_SIZE

    def put(x, y, colour):
        px = size - 1 - x if flip_x else x
        py = size - 1 - y if flip_y else y
        pixels[py, px] = colour

    # Each arm is THICK px thick inside a 1 px outline; the horizontal and vertical arms share the corner square.
    for x in range(0, ARM + 2):
        for y in range(0, THICK + 2):
            put(x, y, OUTLINE)
    for y in range(0, ARM + 2):
        for x in range(0, THICK + 2):
            put(x, y, OUTLINE)
    for x in range(1, ARM + 1):
        for y in range(1, THICK + 1):
            put(x, y, BRASS)
    for y in range(1, ARM + 1):
        for x in range(1, THICK + 1):
            put(x, y, BRASS)
    # Light falls from the top-left of the screen whichever corner this is: lit along the top and left faces, shaded along the
    # bottom and right ones.
    top, bottom = (1, THICK) if not flip_y else (THICK, 1)
    left, right = (1, THICK) if not flip_x else (THICK, 1)
    # Shade first, so a lit face wins where it meets a shaded one at the arms' ends.
    for x in range(1, ARM + 1):
        put(x, bottom, SHADE)
    for y in range(1, ARM + 1):
        put(right, y, SHADE)
    for x in range(1, ARM + 1):
        put(x, top, LIGHT)
    for y in range(1, ARM + 1):
        put(left, y, LIGHT)
    # The rivet sits in the corner square.
    for x in (2, 3):
        for y in (2, 3):
            put(x, y, RIVET if (x, y) == (2, 2) else BRASS)


def brackets():
    pixels = np.zeros((BRACKET_SIZE, BRACKET_SIZE, 4), np.uint8)
    for flip_x in (False, True):
        for flip_y in (False, True):
            corner(pixels, flip_x, flip_y)
    # The centre stays empty so the slicing never stretches a bracket across the stone.
    if pixels[16:32, 16:32, 3].any():
        fail("the brackets reach into the sliced centre")
    return Image.fromarray(pixels, "RGBA")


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
    brackets().save(OUT / "selection-brackets.png")
    glow().save(OUT / "selection-glow.png")
    print("make_navigate_selection: wrote selection-brackets.png and selection-glow.png")


if __name__ == "__main__":
    main()
