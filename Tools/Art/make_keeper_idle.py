"""Builds the walrus shopkeeper's idle animation from the native layers written by make_shop_concept.py.

Layers (Docs/UIThemes/FishingShop/Layers): room, keeper (RGBA), counter front, each with a dimmed-lamp variant.
Idle behaviour (all motion in whole native pixels, so the pixel grid never blurs):
- Breathing: a slow 3.2 s cycle; on the in-breath the keeper rises 1 px, and his head 1 px more (the collar stretches).
- Blinks: heavy lids close over the eye slits (open, half, closed, half, open) at irregular moments, sometimes twice.
- Pipe smoke: small puffs leave the pipe bowl, swell as they climb on a slow S-curl, and fade from pale to dark grey.
- Lamp flicker: an irregular, mostly-steady flicker between the lit and slightly dimmed lamp states.
The loop is 9.6 s at 12 fps; breathing (3 cycles), blinks and smoke are all authored to wrap seamlessly.

Outputs: IdlePreview.gif (2x), Layers/keeper-idle/frame_###.png (native keeper frames with alpha) and idle.json (per-frame
breath offset, blink state, lamp state and smoke puffs), and the game's production frames in
Assets/UIThemes/TackleApparatus/Art/Shop/KeeperIdle: keeper-###.png (keeper with that frame's smoke baked in) and
keeper-idle.json (fps, frame box in native scene pixels, per-frame dim-lamp flags).

Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_keeper_idle.py
"""
import json
import math
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SHOP = ROOT / "Docs/UIThemes/FishingShop"
LAYERS = SHOP / "Layers"
# Production frames for the game (imported by Assets/Editor/TackleShopSetup.cs): keeper + smoke per frame and the lamp timeline.
PRODUCTION = ROOT / "Assets/UIThemes/TackleApparatus/Art/Shop/KeeperIdle"
PROD_EXTRA = 12                      # extra native px to the right of the keeper box, so drifting smoke is never cut
FPS, SECONDS = 12, 9.6
FRAMES = int(FPS * SECONDS)
# Keeper-local features (native pixels, relative to the keeper box top-left).
EYES = [(34, 38), (59, 62)]          # x ranges of the eye slits
LID_ROW, SLIT_ROWS = 26, (27, 28)    # heavy lid line, then the white and pupil rows
SKIN = (0x62, 0x56, 0x54)
LID = (0x10, 0x0D, 0x16)
HEAD_BOTTOM = 64                     # rows above this are the head; the collar row below stretches on the in-breath
PIPE = (75, 53)                      # top of the pipe bowl
SMOKE = [(0xDE, 0xD2, 0xB6), (0xBE, 0xB2, 0x98), (0x92, 0x86, 0x82), (0x66, 0x5C, 0x60)]   # fresh to faded (palette greys)
BLINKS = [(1.10, 1), (4.20, 2), (7.35, 1)]   # (start second, how many blinks)
LAMP_DIM = [(0.8, 0.9), (2.6, 2.7), (2.8, 2.85), (5.5, 5.65), (8.1, 8.2), (8.3, 8.4)]


def breath(t):
    """0 or 1 (body lift) and 0 or 1 (extra head lift) for time t; three 3.2 s breaths per loop."""
    phase = (t % 3.2) / 3.2
    s = .5 - .5 * math.cos(phase * 2 * math.pi)
    return (1 if s > .35 else 0), (1 if s > .75 else 0)


def blink(t):
    """0 open, 1 half, 2 closed: each blink is half, closed, closed, half over about 0.25 s."""
    for start, count in BLINKS:
        for n in range(count):
            u = t - (start + n * .38)
            if 0 <= u < .08: return 1
            if .08 <= u < .2: return 2
            if .2 <= u < .28: return 1
    return 0


def puffs(t):
    """Smoke at time t: (x, y, shade, size) blobs relative to the pipe bowl. Puffs climb for 3 s on
    a slow S-curl as a small cluster of round blobs that swells from 3 to 7 pixels, stays pale for its first half, then fades
    through the palette greys. A new puff leaves every 0.8 s, so the smoke reads as one lazy ribbon."""
    out = []
    for k in range(12):
        born = k * .8 + .2
        for w in (0, -SECONDS):
            age = t - born - w
            if not 0 <= age < 3.0:
                continue
            u = age / 3.0
            x = 3 * math.sin(age * 1.6 + k * .55) + age * 4
            y = -age * 10
            size = 3 + int(u * 4.99)
            shade = 0 if u < .45 else 1 if u < .7 else 2 if u < .88 else 3
            spread = 1 + u * 3
            for ox, oy, s2 in ((0, 0, size), (spread, -spread * .6, size - 1), (-spread * .8, -spread * .3, size - 1)):
                if s2 >= 2:
                    out.append((round(x + ox), round(y + oy), shade, s2))
    return out


def keeper_frame(keeper, lift, head, lid):
    """The keeper sprite for one frame: lifted, head raised (collar row stretched), eyes per blink state."""
    k = keeper.copy()
    if head:
        k[:HEAD_BOTTOM - 1] = keeper[1:HEAD_BOTTOM]       # head and hat up one row
        k[HEAD_BOTTOM - 1] = keeper[HEAD_BOTTOM - 1]      # the collar row fills the gap
    if lid:
        for x0, x1 in EYES:
            for x in range(x0, x1 + 1):
                if lid >= 1: k[SLIT_ROWS[0], x, :3] = SKIN       # lid lowered over the white
                if lid == 2:
                    k[SLIT_ROWS[1], x, :3] = SKIN
                    k[SLIT_ROWS[1], x, :3] = LID if x0 < x < x1 else SKIN   # closed lid line
                    k[LID_ROW, x, :3] = SKIN
    if lift:
        k = np.vstack([k[1:], np.zeros_like(k[:1])])
        k[-1] = keeper[-1]                                 # the body continues below the counter edge
    return k


def main():
    layout = json.loads((LAYERS / "layout.json").read_text())
    x0, y0, x1, y1 = layout["keeper_box"]
    load = lambda n: np.array(Image.open(LAYERS / n).convert("RGBA"))
    lit = {"room": load("room.png"), "keeper": load("keeper.png")[y0:y1, x0:x1], "counter": load("counter.png")}
    dim = {"room": load("room-dim.png"), "keeper": load("keeper-dim.png")[y0:y1, x0:x1], "counter": load("counter-dim.png")}
    frames_dir = LAYERS / "keeper-idle"; frames_dir.mkdir(exist_ok=True)
    gif, timeline = [], []
    for f in range(FRAMES):
        t = f / FPS
        lamp_dim = any(a <= t < b for a, b in LAMP_DIM)
        L = dim if lamp_dim else lit
        lift, head = breath(t); lid = blink(t)
        k = keeper_frame(L["keeper"], lift, head, lid)
        Image.fromarray(k, "RGBA").save(frames_dir / f"frame_{f:03d}.png")
        scene = Image.fromarray(L["room"][..., :3]).convert("RGBA")
        scene.alpha_composite(Image.fromarray(k, "RGBA"), (x0, y0))
        smoke = puffs(t)
        px = scene.load()
        for dx, dy, shade, size in smoke:
            for sx in range(size):
                for sy in range(size):
                    if (sx - (size - 1) / 2) ** 2 + (sy - (size - 1) / 2) ** 2 > (size / 2) ** 2 + .25:
                        continue
                    X, Y = x0 + PIPE[0] + dx + sx, y0 + PIPE[1] + dy - sy - lift - head
                    if 0 <= X < scene.width and 0 <= Y < scene.height:
                        px[X, Y] = SMOKE[shade] + (255,)
        scene.alpha_composite(Image.fromarray(L["counter"], "RGBA"))
        gif.append(scene.convert("RGB").resize((scene.width * 2, scene.height * 2), Image.NEAREST))
        timeline.append({"t": round(t, 3), "lift": lift, "head": head, "blink": lid, "lamp": "dim" if lamp_dim else "lit",
                         "smoke": [list(p) for p in smoke]})
        # Production frame: the keeper with this frame's smoke baked in, on a box widened to the right for the drifting smoke.
        prod = np.zeros((k.shape[0], k.shape[1] + PROD_EXTRA, 4), np.uint8); prod[:, :k.shape[1]] = k
        for dx, dy, shade, size in smoke:
            for sx in range(size):
                for sy in range(size):
                    if (sx - (size - 1) / 2) ** 2 + (sy - (size - 1) / 2) ** 2 > (size / 2) ** 2 + .25:
                        continue
                    X, Y = PIPE[0] + dx + sx, PIPE[1] + dy - sy - lift - head
                    if 0 <= X < prod.shape[1] and 0 <= Y < prod.shape[0]:
                        prod[Y, X, :3] = SMOKE[shade]; prod[Y, X, 3] = 255
        PRODUCTION.mkdir(parents=True, exist_ok=True)
        Image.fromarray(prod, "RGBA").save(PRODUCTION / f"keeper-{f:03d}.png")
    gif[0].save(SHOP / "IdlePreview.gif", save_all=True, append_images=gif[1:], duration=int(1000 / FPS), loop=0, optimize=False)
    (PRODUCTION / "keeper-idle.json").write_text(json.dumps({
        "fps": FPS, "frames": FRAMES, "box": [x0, y0, x1 + PROD_EXTRA, y1],
        "lampDim": [1 if entry["lamp"] == "dim" else 0 for entry in timeline]}))
    (frames_dir / "idle.json").write_text(json.dumps({"fps": FPS, "frames": FRAMES, "keeper_box": [x0, y0, x1, y1],
                                                      "pipe": PIPE, "timeline": timeline}, indent=1))
    print("wrote", SHOP / "IdlePreview.gif", FRAMES, "frames")


if __name__ == "__main__":
    main()
