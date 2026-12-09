"""Builds the Tackle Apparatus control console (the bottom bar under the machine) from the supplied painted bar.

Input:  Docs/UIThemes/TackleApparatusConcept/ControlConsole/control-console-source.png
Output: Assets/UIThemes/TackleApparatus/Art/Common/control-console.png (replaced in place, so its Unity GUID survives).

The bar is drawn at 1310 x 165 on the Discover and Landing screens, a longer shape than the painted source. Instead of
stretching it, the source is cropped to its visible bounds and scaled uniformly to twice the display height. Its two ends
(chamfered corners, screws and the vent) are kept whole, and the middle panel is lengthened by laying the source middle
followed by its mirror image (so that join is seamless), with a short crossfade into the right end. The result is exactly
twice the display size; TackleConsoleSetup slices it at the two ends so wider placements repeat nothing and stretch only the
plain middle. Run with the local venv: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_control_console.py
"""
import json
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Docs/UIThemes/TackleApparatusConcept/ControlConsole/control-console-source.png"
OUT = ROOT / "Assets/UIThemes/TackleApparatus/Art/Common/control-console.png"
SIZE = (2620, 330)          # twice the 1310 x 165 display size
CUTOFF, OPAQUE = 30, 245
LEFT_END, RIGHT_END = 330, 1800   # source columns where the plain middle starts and ends
BLEND = 48                  # output columns crossfaded into the right end


def main():
    rgba = np.array(Image.open(SOURCE).convert("RGBA")).astype(np.float64)
    alpha = rgba[..., 3]
    alpha[alpha <= CUTOFF] = 0
    alpha[alpha >= OPAQUE] = 255
    ys, xs = np.nonzero(alpha)
    x0, y0, x1, y1 = xs.min(), ys.min(), xs.max() + 1, ys.max() + 1
    crop = rgba[y0:y1, x0:x1]
    crop[..., :3] *= crop[..., 3:4] / 255          # premultiply so transparent pixels cannot tint the edge
    scale = SIZE[1] / crop.shape[0]
    width = int(round(crop.shape[1] * scale))
    scaled = np.array(Image.fromarray(np.clip(crop, 0, 255).astype(np.uint8), "RGBA").resize((width, SIZE[1]), Image.LANCZOS)).astype(np.float64)

    left = int(round((LEFT_END - x0) * scale)); right = int(round((RIGHT_END - x0) * scale))
    cap_l, middle, cap_r = scaled[:, :left], scaled[:, left:right], scaled[:, right:]
    needed = SIZE[0] - cap_l.shape[1] - cap_r.shape[1]
    run = np.concatenate([middle, middle[:, ::-1]], axis=1)
    if run.shape[1] < needed: raise SystemExit("The source middle is too short for the console width.")
    run = run[:, :needed].copy()
    # Crossfade the last columns of the lengthened middle into the source columns that lead into the right end.
    lead = scaled[:, right - BLEND:right]
    weight = np.linspace(0, 1, BLEND)[None, :, None]
    run[:, -BLEND:] = run[:, -BLEND:] * (1 - weight) + lead * weight
    out = np.concatenate([cap_l, run, cap_r], axis=1)

    a = out[..., 3:4]
    out[..., :3] = np.where(a > 0, np.minimum(255, out[..., :3] * 255 / np.maximum(a, 1)), 0)
    out[out[..., 3] < 8] = 0
    out[out[..., 3] >= 250, 3] = 255
    Image.fromarray(np.clip(np.rint(out), 0, 255).astype(np.uint8), "RGBA").save(OUT)
    print(json.dumps({"size": SIZE, "crop": [int(x0), int(y0), int(x1), int(y1)], "border_left": cap_l.shape[1], "border_right": cap_r.shape[1]}))


if __name__ == "__main__":
    main()
