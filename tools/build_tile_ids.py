"""
Turns a ripped map image into the two files the game reads: a tile atlas and a tile-id map.

Usage, from anywhere (paths are found from this script's place in tools/):

    python3 tools/build_tile_ids.py overworld
    python3 tools/build_tile_ids.py overworld -xc FF0000 00FF00

  reads    assets/maps/overworld.png
  writes   assets/maps/tiles/overworld-atlas.png     every distinct 16x16 tile, 32 per row
           assets/maps/tiles/overworld-tile_ids.png  one pixel per map cell, id = R + G*256

Two layouts are understood, and the script works out which from the image's width:
  - with a 1-px grid line around every room (161 px per room + 1), like overworld.png (Mister Mike)
  - rooms packed edge to edge (160 px per room), like tail_cave.png (direct rip from game)

If the two output files already exist they are used:
  - the old atlas is loaded first, so every tile keeps its id. Every JSON table (interactive,
    terrain, animated) is keyed by tile id, so renumbering would break every label. Extra atlas
    tiles that aren't on the map (like the dug hole) are kept too. New tiles go at the end.
  - the old tile-id map sets how many cells to read (so rooms drawn below the map, like the
    overworld's alternate rooms, are skipped), and the script reports which cells changed.

-xc / --extra-colors adds solid-color tiles (6-digit hex, with or without #) to the atlas,
e.g. a marker to paint with in an editor. Colours already in the atlas are reported, not
added twice. Quote any color that starts with #, or the shell treats the rest as a comment.

If they don't exist, they are created: ids start at 0 and the map size comes from ROOMS
below, or from how many whole rooms fit in the image.

Needs Pillow and NumPy:  pip install pillow numpy
"""
import argparse
import os
import re
import sys

import numpy as np
from PIL import Image

TILE = 16
ROOM_TILES = (10, 8)   # tiles per room, x and y (a Game Boy screen is 160x128 px)
COLS = 32              # atlas tiles per row (InteractiveTiles.AtlasColumns)

# Rooms across and down for maps whose image holds more than the map itself. Only used when
# there's no old tile-id map to copy the size from.
ROOMS = {"overworld": (16, 16)}

# Project root = the folder above tools/.
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MAPS = os.path.join(ROOT, "assets", "maps")
TILES = os.path.join(MAPS, "tiles")


ROOM_PX = (ROOM_TILES[0] * TILE, ROOM_TILES[1] * TILE)
GRID = 0   # px of grid line before each room: 1 or 0, set by detect_grid()


def detect_grid(img_w):
    """1 if the image has a 1-px line around each room (width = rooms*161 + 1), else 0."""
    if (img_w - 1) % (ROOM_PX[0] + 1) == 0:
        return 1
    if img_w % ROOM_PX[0] == 0:
        return 0
    sys.exit(f"Image width {img_w} isn't whole rooms of {ROOM_PX[0]} px, with or without grid lines.")


def room_stride():
    """Pixels from one room's top-left to the next: the room plus its grid line, if any."""
    return ROOM_PX[0] + GRID, ROOM_PX[1] + GRID


def cell_origin(tx, ty):
    """Top-left pixel of map cell (tx, ty) in the ripped image."""
    sx, sy = room_stride()
    rx, cx = divmod(tx, ROOM_TILES[0])
    ry, cy = divmod(ty, ROOM_TILES[1])
    return GRID + rx * sx + cx * TILE, GRID + ry * sy + cy * TILE


def map_size_in_cells(img_w, img_h, rooms=None):
    """How many cells wide and tall the map is. Counts whole rooms that fit, unless given."""
    sx, sy = room_stride()
    rw, rh = rooms or ((img_w - GRID) // sx, (img_h - GRID) // sy)
    return rw * ROOM_TILES[0], rh * ROOM_TILES[1]


def slot_box(i, cols):
    """Pixel box (x0, y0, x1, y1) of atlas slot i."""
    x, y = (i % cols) * TILE, (i // cols) * TILE
    return x, y, x + TILE, y + TILE


def load_atlas(path, cols):
    """Old atlas tiles as a list of RGB arrays. The list ends at the last non-empty slot."""
    if not path or not os.path.exists(path):
        return []
    atlas = np.array(Image.open(path).convert("RGBA"))
    rows = atlas.shape[0] // TILE
    tiles = []
    for i in range(rows * cols):
        x0, y0, x1, y1 = slot_box(i, cols)
        tiles.append(atlas[y0:y1, x0:x1])
    # Drop empty (fully transparent) slots at the end, so new tiles fill the first free one.
    while tiles and not tiles[-1][..., 3].any():
        tiles.pop()
    return [t[..., :3] for t in tiles]


def read_ids(path):
    """A tile-id map as a 2D int array (R + G*256)."""
    px = np.array(Image.open(path).convert("RGB")).astype(int)
    return px[..., 0] | (px[..., 1] << 8)


def hex_color(text):
    """argparse type: '#FF0000' or 'ff0000' -> 'FF0000'. Rejects anything else."""
    value = text.lstrip("#").upper()
    if not re.fullmatch(r"[0-9A-F]{6}", value):
        raise argparse.ArgumentTypeError(f"{text!r} isn't a 6-digit hex color like FF0000")
    return value


def parse_args():
    parser = argparse.ArgumentParser(
        description="Turn a ripped map image into a tile atlas and a tile-id map.",
        epilog="Example: python3 tools/build_tile_ids.py overworld -xc FF0000 00FF00")
    parser.add_argument("map", help='map name, e.g. "overworld" (reads assets/maps/<map>.png)')
    parser.add_argument("-xc", "--extra-colors", "-extracolors", dest="extra_colors",
                        nargs="+", type=hex_color, default=[], metavar="HEX",
                        help="solid-color tiles to add to the atlas, e.g. FF0000 00FF00")
    return parser.parse_args()


def main():
    global GRID
    args = parse_args()
    map_id = os.path.splitext(os.path.basename(args.map))[0]   # "overworld.png" works too
    map_path = os.path.join(MAPS, f"{map_id}.png")
    atlas_path = os.path.join(TILES, f"{map_id}-atlas.png")
    ids_path = os.path.join(TILES, f"{map_id}-tile_ids.png")
    if not os.path.exists(map_path):
        sys.exit(f"No map image at {map_path}")

    tiles = load_atlas(atlas_path, COLS)
    print(f"Kept {len(tiles)} tiles from {atlas_path}" if tiles else "No atlas yet: numbering from 0")
    old = read_ids(ids_path) if os.path.exists(ids_path) else None

    # The lookup: a tile's raw pixel bytes -> its id. Two tiles are "the same" only if every
    # pixel matches, so bytes make a fast, exact dictionary key.
    lookup = {}
    for i, t in enumerate(tiles):
        lookup.setdefault(t.tobytes(), i)   # setdefault: if the old atlas has a duplicate, keep the first id

    img = np.array(Image.open(map_path).convert("RGB"))
    GRID = detect_grid(img.shape[1])
    if old is not None:                      # same size as before
        h, w = old.shape
    else:
        w, h = map_size_in_cells(img.shape[1], img.shape[0], ROOMS.get(map_id))
    ids = np.zeros((h, w), dtype=int)
    added = []
    for ty in range(h):
        for tx in range(w):
            x, y = cell_origin(tx, ty)
            t = img[y:y + TILE, x:x + TILE]
            if t.shape[:2] != (TILE, TILE):
                sys.exit(f"Cell ({tx},{ty}) runs off the image: check ROOMS and the grid layout.")
            key = t.tobytes()
            # If the old id map's tile here still looks the same, keep that id. This matters
            # when the atlas has two slots with identical art on purpose (same look,
            # different behaviour): the lookup alone would always pick the first one.
            if old is not None and old[ty, tx] < len(tiles) \
                    and tiles[old[ty, tx]].tobytes() == key:
                ids[ty, tx] = old[ty, tx]
                continue
            if key not in lookup:              # a tile we've never seen: give it the next id
                lookup[key] = len(tiles)
                tiles.append(t.copy())
                added.append((lookup[key], tx, ty))
            ids[ty, tx] = lookup[key]

    for hexcol in args.extra_colors:
        rgb = [int(hexcol[k:k + 2], 16) for k in (0, 2, 4)]
        t = np.full((TILE, TILE, 3), rgb, dtype=np.uint8)
        if t.tobytes() in lookup:
            print(f"#{hexcol} is already tile #{lookup[t.tobytes()]}")
        else:
            lookup[t.tobytes()] = len(tiles)
            tiles.append(t)
            print(f"#{hexcol} added as tile #{len(tiles) - 1}")

    # Write the atlas: enough rows for every tile, transparent where there's none.
    rows = -(-len(tiles) // COLS)   # ceiling division
    atlas = np.zeros((rows * TILE, COLS * TILE, 4), dtype=np.uint8)
    for i, t in enumerate(tiles):
        x0, y0, x1, y1 = slot_box(i, COLS)
        atlas[y0:y1, x0:x1, :3] = t
        atlas[y0:y1, x0:x1, 3] = 255

    # Write the ids: low byte in R, high byte in G. PNG is lossless, so the numbers survive.
    out = np.zeros((h, w, 3), dtype=np.uint8)
    out[..., 0] = ids & 0xFF
    out[..., 1] = ids >> 8

    # Check before saving: rebuild every cell from atlas + ids and compare with the image.
    for ty in range(h):
        for tx in range(w):
            x, y = cell_origin(tx, ty)
            x0, y0, x1, y1 = slot_box(ids[ty, tx], COLS)
            if not np.array_equal(atlas[y0:y1, x0:x1, :3], img[y:y + TILE, x:x + TILE]):
                sys.exit(f"Round-trip mismatch at cell ({tx},{ty}); nothing was written.")

    os.makedirs(TILES, exist_ok=True)
    Image.fromarray(atlas, "RGBA").save(atlas_path)
    Image.fromarray(out, "RGB").save(ids_path)
    print(f"Wrote {atlas_path} ({len(tiles)} tiles) and {ids_path} ({w}x{h} cells)")

    # Listing every tile is only useful when a few were added to an existing atlas.
    if added and len(added) <= 20:
        for i, tx, ty in added:
            print(f"  new tile #{i}, first seen at cell ({tx},{ty}), room {(tx // ROOM_TILES[0], ty // ROOM_TILES[1])}")
    elif added:
        print(f"  {len(added)} new tiles, #{added[0][0]} to #{added[-1][0]}")

    if old is not None:
        changed = {}
        for ty, tx in zip(*np.nonzero(old != ids)):
            changed.setdefault((int(old[ty, tx]), int(ids[ty, tx])), []).append((int(tx), int(ty)))
        if not changed:
            print("No cells changed since the old id map.")
        else:
            print(f"{sum(len(v) for v in changed.values())} cells changed since the old id map:")
        for (o, n), cells in sorted(changed.items(), key=lambda kv: -len(kv[1])):
            more = "" if len(cells) <= 4 else f" and {len(cells) - 4} more"
            print(f"  #{o} -> #{n}: {len(cells)} cells, e.g. {cells[:4]}{more}")
        if changed:
            print("Check those tiles' terrain / animated / interactive labels still fit.")


if __name__ == "__main__":
    main()
