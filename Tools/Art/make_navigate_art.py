"""Navigate (Branching Descent) art: the supplied Kelp Fork map painting, the Navigate housing opened along its recess, and the
routes drawn as bubble trails: one quiet layer of every route, and one lit layer per route.

Sources (supplied by the project owner, Docs/UIThemes/TackleApparatusConcept/NavigateKelpFork/Sources):
  Kelp Fork - Background.png        the biome painting, 2000 x 7675, the map's bottom layer
  Kelp Fork - Connections.png       the fixed dashed routes, transparent, the same size and placement; only their path is used
  Kelp Fork - With Connections.png  the two together, the alignment reference
  Kelp Fork - Layout.json           each node's authored centre (image pixels, top-left origin) and the 56 links
  Navigate Machine - Recessed Interior v3.png  the Navigate machine housing with a painted, opaque recessed interior
                                    (1739 x 904, the Landing size)

Outputs (Assets/UIThemes/TackleApparatus/Art/Navigate/):
  navigate-machine.png              the housing with its recess opened: the flat recess floor is cut away so the map shows
                                    through, the recess's painted inner shadow is kept as a translucent darkening over the map's
                                    edge, and the frame, clamps and rivets stay opaque
  KelpFork/kelp-fork-background.png the painting, byte for byte
  KelpFork/kelp-fork-connections.png   the quiet route layer: every link as a trail of small pale bubbles, drawn along a smooth
                                    curve through the painted dashes' centres
  KelpFork/Routes/route-<from>-<to>.png   one link's lit trail: a yellowish rim with a subtle glow on each of its bubbles, cropped; laid over the quiet
                                    layer when the link is travelled or leads to the selected node (the game only dims a travelled one)
  KelpFork/kelp-fork-layout.json    node centres and each route's crop rectangle (image pixels), read by DescentMapSetup

Checks before writing: every image has the expected size; the background under the connector layer reproduces the composite
(the layers line up); the layout's links are exactly the game's Kelp Fork template (the setup re-checks against the asset);
every dash belongs to exactly one link's evenly spaced chain of dashes; and every lit rim covers its quiet one.
Deterministic. Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_navigate_art.py
"""
import json
import shutil
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[2]
SOURCES = ROOT / "Docs/UIThemes/TackleApparatusConcept/NavigateKelpFork/Sources"
OUT = ROOT / "Assets/UIThemes/TackleApparatus/Art/Navigate"
MAP_OUT = OUT / "KelpFork"
ROUTES_OUT = MAP_OUT / "Routes"
MAP_SIZE = (2000, 7675)
HOUSING_SIZE = (1739, 904)
HOUSING_SOURCE = "Navigate Machine - Recessed Interior v3.png"
# The supplied housing's body is painted at alpha 251-254; at or above this it is treated as fully opaque so the desk never
# shows faintly through the machine. Lower values (the silhouette's soft edge) are kept.
OPAQUE_ALPHA = 250
# The recess floor is bounded by a dark painted edge line, beyond which the frame's raised inner wall rises. Pixels at or below
# EDGE_LUMINANCE (closed by one pixel) wall the floor off; the floor then grows downhill into its own inner shadow until it
# meets the edge line's darkest pixels, so the wall above the line stays part of the housing.
EDGE_LUMINANCE = 16
EDGE_GROWTH = 16
# How far in from the recess edge (housing pixels) its painted inner shadow is kept, fading out over the last FADE pixels.
SHADOW_BAND = 40
SHADOW_FADE = 15
# How far (image pixels) a dash may sit from where its chain predicts the next dash.
MAX_DASH_OFFSET = 14.0
# Bubble trails, in image pixels (the map shows at about 0.53 of them). Bubbles sit BUBBLE_SPACING apart along each link, their
# radii cycling through a fixed pattern so a trail reads as rising bubbles rather than a dotted line.
BUBBLE_SPACING = 47.0
BUBBLE_RADIUS = 9.9
BUBBLE_SIZES = (1.25, 0.85, 1.0, 0.7, 1.1, 0.9, 1.4, 0.75)
QUIET_FILL, QUIET_RIM, QUIET_RIM_WIDTH = (170, 230, 225, 55), (200, 240, 235, 215), 2.9
LIT_RIM, LIT_RIM_WIDTH = (255, 220, 110, 255), 3.4
LIT_GLOW, GLOW_BLUR = (255, 214, 120, 70), 3.0
SHINE = (255, 255, 255, 200)
SUPERSAMPLE = 3
PAD = 2
GLOW_PAD = 26


def fail(message):
    sys.exit("make_navigate_art: " + message)


def check_size(image, size, name):
    if image.size != size:
        fail(f"{name} is {image.size}, expected {size}")


def segment_distance(points, a, b):
    """Distance from each point to the segment a-b, and the projection parameter along it."""
    a = np.asarray(a, float); b = np.asarray(b, float)
    d = b - a
    t = np.clip(((points - a) @ d) / (d @ d), 0, 1)
    nearest = a + t[:, None] * d
    return np.linalg.norm(points - nearest, axis=1), t


def open_recess(housing):
    """Cuts the painted recess out of the housing; returns the opened housing and the recess mask.

    The recess floor is the region around the centre walled off by the dark edge line, grown downhill (never into a brighter
    pixel) through its inner shadow up to the line, so the frame's raised inner wall is never cut (the floor's painted
    scratches are enclosed, so they go too). The floor becomes transparent; within SHADOW_BAND of the frame each pixel keeps an alpha equal to how much darker it is than the
    recess floor, so the painted inner shadow darkens the map's edge the way it darkened the empty recess. The outermost
    pixel ring of the recess stays opaque so the frame edge stays crisp. The body's near-opaque alpha is made fully opaque first.
    """
    pixels = np.asarray(housing.convert("RGBA")).copy()
    pixels[..., 3] = np.where(pixels[..., 3] >= OPAQUE_ALPHA, 255, pixels[..., 3])
    luminance = pixels[..., :3].astype(float) @ [0.299, 0.587, 0.114]
    opaque = pixels[..., 3] == 255
    walls = ndimage.binary_dilation((luminance <= EDGE_LUMINANCE) | ~opaque)
    labels, _ = ndimage.label(~walls)
    centre = labels[HOUSING_SIZE[1] // 2, HOUSING_SIZE[0] // 2]
    if centre == 0:
        fail("the housing's centre is not inside the recess")
    recess = ndimage.binary_fill_holes(labels == centre)
    for _ in range(EDGE_GROWTH):
        brightest_neighbour = ndimage.maximum_filter(np.where(recess, luminance, -1.0), size=3)
        downhill = ~recess & opaque & (luminance <= brightest_neighbour)
        if not downhill.any():
            break
        recess |= downhill
    # Painted noise leaves single-pixel pits along the line; closing fills them without reaching past a straight edge.
    recess = ndimage.binary_fill_holes(ndimage.binary_closing(recess, iterations=2)) & opaque
    ys, xs = np.nonzero(recess)
    if xs.min() == 0 or ys.min() == 0 or xs.max() == HOUSING_SIZE[0] - 1 or ys.max() == HOUSING_SIZE[1] - 1:
        fail("the recess leaks to the housing's edge")
    inner = ndimage.distance_transform_edt(recess)
    floor = float(np.median(luminance[recess & (inner > SHADOW_BAND)]))
    darkness = np.clip((floor - luminance) / floor, 0, 1)
    fade = np.clip((SHADOW_BAND - inner) / SHADOW_FADE, 0, 1)
    alpha = np.where(inner <= 1, 1.0, darkness * fade)
    pixels[..., 3] = np.where(recess, np.round(alpha * 255), pixels[..., 3]).astype(np.uint8)
    return Image.fromarray(pixels, "RGBA"), recess


def catmull_rom(points, steps=12):
    """A smooth curve through the points (centripetal ends mirrored), sampled STEPS times per span."""
    points = np.asarray(points, float)
    p = np.vstack([2 * points[0] - points[1], points, 2 * points[-1] - points[-2]])
    out = []
    for i in range(1, len(p) - 2):
        p0, p1, p2, p3 = p[i - 1], p[i], p[i + 1], p[i + 2]
        for t in np.linspace(0, 1, steps, endpoint=False):
            out.append(.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    out.append(points[-1])
    return np.array(out)


def bubble_trail(chain_points):
    """Evenly spaced bubble centres along the smooth curve through a link's dash centres, from its first dash to its last, and
    each bubble's radius."""
    curve = catmull_rom(chain_points)
    along = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(curve, axis=0), axis=1))])
    count = max(2, int(round(along[-1] / BUBBLE_SPACING)) + 1)
    s = np.linspace(0, along[-1], count)
    centres = np.stack([np.interp(s, along, curve[:, 0]), np.interp(s, along, curve[:, 1])], axis=1)
    radii = np.array([BUBBLE_RADIUS * BUBBLE_SIZES[k % len(BUBBLE_SIZES)] for k in range(count)])
    return centres, radii


def draw_bubbles(centres, radii, lit, origin, size):
    """Renders a bubble trail into a transparent image of SIZE whose top-left sits at ORIGIN (image pixels), supersampled and
    reduced with premultiplied alpha. A quiet bubble is a faint pale disc with a rim and a shine; a lit one is only a yellowish
    rim, a little wider than the quiet rim it covers, with a subtle glow around it, so the quiet bubble's body and shine show
    through unchanged."""
    k = SUPERSAMPLE
    w, h = size[0] * k, size[1] * k
    body = Image.new("RGBA", (w, h), (0, 0, 0, 0)); draw = ImageDraw.Draw(body)
    glow = Image.new("RGBA", (w, h), (0, 0, 0, 0)); glow_draw = ImageDraw.Draw(glow)
    for (x, y), r in zip(centres, radii):
        x, y, r = (x - origin[0]) * k, (y - origin[1]) * k, r * k
        if lit:
            glow_draw.ellipse([x - 1.35 * r, y - 1.35 * r, x + 1.35 * r, y + 1.35 * r], outline=LIT_GLOW, width=round(.7 * r))
            draw.ellipse([x - r, y - r, x + r, y + r], outline=LIT_RIM, width=round(LIT_RIM_WIDTH * k))
        else:
            draw.ellipse([x - r, y - r, x + r, y + r], fill=QUIET_FILL, outline=QUIET_RIM, width=round(QUIET_RIM_WIDTH * k))
            draw.ellipse([x - .55 * r, y - .6 * r, x - .1 * r, y - .15 * r], fill=SHINE)
    if lit:
        glow = glow.filter(ImageFilter.GaussianBlur(GLOW_BLUR * k))
        glow.alpha_composite(body); body = glow
    return body.convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA")


def trace_links(connections, layout):
    """Follows every painted link's chain of dashes in the connector layer.

    Returns (links, centres, labels, dots, owners, chains): the layout's links, node centres, the dash label image, each dash's
    centre, each dash's link index, and each link's dashes in order from its first node to its second.
    """
    centres = {node["id"]: node["center"] for node in layout["nodes"]}
    links = [tuple(link) for link in layout["connections"]]
    if len(set(links)) != len(links) or any(a not in centres or b not in centres for a, b in links):
        fail("the layout's links are duplicated or name a missing node")

    # Every dash (one connected run of connector pixels) belongs to one link. The painted links bow and need not aim exactly at
    # the node centres, and near a shared node two links' end dashes can sit closer to the other link's run. So only dashes that
    # clearly lie on one straight run are assigned first; then each link's chain is followed outwards a dash at a time, the
    # next dash being the one where the chain's own spacing and heading predict it.
    alpha = np.asarray(connections)[..., 3]
    labels, count = ndimage.label(alpha > 0, structure=np.ones((3, 3)))
    dots = np.array([(x, y) for y, x in ndimage.center_of_mass(alpha > 0, labels, range(1, count + 1))])
    ends = [(np.asarray(centres[a], float), np.asarray(centres[b], float)) for a, b in links]
    straight = np.stack([segment_distance(dots, a, b)[0] for a, b in ends], axis=1)
    order = np.sort(straight, axis=1)
    owners = np.where(order[:, 1] - order[:, 0] > 12, np.argmin(straight, axis=1), -1)

    def chain(li):
        a, b = ends[li]; d = b - a
        members = np.nonzero(owners == li)[0]
        return members[np.argsort(((dots[members] - a) @ d) / (d @ d))]

    grown = True
    while grown:
        grown = False
        for li in range(len(links)):
            members = chain(li)
            if len(members) < 2:
                fail(f"link {links[li][0]}-{links[li][1]} has fewer than two clear dashes")
            for end, neighbour in ((members[0], members[1]), (members[-1], members[-2])):
                predicted = 2 * dots[end] - dots[neighbour]
                free = np.nonzero(owners < 0)[0]
                if len(free) == 0:
                    continue
                gap = np.linalg.norm(dots[free] - predicted, axis=1)
                if gap.min() < MAX_DASH_OFFSET:
                    owners[free[np.argmin(gap)]] = li; grown = True
    if (owners < 0).any():
        lost = dots[owners < 0][0]
        fail(f"{int((owners < 0).sum())} dashes belong to no link chain, e.g. at ({lost[0]:.0f}, {lost[1]:.0f})")
    # Each chain is evenly spaced: no dash was taken from a neighbouring link.
    worst = 0.0
    for li in range(len(links)):
        steps = np.linalg.norm(np.diff(dots[chain(li)], axis=0), axis=1)
        worst = max(worst, float(steps.max() / np.median(steps)), float(np.median(steps) / steps.min()))
    print(f"{count} dashes in {len(links)} link chains; most uneven step {worst:.2f}x the chain's median")
    if worst > 1.35:
        fail("a link's dash chain is unevenly spaced")
    return links, centres, labels, dots, owners, {li: chain(li) for li in range(len(links))}


def main():
    layout = json.loads((SOURCES / "Kelp Fork - Layout.json").read_text(encoding="utf-8"))
    background = Image.open(SOURCES / "Kelp Fork - Background.png")
    connections = Image.open(SOURCES / "Kelp Fork - Connections.png")
    composite = Image.open(SOURCES / "Kelp Fork - With Connections.png")
    housing = Image.open(SOURCES / HOUSING_SOURCE)
    for image, name in ((background, "background"), (connections, "connections"), (composite, "composite")):
        check_size(image, MAP_SIZE, name)
    check_size(housing, HOUSING_SIZE, "housing")
    if connections.mode != "RGBA" or housing.mode != "RGBA":
        fail("the connector layer and the housing need an alpha channel")
    if (layout["images"]["width"], layout["images"]["height"]) != MAP_SIZE:
        fail("the layout describes a different image size")

    # The layers line up: the background under the connectors reproduces the supplied composite.
    stacked = background.convert("RGBA"); stacked.alpha_composite(connections)
    difference = np.abs(np.asarray(stacked.convert("RGB"), np.int16) - np.asarray(composite.convert("RGB"), np.int16))
    mean, off = float(difference.mean()), float((difference.max(axis=2) > 24).mean())
    print(f"layer alignment: mean difference {mean:.3f}, pixels off by more than 24: {off:.5%}")
    if mean > 1.0 or off > 0.001:
        fail("the background and connector layers do not reproduce the composite")

    links, _, _, dots, _, chains = trace_links(connections, layout)

    OUT.mkdir(parents=True, exist_ok=True); MAP_OUT.mkdir(parents=True, exist_ok=True)
    if ROUTES_OUT.exists():
        for old in ROUTES_OUT.glob("route-*.png"):
            old.unlink()
    ROUTES_OUT.mkdir(parents=True, exist_ok=True)
    opened, recess = open_recess(housing)
    opened.save(OUT / "navigate-machine.png", optimize=True)
    shutil.copyfile(SOURCES / "Kelp Fork - Background.png", MAP_OUT / "kelp-fork-background.png")

    # Every link becomes a bubble trail: quiet on the shared route layer, lit on its own sprite at the same bubbles.
    quiet_layer = Image.new("RGBA", MAP_SIZE, (0, 0, 0, 0))
    routes = []
    for li, (a, b) in enumerate(links):
        if len(chains[li]) < 3:
            fail(f"link {a}-{b} has {len(chains[li])} dashes")
        bubbles, radii = bubble_trail(dots[chains[li]])
        reach = radii.max()
        for pad, lit in ((PAD, False), (GLOW_PAD, True)):
            x0 = max(0, int(np.floor((bubbles[:, 0] - reach).min())) - pad); x1 = min(MAP_SIZE[0], int(np.ceil((bubbles[:, 0] + reach).max())) + pad)
            y0 = max(0, int(np.floor((bubbles[:, 1] - reach).min())) - pad); y1 = min(MAP_SIZE[1], int(np.ceil((bubbles[:, 1] + reach).max())) + pad)
            trail = draw_bubbles(bubbles, radii, lit, (x0, y0), (x1 - x0, y1 - y0))
            if not lit:
                quiet_layer.alpha_composite(trail, (x0, y0))
                continue
            # Each lit rim hides the quiet rim beneath it: across the middle of the rim the lit sprite is nearly opaque.
            rim_x = (bubbles[:, 0] + radii - QUIET_RIM_WIDTH / 2 - x0).astype(int)
            rim_alpha = np.asarray(trail)[(bubbles[:, 1] - y0).astype(int), rim_x, 3]
            if rim_alpha.min() < 200:
                fail(f"link {a}-{b}'s lit rims would not cover its quiet ones")
            name = f"route-{a}-{b}"
            trail.save(ROUTES_OUT / (name + ".png"), optimize=True)
            routes.append({"from": a, "to": b, "sprite": name, "rect": [x0, y0, x1 - x0, y1 - y0], "bubbles": int(len(bubbles))})
    quiet_layer.save(MAP_OUT / "kelp-fork-connections.png", optimize=True)

    # The map window is the whole recess: the map fills it and the frame covers what lies beyond its edge.
    wy, wx = np.nonzero(recess)
    out = {
        "name": layout["name"], "biome": layout["biome"], "imageSize": list(MAP_SIZE),
        "contentScale": 1 / layout["coordinates"]["scaleFromLayout"],
        "housingWindow": [int(wx.min()), int(wy.min()), int(wx.max() - wx.min() + 1), int(wy.max() - wy.min() + 1)],
        "nodes": [{"id": n["id"], "depth": n["depth"], "center": n["center"]} for n in layout["nodes"]],
        "routes": routes,
    }
    (MAP_OUT / "kelp-fork-layout.json").write_text(json.dumps(out, indent=1) + "\n", encoding="utf-8")
    print(f"wrote {len(routes)} bubble routes ({sum(r['bubbles'] for r in routes)} bubbles); housing window {out['housingWindow']}")


if __name__ == "__main__":
    main()
