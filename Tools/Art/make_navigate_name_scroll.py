"""Navigate node name scroll: the parchment that unrolls beside a hovered node to show its name.

Source (supplied by the project owner, Docs/UIThemes/TackleApparatusConcept/NavigateNodes/Sources/Parchment Hover Animation):
  Parchment Unroll - Sprite Sheet.png   1280 x 336, transparent: 12 frames in a 4 x 3 grid of 320 x 112 cells, read left to
                                        right, top to bottom, from a rolled scroll to a fully open, blank strip
  Parchment Unroll - Hover Preview.gif  the owner's demonstration over the map (reference only): the strip unrolls to the right
                                        of the icon in about 0.22 s, the name appears once it is fully open, and on leaving the
                                        name goes and the strip rolls back up about twice as fast

Outputs (Assets/UIThemes/TackleApparatus/Art/Navigate/NameScroll/):
  name-scroll-00.png .. name-scroll-11.png   the frames, each its whole 320 x 112 cell so the roll keeps its authored position;
                                        near-opaque alpha (250-254) made opaque, near-transparent specks (1-2) cleared
  name-scroll.json                      the cell size, and the open strip's rectangle in the last frame (cell pixels, top-left
                                        origin), where DescentMapSetup lays the name

Checks before writing: the sheet's size; every frame lies inside its own cell; the strip only grows; the last frame is the open
strip. Deterministic. Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_navigate_name_scroll.py
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Docs/UIThemes/TackleApparatusConcept/NavigateNodes/Sources/Parchment Hover Animation/Parchment Unroll - Sprite Sheet.png"
OUT = ROOT / "Assets/UIThemes/TackleApparatus/Art/Navigate/NameScroll"
COLUMNS, ROWS = 4, 3
CELL = (320, 112)


def fail(message):
    sys.exit("make_navigate_name_scroll: " + message)


def main():
    sheet = Image.open(SOURCE)
    if sheet.size != (COLUMNS * CELL[0], ROWS * CELL[1]) or sheet.mode != "RGBA":
        fail(f"the sheet is {sheet.size} {sheet.mode}, expected {COLUMNS * CELL[0]} x {ROWS * CELL[1]} RGBA")
    pixels = np.asarray(sheet).copy()
    alpha = pixels[..., 3]
    alpha[alpha >= 250] = 255
    alpha[alpha <= 2] = 0

    OUT.mkdir(parents=True, exist_ok=True)
    for old in OUT.glob("name-scroll-*.png"):
        old.unlink()
    widths, last = [], None
    for index in range(COLUMNS * ROWS):
        row, column = divmod(index, COLUMNS)
        cell = pixels[row * CELL[1]:(row + 1) * CELL[1], column * CELL[0]:(column + 1) * CELL[0]]
        a = cell[..., 3]
        if not a.any() or a[0].any() or a[-1].any() or a[:, 0].any() or a[:, -1].any():
            fail(f"frame {index} is empty or touches its cell's edge")
        ys, xs = np.nonzero(a)
        widths.append(int(xs.max() - xs.min() + 1)); last = (int(xs.min()), int(ys.min()), int(xs.max() + 1), int(ys.max() + 1))
        Image.fromarray(cell, "RGBA").save(OUT / f"name-scroll-{index:02d}.png", optimize=True)
    if any(b < a for a, b in zip(widths, widths[1:])):
        fail(f"the strip does not only grow: {widths}")
    open_strip = [last[0], last[1], last[2] - last[0], last[3] - last[1]]
    out = {"frames": COLUMNS * ROWS, "cell": list(CELL), "open": open_strip}
    (OUT / "name-scroll.json").write_text(json.dumps(out, indent=1) + "\n", encoding="utf-8")
    print(f"wrote {COLUMNS * ROWS} frames; widths {widths}; open strip {open_strip}")


if __name__ == "__main__":
    main()
