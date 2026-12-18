"""Painted Black Market contract bills: the owner's generated bills (Docs/UIThemes/BlackMarketConcept/Bills/<contract id>.png,
1136 x 1385, the torn paper cut out on transparency) cropped to the paper and scaled to twice the bill's 440 x 540 screen size,
so the game draws them filtered smoothly like the market's other painted plates.

Outputs (Assets/UIThemes/TackleApparatus/Art/BlackMarket/Bills/):
  bill-<contract id>.png  880 x 1080
  bill-outline.png        896 x 1096, the signed contract's thin selection ring traced on the bills' shared torn edge (white,
                          tinted in game), padded 8 px (4 on screen) like the native bill's contract-outline.png so it takes
                          the same rectangle

The supplied cut-out follows a smooth line outside the torn edge, so the generator's black backdrop still fills the gaps
between the paper's teeth (up to about 16 source pixels, a thick dark border in game). The script re-cuts each bill: near-black
pixels connected to the outside become transparent, except a thin ink line kept along the paper's torn edge.

Every source must share one paper outline (the bills are one family, and the game lays its progress text and stamps over the
same empty strip of each), so the script stops on a source whose cut-out differs. Deterministic.
Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_contract_bills.py
"""
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
SOURCES = ROOT / "Docs/UIThemes/BlackMarketConcept/Bills"
PRODUCTION = ROOT / "Assets/UIThemes/TackleApparatus/Art/BlackMarket/Bills"
SIZE = (880, 1080)  # 2 x the 440 x 540 bill on the 1920 x 1080 stage
BACKDROP = 56       # brightest channel of the generator's near-black backdrop
INK_LINE = 3        # source pixels of dark edge kept around the paper (about 1 px on screen)
OUTLINE_PAD = 10    # source pixels around the paper on the outline's canvas (8 px at 2x, 4 on screen)
OUTLINE_HALF = 2.5  # half the ring's width in source pixels (the ring is about 2 px wide on screen)
OUTLINE_SIZE = (896, 1096)


def recut(image):
    """Clears the backdrop left between the torn edge's teeth, keeping a thin ink line along the paper."""
    pixels = np.array(image)
    alpha = pixels[:, :, 3]
    outside = alpha == 0
    dark = pixels[:, :, :3].max(axis=2) <= BACKDROP
    # Backdrop: dark pixels connected to the transparent surround.
    regions, _ = ndimage.label(outside | dark)
    touching = np.unique(regions[outside])
    backdrop = np.isin(regions, touching[touching > 0]) & ~outside
    paper = (alpha > 0) & ~backdrop
    ink = ndimage.binary_dilation(paper, iterations=INK_LINE) & backdrop
    pixels[:, :, 3] = np.where(paper | ink, alpha, 0)
    return Image.fromarray(pixels)


def outline(paper_mask):
    """A smooth white ring centred on the paper's edge, on a canvas padded around the paper."""
    mask = np.pad(paper_mask, OUTLINE_PAD)
    signed = ndimage.distance_transform_edt(~mask) - ndimage.distance_transform_edt(mask)
    ring = np.clip(OUTLINE_HALF + .5 - np.abs(signed), 0, 1)
    pixels = np.zeros(mask.shape + (4,), np.uint8)
    pixels[:, :, :3] = 255
    pixels[:, :, 3] = np.round(ring * 255).astype(np.uint8)
    return Image.fromarray(pixels).convert("RGBa").resize(OUTLINE_SIZE, Image.LANCZOS).convert("RGBA")


def main():
    sources = sorted(SOURCES.glob("*.png"))
    if not sources:
        raise SystemExit("No bills in " + str(SOURCES))
    PRODUCTION.mkdir(parents=True, exist_ok=True)
    outline_alpha = None
    edge = None
    for source in sources:
        image = Image.open(source).convert("RGBA")
        alpha = np.array(image.getchannel("A"))
        if outline_alpha is None:
            outline_alpha = alpha
        elif alpha.shape != outline_alpha.shape or not np.array_equal(alpha > 0, outline_alpha > 0):
            raise SystemExit(source.name + ": its paper outline differs from the other bills.")
        paper = recut(image).crop(image.getchannel("A").getbbox())
        cut = np.array(paper.getchannel("A")) > 0
        if edge is None:
            edge = cut
        elif not np.array_equal(edge, cut):
            raise SystemExit(source.name + ": its re-cut torn edge differs from the other bills, so one outline cannot fit all.")
        # Scale in premultiplied alpha so the transparent surround does not bleed into the torn edge.
        bill = paper.convert("RGBa").resize(SIZE, Image.LANCZOS).convert("RGBA")
        bill.save(PRODUCTION / ("bill-" + source.stem + ".png"), optimize=True)
        print("bill-" + source.stem + ".png", paper.size, "->", SIZE)
    outline(edge).save(PRODUCTION / "bill-outline.png", optimize=True)
    print("bill-outline.png", OUTLINE_SIZE)


if __name__ == "__main__":
    main()
