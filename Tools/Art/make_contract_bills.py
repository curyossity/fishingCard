"""Painted Black Market contract bills: the owner's generated bills (Docs/UIThemes/BlackMarketConcept/Bills/<contract id>.png,
1136 x 1385, the torn paper cut out on transparency) cropped to the paper and scaled to twice the bill's 440 x 540 screen size,
so the game draws them filtered smoothly like the market's other painted plates.

Outputs (Assets/UIThemes/TackleApparatus/Art/BlackMarket/Bills/): bill-<contract id>.png, 880 x 1080.

Every source must share one paper outline (the bills are one family, and the game lays its progress text and stamps over the
same empty strip of each), so the script stops on a source whose cut-out differs. Deterministic.
Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_contract_bills.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SOURCES = ROOT / "Docs/UIThemes/BlackMarketConcept/Bills"
PRODUCTION = ROOT / "Assets/UIThemes/TackleApparatus/Art/BlackMarket/Bills"
SIZE = (880, 1080)  # 2 x the 440 x 540 bill on the 1920 x 1080 stage


def main():
    sources = sorted(SOURCES.glob("*.png"))
    if not sources:
        raise SystemExit("No bills in " + str(SOURCES))
    PRODUCTION.mkdir(parents=True, exist_ok=True)
    outline = None
    for source in sources:
        image = Image.open(source).convert("RGBA")
        alpha = np.array(image.getchannel("A"))
        if outline is None:
            outline = alpha
        elif alpha.shape != outline.shape or not np.array_equal(alpha > 0, outline > 0):
            raise SystemExit(source.name + ": its paper outline differs from the other bills.")
        paper = image.crop(image.getchannel("A").getbbox())
        # Scale in premultiplied alpha so the transparent surround does not bleed into the torn edge.
        bill = paper.convert("RGBa").resize(SIZE, Image.LANCZOS).convert("RGBA")
        bill.save(PRODUCTION / ("bill-" + source.stem + ".png"), optimize=True)
        print("bill-" + source.stem + ".png", paper.size, "->", SIZE)


if __name__ == "__main__":
    main()
