"""The Black Market background's candle as its own animated layer (sources in Docs/UIThemes/BlackMarketConcept/Backgrounds,
generated with ChatGPT's built-in image generation; prompts in ChatGPTPrompt.txt):

- market-back-room.png   the ChatGPT back-room table (chatgpt-back-room.png) with the candle's painted flame removed: only the
                         flame's own pixels (feathered) are taken from chatgpt-back-room-no-flame.png, so the painted light
                         around it and every other pixel of the approved image stay unchanged. Scaled from 1672 x 941 to 1920 x 1080 like before.
- candle-flame-0..7.png  the 8 frames of chatgpt-candle-flame-sheet.png (4 x 2 cells of 384 x 512), with the sheet's faint
                         painted halo removed (the game draws its own flickering glow), scaled so frame 0 matches the painted
                         flame's height on the background, graded to the painted flame's saturation and brightness, and
                         placed on one shared canvas with every flame's base at the same bottom-centre point, so the frames
                         swap without jitter.
- candle-glow.png        a soft, edgeless warm light the game flickers with the flame (filtered smoothly, not pixel art).
- candle-layout.json     where the flame's base sits on the 1920 x 1080 stage and the frame canvas size, for the Unity setup.

Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_black_market_candle.py
"""
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "Docs/UIThemes/BlackMarketConcept/Backgrounds"
OUT = ROOT / "Assets/UIThemes/TackleApparatus/Art/BlackMarket"
STAGE = (1920, 1080)
CANDLE_REGION = (1440, 0, 1672, 200)   # in the 1672 x 941 source: the candle, its dish and the flame
FLAME_FLOOR = 64                        # source row where the candle's lit top begins; the flame is above it
FLAME_FOOT = 3                          # source rows the flame's foot overlaps the wick, so no gap shows
FRAMES, COLS, CELL = 8, 4, (384, 512)
SOLID_ALPHA = 120                       # the sheet's painted halo is faint (alpha < 20); the flame itself is opaque


def background():
    """The approved background with only the candle area replaced by the flameless edit; returns the painted flame's box."""
    original = Image.open(SRC / "chatgpt-back-room.png").convert("RGB")
    flameless = Image.open(SRC / "chatgpt-back-room-no-flame.png").convert("RGB")
    a = np.array(original).astype(int); b = np.array(flameless).astype(int)
    x0, y0, x1, y1 = CANDLE_REGION
    region = a[y0:y1, x0:x1]
    diff = np.abs(region - b[y0:y1, x0:x1]).sum(2)
    # The flame is the saturated orange area the edit removed, above the candle's lit top (FLAME_FLOOR); the
    # columns are taken from the flame's widest row so stray lit wax beside it does not widen the box.
    orange = (region[..., 0] > 190) & (region[..., 0] - region[..., 2] > 90) & (diff > 80)
    orange[FLAME_FLOOR - y0:] = False
    ys, xs = np.nonzero(orange)
    rows = np.bincount(ys); widest = rows.argmax()
    cols = xs[ys == widest]
    flame = (cols.min() + x0, ys.min() + y0, cols.max() + x0 + 1, ys.max() + y0 + 1 + FLAME_FOOT)
    # Only the flame itself is replaced: its pixels, grown a little and feathered, so the painted light on the candle, wall
    # and table around it stays exactly as approved and no edge of the patch shows.
    mask = np.zeros(a.shape[:2], np.uint8)
    lit = (a[..., 0] > 150) & (a[..., 0] - a[..., 2] > 60) & (np.abs(a - b).sum(2) > 60)
    fx0, fy0, fx1, fy1 = flame
    window = np.zeros_like(lit); window[fy0 - 4:fy1, fx0 - 6:fx1 + 6] = True
    mask[lit & window] = 255
    soft = Image.fromarray(mask).filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(1.5))
    patched = Image.composite(flameless, original, soft)
    patched.resize(STAGE, Image.LANCZOS).save(OUT / "market-back-room.png")
    fx0, fy0, fx1, fy1 = flame
    box = (slice(fy0, fy1), slice(fx0, fx1))
    painted = a[box][(np.abs(a[box] - b[box]).sum(2) > 60) & (a[box][..., 0] > 120)]
    return flame, original.size, painted


def frames(target_height, painted):
    """The 8 flames, halo removed, scaled to target_height (frame 0), on one canvas with a shared bottom-centre base, and
    colour-graded to the painted flame's saturation and brightness. Edges stay fully opaque, like the rest of the pixel art."""
    sheet = np.array(Image.open(SRC / "chatgpt-candle-flame-sheet.png").convert("RGBA"))
    cells = []
    for i in range(FRAMES):
        cx, cy = (i % COLS) * CELL[0], (i // COLS) * CELL[1]
        cell = sheet[cy:cy + CELL[1], cx:cx + CELL[0]].copy()
        solid = cell[..., 3] >= SOLID_ALPHA
        cell[~solid] = 0; cell[solid, 3] = 255
        ys, xs = np.nonzero(solid)
        base_y = ys.max()
        base_x = (xs[ys >= base_y - 12].min() + xs[ys >= base_y - 12].max()) / 2      # centre of the flame's foot
        cells.append((cell, base_x, base_y, ys.min()))
    first = cells[0]
    scale = target_height / (first[2] - first[3] + 1)
    # One canvas that holds every frame with its base at the bottom centre.
    left = max(c[1] - np.nonzero(c[0][..., 3])[1].min() for c in cells)
    right = max(np.nonzero(c[0][..., 3])[1].max() - c[1] for c in cells)
    top = max(c[2] - c[3] for c in cells)
    w = int(np.ceil((max(left, right) * 2 + 2) * scale)) + 2; h = int(np.ceil((top + 2) * scale)) + 2
    shrunk = []
    for cell, bx, by, _ in cells:
        src = Image.fromarray(cell, "RGBA").crop((int(bx - max(left, right) - 1), int(by - top - 1), int(bx + max(left, right) + 1), int(by + 1)))
        a = np.array(src.resize((w, h), Image.LANCZOS)); a[..., 3] = np.where(a[..., 3] >= 128, 255, 0)   # crisp edges
        shrunk.append(a)
    # Grade, not repaint: scale saturation and brightness by how the painted flame differs from the sheet (medians over
    # the flame pixels), so every pixel keeps its place in the shading and the dark outline still defines the shape.
    hsv = lambda rgb: np.array(Image.fromarray(rgb.reshape(1, -1, 3).astype(np.uint8)).convert("HSV")).reshape(-1, 3).astype(float)
    target = hsv(painted)
    source = np.concatenate([hsv(a[a[..., 3] > 0][:, :3]) for a in shrunk])
    sat = np.median(target[:, 1]) / np.median(source[:, 1]); val = np.median(target[:, 2]) / np.median(source[:, 2])
    for i, a in enumerate(shrunk):
        graded = np.array(Image.fromarray(a[..., :3]).convert("HSV")).astype(float)
        graded[..., 1] *= sat; graded[..., 2] *= val
        a[..., :3] = np.array(Image.fromarray(graded.clip(0, 255).astype(np.uint8), "HSV").convert("RGB"))
        Image.fromarray(a, "RGBA").save(OUT / f"candle-flame-{i}.png")
    print(f"grade: saturation x{sat:.2f}, brightness x{val:.2f}")
    return w, h


def glow(size=512):
    """A soft warm light with no visible edge: a gaussian falloff that reaches zero before the texture's border, dithered so
    the dark room shows no banding. The game uses it twice: a wide light over the corner and a smaller warm core."""
    yy, xx = np.mgrid[0:size, 0:size].astype(float)
    r = np.hypot(xx - size / 2 + .5, yy - size / 2 + .5) / (size / 2)
    alpha = np.exp(-(r * r) / (2 * .36 ** 2)) * np.clip((1 - r) / .15, 0, 1)
    dither = np.random.default_rng(7).random(alpha.shape) - .5
    img = np.zeros((size, size, 4), np.uint8); img[..., 0] = 255; img[..., 1] = 138; img[..., 2] = 48
    img[..., 3] = np.clip(alpha * 255 + dither, 0, 255).astype(np.uint8)
    Image.fromarray(img, "RGBA").save(OUT / "candle-glow.png")


def main():
    flame, source, painted = background()
    sx = STAGE[0] / source[0]; sy = STAGE[1] / source[1]
    height = (flame[3] - flame[1]) * sy
    w, h = frames(height, painted)
    glow()
    base = ((flame[0] + flame[2]) / 2 * sx, flame[3] * sy)
    layout = {"flameBase": [round(base[0], 1), round(base[1], 1)], "frameSize": [w, h], "frames": FRAMES,
              "paintedFlame": [round(v, 1) for v in (flame[0] * sx, flame[1] * sy, flame[2] * sx, flame[3] * sy)]}
    (OUT / "candle-layout.json").write_text(json.dumps(layout, indent=1))
    print("flame on stage", layout)


if __name__ == "__main__":
    main()
