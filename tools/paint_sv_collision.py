import argparse
from PIL import Image

SOLID_IDS = {0, 2, 21, 22, 24, 26}

parser = argparse.ArgumentParser()
parser.add_argument("tile_ids")
parser.add_argument("collision")
parser.add_argument("--rooms", nargs="+", required=True, help="side-view rooms as x,y")
parser.add_argument("--room-size", default="10,8", help="cells per room")
args = parser.parse_args()

ids = Image.open(args.tile_ids).convert("RGBA")
mask = Image.open(args.collision).convert("RGB")
cells_x, cells_y = (int(v) for v in args.room_size.split(","))

for room in args.rooms:
    rx, ry = (int(v) for v in room.split(","))
    for cy in range(cells_y):
        for cx in range(cells_x):
            x, y = rx * cells_x + cx, ry * cells_y + cy
            r, g, _, _ = ids.getpixel((x, y))
            colour = (255, 255, 255) if (r + g * 256) in SOLID_IDS else (0, 0, 0)
            mask.paste(colour, (x * 16, y * 16, x * 16 + 16, y * 16 + 16))

mask.save(args.collision)