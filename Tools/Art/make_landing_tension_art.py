"""Art for the Landing's tension layer (LandingTension), written to Assets/UIThemes/TackleApparatus/Art/Landing/Indicators/:
- last-cast-vignette: a soft white edge vignette (transparent centre, edges fading in), tinted red in the game and pulsed on
  the final attempt;
- lamp-spark: the glowing spark an unused attempt lamp fires into the trophy size, in the lit lamp's own colours (its hot
  cream core and amber body, sampled from Art/Common/lamp-on.png), drawn additively by the game.

Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_landing_tension_art.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
FOLDER = ROOT / "Assets/UIThemes/TackleApparatus/Art/Landing/Indicators"
OUT = FOLDER / "last-cast-vignette.png"
SPARK = FOLDER / "lamp-spark.png"
LAMP_CORE, LAMP_BODY = np.array([252, 231, 167.]), np.array([239, 190, 97.])   # the lit lamp's hot core and amber body
W, H = 480, 270                                   # a quarter of the stage; the game stretches it smoothly


def vignette():
    """Alpha rises from nothing in the middle to full at the corners, with most of the colour hugging the edges."""
    yy, xx = np.mgrid[0:H, 0:W].astype(float)
    dx, dy = (xx + .5) / W * 2 - 1, (yy + .5) / H * 2 - 1
    r = np.sqrt((dx ** 2) * .9 + dy ** 2 * 1.1) / np.sqrt(2)          # 0 centre, about 1 at the corners
    a = np.clip((r - .42) / .5, 0, 1) ** 1.8
    out = np.zeros((H, W, 4), np.uint8)
    out[..., :3] = 255
    out[..., 3] = (a * 255).round().astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def spark(n=96):
    """A round glowing spark: a small hot core in the lamp's cream, an amber body and a soft halo fading to nothing."""
    yy, xx = np.mgrid[0:n, 0:n].astype(float)
    r = np.hypot(xx + .5 - n / 2, yy + .5 - n / 2) / (n / 2)
    core = np.exp(-(r / .22) ** 2)
    halo = np.clip(1 - r, 0, 1) ** 2.2
    t = np.clip(core * 1.4, 0, 1)[..., None]
    rgb = LAMP_BODY * (1 - t) + LAMP_CORE * t
    a = np.clip(core + halo * .85, 0, 1)
    out = np.dstack([rgb.clip(0, 255), a * 255]).round().astype(np.uint8)
    return Image.fromarray(out, "RGBA")


if __name__ == "__main__":
    vignette().save(OUT)
    spark().save(SPARK)
    print("wrote", OUT.relative_to(ROOT), "and", SPARK.relative_to(ROOT))
