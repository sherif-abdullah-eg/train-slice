"""Draw the cab's surface textures.

The cab was flat-coloured boxes. These are the surfaces that make it read as a real cab: laminate
with grain, a padded wall with seams, black panels carrying drawn gauges and switches with engraved
labels, two displays, a radio face, leather for the seat. Drawn here rather than photographed so
every panel's layout is ours to place, and written into Assets/Resources/cab so the player can load
them at runtime with Resources.Load.
"""
import math, os, random
from PIL import Image, ImageDraw, ImageFilter

OUT = "/workspace/train-slice/Assets/Resources/cab"
os.makedirs(OUT, exist_ok=True)
random.seed(7)


def noise(size, amount, blur=0.0):
    w, h = size
    im = Image.new("L", size)
    px = im.load()
    for y in range(h):
        for x in range(w):
            px[x, y] = 128 + int(random.uniform(-amount, amount))
    if blur:
        im = im.filter(ImageFilter.GaussianBlur(blur))
    return im


def grain(size=(1024, 1024), streak=0.0, warm=(0.60, 0.40, 0.24), contrast=16):
    """Laminate or painted metal: a flat colour with fine noise and long soft streaks."""
    w, h = size
    im = Image.new("RGB", size, tuple(int(c * 255) for c in warm))
    px = im.load()
    n = noise(size, contrast, 1.2)
    np_ = n.load()
    # wood grain: long, low-contrast waves running across the panel
    for y in range(h):
        for x in range(w):
            wave = math.sin(x * 0.9 + math.sin(y * 0.012) * 6.0) * streak
            wave += math.sin(x * 0.23 + y * 0.004) * streak * 0.6
            d = (np_[x, y] - 128) * 0.35 + wave
            r, g, b = px[x, y]
            px[x, y] = (max(0, min(255, int(r + d))),
                        max(0, min(255, int(g + d * 0.85))),
                        max(0, min(255, int(b + d * 0.7))))
    # a satin sheen across the top, as if lit from the windscreen
    sheen = Image.new("L", size, 0)
    sp = sheen.load()
    for y in range(h):
        v = int(46 * max(0.0, 1.0 - abs(y - h * 0.32) / (h * 0.55)))
        for x in range(w):
            sp[x, y] = v
    im = Image.composite(Image.new("RGB", size, (255, 250, 240)), im, sheen.point(lambda v: int(v * 0.55)))
    return im


def panel(size, base=(18, 18, 20)):
    im = Image.new("RGB", size, base)
    d = ImageDraw.Draw(im)
    n = noise(size, 10, 1.0)
    im = Image.composite(im, Image.new("RGB", size, (28, 28, 31)), n.point(lambda v: 128 - v))
    return im


def gauge(d, cx, cy, r, label, maximum, unit="", red_from=0.82, colour=(238, 236, 230)):
    """One round dial: bezel, black face, ticks, numbers, red needle, glass highlight."""
    # bezel
    d.ellipse([cx - r - 6, cy - r - 6, cx + r + 6, cy + r + 6], fill=(96, 96, 100))
    d.ellipse([cx - r - 3, cy - r - 3, cx + r + 3, cy + r + 3], fill=(150, 150, 156))
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(12, 12, 14))
    a0, a1 = math.radians(210), math.radians(-30)
    # ticks and numbers
    for i in range(11):
        t = i / 10.0
        a = a0 + (a1 - a0) * t
        long_tick = i % 2 == 0
        r0 = r * (0.80 if long_tick else 0.87)
        x0, y0 = cx + math.cos(a) * r0, cy - math.sin(a) * r0
        x1, y1 = cx + math.cos(a) * r * 0.95, cy - math.sin(a) * r * 0.95
        d.line([x0, y0, x1, y1], fill=colour, width=3 if long_tick else 2)
        if long_tick:
            vx = cx + math.cos(a) * r * 0.66
            vy = cy - math.sin(a) * r * 0.66
            txt = str(int(maximum * t))
            d.text((vx - 3 * len(txt), vy - 5), txt, fill=colour)
    # the red arc at the top of the scale
    d.arc([cx - r * 0.95, cy - r * 0.95, cx + r * 0.95, cy + r * 0.95],
          -30, -30 + 60 * (1 - red_from) * 6, fill=(190, 40, 36), width=5)
    # needle
    a = a0 + (a1 - a0) * 0.34
    d.line([cx, cy, cx + math.cos(a) * r * 0.78, cy - math.sin(a) * r * 0.78], fill=(214, 60, 44), width=4)
    d.ellipse([cx - 6, cy - 6, cx + 6, cy + 6], fill=(70, 70, 74))
    d.text((cx - 4 * len(label), cy + r * 0.42), label, fill=colour)
    if unit:
        d.text((cx - 3 * len(unit), cy + r * 0.60), unit, fill=(180, 178, 172))


def make_gauges():
    size = (1024, 512)
    im = panel(size)
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, size[0] - 1, size[1] - 1], outline=(58, 58, 62), width=4)
    names = [("SPEED", 140, "km/h"), ("AMPS", 1200, "A"), ("AIR BRAKE", 10, "bar"), ("VOLTS", 150, "V")]
    for i, (name, mx, unit) in enumerate(names):
        cx = 128 + i * 256
        gauge(d, cx, 210, 96, name, mx, unit)
    # engraved label strip along the bottom, and two rows of small lamps
    d.rectangle([18, 350, size[0] - 18, 372], fill=(30, 30, 33), outline=(70, 70, 74))
    for i, txt in enumerate(["TRACTION", "BRAKE", "DOOR", "ENGINE", "ALARM"]):
        d.text((40 + i * 190, 355), txt, fill=(206, 204, 198))
    for i in range(18):
        x = 40 + i * 52
        col = [(70, 190, 90), (200, 60, 50), (220, 170, 60)][i % 3]
        d.ellipse([x, 400, x + 22, 422], fill=col)
        d.ellipse([x + 3, 403, x + 19, 419], fill=tuple(min(255, c + 60) for c in col))
    return im


def make_switches():
    size = (1024, 512)
    im = panel(size)
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, size[0] - 1, size[1] - 1], outline=(58, 58, 62), width=4)
    # three banks of toggle switches, each with its engraved label above it
    for bank in range(3):
        x0 = 24 + bank * 336
        d.rectangle([x0, 24, x0 + 312, 300], outline=(80, 80, 84), width=2)
        for row in range(3):
            for col in range(6):
                x = x0 + 30 + col * 50
                y = 70 + row * 78
                # the switch body and its lever, drawn tilted so the bank reads as thrown switches
                d.rectangle([x - 12, y - 6, x + 12, y + 16], fill=(40, 40, 43))
                d.line([x, y + 12, x + 5, y - 22], fill=(186, 186, 190), width=5)
                d.ellipse([x + 1, y - 28, x + 9, y - 20], fill=(220, 220, 224))
                d.text((x - 12, y + 22), "S%d" % (row * 6 + col + 1), fill=(196, 194, 188))
    # lamps along the bottom
    for i in range(14):
        x = 36 + i * 70
        col = [(80, 200, 100), (210, 70, 60), (225, 175, 60), (80, 140, 220)][i % 4]
        d.ellipse([x, 350, x + 34, 384], fill=col)
        d.ellipse([x + 5, 355, x + 29, 379], fill=tuple(min(255, c + 70) for c in col))
        d.text((x + 2, 396), "L%d" % (i + 1), fill=(190, 188, 182))
    return im


def make_screen(kind):
    size = (512, 512)
    if kind == "map":
        im = Image.new("RGB", size, (10, 22, 34))
        d = ImageDraw.Draw(im)
        d.rectangle([0, 0, size[0] - 1, 42], fill=(24, 58, 92))
        d.text((12, 12), "ROUTE   ALEXANDRIA - KAFR EL DAWWAR", fill=(190, 220, 245))
        for i in range(6):
            y = 70 + i * 26
            d.text((16, y), "SIDI GABER     %.1f km" % (0.4 + i * 1.7), fill=(120, 200, 170))
        d.line([30, 250, 470, 250], fill=(60, 120, 160), width=3)
        d.line([30, 250, 140, 210, 260, 250, 380, 214, 470, 250], fill=(90, 210, 190), width=4)
        for i in range(4):
            d.rectangle([24, 300 + i * 44, 488, 336 + i * 44], outline=(50, 90, 120))
            d.text((34, 310 + i * 44), "AXLE %d   OK" % (i + 1), fill=(150, 190, 210))
        return im
    im = Image.new("RGB", size, (14, 16, 20))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, size[0] - 1, 40], fill=(40, 44, 52))
    d.text((12, 12), "DIAGNOSTICS", fill=(200, 204, 210))
    for i in range(7):
        y = 62 + i * 34
        d.rectangle([18, y, 494, y + 26], fill=(26, 30, 38))
        d.text((28, y + 5), "CHANNEL %02d" % (i + 1), fill=(150, 160, 176))
        d.text((360, y + 5), "%5.2f" % (1.2 + i * 0.37), fill=(120, 220, 180))
    for i in range(6):
        d.rectangle([18 + i * 82, 400, 90 + i * 82, 452], fill=(46, 52, 62), outline=(80, 88, 100))
    return im


def make_radio():
    size = (512, 256)
    im = Image.new("RGB", size, (188, 190, 194))
    d = ImageDraw.Draw(im)
    n = noise(size, 8, 0.8)
    im = Image.composite(im, Image.new("RGB", size, (168, 170, 176)), n.point(lambda v: 128 - v))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, size[0] - 1, size[1] - 1], outline=(120, 122, 128), width=4)
    d.rectangle([20, 24, 300, 96], fill=(18, 40, 30))
    d.text((32, 40), "CH 12   SIDI GABER", fill=(120, 240, 150))
    d.text((32, 62), "TX  ----  RX  OK", fill=(120, 220, 160))
    for i in range(6):
        d.rectangle([20 + i * 48, 116, 60 + i * 48, 152], fill=(52, 54, 60), outline=(120, 122, 128))
    for i in range(24):
        y = 176 + (i % 3) * 8
        d.line([20 + i * 20, 176, 20 + i * 20, 236], fill=(140, 142, 148))
    d.ellipse([392, 40, 480, 128], fill=(60, 62, 68))
    d.ellipse([404, 52, 468, 116], fill=(38, 40, 44))
    return im


def make_wall():
    size = (1024, 1024)
    im = grain(size=size, warm=(0.80, 0.72, 0.55), streak=0.6, contrast=9)
    d = ImageDraw.Draw(im)
    # padded panels: seams, a bead down each seam, and rivets along the top and bottom rails
    for i in range(1, 4):
        x = i * size[0] // 4
        d.line([x, 0, x, size[1]], fill=(150, 138, 112), width=3)
        d.line([x + 3, 0, x + 3, size[1]], fill=(214, 202, 176), width=2)
    for i in range(1, 3):
        y = i * size[1] // 3
        d.line([0, y, size[0], y], fill=(150, 138, 112), width=3)
        d.line([0, y + 3, size[0], y + 3], fill=(214, 202, 176), width=2)
    for x in range(20, size[0], 60):
        for y in (16, size[1] - 22):
            d.ellipse([x - 5, y - 5, x + 5, y + 5], fill=(196, 186, 162))
            d.ellipse([x - 2, y - 2, x + 2, y + 2], fill=(150, 142, 122))
    return im


def make_ceiling():
    size = (1024, 512)
    im = grain(size=size, warm=(0.34, 0.28, 0.22), streak=0.4, contrast=7)
    d = ImageDraw.Draw(im)
    for i in range(1, 5):
        x = i * size[0] // 5
        d.line([x, 0, x, size[1]], fill=(26, 22, 18), width=4)
    d.rectangle([0, 0, size[0] - 1, size[1] - 1], outline=(26, 22, 18), width=5)
    for i in range(24):
        x = 30 + i * 42
        d.ellipse([x, 26, x + 9, 35], fill=(120, 110, 96))
        d.ellipse([x, size[1] - 36, x + 9, size[1] - 27], fill=(120, 110, 96))
    return im


def make_floor():
    size = (512, 512)
    im = Image.new("RGB", size, (34, 32, 30))
    d = ImageDraw.Draw(im)
    for i in range(0, size[0], 32):
        d.rectangle([i, 0, i + 18, size[1]], fill=(46, 44, 41))
        d.line([i + 18, 0, i + 18, size[1]], fill=(20, 19, 18), width=3)
    n = noise(size, 14, 1.0)
    return Image.composite(im, Image.new("RGB", size, (24, 23, 22)), n.point(lambda v: 128 - v))


def make_seat():
    size = (512, 512)
    im = Image.new("RGB", size, (28, 28, 30))
    d = ImageDraw.Draw(im)
    for y in range(0, size[1], 6):
        v = 30 + int(6 * math.sin(y * 0.5))
        d.line([0, y, size[0], y], fill=(v, v, v + 2))
    for x in range(0, size[0], 64):
        d.line([x, 0, x, size[1]], fill=(46, 46, 50), width=2)
        for y in range(12, size[1], 26):
            d.line([x - 4, y, x + 4, y], fill=(70, 70, 74))
    return im


def make_desk():
    return grain(size=(1024, 1024), warm=(0.56, 0.36, 0.21), streak=1.4, contrast=14)


def save(im, name):
    path = os.path.join(OUT, name + ".png")
    im.save(path)
    print(path, im.size)


save(make_desk(), "desk")
save(make_wall(), "wall")
save(make_ceiling(), "ceiling")
save(make_floor(), "floor")
save(make_seat(), "seat")
save(make_gauges(), "gauges")
save(make_switches(), "switches")
save(make_screen("map"), "screen_map")
save(make_screen("list"), "screen_list")
save(make_radio(), "radio")
