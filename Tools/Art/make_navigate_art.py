"""Navigate (Branching Descent) art: the supplied Kelp Fork map layers, the Navigate housing opened along its recess, and one highlight layer per route.

Sources (supplied by the project owner, Docs/UIThemes/TackleApparatusConcept/NavigateKelpFork/Sources):
  Kelp Fork - Background.png        the biome painting, 2000 x 7675, the map's bottom layer
  Kelp Fork - Connections.png       the fixed dashed routes, transparent, the same size and placement
  Kelp Fork - With Connections.png  the two together, the alignment reference
  Kelp Fork - Layout.json           each node's authored centre (image pixels, top-left origin) and the 42 links
  Navigate Machine - Recessed Interior v3.png  the Navigate machine housing with a painted, opaque recessed interior
                                    (1739 x 904, the Landing size)

Outputs (Assets/UIThemes/TackleApparatus/Art/Navigate/):
  navigate-machine.png              the housing with its recess opened: the flat recess floor is cut away so the map shows
                                    through, the recess's painted inner shadow is kept as a translucent darkening over the map's
                                    edge, and the frame, clamps and rivets stay opaque
  KelpFork/kelp-fork-background.png, KelpFork/kelp-fork-connections.png   the two layers, byte for byte
  KelpFork/Routes/route-<from>-<to>.png   one link's own dashes, cut from the connector layer: white, the connector's alpha,
                                    cropped; tinted in the game, so a selected or travelled link lights along its own dashes
  KelpFork/kelp-fork-layout.json    node centres and each route's crop rectangle (image pixels), read by DescentMapSetup

Checks before writing: every image has the expected size; the background under the connector layer reproduces the composite
(the layers line up); the layout's links are exactly the game's Kelp Fork template (the setup re-checks against the asset);
and every dash belongs to exactly one link's evenly spaced chain of dashes.
Deterministic. Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_navigate_art.py
"""
import json
import shutil
import sys
from pathlib import Path

import numpy as np
from PIL import Image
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
PAD = 2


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
    owners = np.concatenate([[-1], owners])

    OUT.mkdir(parents=True, exist_ok=True); MAP_OUT.mkdir(parents=True, exist_ok=True)
    if ROUTES_OUT.exists():
        for old in ROUTES_OUT.glob("route-*.png"):
            old.unlink()
    ROUTES_OUT.mkdir(parents=True, exist_ok=True)
    opened, recess = open_recess(housing)
    opened.save(OUT / "navigate-machine.png", optimize=True)
    shutil.copyfile(SOURCES / "Kelp Fork - Background.png", MAP_OUT / "kelp-fork-background.png")
    shutil.copyfile(SOURCES / "Kelp Fork - Connections.png", MAP_OUT / "kelp-fork-connections.png")

    routes = []
    for li, (a, b) in enumerate(links):
        members = np.nonzero(owners == li)[0]
        if len(members) < 3:
            fail(f"link {a}-{b} has {len(members)} dashes")
        mask = np.isin(labels, members)
        ys, xs = np.nonzero(mask)
        x0, x1 = max(0, xs.min() - PAD), min(MAP_SIZE[0], xs.max() + 1 + PAD)
        y0, y1 = max(0, ys.min() - PAD), min(MAP_SIZE[1], ys.max() + 1 + PAD)
        crop = np.zeros((y1 - y0, x1 - x0, 4), np.uint8)
        crop[..., :3] = 255
        crop[..., 3] = np.where(mask[y0:y1, x0:x1], alpha[y0:y1, x0:x1], 0)
        name = f"route-{a}-{b}"
        Image.fromarray(crop, "RGBA").save(ROUTES_OUT / (name + ".png"), optimize=True)
        routes.append({"from": a, "to": b, "sprite": name, "rect": [int(x0), int(y0), int(x1 - x0), int(y1 - y0)], "dashes": int(len(members))})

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
    print(f"wrote {len(routes)} routes; housing window {out['housingWindow']}")


if __name__ == "__main__":
    main()
