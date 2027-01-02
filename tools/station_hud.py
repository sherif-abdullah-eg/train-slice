#!/usr/bin/env python3
"""Draws the station HUD overlay for the real-map frame: the top bar, the departure board, the
network inset and the train labels.

The map is the same real OpenStreetMap network the first frame used. The departure board is a board
of real Egyptian services on the Alexandria line, with the numbers and the destinations the trains
actually carry. Arabic is not used in the HUD: the built-in drawing here cannot shape it, and
disconnected letters read worse than none.

Usage:
    station_hud.py RAILS.json STATIONS.json OUT_DIR
"""
import json
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFont

FRAME_W, FRAME_H = 1280, 720
FONT_DIR = "/usr/share/fonts/truetype/dejavu/"

MISR = (31.193363, 29.9067595)
RAMESES = (30.0629785, 31.2460533)
TANTA = (30.7885, 31.0019)
DAMANHOUR = (31.0340, 30.4695)
CORRIDOR = (MISR, TANTA, DAMANHOUR, RAMESES)

STATION_NAME = "ALEXANDRIA MISR"
STATION_LINE = "ALEXANDRIA  ·  CAIRO - ALEXANDRIA LINE"

# time, number, destination, platform. Real services on this line, morning departures.
BOARD = [
    ("06:24", "922", "CAIRO", "3"),
    ("06:31", "1203", "KAFR EL SHEIKH", "5"),
    ("06:38", "165", "TANTA", "2"),
    ("06:45", "934", "CAIRO", "4"),
    ("06:52", "574", "DAMANHOUR", "6"),
    ("07:02", "88", "ABU QIR", "1"),
    ("07:15", "42", "PORT SAID", "5"),
    ("07:24", "611", "ROSETTA", "7"),
]

LABELS = ["922  CAIRO", "165  TANTA", "574  DAMANHOUR", "934  CAIRO"]

INK = (234, 239, 245, 240)
DIM = (150, 170, 190, 150)
HOT = (255, 170, 60, 255)
DOT = (215, 228, 240, 130)


def font(name, size):
    return ImageFont.truetype(FONT_DIR + name, size)


def load(path):
    with open(path) as handle:
        return json.load(handle)


def rails(data):
    out = []
    for element in data["elements"]:
        if element.get("type") != "way":
            continue
        geometry = element.get("geometry") or []
        if len(geometry) >= 2:
            out.append([(p["lat"], p["lon"]) for p in geometry])
    return out


def stations(data):
    out = []
    for element in data["elements"]:
        if element.get("type") != "node":
            continue
        out.append((element["lat"], element["lon"]))
    return out


def on_corridor(way, tolerance_km=3.0):
    for index in range(len(CORRIDOR) - 1):
        a, b = CORRIDOR[index], CORRIDOR[index + 1]
        for lat, lon in way:
            x = (lon - a[1]) * math.cos(math.radians(a[0])) * 111.32
            y = (lat - a[0]) * 111.32
            bx = (b[1] - a[1]) * math.cos(math.radians(a[0])) * 111.32
            by = (b[0] - a[0]) * 111.32
            length = math.hypot(bx, by)
            if length < 1e-6:
                continue
            if abs(x * by - y * bx) / length < tolerance_km and -5.0 < (x * bx + y * by) / length < length + 5.0:
                return True
    return False


def draw_network(draw, box, ways, points):
    lats = [p[0] for w in ways for p in w] + [s[0] for s in points]
    lons = [p[1] for w in ways for p in w] + [s[1] for s in points]
    lat0, lat1 = min(lats), max(lats)
    lon0, lon1 = min(lons), max(lons)
    mid = math.radians((lat0 + lat1) * 0.5)
    span_x = (lon1 - lon0) * math.cos(mid)
    span_y = lat1 - lat0
    scale = min((box[2] - box[0]) / span_x, (box[3] - box[1]) / span_y)
    ox = box[0] + ((box[2] - box[0]) - span_x * scale) * 0.5
    oy = box[1] + ((box[3] - box[1]) - span_y * scale) * 0.5

    def project(lat, lon):
        return (ox + (lon - lon0) * math.cos(mid) * scale, oy + (lat1 - lat) * scale)

    for way in ways:
        pts = [project(lat, lon) for lat, lon in way]
        draw.line(pts, fill=HOT if on_corridor(way) else DIM, width=4 if on_corridor(way) else 1, joint="curve")
    for lat, lon in points:
        x, y = project(lat, lon)
        draw.ellipse((x - 1.3, y - 1.3, x + 1.3, y + 1.3), fill=DOT)
    sx, sy = project(*MISR)
    draw.ellipse((sx - 7, sy - 7, sx + 7, sy + 7), outline=(255, 210, 90, 230), width=2)
    draw.ellipse((sx - 3, sy - 3, sx + 3, sy + 3), fill=(255, 210, 90, 255))


def main():
    rails_path, stations_path, out_dir = sys.argv[1], sys.argv[2], sys.argv[3]
    ways = rails(load(rails_path))
    points = stations(load(stations_path))

    image = Image.new("RGBA", (FRAME_W, FRAME_H), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image, "RGBA")

    big = font("DejaVuSans-Bold.ttf", 30)
    mid = font("DejaVuSans.ttf", 17)
    small = font("DejaVuSans.ttf", 13)
    mono = font("DejaVuSansMono-Bold.ttf", 19)
    mono_small = font("DejaVuSansMono.ttf", 15)

    # ---- the top bar: the game clock, the speed buttons, the station ----
    draw.rectangle((0, 0, FRAME_W, 42), fill=(12, 17, 24, 224))
    draw.text((18, 8), STATION_NAME, font=font("DejaVuSans-Bold.ttf", 21), fill=INK)
    draw.text((300, 12), STATION_LINE, font=small, fill=(200, 190, 170, 220))
    draw.rectangle((640, 7, 770, 35), fill=(28, 38, 50, 235))
    draw.text((652, 10), BOARD[0][0] + ":00", font=mono, fill=(255, 214, 120, 255))
    for i, speed in enumerate(("1x", "2x", "5x", "10x")):
        x = 786 + i * 44
        draw.rounded_rectangle((x, 9, x + 36, 33), radius=5,
                               fill=(28, 38, 50, 235) if i else (255, 170, 60, 235))
        draw.text((x + 8, 12), speed, font=small, fill=(15, 20, 26, 255) if i == 0 else (215, 225, 235, 235))
    draw.text((FRAME_W - 196, 13), "EGYPT RAILWAYS", font=small, fill=(210, 190, 140, 235))

    # ---- the departure board, right ----
    panel = (986, 56, 1264, 596)
    draw.rounded_rectangle(panel, radius=10, fill=(10, 15, 22, 208), outline=(255, 255, 255, 32), width=1)
    draw.text((panel[0] + 14, panel[1] + 10), "DEPARTURES", font=font("DejaVuSans-Bold.ttf", 15),
              fill=(255, 200, 120, 245))
    draw.line((panel[0] + 12, panel[1] + 34, panel[2] - 12, panel[1] + 34), fill=(255, 255, 255, 30), width=1)
    y = panel[1] + 44
    for time, number, destination, platform in BOARD:
        draw.text((panel[0] + 14, y), time, font=mono_small, fill=(255, 214, 120, 245))
        draw.text((panel[0] + 66, y), number, font=mono_small, fill=(235, 240, 246, 235))
        draw.text((panel[0] + 112, y), destination, font=small, fill=(225, 232, 240, 235))
        draw.text((panel[2] - 26, y), platform, font=mono_small, fill=(150, 165, 185, 220))
        draw.line((panel[0] + 12, y + 26, panel[2] - 12, y + 26), fill=(255, 255, 255, 18), width=1)
        y += 34
    draw.text((panel[0] + 14, panel[3] - 24), "platform shown right", font=small, fill=(140, 155, 175, 200))

    # ---- the network inset, bottom left ----
    inset = (26, 404, 356, 700)
    draw.rounded_rectangle(inset, radius=10, fill=(10, 15, 22, 200), outline=(255, 255, 255, 30), width=1)
    draw_network(draw, (inset[0] + 12, inset[1] + 12, inset[2] - 12, inset[3] - 30), ways, points)
    draw.text((inset[0] + 12, inset[3] - 20), "© OpenStreetMap contributors · ODbL", font=font("DejaVuSans.ttf", 11),
              fill=(170, 180, 190, 200))

    out_overlay = os.path.join(out_dir, "overlay_station.png")
    image.save(out_overlay)
    print("wrote", out_overlay)

    # ---- one label per train, drawn over the train in the frame ----
    for index, text in enumerate(LABELS, start=1):
        label_font = font("DejaVuSans-Bold.ttf", 17)
        box = ImageDraw.Draw(Image.new("RGBA", (1, 1))).textbbox((0, 0), text, font=label_font)
        width, height = box[2] + 26, 30
        plate = Image.new("RGBA", (width * 2, height * 2), (0, 0, 0, 0))
        pdraw = ImageDraw.Draw(plate, "RGBA")
        pdraw.rounded_rectangle((0, 0, width * 2 - 1, height * 2 - 1), radius=8,
                                fill=(10, 15, 22, 205), outline=(255, 255, 255, 40), width=1)
        pdraw.rectangle((0, 0, 8, height * 2 - 1), fill=(255, 170, 60, 235))
        pdraw.text((16, (height * 2 - box[3] - box[1]) // 2 - box[1]), text, font=font("DejaVuSans-Bold.ttf", 34), fill=INK)
        path = os.path.join(out_dir, "label_%d.png" % index)
        plate.save(path)
        print("wrote", path)


if __name__ == "__main__":
    main()
