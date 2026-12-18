"""The Black Market's red wax seal: the owner's generated seal (Docs/UIThemes/BlackMarketConcept/Seal/wax-seal-source.png,
1254 x 1254 on transparency) cropped tight to the wax, centred on a square and scaled to 144 x 144, twice the largest size it
is drawn at (72 px), so the game filters it smoothly like the painted bills, whose lettered seals it matches.

Output: Assets/UIThemes/TackleApparatus/Art/BlackMarket/wax-seal.png, written over the earlier pixel seal so every placement
(Set Sail, the contract drawer's ear, the native bill and the HAUL PAID contract line) keeps its sprite reference.

The source's wax is very slightly translucent (alpha 250 to 254); it is made opaque so the table never shows through.
Deterministic. Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_wax_seal.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Docs/UIThemes/BlackMarketConcept/Seal/wax-seal-source.png"
OUTPUT = ROOT / "Assets/UIThemes/TackleApparatus/Art/BlackMarket/wax-seal.png"
SIZE = 144


def main():
    pixels = np.array(Image.open(SOURCE).convert("RGBA"))
    alpha = pixels[:, :, 3]
    alpha[alpha >= 250] = 255
    alpha[alpha < 16] = 0                     # faint generator haze around the wax
    ys, xs = np.nonzero(alpha)
    wax = Image.fromarray(pixels).crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    side = max(wax.size)
    square = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    square.paste(wax, ((side - wax.width) // 2, (side - wax.height) // 2))
    # Scale in premultiplied alpha so the transparent surround does not darken the wax's edge.
    seal = square.convert("RGBa").resize((SIZE, SIZE), Image.LANCZOS).convert("RGBA")
    seal.save(OUTPUT, optimize=True)
    print(OUTPUT.name, wax.size, "->", seal.size)


if __name__ == "__main__":
    main()
