"""The overkill strip (LandingTension's plaque over the beaten creature card's Resistance bar), written to
Assets/UIThemes/TackleApparatus/Art/Common/overkill-strip.png from the supplied painting in
Docs/UIThemes/TackleApparatusConcept/OverkillStrip/source.png.

The painting is smooth (no pixel grid) on a large transparent canvas with faint stray pixels around the bar. This trims to
the bar's solid outline (alpha above 64), clears anything fainter outside it, and scales it smoothly to 88 px tall: the
strip's 44-unit height at the 2x physical scale of a 4K screen. The game 9-slices it so the chamfered, riveted ends keep
their shape while the dark middle takes the strip's width.

Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_overkill_strip.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Docs/UIThemes/TackleApparatusConcept/OverkillStrip/source.png"
OUT = ROOT / "Assets/UIThemes/TackleApparatus/Art/Common/overkill-strip.png"
HEIGHT = 88


def main():
    """Trims, cleans and scales the supplied bar, then reports where its dark recess and rivets land."""
    im = Image.open(SOURCE).convert("RGBA")
    alpha = np.array(im.getchannel("A"))
    solid = Image.fromarray(((alpha > 64) * 255).astype(np.uint8))
    bar = im.crop(solid.getbbox())
    width = round(bar.width * HEIGHT / bar.height)
    # Premultiply before scaling so the transparent canvas's colour never bleeds into the edges.
    rgba = np.array(bar).astype(float)
    rgba[..., :3] *= rgba[..., 3:4] / 255
    scaled = np.array(Image.fromarray(rgba.round().astype(np.uint8)).resize((width, HEIGHT), Image.LANCZOS)).astype(float)
    a = scaled[..., 3:4]
    scaled[..., :3] = np.where(a > 0, scaled[..., :3] * 255 / np.maximum(a, 1), 0)
    scaled[..., 3] = np.where(scaled[..., 3] < 6, 0, scaled[..., 3])
    out = Image.fromarray(np.clip(scaled, 0, 255).round().astype(np.uint8))
    OUT.parent.mkdir(parents=True, exist_ok=True)
    out.save(OUT)
    # The recess: the dark rows and columns through the middle.
    px = np.array(out).astype(int)
    lum = px[..., :3].sum(axis=2)
    mid_row, mid_col = lum[HEIGHT // 2], lum[:, width // 2]
    dark_cols = np.where(mid_row < 120)[0]
    dark_rows = np.where(mid_col < 120)[0]
    print(f"{OUT.relative_to(ROOT)} {width}x{HEIGHT} (from {bar.width}x{bar.height})")
    print(f"recess x {dark_cols.min()}-{dark_cols.max()}  y {dark_rows.min()}-{dark_rows.max()}")
    bright = np.where(lum[HEIGHT // 2] > 300)[0]
    print("bright columns on the middle row (rivets and frame):", [int(c) for c in bright if c < 120 or c > width - 120])


if __name__ == "__main__":
    main()
