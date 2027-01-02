#!/usr/bin/env python3
"""Draws the apartment facade tiles the town's buildings are clad in.

Our own work: a window, a balcony railing, an air-conditioning unit, a satellite dish and a storey
line, on the sand and beige walls Egyptian blocks are painted. Drawn here rather than cut out of a
photograph so the repository carries nothing third-party that has not been licensed and recorded.

One tile is one bay by one storey (3.5 m by 3.0 m). The wall colour varies per tile so a street does
not look like one building repeated.

Usage:
    facade_tiles.py OUT_DIR
"""
import os
import random
import sys

from PIL import Image, ImageDraw, ImageFilter

SS = 4                      # supersample, then shrink: clean edges without an anti-alias library
SIZE = 256
WALLS = [(214, 196, 168), (206, 188, 172), (196, 186, 160), (212, 190, 178)]


def wall(draw, size, colour, seed):
    random.seed(seed)
    draw.rectangle((0, 0, size, size), fill=colour)
    # a little grain so a flat wall does not read as plastic
    for _ in range(size * 40):
        x = random.randrange(size)
        y = random.randrange(size)
        shade = random.randint(-9, 9)
        draw.point((x, y), fill=(max(0, min(255, colour[0] + shade)),
                                 max(0, min(255, colour[1] + shade)),
                                 max(0, min(255, colour[2] + shade))))


def window(draw, size, x0, y0, x1, y1):
    frame = (238, 236, 230)
    glass = (78, 90, 104)
    draw.rectangle((x0 - size * 0.012, y0 - size * 0.012, x1 + size * 0.012, y1 + size * 0.012), fill=frame)
    draw.rectangle((x0, y0, x1, y1), fill=glass)
    # two panes and a highlight down one edge, so the glass is not a black hole
    mid = (x0 + x1) * 0.5
    draw.line((mid, y0, mid, y1), fill=frame, width=max(1, int(size * 0.008)))
    draw.line((x0 + (x1 - x0) * 0.12, y0, x0 + (x1 - x0) * 0.12, y1),
              fill=(104, 118, 132), width=max(1, int(size * 0.010)))


def balcony(draw, size, x0, x1, y_top):
    rail = (150, 148, 142)
    slab = (226, 220, 210)
    h = size * 0.20
    draw.rectangle((x0 - size * 0.05, y_top, x1 + size * 0.05, y_top + h * 0.16), fill=slab)
    bars = 11
    for i in range(bars):
        bx = x0 - size * 0.04 + (x1 - x0 + size * 0.08) * i / (bars - 1)
        draw.line((bx, y_top + h * 0.16, bx, y_top + h), fill=rail, width=max(1, int(size * 0.010)))
    draw.line((x0 - size * 0.04, y_top + h, x1 + size * 0.04, y_top + h), fill=rail,
              width=max(1, int(size * 0.016)))


def ac_unit(draw, size, x, y, w, h):
    body = (222, 224, 226)
    shadow = (176, 170, 162)
    draw.rectangle((x + size * 0.012, y + size * 0.012, x + w + size * 0.012, y + h + size * 0.012), fill=shadow)
    draw.rectangle((x, y, x + w, y + h), fill=body)
    for i in range(5):
        yy = y + h * (0.2 + 0.14 * i)
        draw.line((x + w * 0.08, yy, x + w * 0.92, yy), fill=(198, 200, 202), width=max(1, int(size * 0.006)))


def dish(draw, size, cx, cy, r):
    draw.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(232, 232, 228), outline=(160, 158, 152),
                 width=max(1, int(size * 0.008)))
    draw.line((cx, cy + r * 0.6, cx, cy + r * 1.9), fill=(150, 148, 142), width=max(1, int(size * 0.008)))


def storey_line(draw, size):
    draw.line((0, size - 1, size, size - 1), fill=(176, 168, 158), width=max(1, int(size * 0.010)))


def tile(path, index, seed):
    random.seed(seed)
    size = SIZE * SS
    image = Image.new("RGB", (size, size), (255, 255, 255))
    draw = ImageDraw.Draw(image)
    wall(draw, size, WALLS[index % len(WALLS)], seed)

    wx0, wy0 = size * 0.30, size * 0.18
    wx1, wy1 = size * 0.70, size * 0.56
    window(draw, size, wx0, wy0, wx1, wy1)

    if index in (0, 3):
        balcony(draw, size, wx0, wx1, wy1 + size * 0.02)
    if index in (1, 3):
        ac_unit(draw, size, size * 0.06, size * 0.10, size * 0.16, size * 0.11)
    if index == 2:
        # shutters: two panels either side of the opening
        for sx in (wx0 - size * 0.10, wx1 + size * 0.02):
            draw.rectangle((sx, wy0, sx + size * 0.08, wy1), fill=(196, 190, 180),
                           outline=(160, 154, 146), width=max(1, int(size * 0.006)))
    if index in (1, 2):
        dish(draw, size, size * 0.80, size * 0.16, size * 0.055)

    storey_line(draw, size)
    image = image.resize((SIZE, SIZE), Image.LANCZOS)
    image = image.filter(ImageFilter.SMOOTH)
    image.save(path)
    print("wrote", path)


def main():
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    for index in range(4):
        tile(os.path.join(out, "facade_tile_%d.png" % (index + 1)), index, 41 + index * 7)


if __name__ == "__main__":
    main()
