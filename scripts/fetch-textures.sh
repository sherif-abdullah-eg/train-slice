#!/usr/bin/env bash
# Downloads CC0 PBR texture sets from ambientCG (https://ambientcg.com, CC0 licence)
# into Assets/Textures/<Id>/ so MaterialLibrary can bind real albedo, normal and roughness maps.
set -euo pipefail

DEST="Assets/Textures"
mkdir -p "$DEST"
TMP=$(mktemp -d)

ASSETS="Concrete034 Gravel043 PaintedMetal004 Metal027 Planks009 Plaster001 Ground037 Rust004 Gravel023"

for id in $ASSETS; do
  if [ -d "$DEST/$id" ] && [ -n "$(ls -A "$DEST/$id" 2>/dev/null)" ]; then
    echo "[TEX] $id already present"
    continue
  fi
  echo "[TEX] fetching $id"
  if ! curl -sSL -m 180 -o "$TMP/$id.zip" "https://ambientcg.com/get?file=${id}_1K-JPG.zip"; then
    echo "[TEX] download failed for $id"
    continue
  fi
  mkdir -p "$DEST/$id"
  unzip -o -q -j "$TMP/$id.zip" \
    "${id}_1K-JPG_Color.jpg" "${id}_1K-JPG_NormalGL.jpg" \
    "${id}_1K-JPG_Roughness.jpg" "${id}_1K-JPG_Metalness.jpg" \
    "${id}_1K-JPG_AmbientOcclusion.jpg" -d "$DEST/$id" 2>/dev/null || true
  rm -f "$TMP/$id.zip"
  echo "[TEX] $id -> $(ls "$DEST/$id" | tr '\n' ' ')"
done

rm -rf "$TMP"
echo "[TEX] texture sets in place: $(ls "$DEST" | tr '\n' ' ')"
