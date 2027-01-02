#!/usr/bin/env bash
# Fetches the town around Alexandria Misr from OpenStreetMap (Overpass API): buildings and streets
# within 900 m, and the land use, water, sand and parks within 1600 m. tools/osm_town.py turns the
# result into Assets/Editor/OsmTownData.cs. The output is ODbL data and is not committed.
set -euo pipefail
OUT="${1:-/tmp/osm-town}"
mkdir -p "$OUT"
UA='train-slice/1.0 (station district build)'
AT='31.193363,29.906759'

echo "== buildings and streets, 900 m =="
Q="[out:json][timeout:90];(way[\"building\"](around:900,$AT);way[\"highway\"](around:900,$AT););out geom;"
curl -s -m 120 -A "$UA" --get --data-urlencode "data=$Q" https://overpass-api.de/api/interpreter -o "$OUT/town.json"
echo "town.json $(wc -c < "$OUT/town.json") bytes"

echo "== land use, 1600 m =="
Q="[out:json][timeout:100];(way[\"landuse\"](around:1600,$AT);way[\"natural\"](around:1600,$AT);way[\"leisure\"](around:1600,$AT);way[\"amenity\"~\"^(parking|grave_yard|marketplace)\$\"](around:1600,$AT);way[\"railway\"~\"^(yard|station|turntable)\$\"](around:1600,$AT);relation[\"landuse\"](around:1600,$AT);relation[\"natural\"](around:1600,$AT);relation[\"leisure\"](around:1600,$AT););out geom;"
curl -s -m 110 -A "$UA" --get --data-urlencode "data=$Q" https://overpass-api.de/api/interpreter -o "$OUT/landuse.json"
echo "landuse.json $(wc -c < "$OUT/landuse.json") bytes"

python3 - "$OUT" <<'PY'
import json, sys, os
out = sys.argv[1]
a = json.load(open(os.path.join(out, "town.json")))
b = json.load(open(os.path.join(out, "landuse.json")))
merged = {"version": 0.6, "generator": "fetch-town.sh", "elements": a["elements"] + b["elements"]}
json.dump(merged, open(os.path.join(out, "merged.json"), "w"))
print("merged.json", len(merged["elements"]), "elements")
PY
echo "now: python3 tools/osm_town.py $OUT/merged.json Assets/Editor/OsmTownData.cs"
