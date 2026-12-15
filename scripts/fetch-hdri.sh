#!/usr/bin/env bash
# Downloads a CC0 midday sky HDRI from Poly Haven into Assets/Textures/Sky/.
# Used as both the skybox and the ambient source, so the interior gets real
# directional and bounced light instead of a flat ambient colour.
set -euo pipefail

DEST="Assets/Textures/Sky"
SLUG="${HDRI_SLUG:-kloofendal_43d_clear_puresky}"
mkdir -p "$DEST"

if [ -f "$DEST/${SLUG}_1k.hdr" ]; then
  echo "[HDRI] already present: $SLUG"
  exit 0
fi

URL="https://dl.polyhaven.org/file/ph-assets/HDRIs/hdr/1k/${SLUG}_1k.hdr"
echo "[HDRI] fetching $URL"
if curl -sSL -m 120 -o "$DEST/${SLUG}_1k.hdr" "$URL"; then
  echo "[HDRI] $SLUG -> $(stat -c%s "$DEST/${SLUG}_1k.hdr") bytes"
else
  echo "[HDRI] download failed"
  rm -f "$DEST/${SLUG}_1k.hdr"
fi
