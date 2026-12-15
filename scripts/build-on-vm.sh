#!/usr/bin/env bash
# Runs on a rented Linux VM (route A). Installs docker, pulls the Unity 6.7 + Android image,
# and runs the same build script the GitHub runner uses.
set -euo pipefail
IMAGE="unityci/editor:ubuntu-6000.7.0f1-android-4.0.0"
REPO_DIR="$(cd "$(dirname "$0")/.." && pwd)"

command -v docker >/dev/null || { echo "docker missing: install it first"; exit 1; }
docker pull "$IMAGE"

docker run --rm \
  -v "$REPO_DIR":/work -w /work \
  -e UNITY_EMAIL -e UNITY_PASSWORD -e UNITY_LICENSE \
  -e ANDROID_KEYSTORE_PATH -e ANDROID_KEYSTORE_PASS -e ANDROID_KEYALIAS_NAME -e ANDROID_KEYALIAS_PASS \
  "$IMAGE" bash -c "bash scripts/ci-build.sh"
