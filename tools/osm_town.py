#!/usr/bin/env python3
"""Turns OpenStreetMap data around Alexandria Misr into the game's local metres.

The station is the origin of the scene and the tracks run along +z toward Sidi Gaber, so the
projection is anchored on the station's own OSM point and rotated onto the bearing to Sidi Gaber.
Over a kilometre that is accurate to a few metres, which is what a station district needs.

Buildings come out as an oriented box each (centre, width, depth, rotation, height) and roads as
straight ribbons (two ends and a width). Both are written into a generated C# file, the same way the
line alignment is, so the scene build reads numbers rather than parsing JSON at build time.

Usage:
    osm_town.py TOWN.json OUT.cs
"""
import json
import math
import sys

MISR = (31.193363, 29.906759)
SIDI_GABER = (31.2189912, 29.942465)
M_PER_DEG = 111320.0

# the station's own site, kept clear of OSM buildings: the model carries its buildings and platforms
CLEAR = (-48.0, 48.0, -30.0, 210.0)

ROAD_WIDTH = {
    "trunk": 20.0, "primary": 18.0, "secondary": 14.0, "tertiary": 11.0,
    "residential": 8.0, "unclassified": 7.0, "service": 5.0,
}


def basis():
    north = (SIDI_GABER[0] - MISR[0]) * M_PER_DEG
    east = (SIDI_GABER[1] - MISR[1]) * M_PER_DEG * math.cos(math.radians(MISR[0]))
    length = math.hypot(north, east)
    zn, ze = north / length, east / length        # unit vector along the line, in (north, east)
    xn, xe = ze, -zn                              # to the right of travel
    return (zn, ze), (xn, xe)


Z_AXIS, X_AXIS = basis()


def project(lat, lon):
    north = (lat - MISR[0]) * M_PER_DEG
    east = (lon - MISR[1]) * M_PER_DEG * math.cos(math.radians(MISR[0]))
    z = north * Z_AXIS[0] + east * Z_AXIS[1]
    x = north * X_AXIS[0] + east * X_AXIS[1]
    return x, z


def polygon(points):
    return [project(p["lat"], p["lon"]) for p in points if "lat" in p]


def centroid(pts):
    sx = sum(p[0] for p in pts)
    sz = sum(p[1] for p in pts)
    return sx / len(pts), sz / len(pts)


def oriented_box(pts):
    """Centre, width, depth and rotation of the smallest box along the longest edge."""
    best = None
    for i in range(len(pts)):
        ax, az = pts[i]
        bx, bz = pts[(i + 1) % len(pts)]
        dx, dz = bx - ax, bz - az
        length = math.hypot(dx, dz)
        if length < 0.5:
            continue
        ux, uz = dx / length, dz / length
        vx, vz = -uz, ux
        us = [p[0] * ux + p[1] * uz for p in pts]
        vs = [p[0] * vx + p[1] * vz for p in pts]
        area = (max(us) - min(us)) * (max(vs) - min(vs))
        if best is None or area < best[0]:
            best = (area, ux, uz, min(us), max(us), min(vs), max(vs))
    if best is None:
        return None
    _, ux, uz, u0, u1, v0, v1 = best
    cu, cv = (u0 + u1) * 0.5, (v0 + v1) * 0.5
    # back to world
    cx = cu * ux + cv * -uz
    cz = cu * uz + cv * ux
    angle = math.degrees(math.atan2(ux, uz))
    return cx, cz, u1 - u0, v1 - v0, angle


def height_of(tags):
    for key in ("height", "building:height"):
        if key in tags:
            try:
                return max(3.0, float(str(tags[key]).replace("m", "").strip()))
            except ValueError:
                pass
    if "building:levels" in tags:
        try:
            return max(3.0, float(tags["building:levels"]) * 3.2)
        except ValueError:
            pass
    kind = (tags.get("building") or "").lower()
    if kind in ("shed", "garage", "garages", "hut", "kiosk", "roof"):
        return 4.0
    if kind in ("apartments", "residential", "commercial", "office"):
        return 16.0
    return 11.0


def inside_clear(x, z):
    return CLEAR[0] <= x <= CLEAR[1] and CLEAR[2] <= z <= CLEAR[3]


def main():
    src, out = sys.argv[1], sys.argv[2]
    with open(src) as handle:
        data = json.load(handle)

    buildings = []
    roads = []
    for element in data["elements"]:
        tags = element.get("tags") or {}
        geometry = element.get("geometry")
        if not geometry or len(geometry) < 2:
            continue
        pts = polygon(geometry)

        if "building" in tags and len(pts) >= 3:
            box = oriented_box(pts)
            if box is None:
                continue
            cx, cz, w, d, angle = box
            if inside_clear(cx, cz):
                continue
            if w < 2.0 or d < 2.0 or w > 90.0 or d > 90.0:
                continue
            buildings.append((cx, cz, w, d, angle, height_of(tags)))
            continue

        if "highway" in tags:
            width = ROAD_WIDTH.get(tags["highway"])
            if width is None:
                continue
            for i in range(len(pts) - 1):
                x1, z1 = pts[i]
                x2, z2 = pts[i + 1]
                if math.hypot(x2 - x1, z2 - z1) < 2.0:
                    continue
                if inside_clear((x1 + x2) * 0.5, (z1 + z2) * 0.5):
                    continue
                roads.append((x1, z1, x2, z2, width))

    print("buildings %d, road segments %d" % (len(buildings), len(roads)))

    lines = [
        "// Generated by tools/osm_town.py from OpenStreetMap data. Do not hand-edit.",
        "// Buildings are oriented boxes (centre x, centre z, width, depth, rotation, height) and roads",
        "// are straight ribbons (x1, z1, x2, z2, width), all in the scene's own metres, anchored on",
        "// Alexandria Misr's OSM point and rotated onto the bearing to Sidi Gaber.",
        "// Data (c) OpenStreetMap contributors, ODbL 1.0.",
        "public static class OsmTownData",
        "{",
        "    public static readonly float[] Buildings =",
        "    {",
    ]
    row = []
    for b in buildings:
        row.extend("%.1ff" % v for v in b)
        if len(row) >= 12:
            lines.append("        " + ", ".join(row) + ",")
            row = []
    if row:
        lines.append("        " + ", ".join(row) + ",")
    lines += ["    };", "", "    public static readonly float[] Roads =", "    {"]
    row = []
    for r in roads:
        row.extend("%.1ff" % v for v in r)
        if len(row) >= 15:
            lines.append("        " + ", ".join(row) + ",")
            row = []
    if row:
        lines.append("        " + ", ".join(row) + ",")
    lines += ["    };", "}", ""]

    with open(out, "w") as handle:
        handle.write("\n".join(lines))
    print("wrote", out)


if __name__ == "__main__":
    main()
