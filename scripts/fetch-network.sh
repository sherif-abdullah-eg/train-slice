#!/usr/bin/env bash
# Fetches Egypt's railway network from OpenStreetMap (Overpass API) for the map overlay.
# The output is ODbL data and is not committed; tools/network_map.py turns it into the overlay PNG.
set -euo pipefail
OUT="${1:-/tmp/osm-network}"
mkdir -p "$OUT"
UA='train-slice/1.0 (railway map build)'

echo "== stations and halts =="
Q='[out:json][timeout:60];area["ISO3166-1"="EG"]->.a;(node["railway"="station"](area.a);node["railway"="halt"](area.a););out body;'
curl -s -m 120 -A "$UA" --get --data-urlencode "data=$Q" https://overpass-api.de/api/interpreter -o "$OUT/stations.json"
echo "stations.json $(wc -c < "$OUT/stations.json") bytes"

echo "== rail ways =="
Q='[out:json][timeout:90];area["ISO3166-1"="EG"]->.a;way["railway"="rail"](area.a);out geom;'
curl -s -m 180 -A "$UA" --get --data-urlencode "data=$Q" https://overpass-api.de/api/interpreter -o "$OUT/rails.json"
echo "rails.json $(wc -c < "$OUT/rails.json") bytes"
