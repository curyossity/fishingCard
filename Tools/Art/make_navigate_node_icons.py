"""Navigate (Branching Descent) encounter nodes: the supplied "Layered Reef Runes" set, prepared for the map. Each node is a
carved reef stone (five variations) with a rune for its label laid over the stone's flat face.

Sources (supplied by the project owner, Docs/UIThemes/TackleApparatusConcept/NavigateNodes/Sources/Layered Reef Runes):
  stones/<stone>.png                    512 x 512 transparent stones, the painted stone within 24..488 px: split-basalt,
                                        water-worn-slate, layered-shale, broken-ledge, mossed-slate
  icons/<label>.png                     512 x 512 transparent runes on the same registration, one per node label: the five
                                        creature tags, the four rarities, upgrade, new-species, high-value, unknown, apex
  Layered Reef Runes - Face Fit.json    per rune and stone: the rune's scale about the centre and its offset in canvas pixels
                                        (y down) so the whole rune sits on that stone's flat face
  Layered Reef Runes - Layout.json      the plain shared registration and clearances (reference)
  Compare Reef Runes*.html              the owner's comparison pages (reference only)

Outputs (Assets/UIThemes/TackleApparatus/Art/Navigate/Nodes/):
  Stones/stone-<stone>.png   192 x 192, about twice the node's on-screen size so it stays crisp without mipmaps
  node-<label>.png           192 x 192 runes (the label lower-case, spaces as hyphens: node-new-species.png)
  node-fit.json              the stone order and, per rune, one fit per stone in that order: its scale and its offset as a
                             fraction of the node's size in Unity UI coordinates (y up), read by DescentMapSetup

Processing: the bodies are painted at alpha 251-254, so alpha at or above OPAQUE_ALPHA becomes fully opaque, and stray
near-transparent specks (alpha at or below SPECK_ALPHA) become fully transparent; colour is premultiplied for the downscale
(so no dark fringe bleeds in from transparent pixels) and the result is written straight-alpha.
Checks before writing: every source is 512 x 512 RGBA, every label has a rune and a fit for every stone, and every scale is
positive. Deterministic. Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_navigate_node_icons.py
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SET = ROOT / "Docs/UIThemes/TackleApparatusConcept/NavigateNodes/Sources/Layered Reef Runes"
FIT = SET / "Layered Reef Runes - Face Fit.json"
OUT = ROOT / "Assets/UIThemes/TackleApparatus/Art/Navigate/Nodes"
STONES_OUT = OUT / "Stones"
# The stones in the order the game cycles through them.
STONES = ["split-basalt", "water-worn-slate", "layered-shale", "broken-ledge", "mossed-slate"]
# The node labels with a rune (DescentGuarantee.Label); Treasure is never placed and has none.
LABELS = ["Schooling", "Predator", "Anchored", "Armored", "Elusive", "Common", "Uncommon", "Rare", "Legendary",
          "Upgrade", "New Species", "High Value", "Unknown", "Apex"]
SOURCE_SIZE, SIZE = (512, 512), 192
OPAQUE_ALPHA, SPECK_ALPHA = 250, 2


def fail(message):
    sys.exit("make_navigate_node_icons: " + message)


def prepare(path):
    """The image with clean alpha, downscaled in premultiplied colour."""
    if not path.exists():
        fail(f"missing {path}")
    image = Image.open(path)
    if image.size != SOURCE_SIZE or image.mode != "RGBA":
        fail(f"{path.name} is {image.size} {image.mode}, expected {SOURCE_SIZE} RGBA")
    pixels = np.asarray(image).astype(np.float64)
    alpha = pixels[..., 3]
    alpha = np.where(alpha >= OPAQUE_ALPHA, 255, np.where(alpha <= SPECK_ALPHA, 0, alpha))
    if not (alpha == 0).any() or not (alpha == 255).any():
        fail(f"{path.name} has no transparent surround or no opaque body")
    premultiplied = np.dstack([pixels[..., :3] * (alpha[..., None] / 255), alpha])
    channels = [Image.fromarray(premultiplied[..., i].astype(np.float32), "F").resize((SIZE, SIZE), Image.LANCZOS) for i in range(4)]
    rgb = np.stack([np.asarray(c) for c in channels[:3]], -1); a = np.clip(np.asarray(channels[3]), 0, 255)
    straight = np.where(a[..., None] > 0, rgb * 255 / np.maximum(a[..., None], 1e-6), 0)
    out = np.dstack([np.clip(straight, 0, 255), a]).round().astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def main():
    fit = json.loads(FIT.read_text(encoding="utf-8"))
    if (fit["canvasPx"]["width"], fit["canvasPx"]["height"]) != SOURCE_SIZE:
        fail("the face fit is not for a 512 x 512 canvas")
    runes = []
    for label in LABELS:
        slug = label.lower().replace(" ", "-")
        pairs = fit["pairs"].get(slug.replace("-", "_"))
        if pairs is None:
            fail(f"no face fit for {label}")
        fits = []
        for stone in STONES:
            pair = pairs.get(stone)
            if pair is None or pair["scale"] <= 0:
                fail(f"no usable face fit for {label} on {stone}")
            # Canvas pixels, y down -> a fraction of the node's size, y up (Unity UI).
            fits.append({"stone": stone, "scale": pair["scale"], "x": pair["offsetPx"]["x"] / SOURCE_SIZE[0], "y": -pair["offsetPx"]["y"] / SOURCE_SIZE[1]})
        runes.append({"label": label, "fits": fits})
    images = {STONES_OUT / f"stone-{s}.png": prepare(SET / "stones" / f"{s}.png") for s in STONES}
    images.update({OUT / f"node-{l.lower().replace(' ', '-')}.png": prepare(SET / "icons" / f"{l.lower().replace(' ', '-')}.png") for l in LABELS})
    STONES_OUT.mkdir(parents=True, exist_ok=True)
    for path, image in images.items():
        image.save(path, optimize=True)
        print(f"wrote {path.relative_to(OUT).as_posix()}")
    (OUT / "node-fit.json").write_text(json.dumps({"stones": STONES, "runes": runes}, indent=2) + "\n", encoding="utf-8")
    print("wrote node-fit.json")


if __name__ == "__main__":
    main()
