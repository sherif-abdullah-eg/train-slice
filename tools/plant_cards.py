#!/usr/bin/env python3
"""Draw the plant cards the farm uses for its crops and its verge.

Alpha cards are how a field is done: one image of a clump of wheat, drawn with its own alpha, placed
a few thousand times at different rotations and sizes. Geometry stalks cannot reach this density, and
a photo cut-out of a single plant cannot give the variation a field needs.

Everything here is drawn by this script, so it is our own work and carries no third-party licence.
The colours are taken from the delta in the dry season: straw gold with a green base, olive-green
verge grass, and date palm fronds dark on top and dusty underneath.
"""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter

OUT = "/workspace/train-slice/Assets/Textures/plants"
SS = 4  # supersample factor


def lerp(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(len(a)))


def blade(draw, x0, y0, x1, y1, bend, width0, width1, colour, alpha=255):
    """A tapered curved blade from (x0,y0) to (x1,y1), bending by `bend` sideways."""
    steps = 14
    left, right = [], []
    for i in range(steps + 1):
        t = i / steps
        x = x0 + (x1 - x0) * t + bend * math.sin(t * math.pi) * (1 - t * 0.4)
        y = y0 + (y1 - y0) * t
        w = width0 + (width1 - width0) * t
        dx, dy = (x1 - x0), (y1 - y0)
        length = math.hypot(dx, dy) or 1.0
        nx, ny = -dy / length, dx / length
        left.append((x + nx * w * 0.5, y + ny * w * 0.5))
        right.append((x - nx * w * 0.5, y - ny * w * 0.5))
    draw.polygon(left + right[::-1], fill=colour + (alpha,))


def wheat(path, seed, stems=22, size=1024, green_base=True):
    random.seed(seed)
    W = size * SS
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    base = (W * 0.5, W * 0.99)

    for i in range(stems):
        sx = base[0] + random.uniform(-0.26, 0.26) * W
        height = random.uniform(0.58, 0.94) * W
        tipx = sx + random.uniform(-0.10, 0.10) * W
        tipy = base[1] - height
        bend = random.uniform(-0.05, 0.05) * W
        # the stem, green at the root and straw at the ear
        stem = (196, 176, 96) if not green_base else lerp((118, 132, 62), (206, 186, 104), 0.35)
        blade(d, sx, base[1], tipx, tipy, bend, 0.016 * W, 0.007 * W, stem)
        # two leaves partway up, darker
        for k in (0.18, 0.34, 0.52):
            ly = base[1] - height * k
            lx = sx + (tipx - sx) * k + bend * math.sin(k * math.pi)
            side = -1 if random.random() < 0.5 else 1
            blade(d, lx, ly, lx + side * random.uniform(0.06, 0.13) * W, ly - random.uniform(0.10, 0.22) * W,
                  side * 0.03 * W, 0.008 * W, 0.001 * W, lerp((104, 118, 54), (146, 148, 74), random.random()))
        # the ear: grains down both sides of the top fifth, then awns
        ear_len = random.uniform(0.13, 0.19) * W
        grains = 26
        for g in range(grains):
            t = g / (grains - 1)
            gx = tipx + (tipx - sx) * 0.02 + random.uniform(-0.004, 0.004) * W
            gy = tipy + ear_len * t
            for side in (-1, 1):
                gxp = gx + side * 0.012 * W * (1 - t * 0.35)
                gy2 = gy + random.uniform(-0.002, 0.002) * W
                rx, ry = 0.0072 * W, 0.0135 * W
                shade = lerp((214, 190, 108), (232, 212, 138), random.random())
                d.ellipse([gxp - rx, gy2 - ry, gxp + rx, gy2 + ry], fill=shade + (255,))
        for a in range(12):
            ax = tipx + random.uniform(-0.012, 0.012) * W
            blade(d, ax, tipy + ear_len * 0.6, ax + random.uniform(-0.03, 0.03) * W, tipy - random.uniform(0.02, 0.06) * W,
                  0, 0.0016 * W, 0.0004 * W, (222, 202, 132))

    img = img.resize((size, size), Image.LANCZOS)
    img.save(path)
    print("wrote", path)


def grass(path, seed, blades=44, size=512, dry=0.5):
    random.seed(seed)
    W = size * SS
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    base_y = W * 0.99
    for i in range(blades):
        sx = W * 0.5 + random.uniform(-0.30, 0.30) * W
        h = random.uniform(0.35, 0.92) * W
        tipx = sx + random.uniform(-0.20, 0.20) * W
        col = lerp((92, 104, 48), (176, 164, 96), random.random() * dry + (1 - dry) * 0.2)
        blade(d, sx, base_y, tipx, base_y - h, random.uniform(-0.06, 0.06) * W,
              0.014 * W, 0.0018 * W, col)
    img = img.resize((size, size), Image.LANCZOS)
    img.save(path)
    print("wrote", path)


def palm_frond(path, seed, size=1024):
    """A date palm frond: a rachis with leaflets either side, drooping at the tip."""
    random.seed(seed)
    W = size * SS
    H = W
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # the frond runs from the bottom centre up and over
    x0, y0 = W * 0.5, H * 0.99
    x1, y1 = W * 0.5, H * 0.10
    curve = 0.14 * W

    def spine(t):
        x = x0 + curve * math.sin(t * math.pi * 0.85) * t
        y = y0 + (y1 - y0) * t
        return x, y

    # rachis
    pts = [spine(i / 40) for i in range(41)]
    for i in range(len(pts) - 1):
        d.line([pts[i], pts[i + 1]], fill=(96, 104, 56, 255), width=int(0.008 * W))

    leaflets = 34
    for i in range(leaflets):
        t = 0.06 + 0.92 * i / (leaflets - 1)
        bx, by = spine(t)
        length = (0.46 - 0.20 * t) * W * random.uniform(0.85, 1.15)
        for side in (-1, 1):
            droop = 0.22 + 0.35 * t
            tx = bx + side * length * 0.55
            ty = by + length * droop
            top = lerp((72, 92, 44), (108, 124, 58), random.random())
            blade(d, bx, by, tx, ty, side * 0.03 * W, 0.016 * W, 0.0022 * W, top)
    img = img.resize((size, size), Image.LANCZOS)
    img.save(path)
    print("wrote", path)


def main():
    os.makedirs(OUT, exist_ok=True)
    wheat(os.path.join(OUT, "wheat_a.png"), seed=11)
    wheat(os.path.join(OUT, "wheat_b.png"), seed=27, stems=10)
    wheat(os.path.join(OUT, "wheat_c.png"), seed=53, stems=16)
    # dry is the share of straw in the tuft. At 0.5 and 0.75 the verge came out straw next to a
    # green bank, which reads as dead grass in a country where the banks are grazed green.
    grass(os.path.join(OUT, "grass_a.png"), seed=5, dry=0.32)
    grass(os.path.join(OUT, "grass_b.png"), seed=9, blades=34, dry=0.45)
    palm_frond(os.path.join(OUT, "frond_a.png"), seed=3)


if __name__ == "__main__":
    main()
