"""Writes Board/stock.json: how each catalogue item hangs on the Tackle Shop board.

Every entry gives the item's sprite (relative to Art/Shop/, no extension), its size in board pixels (the 1060 x 1484 board
from the Hanging Shop Pack), its Unity pivot (the eye that rests on the nail) and where that eye sits relative to its
slot: x from the slot centre, y below the nail row's centre (board y 372). The three hooks come straight from the pack's
Layout.json. Rods and reels have no board art yet; until it is supplied they reuse their older hanging art from Hanging/
(items.json, drawn at twice the 1920 x 1080 stage), marked "interim": true.

Run: .local-tools/earshot/venv/Scripts/python.exe -I Tools/Art/make_shop_board_stock.py <project root>
"""
import json
import sys
from pathlib import Path

ROOT = Path(sys.argv[1] if len(sys.argv) > 1 else ".")
SHOP = ROOT / "Assets/UIThemes/TackleApparatus/Art/Shop"
BOARD_SCALE = 720 / 1060  # stage pixels per board pixel
NAIL_ROW = 372
HOOK_IDS = {"barbed": "barbed_hook", "living": "living_hook", "twinfang": "twinfang_hook"}


def main():
    layout = json.loads((SHOP / "Board/layout.json").read_text(encoding="utf-8"))
    hanging = json.loads((SHOP / "Hanging/items.json").read_text(encoding="utf-8"))
    slots = layout["slotCenters"]
    entries = []
    for index, hook in enumerate(layout["hooks"]):
        x, y, w, h = hook["bounds"]
        entries.append({"id": HOOK_IDS[hook["id"]], "sprite": "Board/Hooks/" + hook["id"], "size": [w, h],
                        "pivot": hook["unityPivot"],
                        "eye": [hook["eyeCenter"][0] - slots[index], hook["eyeCenter"][1] - NAIL_ROW], "interim": False})
    for item in hanging["items"]:
        if item["id"].endswith("_hook"):
            continue
        w, h = (round(s * item["pixel"] / BOARD_SCALE, 2) for s in item["size"])
        entries.append({"id": item["id"], "sprite": "Hanging/item-" + item["id"], "size": [w, h],
                        "pivot": [item["eye"][0], round(1 - item["eye"][1], 4)], "eye": [0, 40], "interim": True})
    (SHOP / "Board/stock.json").write_text(json.dumps({"items": entries}, indent=2) + "\n", encoding="utf-8")
    print(len(entries), "items")


if __name__ == "__main__":
    main()
