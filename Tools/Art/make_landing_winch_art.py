"""The Landing winch: the painted parts of the Landing machine's lower row (lamp bank, line drum and guide), written to
Assets/UIThemes/TackleApparatus/Art/Landing/Winch/ from the supplied paintings in
Docs/UIThemes/TackleApparatusConcept/LandingWinch/Sources/, plus the machine with that row cleared.

- Each part is painted large and smooth (no shared pixel grid). It is scaled, alpha-premultiplied with Lanczos, to twice its
  height in the supplied layout (the 2x physical scale of a 4K screen), keeping its own aspect, so LandingWinchSetup draws
  it at half its pixels.
- "Landing Cabinet - Clean Lower Row.png" is the game's empty Landing machine (Tools/Art/make_empty_landing_machine.py) with
  the two old caption plates painted out of the lower row. It replaces landing-machine-empty.png only after checking that
  every pixel outside the lower row, and every alpha value, matches the current machine; rerunning
  make_empty_landing_machine.py brings the plates back, so rerun this script after it.

Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_landing_winch_art.py
"""
import json
import shutil
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SOURCES = ROOT / "Docs/UIThemes/TackleApparatusConcept/LandingWinch/Sources"
OUT = ROOT / "Assets/UIThemes/TackleApparatus/Art/Landing/Winch"
MACHINE = ROOT / "Assets/UIThemes/TackleApparatus/Art/Landing/Combat/landing-machine-empty.png"
CABINET = SOURCES / "Landing Cabinet - Clean Lower Row.png"
LOWER_ROW = (544, 742, 1499, 838)  # x0, y0, x1, y1 in machine pixels: the only area the clean cabinet may change


def scale(source, height):
    """Premultiplied Lanczos resize to the given height, keeping the source's aspect."""
    im = Image.open(source).convert("RGBA")
    width = round(im.width * height / im.height)
    rgba = np.array(im).astype(float)
    rgba[..., :3] *= rgba[..., 3:4] / 255
    out = np.array(Image.fromarray(rgba.round().astype(np.uint8)).resize((width, height), Image.LANCZOS)).astype(float)
    a = out[..., 3:4]
    out[..., :3] = np.where(a > 0, out[..., :3] * 255 / np.maximum(a, 1), 0)
    out[..., 3] = np.where(out[..., 3] < 6, 0, out[..., 3])
    return Image.fromarray(np.clip(out, 0, 255).round().astype(np.uint8))


def machine():
    """Swaps in the cleared lower row after proving nothing else in the machine changes."""
    current = np.array(Image.open(MACHINE).convert("RGBA")).astype(int)
    clean = np.array(Image.open(CABINET).convert("RGBA")).astype(int)
    if current.shape != clean.shape:
        raise SystemExit(f"The clean cabinet is {clean.shape}, the machine {current.shape}.")
    outside = np.ones(current.shape[:2], bool)
    x0, y0, x1, y1 = LOWER_ROW
    outside[y0:y1, x0:x1] = False
    if (current[..., 3] != clean[..., 3]).any() or (np.abs(current - clean).sum(axis=2)[outside] > 0).any():
        raise SystemExit("The clean cabinet changes the machine outside its lower row; refusing to replace it.")
    shutil.copyfile(CABINET, MACHINE)
    print(f"{MACHINE.relative_to(ROOT)} <- clean lower row")


def main():
    """Writes every winch part at 2x its layout height and reports the sizes LandingWinchSetup draws them at."""
    layout = json.loads((SOURCES / "Landing Winch Layout.json").read_text(encoding="utf-8"))
    OUT.mkdir(parents=True, exist_ok=True)
    for layer in layout["layers"]:
        x, y, w, h = layer["rect"]
        part = scale(SOURCES / layer["file"], h * 2)
        path = OUT / (layer["key"] + ".png")
        part.save(path)
        print(f"{path.relative_to(ROOT)} {part.width}x{part.height} (layout {w}x{h}, drawn {part.width / 2:g}x{part.height / 2:g})")
    machine()


if __name__ == "__main__":
    main()
