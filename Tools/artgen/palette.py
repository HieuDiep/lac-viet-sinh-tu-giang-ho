"""Shared colour palette atlas for every in-house low-poly prop.

8 x 8 swatches, 32 px each -> 256 x 256 PNG. Colours follow Docs/ART_STYLE.md:
jade bay water, bamboo greens, warm limestone grey, ironwood brown, lacquer red, terracotta tiles.
Change a colour here, re-run build_all.py, and every prop updates (UVs only reference swatch slots).
"""
from __future__ import annotations

GRID = 8
CELL = 32

# row-major: (name, hex)
SWATCHES = [
    # row 0 - bamboo & foliage
    ("bamboo_dark", "#3d6a2c"), ("bamboo_mid", "#5f9236"), ("bamboo_light", "#8fbb4c"), ("bamboo_node", "#c9c46c"),
    ("leaf_dark", "#2d5a2e"), ("leaf_mid", "#4c8a3c"), ("leaf_light", "#80b452"), ("grass", "#6ca444"),
    # row 1 - limestone karst, ground
    ("rock_dark", "#5b5852"), ("rock_mid", "#857f75"), ("rock_light", "#a8a194"), ("rock_wet", "#3f4a47"),
    ("moss", "#47783a"), ("moss_light", "#6b9c48"), ("sand", "#d9c99e"), ("mud", "#7a684c"),
    # row 2 - wood & roof
    ("wood_dark", "#4a2d1c"), ("wood_mid", "#6f4527"), ("wood_light", "#9c6b3f"), ("lacquer_red", "#a6302a"),
    ("gold", "#c9a23a"), ("roof_tile", "#8c3e28"), ("roof_tile_dark", "#682c1d"), ("roof_ridge", "#b5563c"),
    # row 3 - walls, cloth
    ("plaster", "#e9ddc2"), ("plaster_shadow", "#c8b893"), ("brick", "#9b4a31"), ("stone_base", "#7e7a71"),
    ("thatch", "#caa661"), ("straw_dark", "#9a7a40"), ("indigo", "#2e3d6b"), ("cloth_brown", "#6b4a2e"),
    # row 4 - water & misc
    ("water_deep", "#0f5b63"), ("water_shallow", "#2fa39a"), ("foam", "#e8f4ef"), ("bronze", "#8a6a2e"),
    ("bronze_dark", "#5a4520"), ("ceramic_blue", "#3a5f8a"), ("ceramic_white", "#e8e6dc"), ("charcoal", "#2a2623"),
    # row 5 - costume cloth (T-042)
    ("cloth_indigo_light", "#4a5f9a"), ("cloth_red", "#b23a2e"), ("cloth_ochre", "#b07a3a"), ("cloth_black", "#26221f"),
    ("cloth_cream", "#efe4c8"), ("sash_green", "#3f8a5a"), ("sash_pink", "#d77a8a"), ("cloth_umber", "#7a4b2a"),
    # row 6 - beasts (T-046)
    ("fur_orange", "#d27a2c"), ("fur_white", "#f0e6d2"), ("hide_grey", "#55524d"), ("fur_brown", "#7c5636"),
    ("scale_green", "#557f3b"), ("scale_jade", "#2c8c80"), ("horn_ivory", "#d8cdaa"), ("eye_yellow", "#efc63e"),
]

_NAME_TO_INDEX = {n: i for i, (n, _) in enumerate(SWATCHES)}


def uv_of(name: str):
    if name not in _NAME_TO_INDEX:
        raise KeyError(f"unknown palette colour '{name}'")
    i = _NAME_TO_INDEX[name]
    col, row = i % GRID, i // GRID
    # OBJ/Unity UV origin is bottom-left; row 0 is the top row of the image.
    return [(col + 0.5) / GRID, 1.0 - (row + 0.5) / GRID]


def hex_to_rgb(h: str):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def write_png(path: str):
    from PIL import Image

    size = GRID * CELL
    img = Image.new("RGB", (size, size), hex_to_rgb("#ff00ff"))  # magenta = unused slot
    px = img.load()
    for i, (_, hx) in enumerate(SWATCHES):
        col, row = i % GRID, i // GRID
        rgb = hex_to_rgb(hx)
        for y in range(row * CELL, (row + 1) * CELL):
            for x in range(col * CELL, (col + 1) * CELL):
                px[x, y] = rgb
    img.save(path)


def write_mtl(path: str, texture: str = "LacViet_Palette.png"):
    with open(path, "w", newline="\n") as fh:
        fh.write("# LAC VIET shared palette material\n")
        fh.write(f"newmtl LacViet_Palette\nKd 1 1 1\nmap_Kd {texture}\n")
