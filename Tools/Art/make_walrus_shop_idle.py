"""The tackle shop's scene and idle animation, built from ChatGPT's full-resolution renders (1672 x 941, generated with its
built-in image generation; Docs/UIThemes/FishingShop/NewDirection/Source/FullResolution). The game shows them smoothly
scaled to 1920 x 1080, like the Black Market background, so all of the painted detail survives. Nothing is regenerated:
the animation moves, overlays and relights the delivered pixels.

Clean-up of the delivered cutouts:
- keeper-source: nearly opaque body (alpha ~250) with soft edges; the alpha is stretched so the body is solid.
- lamp-unlit-new-transparent (the lamp, a clean cutout on a 1268 x 1240 canvas) and lamp-fire/ (a 40-frame flame loop at
  20 fps made in the local PixelFX painter, placed on that canvas by lamp-fire.json): the lamp is scaled so its shade rim
  matches the room's original lamp (the shade width and rim height of the concept's lamp) with its chain reaching the
  ceiling, and the flame frames are scaled the same way.

Game parts (Assets/UIThemes/TackleApparatus/Art/Shop/Scene, source pixels; scene.json holds rectangles and timing):
- room: the room plate as delivered.
- keeper-upper / keeper-lower: the keeper split at the forearms with shared rows; the upper part rises smoothly on the
  in-breath, its lowest rows fading into the forearms' copy of them so the join stays soft, while the flippers stay
  planted on the counter.
- lids-half / lids-closed: blink overlays for both eyes, made of the skin above each eye slid down, with a soft lash line.
- lamp: the lamp, relit by its own flame (see relight), which the game swings about its chain top; flame-00..39: the
  flame frames, which ride on the lamp.
  Both are written at twice the stage's resolution (TEXEL_DENSITY), so they stay sharp on 4K screens.
- scene.json: per-frame breath, lid and flicker values over a seamless 9.6 s loop at 12 fps, the sway, and the dust motes.
The game's lamp light is the Black Market candle's edgeless glow, drawn additively.

Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_walrus_shop_idle.py
"""
import json
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "Docs/UIThemes/FishingShop/NewDirection/Source/FullResolution"
PRODUCTION = ROOT / "Assets/UIThemes/TackleApparatus/Art/Shop/Scene"
FPS, SECONDS = 12, 9.6
FRAMES = round(FPS * SECONDS)

# Keeper (source pixels).
KEEPER_ALPHA = (24, 230)                    # alpha below the first is dropped, above the second is solid
SPLIT_ROW, SHARED_ROWS = 617, 14            # forearms (flippers on the counter, lure) from SPLIT_ROW down never move
SEAM_FEATHER = 9                            # rows over which the upper body's lower edge fades into the forearms
BREATH_PX = 1.8                             # how far the upper body rises at the top of the in-breath
# Each eye as an almond (centre x, centre y, half width, half height): the near eye, and the far eye half under the cap brim.
EYES = [(441, 388, 12, 7), (545, 366, 8, 5.5)]
LID_BAND = 5                                # rows of lid skin above each eye that are stretched over it
BLINKS = [(1.4, False), (4.6, True), (7.5, False)]   # seconds into the loop; True = a quick double blink
# Lamp: its shade rim (the widest row) is matched to the concept lamp's rim, so the new lamp hangs where the old one did.
LAMP_FILE, FIRE_DIR = "lamp-unlit-new-transparent.png", "lamp-fire"
RIM_WIDTH, RIM_CENTRE_X = 216, 504.5        # the concept lamp's shade rim in source pixels (width, centre x)
TEXEL_DENSITY = 2 * 1920 / 1672             # lamp and flame texels per source pixel: twice the 1920 x 1080 stage
# The lamp is delivered unlit; it is relit by its own flame (lamp canvas pixels): the chimney glass glows amber around the
# flame, and the brass, bars and the shade's underside catch warm light falling off from it. The shade's top stays dim.
FLAME_CENTRE = (633, 800)                    # the middle of the flame on the lamp canvas
GLASS = ((630, 770), (122, 116), 878)        # chimney ellipse (centre, radii) and the burner's top row
GLASS_GLOW = np.array([236, 142, 62.])       # glass lit near the flame: a deep amber
WARM = np.array([255, 160, 80.])             # light falling on the metal
GLASS_REACH, METAL_REACH, METAL_LIGHT = 105, 420, .55
SWAY_DEGREES, SWAY_CYCLES = .7, 2
# Dust motes (source pixels): origin, cycles per loop, phase.
DUST = [(392, 522, 1, .1), (601, 444, 2, .55), (313, 366, 1, .7), (679, 601, 1, .35), (536, 313, 2, .2), (444, 653, 1, .85)]
DUST_SWAY, DUST_RISE, DUST_ALPHA = 13, 104, .5


def load(name):
    return np.array(Image.open(SRC / name).convert("RGBA")).astype(float)


def stretch_alpha(a, lo, hi):
    """Alpha below lo becomes 0, above hi becomes 255, linear between."""
    out = a.copy()
    out[..., 3] = np.clip((a[..., 3] - lo) / (hi - lo), 0, 1) * 255
    return out


def breath(t):
    """0..1: the in-breath, a smooth swell over each 3.2 s cycle."""
    phase = (t / (SECONDS / 3)) % 1
    return .5 - .5 * math.cos(2 * math.pi * phase)


def blink(t):
    """Lid state for this moment: 0 open, 1 half, 2 closed."""
    steps = [1, 2, 2, 1]
    for start, double in BLINKS:
        for offset in ((0, .45) if double else (0,)):
            k = int(round((t - start - offset) * FPS))
            if 0 <= k < len(steps):
                return steps[k]
    return 0


def flicker(t):
    """A deterministic flicker value in [-1, 1], periodic over the loop."""
    w = 2 * math.pi * t / SECONDS
    return .55 * math.sin(w * 7 + .4) + .3 * math.sin(w * 17 + 1.9) + .15 * math.sin(w * 29 + 2.6)


def lids(keeper, lid):
    """An overlay of only the pixels a blink changes. Each eye's almond is covered from its top edge, halfway or fully, by
    the thin band of lid skin just above that edge, stretched downwards column by column so the lid follows the eye's
    curve; it ends in a soft dark lash line, and its edge is feathered so the lid melts into the face."""
    out = np.zeros_like(keeper)
    for cx, cy, rx, ry in EYES:
        x0, x1 = int(cx - rx) - 2, int(math.ceil(cx + rx)) + 3
        y0, y1 = int(cy - ry) - LID_BAND - 2, int(math.ceil(cy + ry)) + 3
        rgb = np.zeros((y1 - y0, x1 - x0, 3)); mask = np.zeros((y1 - y0, x1 - x0))
        for x in range(x0, x1):
            u = (x + .5 - cx) / rx
            if abs(u) >= 1:
                continue
            half = ry * math.sqrt(1 - u * u)
            top, bottom = cy - half, cy + half
            reach = top + (bottom - top) * (1 if lid == 2 else .5)
            band = keeper[int(top) - LID_BAND:int(top), x, :3]                 # the lid skin just above this column
            first, last = int(math.floor(top)), int(math.ceil(reach))
            for y in range(first, last):
                v = (y - first) / max(1, last - first - 1)
                rgb[y - y0, x - x0] = band[min(LID_BAND - 1, int(v * LID_BAND))]
                mask[y - y0, x - x0] = 1
            rgb[last - 1 - y0, x - x0] *= .45                                   # the lash line
            if last - 2 >= first:
                rgb[last - 2 - y0, x - x0] *= .78
        soft = np.array(Image.fromarray((mask * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(.7))) / 255.
        soft = np.maximum(soft, mask * .85)
        rgb = np.where(mask[..., None] > 0, rgb, keeper[y0:y1, x0:x1, :3])     # the feathered rim blends into the face
        out[y0:y1, x0:x1, :3] = rgb
        out[y0:y1, x0:x1, 3] = soft * 255
    return out


def relight(canvas):
    """The lamp lit by its own flame: the chimney glass glows amber (brightest around the flame), and the metal catches warm
    light that falls off with distance from the flame, fully on the shade's underside and the parts below its rim, only a
    little on the shade's top, which faces away from the flame."""
    a = np.array(canvas).astype(float)
    h, w = a.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w].astype(float)
    r = np.hypot(xx - FLAME_CENTRE[0], yy - FLAME_CENTRE[1])
    (gx, gy), (rx, ry), burner = GLASS
    glass = ((((xx - gx) / rx) ** 2 + ((yy - gy) / ry) ** 2) <= 1) & (yy < burner)
    rgb = a[..., :3]
    sat = rgb.max(-1) - rgb.min(-1)
    solid = a[..., 3] > 128
    rim_row = int(solid.sum(1).argmax())
    pane = glass & (sat < 60) & (yy > rim_row + 10)                              # the grey glass below the shade, not the bars
    near = np.exp(-(r / GLASS_REACH) ** 2)
    glow = (.3 + .7 * near)[..., None]
    lit_glass = rgb * (1 - .7 * glow) + GLASS_GLOW * glow * (.55 + .45 * (rgb.mean(-1, keepdims=True) / 120).clip(0, 1.4))
    rgb = np.where(pane[..., None], lit_glass, rgb)
    facing = np.where(yy >= rim_row - 6, 1.0, .18)                               # under the rim faces the flame
    fall = np.exp(-(r / METAL_REACH) ** 2) * facing * METAL_LIGHT
    rgb = np.where(pane[..., None], rgb, rgb * (1 + fall[..., None] * .6) + WARM * fall[..., None] * .35)
    a[..., :3] = rgb.clip(0, 255)
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def lamp_parts():
    """The lamp and its flame frames, sized and placed in source pixels. Returns the lamp texture, the flame frame textures,
    the lamp's scene rectangle, the flame's rectangle on the lamp, the chain-top pivot, the wick and the flame's fps."""
    canvas = relight(Image.open(SRC / LAMP_FILE).convert("RGBA"))
    alpha = np.array(canvas)[..., 3]
    solid = alpha > 128
    widths = solid.sum(1)
    rim_row = int(widths.argmax())
    cols = np.nonzero(solid[rim_row])[0]
    scale = RIM_WIDTH / (cols.max() - cols.min() + 1)                            # source pixels per canvas pixel
    chain_row = int(np.nonzero(widths)[0].min())
    chain_x = float(np.nonzero(solid[chain_row + 2])[0].mean())
    x0, y0, x1, y1 = canvas.getbbox()
    lamp_x = RIM_CENTRE_X - ((cols.min() + cols.max()) / 2 - x0) * scale
    lamp_y = -(chain_row - y0) * scale                                             # the chain's top at the ceiling
    density = scale * TEXEL_DENSITY
    crop = canvas.crop((x0, y0, x1, y1))
    lamp = crop.convert("RGBa").resize((round(crop.width * density), round(crop.height * density)), Image.LANCZOS).convert("RGBA")
    fire = json.loads((SRC / FIRE_DIR / "lamp-fire.json").read_text())
    sheet = Image.open(SRC / FIRE_DIR / fire["image"]).convert("RGBA")
    fw, fh, cols_n = fire["frame"]["width"], fire["frame"]["height"], fire["frame"]["columns"]
    frames = []
    for i in range(fire["frame"]["count"]):
        cell = sheet.crop(((i % cols_n) * fw, (i // cols_n) * fh, (i % cols_n + 1) * fw, (i // cols_n + 1) * fh))
        frames.append(cell.convert("RGBa").resize((round(fw * density), round(fh * density)), Image.LANCZOS).convert("RGBA"))
    at = fire["frameTopLeftOnLamp"]
    lamp_rect = [lamp_x, lamp_y, crop.width * scale, crop.height * scale]
    flame_rect = [(at["x"] - x0) * scale, (at["y"] - y0) * scale, fw * scale, fh * scale]   # relative to the lamp
    pivot = [lamp_x + (chain_x - x0) * scale, 0.0]
    wick = [lamp_x + (fire["wickPixelOnLamp"]["x"] - x0) * scale, lamp_y + (fire["wickPixelOnLamp"]["y"] - y0) * scale]
    glow_centre = [(FLAME_CENTRE[0] - x0) * scale, (FLAME_CENTRE[1] - y0) * scale]               # relative to the lamp
    return lamp, frames, lamp_rect, flame_rect, pivot, wick, fire["fps"], glow_centre


def opaque_box(a, threshold=8):
    ys, xs = np.nonzero(a[..., 3] > threshold)
    return int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1


def main():
    PRODUCTION.mkdir(parents=True, exist_ok=True)
    # Parts are rewritten in place (their .meta files, and so the prefab's references, stay); only parts this version no
    # longer makes are removed, with their .meta files.
    keep = {"room", "keeper-upper", "keeper-lower", "lids-half", "lids-closed", "lamp"} | {f"flame-{i:02d}" for i in range(40)}
    for old in PRODUCTION.glob("*.png"):
        if old.stem not in keep:
            old.unlink()
            meta = old.with_name(old.name + ".meta")
            if meta.exists():
                meta.unlink()
    save = lambda a, name: Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA").save(PRODUCTION / f"{name}.png")
    room = Image.open(SRC / "room-source.png").convert("RGBA")
    room.save(PRODUCTION / "room.png")
    keeper = stretch_alpha(load("keeper-source.png"), *KEEPER_ALPHA)
    kx0, ky0, kx1, ky1 = opaque_box(keeper)
    # The upper body's lowest rows fade out over the forearms' copy of the same rows, so when it rises the join is a soft
    # blend rather than a hard line.
    upper = keeper[ky0:SPLIT_ROW, kx0:kx1].copy()
    fade = np.linspace(1, 0, SEAM_FEATHER + 1)[1:]
    upper[-SEAM_FEATHER:, :, 3] *= fade[:, None]
    save(upper, "keeper-upper")
    save(keeper[SPLIT_ROW - SHARED_ROWS:ky1, kx0:kx1], "keeper-lower")
    lx0 = int(min(e[0] - e[2] for e in EYES)) - 4; ly0 = int(min(e[1] - e[3] for e in EYES)) - LID_BAND - 4
    lx1 = int(max(e[0] + e[2] for e in EYES)) + 5; ly1 = int(max(e[1] + e[3] for e in EYES)) + 5
    for lid, name in ((1, "lids-half"), (2, "lids-closed")):
        save(lids(keeper, lid)[ly0:ly1, lx0:lx1], name)
    lamp, flames, lamp_rect, flame_rect, pivot, wick, flame_fps, glow_centre = lamp_parts()
    lamp.save(PRODUCTION / "lamp.png")
    for i, frame in enumerate(flames):
        frame.save(PRODUCTION / f"flame-{i:02d}.png")
    scene = {
        "source": [room.width, room.height], "fps": FPS, "frames": FRAMES,
        "keeperUpper": [kx0, ky0, kx1 - kx0, SPLIT_ROW - ky0],
        "keeperLower": [kx0, SPLIT_ROW - SHARED_ROWS, kx1 - kx0, ky1 - SPLIT_ROW + SHARED_ROWS],
        "lids": [lx0, ly0, lx1 - lx0, ly1 - ly0],
        "lamp": [round(v, 2) for v in lamp_rect], "flameOnLamp": [round(v, 2) for v in flame_rect],
        "flameFrames": len(flames), "flameFps": flame_fps, "glassGlowOnLamp": [round(v, 2) for v in glow_centre],
        "lampPivot": [round(v, 2) for v in pivot], "swayDegrees": SWAY_DEGREES, "swayCycles": SWAY_CYCLES,
        "light": [round(wick[0], 2), round(wick[1] - 14, 2)],
        "breathPixels": BREATH_PX,
        "breath": [round(breath(i / FPS), 4) for i in range(FRAMES)],
        "lid": [blink(i / FPS) for i in range(FRAMES)],
        "flicker": [round(flicker(i / FPS), 4) for i in range(FRAMES)],
        "dust": [{"x": x, "y": y, "cycles": c, "phase": ph} for x, y, c, ph in DUST],
        "dustSway": DUST_SWAY, "dustRise": DUST_RISE, "dustAlpha": DUST_ALPHA,
    }
    (PRODUCTION / "scene.json").write_text(json.dumps(scene))
    print("scene parts written; keeper", (kx0, ky0, kx1, ky1), "lamp", scene["lamp"], "flame", scene["flameOnLamp"], "pivot", scene["lampPivot"])


if __name__ == "__main__":
    main()
