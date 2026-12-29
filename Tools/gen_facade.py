# Generates the tileable Alexandrian apartment facade used on the building boxes.
# Drawn here rather than taken from a photograph: every pixel is ours, so there is no
# rights question and nothing of Google's imagery ends up in the build.
import random, math
from PIL import Image, ImageDraw, ImageFilter

W = H = 1024
BAYS = 4
STOREYS = 4
BW, BH = W // BAYS, H // STOREYS

def rnd(seed):
    return random.Random(seed)

img = Image.new("RGB", (W, H), (216, 200, 172))
d = ImageDraw.Draw(img)

# plaster: per-bay tint variation plus fine grain, so four bays do not read as one stamp
for by in range(STOREYS):
    for bx in range(BAYS):
        r = rnd(bx * 97 + by * 31 + 7)
        tint = (r.randint(-14, 10), r.randint(-12, 8), r.randint(-16, 6))
        col = (216 + tint[0], 200 + tint[1], 172 + tint[2])
        d.rectangle([bx * BW, by * BH, bx * BW + BW, by * BH + BH], fill=col)

grain = Image.effect_noise((W, H), 26).convert("L")
img = Image.blend(img, Image.merge("RGB", (grain, grain, grain)), 0.10)

d = ImageDraw.Draw(img)

# storey band and sill line, the horizontal rhythm that makes a block read as apartments
for by in range(STOREYS + 1):
    y = min(H - 1, by * BH)
    d.rectangle([0, max(0, y - 5), W, y + 2], fill=(196, 179, 152))
    d.line([0, y + 3, W, y + 3], fill=(170, 154, 130))

# rain streaks under every sill, thin and vertical, slightly darker than the wall
for i in range(70):
    r = rnd(i * 13 + 3)
    x = r.randint(0, W - 1)
    y0 = r.randint(0, H - 60)
    ln = r.randint(20, 90)
    for k in range(ln):
        a = 0.05 * (1 - k / ln)
        px = img.getpixel((x, min(H - 1, y0 + k)))
        img.putpixel((x, min(H - 1, y0 + k)),
                     (int(px[0] * (1 - a) + 150 * a), int(px[1] * (1 - a) + 138 * a), int(px[2] * (1 - a) + 118 * a)))

d = ImageDraw.Draw(img)

def window(x, y, w, h, r):
    # reveal: a dark inset with a soft blue reflection down one side
    d.rectangle([x - 3, y - 3, x + w + 3, y + h + 3], fill=(178, 162, 136))
    d.rectangle([x, y, x + w, y + h], fill=(38, 42, 48))
    for k in range(w):
        t = k / max(1, w - 1)
        v = int(58 + 34 * math.sin(t * 3.0))
        d.line([x + k, y, x + k, y + h], fill=(v, v + 6, v + 14))
    # mullion and a couple of panes lit differently
    d.line([x + w // 2, y, x + w // 2, y + h], fill=(150, 138, 116))
    if r.random() < 0.45:
        px = x + r.randint(4, max(5, w - 24))
        py = y + r.randint(4, max(5, h - 24))
        d.rectangle([px, py, px + r.randint(14, 26), py + r.randint(14, 26)], fill=(120, 96, 72))
    if r.random() < 0.25:
        # curtain
        cw = r.randint(10, 24)
        side = 0 if r.random() < 0.5 else w - cw
        d.rectangle([x + side, y, x + side + cw, y + h], fill=(198, 186, 162))
    # sill
    d.rectangle([x - 8, y + h + 3, x + w + 8, y + h + 11], fill=(206, 190, 164))

def balcony(x, y, w, h, r):
    # slab under the window, railing in front: the thing that makes these blocks Egyptian
    slab_y = y + h + 6
    d.rectangle([x - 14, slab_y, x + w + 14, slab_y + 10], fill=(200, 184, 158))
    d.rectangle([x - 14, slab_y + 10, x + w + 14, slab_y + 16], fill=(168, 152, 128))
    rail_top = slab_y - 62
    d.line([x - 14, rail_top, x + w + 14, rail_top], fill=(120, 112, 100), width=3)
    bars = max(6, (w + 28) // 9)
    for i in range(bars):
        bx = x - 14 + i * (w + 28) / bars
        d.line([bx, rail_top, bx, slab_y], fill=(132, 124, 112), width=2)
    # laundry on some balconies
    if r.random() < 0.3:
        for i in range(r.randint(2, 4)):
            lx = x + r.randint(0, w - 20)
            d.rectangle([lx, rail_top + 4, lx + r.randint(8, 16), rail_top + r.randint(18, 34)],
                        fill=(r.randint(150, 230), r.randint(150, 230), r.randint(150, 230)))

def ac_unit(x, y, r):
    w, h = 30, 22
    d.rectangle([x, y, x + w, y + h], fill=(226, 224, 214))
    d.rectangle([x, y, x + w, y + 3], fill=(200, 198, 188))
    d.line([x + 4, y + h - 5, x + w - 4, y + h - 5], fill=(170, 168, 160))

def dish(x, y, r):
    rad = 13
    d.ellipse([x, y, x + rad * 2, y + rad * 1.6], fill=(214, 212, 206), outline=(160, 158, 152))
    d.line([x + rad, y + rad, x + rad, y + rad + 14], fill=(120, 118, 112), width=2)

for by in range(STOREYS):
    for bx in range(BAYS):
        r = rnd(bx * 41 + by * 733 + 11)
        w = int(BW * r.uniform(0.40, 0.50))
        h = int(BH * r.uniform(0.42, 0.50))
        x = bx * BW + (BW - w) // 2 + r.randint(-6, 6)
        y = by * BH + int(BH * 0.20) + r.randint(-5, 5)
        window(x, y, w, h, r)
        if r.random() < 0.55:
            balcony(x, y, w, h, r)
        if r.random() < 0.30:
            ac_unit(x + w + 10 if r.random() < 0.5 else x - 40, y + r.randint(0, h // 2), r)
        if r.random() < 0.18:
            dish(x + w + 6, y - 26, r)

# ground floor: shops, shutters, a darker plinth, so the bottom of the block is not four more flats
gy = (STOREYS - 1) * BH
d.rectangle([0, gy, W, H], fill=(198, 184, 160))
for bx in range(BAYS):
    r = rnd(bx * 311 + 5)
    x0 = bx * BW + 12
    x1 = bx * BW + BW - 12
    top = gy + 46
    shut = r.random() < 0.5
    d.rectangle([x0, top, x1, H - 8], fill=(88, 86, 82) if shut else (46, 50, 56))
    if shut:
        for yy in range(top, H - 8, 7):
            d.line([x0, yy, x1, yy], fill=(104, 102, 98))
    else:
        d.rectangle([x0, top, x1, top + 26], fill=(70, 74, 84))
        d.rectangle([x0 + 6, top + 30, x1 - 6, H - 12], fill=(120, 112, 96))
    # signboard above the shop
    d.rectangle([x0 - 4, top - 26, x1 + 4, top - 2],
                fill=(r.randint(90, 170), r.randint(60, 120), r.randint(50, 100)))
d.rectangle([0, H - 8, W, H], fill=(150, 138, 118))

img = img.filter(ImageFilter.SMOOTH)
out = "/workspace/train-slice/Assets/Textures/facade_alex.png"
img.save(out)
print("wrote", out, img.size)
