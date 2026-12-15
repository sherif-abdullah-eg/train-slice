#!/usr/bin/env bash
# Runs INSIDE unityci/editor:ubuntu-6000.7.0f1-android-4.0.0
# Produces build/TrainSlice.apk in the mounted work directory.
set -euo pipefail

UNITY_ROOT="${UNITY_PATH:-/opt/unity}"
UNITY_BIN="$UNITY_ROOT/Editor/Unity"
PROJECT="/tmp/TrainSlice"
LOG_DIR="${PWD}/build-logs"
mkdir -p "$LOG_DIR"

echo "== unityci image contents =="
ls -la "$UNITY_ROOT/Editor/Unity" 2>/dev/null || { echo "editor binary not found at $UNITY_BIN"; ls "$UNITY_ROOT" 2>/dev/null; exit 1; }
"$UNITY_BIN" -version || true

echo "== license =="
LIC_DIR="$HOME/.local/share/unity3d/Unity"
mkdir -p "$LIC_DIR"
if [ -n "${UNITY_LICENSE:-}" ]; then
  printf '%s' "$UNITY_LICENSE" > "$LIC_DIR/Unity_lic.ulf"
  echo "wrote Unity_lic.ulf from UNITY_LICENSE secret"
else
  CLIENT=$(find "$UNITY_ROOT" -name 'Unity.Licensing.Client' -type f 2>/dev/null | head -1 || true)
  echo "licensing client: ${CLIENT:-not found}"
  if [ -z "${UNITY_EMAIL:-}" ] || [ -z "${UNITY_PASSWORD:-}" ]; then
    echo "no UNITY_LICENSE and no UNITY_EMAIL/UNITY_PASSWORD; cannot activate"; exit 2
  fi
  if [ -n "$CLIENT" ]; then
    "$CLIENT" --activate-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" --include-personal \
      || echo "activate-ulf returned non-zero (continuing to see if a licence exists)"
  else
    echo "licensing client missing; trying editor credential activation"
    "$UNITY_BIN" -batchmode -quit -nographics -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" -logFile - || true
  fi
  ls -la "$LIC_DIR" || true
fi

echo "== create project =="
rm -rf "$PROJECT"
"$UNITY_BIN" -batchmode -quit -createProject "$PROJECT" -logFile "$LOG_DIR/create.log" || {
  echo "project creation failed; tail of log:"; tail -60 "$LOG_DIR/create.log"; exit 3; }
echo "created $PROJECT"

echo "== copy project assets =="
mkdir -p "$PROJECT/Assets"
cp -r Assets/. "$PROJECT/Assets/"

echo "== add URP =="
"$UNITY_BIN" -batchmode -quit -projectPath "$PROJECT" -executeMethod ProjectSetup.AddUrp -logFile "$LOG_DIR/urp-add.log" || {
  echo "URP add failed; tail:"; tail -60 "$LOG_DIR/urp-add.log"; exit 4; }
grep -E "URP package resolved|URP package add failed" "$LOG_DIR/urp-add.log" || true

echo "== create URP pipeline asset =="
"$UNITY_BIN" -batchmode -quit -projectPath "$PROJECT" -executeMethod ProjectSetup.CreateUrpAsset -logFile "$LOG_DIR/urp-asset.log" || {
  echo "URP asset step failed; tail:"; tail -40 "$LOG_DIR/urp-asset.log"; }
grep -E "URP pipeline asset|continuing on built-in" "$LOG_DIR/urp-asset.log" || true

echo "== build apk =="
"$UNITY_BIN" -batchmode -quit -nographics -projectPath "$PROJECT" -executeMethod BuildAndroid.Build -logFile "$LOG_DIR/build.log" || {
  echo "build failed; tail:"; tail -80 "$LOG_DIR/build.log"; exit 5; }
grep -E "^\[BUILD\]" "$LOG_DIR/build.log" || true

if [ ! -f "$PROJECT/build/TrainSlice.apk" ]; then echo "APK missing"; exit 6; fi
mkdir -p build
cp "$PROJECT/build/TrainSlice.apk" build/TrainSlice.apk
echo "== done =="
ls -l build/TrainSlice.apk
sha256sum build/TrainSlice.apk
