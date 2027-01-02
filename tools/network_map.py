#!/usr/bin/env python3
"""Draws the real Egyptian railway network into a HUD overlay for the game frame.

The data is OpenStreetMap (Overpass API): every railway=rail way in Egypt and every station or halt
node, which is about 4,100 ways and 680 stations. The map is a plain equirectangular projection,
good enough for a country-sized inset, and the corridor the game runs on (Cairo to Alexandria) is
drawn on top in colour so the frame says which line the train is on.

Usage:
    network_map.py RAILS.json STATIONS.json OUT.png

OpenStreetMap data is ODbL: the overlay carries "© OpenStreetMap contributors" on its face.
"""
import json
import math
import sys

from PIL import Image, ImageDraw, ImageFont

FRAME_W, FRAME_H = 1280, 720
PANEL = (28, 200, 588, 700)          # left, top, right, bottom of the map panel
PAD = 20

# the corridor the game runs on, as the real line runs it: Cairo, Tanta, Damanhour, Alexandria.
# A straight line between the two ends is not the railway: the line bows north through Tanta by
# about forty kilometres, and a straight-line test coloured only the last few kilometres of it.
MISR = (31.193363, 29.9067595)          # Alexandria Misr, the station the game starts at
RAMESES = (30.0629785, 31.2460533)
TANTA = (30.7885, 31.0019)
DAMANHOUR = (31.0340, 30.4695)
SIDI_GABER = (31.2189912, 29.942465)
CORRIDOR = (MISR, TANTA, DAMANHOUR, RAMESES)
STATION_NAME = "ALEXANDRIA MISR"
STATION_LINE = "ALEXANDRIA  ·  CAIRO - ALEXANDRIA LINE"

FONT_DIR = "/usr/share/fonts/truetype/dejavu/"
INK = (232, 238, 245, 235)
DIM = (150, 170, 190, 150)
HOT = (255, 170, 60, 255)
DOT = (215, 228, 240, 130)


def load(path):
    with open(path) as handle:
        return json.load(handle)


def rail_points(data):
    """Every point of every rail way, as (lat, lon), with the way's index."""
    ways = []
    for element in data["elements"]:
        if element.get("type") != "way":
            continue
        geometry = element.get("geometry") or []
        if len(geometry) < 2:
            continue
        ways.append([(point["lat"], point["lon"]) for point in geometry])
    return ways


def station_points(data):
    out = []
    for element in data["elements"]:
        if element.get("type") != "node":
            continue
        tags = element.get("tags") or {}
        out.append((element["lat"], element["lon"], tags.get("name:en") or tags.get("name") or ""))
    return out


def near_corridor(way, tolerance_km=3.0):
    """True when the way runs along the Cairo to Alexandria corridor."""
    for index in range(len(CORRIDOR) - 1):
        a = CORRIDOR[index]
        b = CORRIDOR[index + 1]
        for lat, lon in way:
        # distance from the point to the straight line between the two ends, in kilometres
            x = (lon - a[1]) * math.cos(math.radians(a[0])) * 111.32
            y = (lat - a[0]) * 111.32
            bx = (b[1] - a[1]) * math.cos(math.radians(a[0])) * 111.32
            by = (b[0] - a[0]) * 111.32
            length = math.hypot(bx, by)
            if length < 1e-6:
                continue
            cross = abs(x * by - y * bx) / length
            along = (x * bx + y * by) / length
            if cross < tolerance_km and -5.0 < along < length + 5.0:
                return True
    return False


def main():
    rails_path, stations_path, out_path = sys.argv[1], sys.argv[2], sys.argv[3]
    ways = rail_points(load(rails_path))
    stations = station_points(load(stations_path))

    lats = [p[0] for w in ways for p in w] + [s[0] for s in stations]
    lons = [p[1] for w in ways for p in w] + [s[1] for s in stations]
    lat0, lat1 = min(lats), max(lats)
    lon0, lon1 = min(lons), max(lons)
    mid = math.radians((lat0 + lat1) * 0.5)
    span_x = (lon1 - lon0) * math.cos(mid)
    span_y = lat1 - lat0

    box = (PANEL[0] + PAD, PANEL[1] + PAD, PANEL[2] - PAD, PANEL[3] - PAD)
    scale = min((box[2] - box[0]) / span_x, (box[3] - box[1]) / span_y)
    used_w = span_x * scale
    used_h = span_y * scale
    origin_x = box[0] + ((box[2] - box[0]) - used_w) * 0.5
    origin_y = box[1] + ((box[3] - box[1]) - used_h) * 0.5

    def project(lat, lon):
        x = origin_x + (lon - lon0) * math.cos(mid) * scale
        y = origin_y + (lat1 - lat) * scale
        return (x, y)

    image = Image.new("RGBA", (FRAME_W, FRAME_H), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image, "RGBA")

    # the panel, so the map reads over whatever the frame behind it is
    draw.rounded_rectangle(PANEL, radius=14, fill=(8, 12, 18, 205), outline=(255, 255, 255, 36), width=1)

    hot = 0
    for way in ways:
        points = [project(lat, lon) for lat, lon in way]
        if near_corridor(way):
            draw.line(points, fill=HOT, width=3, joint="curve")
            hot += 1
        else:
            draw.line(points, fill=DIM, width=1, joint="curve")

    for lat, lon, _ in stations:
        x, y = project(lat, lon)
        draw.ellipse((x - 1.5, y - 1.5, x + 1.5, y + 1.5), fill=DOT)

    # the station this frame is at
    sx, sy = project(*MISR)
    draw.ellipse((sx - 9, sy - 9, sx + 9, sy + 9), outline=(255, 210, 90, 230), width=2)
    draw.ellipse((sx - 4, sy - 4, sx + 4, sy + 4), fill=(255, 210, 90, 255))

    name_font = ImageFont.truetype(FONT_DIR + "DejaVuSans-Bold.ttf", 56)
    line_font = ImageFont.truetype(FONT_DIR + "DejaVuSans.ttf", 20)
    tiny = ImageFont.truetype(FONT_DIR + "DejaVuSans.ttf", 14)

    # the station name, on its own plate at the top left
    name_box = draw.textbbox((0, 0), STATION_NAME, font=name_font)
    line_box = draw.textbbox((0, 0), STATION_LINE, font=line_font)
    plate_w = max(name_box[2], line_box[2]) + 44
    plate_h = 56 + (name_box[3] - name_box[1]) + 12 + (line_box[3] - line_box[1]) + 30
    draw.rounded_rectangle((28, 26, 28 + plate_w, 26 + plate_h), radius=12,
                           fill=(8, 12, 18, 190), outline=(255, 255, 255, 30), width=1)
    draw.text((50, 40), STATION_NAME, font=name_font, fill=INK)
    draw.text((52, 40 + (name_box[3] - name_box[1]) + 12), STATION_LINE, font=line_font, fill=(210, 200, 180, 235))

    draw.text((PANEL[0] + PAD, PANEL[3] - 26), "© OpenStreetMap contributors · ODbL", font=tiny,
              fill=(170, 180, 190, 200))
    draw.text((PANEL[2] - PAD - 108, PANEL[1] + 10), "REAL NETWORK", font=tiny, fill=(255, 170, 60, 220))

    image.save(out_path)
    print("wrote %s: %d ways (%d on the corridor), %d stations" % (out_path, len(ways), hot, len(stations)))


if __name__ == "__main__":
    main()
