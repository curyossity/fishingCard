"""Navigate node name scroll: the parchment that unrolls beside a hovered node to show its name.

Source (supplied by the project owner, Docs/UIThemes/TackleApparatusConcept/NavigateNodes/Sources/Parchment Hover Animation):
  Parchment Unroll - Sprite Sheet.png   1280 x 336, transparent: 12 frames in a 4 x 3 grid of 320 x 112 cells, read left to
                                        right, top to bottom, from a rolled scroll to a fully open, blank strip
  Parchment Unroll - Hover Preview.gif  the owner's demonstration over the map (reference only): the strip unrolls to the right
                                        of the icon in about 0.22 s, the name appears once it is fully open, and on leaving the
                                        name goes and the strip rolls back up about twice as fast (the game keeps the timing but
                                        writes the name earlier, letter by letter as the parchment opens under it)

Outputs (Assets/UIThemes/TackleApparatus/Art/Navigate/NameScroll/):
  name-scroll-00.png .. name-scroll-11.png   the frames, each its whole 320 x 112 cell so the roll keeps its authored position;
                                        near-opaque alpha (250-254) made opaque, near-transparent specks (1-2) cleared
  name-scroll.json                      the cell size; the open strip's rectangle in the last frame (cell pixels, top-left
                                        origin), where DescentMapSetup lays the name; and each frame's reveal edge: how far right
                                        (cell pixels) the flat, unrolled parchment reaches before the roll (0 while still rolled),
                                        so the game shows each letter as soon as the parchment under it is open

Checks before writing: the sheet's size; every frame lies inside its own cell; the strip only grows; the last frame is the open
strip; the reveal edges only move right and reach the open strip's end. Deterministic. Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_navigate_name_scroll.py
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
# The reveal edge is found on the strip's middle rows: the flat parchment there is one even tone, and the roll (or the strip's
# torn end) begins at the first column after FLAT_START that departs from it by more than FLAT_TOLERANCE. A frame whose flat run is
# shorter than MIN_FLAT columns is still rolled up.
MIDDLE_ROWS = slice(45, 65)
FLAT_START, FLAT_TOLERANCE, MIN_FLAT = 30, 10, 5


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
    widths, edges, last = [], [], None
    luminance = pixels[..., :3].astype(float) @ [0.299, 0.587, 0.114]
    for index in range(COLUMNS * ROWS):
        row, column = divmod(index, COLUMNS)
        cell = pixels[row * CELL[1]:(row + 1) * CELL[1], column * CELL[0]:(column + 1) * CELL[0]]
        a = cell[..., 3]
        if not a.any() or a[0].any() or a[-1].any() or a[:, 0].any() or a[:, -1].any():
            fail(f"frame {index} is empty or touches its cell's edge")
        ys, xs = np.nonzero(a)
        widths.append(int(xs.max() - xs.min() + 1)); last = (int(xs.min()), int(ys.min()), int(xs.max() + 1), int(ys.max() + 1))
        tone = np.where(a[MIDDLE_ROWS].min(axis=0) > 200, luminance[row * CELL[1]:(row + 1) * CELL[1], column * CELL[0]:(column + 1) * CELL[0]][MIDDLE_ROWS].mean(axis=0), -1)
        edges.append(tone)
        Image.fromarray(cell, "RGBA").save(OUT / f"name-scroll-{index:02d}.png", optimize=True)
    if any(b < a for a, b in zip(widths, widths[1:])):
        fail(f"the strip does not only grow: {widths}")
    open_strip = [last[0], last[1], last[2] - last[0], last[3] - last[1]]
    flat = float(np.median(edges[-1][FLAT_START:FLAT_START + 20]))
    reveal = []
    for tone in edges:
        off = np.nonzero(np.abs(tone[FLAT_START:] - flat) > FLAT_TOLERANCE)[0]
        edge = FLAT_START + (int(off[0]) if len(off) else len(tone) - FLAT_START)
        reveal.append(edge if edge - FLAT_START >= MIN_FLAT else 0)
    if any(b < a for a, b in zip(reveal, reveal[1:])) or reveal[-1] < last[2] - 12:
        fail(f"the reveal edges do not open steadily to the strip's end: {reveal}")
    out = {"frames": COLUMNS * ROWS, "cell": list(CELL), "open": open_strip, "reveal": reveal}
    (OUT / "name-scroll.json").write_text(json.dumps(out, indent=1) + "\n", encoding="utf-8")
    print(f"wrote {COLUMNS * ROWS} frames; widths {widths}; reveal edges {reveal}; open strip {open_strip}")


if __name__ == "__main__":
    main()
