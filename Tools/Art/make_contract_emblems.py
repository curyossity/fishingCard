"""Black Market buyer emblems for the contracts added after the first pool, in the same worn ink-stamp style as the original
five (Tools/Art/make_black_market_art.py): a 32 x 32 native stamp, an outer and inner ring around a 24 x 24 one-bit icon, in
stamp ink with about one pixel in ten dropped out, saved at 2x with nearest neighbour.

Outputs (Assets/UIThemes/TackleApparatus/Art/BlackMarket/):
  emblem-reef.png      Reef Cuttings     a branching coral on a rock
  emblem-ghost.png     Ghost Catch       a fish drawn in broken outline, half there
  emblem-hunt.png      Hunter and Prey   a large open-mouthed fish closing on a small one
  emblem-ledger.png    Full Ledger       an open ledger with ruled lines
  emblem-prize.png     Prize Specimen    a rosette with a star
  emblem-rare.png      Rare Haul         a cut gem
  emblem-school.png    Tight School      three fish packed side by side

Original icons; no game artwork copied. The dropout pattern uses its own seeded stream per emblem, so the original five and
every other asset stay byte-identical. Deterministic.
Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_contract_emblems.py
"""
import math
import zlib
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
PRODUCTION = ROOT / "Assets/UIThemes/TackleApparatus/Art/BlackMarket"
INK_STAMP = (52, 40, 30)
SCALE = 2


def _reef(d):  # branching coral on a rock
    d.line((12, 20, 12, 8), fill=1, width=2)
    d.line((12, 14, 6, 9), fill=1, width=2); d.line((6, 9, 6, 4), fill=1, width=2)
    d.line((12, 12, 18, 7), fill=1, width=2); d.line((18, 7, 18, 3), fill=1, width=2)
    d.line((12, 8, 10, 3), fill=1, width=1); d.line((6, 7, 3, 5), fill=1); d.line((18, 6, 21, 4), fill=1)
    d.pieslice((4, 18, 20, 26), 180, 360, fill=1)


def _ghost(d):  # a fish in broken outline
    for a in range(0, 360, 30):
        x0 = 10 + 7 * math.cos(math.radians(a)); y0 = 12 + 5 * math.sin(math.radians(a))
        x1 = 10 + 7 * math.cos(math.radians(a + 16)); y1 = 12 + 5 * math.sin(math.radians(a + 16))
        d.line((x0, y0, x1, y1), fill=1)
    d.line((17, 12, 22, 7), fill=1); d.line((22, 17, 22, 14), fill=1); d.line((17, 12, 22, 17), fill=1)
    d.point((7, 11), fill=1)


def _hunt(d):  # a large open-mouthed fish closing on a small one
    d.polygon([(4, 12), (0, 7), (0, 17)], fill=1)                    # tail
    d.ellipse((3, 6, 16, 18), outline=1, width=2)
    d.polygon([(16, 12), (11, 8), (11, 16)], fill=0)                 # open jaws
    d.line((11, 8, 16, 7), fill=1); d.line((11, 16, 16, 17), fill=1)
    d.point((8, 10), fill=1)
    d.ellipse((18, 10, 23, 14), fill=1); d.polygon([(19, 12), (17, 10), (17, 14)], fill=1)


def _ledger(d):  # an open ledger with ruled lines
    d.polygon([(1, 5), (11, 7), (11, 21), (1, 19)], outline=1)
    d.polygon([(22, 5), (12, 7), (12, 21), (22, 19)], outline=1)
    for y in (10, 13, 16):
        d.line((3, y, 9, y + 1), fill=1); d.line((14, y + 1, 20, y), fill=1)


def _prize(d):  # a rosette with a star
    d.ellipse((4, 1, 19, 16), outline=1, width=2)
    pts = []
    for i in range(10):
        r = 5 if i % 2 == 0 else 2.2
        a = math.radians(-90 + i * 36)
        pts.append((11.5 + r * math.cos(a), 8.5 + r * math.sin(a)))
    d.polygon(pts, fill=1)
    d.polygon([(7, 15), (5, 23), (8, 21), (10, 16)], fill=1)
    d.polygon([(16, 15), (18, 23), (15, 21), (13, 16)], fill=1)


def _rare(d):  # a cut gem
    d.polygon([(4, 9), (8, 4), (15, 4), (19, 9), (11.5, 21)], outline=1, fill=0)
    d.line((4, 9, 19, 9), fill=1)
    d.line((8, 4, 10, 9), fill=1); d.line((15, 4, 13, 9), fill=1)
    d.line((10, 9, 11.5, 21), fill=1); d.line((13, 9, 11.5, 21), fill=1)
    d.line((4, 9, 11.5, 21), fill=1, width=2); d.line((19, 9, 11.5, 21), fill=1, width=2)


def _school(d):  # three fish packed side by side
    for y in (3, 10, 17):
        d.ellipse((7, y, 19, y + 4), fill=1)
        d.polygon([(8, y + 2), (3, y), (3, y + 4)], fill=1)
        d.point((16, y + 1), fill=0)


EMBLEMS = {"reef": _reef, "ghost": _ghost, "hunt": _hunt, "ledger": _ledger, "prize": _prize, "rare": _rare, "school": _school}


def emblem(name):
    """A worn ink stamp: a 32 x 32 ring around the 24 x 24 icon, with ink dropouts from the emblem's own seeded stream."""
    icon_img = Image.new("1", (24, 24), 0)
    EMBLEMS[name](ImageDraw.Draw(icon_img))
    px = np.zeros((32, 32, 4), np.uint8)
    yy, xx = np.mgrid[0:32, 0:32]
    d = np.hypot(xx - 15.5, yy - 15.5)
    ring = (d <= 15.5) & (d >= 14) | ((d <= 12.6) & (d >= 12))
    icon = np.zeros((32, 32), bool)
    icon[4:28, 4:28] = np.array(icon_img, bool)
    ink = ring | icon
    dropout = np.random.default_rng(zlib.crc32(name.encode())).random((32, 32)) < .1
    px[ink & ~dropout] = (*INK_STAMP, 235)
    px[ink & dropout] = (*INK_STAMP, 90)
    return px


def main():
    PRODUCTION.mkdir(parents=True, exist_ok=True)
    for name in EMBLEMS:
        img = Image.fromarray(emblem(name), "RGBA")
        img.resize((img.width * SCALE, img.height * SCALE), Image.NEAREST).save(PRODUCTION / f"emblem-{name}.png")
        print(f"wrote emblem-{name}.png")


if __name__ == "__main__":
    main()
