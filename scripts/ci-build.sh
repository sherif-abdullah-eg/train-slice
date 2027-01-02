#!/usr/bin/env bash
# Runs INSIDE unityci/editor:ubuntu-6000.7.0f1-android-4.0.0
# Produces build/TrainSlice.apk in the mounted work directory.
set -euo pipefail

# One short stretch of corridor is built and captured at a time, so the camera and the
# track are always in the same picture. Unset these to build the whole 7.6 km line.
export SCOPE_START="${SCOPE_START:-2900}"
export SCOPE_END="${SCOPE_END:-3500}"
echo "== scope: corridor from $SCOPE_START m to $SCOPE_END m =="

UNITY_ROOT="${UNITY_PATH:-/opt/unity}"
UNITY_BIN="$UNITY_ROOT/Editor/Unity"
PROJECT="/tmp/TrainSlice"
LOG_DIR="${PWD}/build-logs"
mkdir -p "$LOG_DIR"

# On any failure, publish the log with the frames branch so the failure is readable
# from outside the runner. Without this a failed step leaves no evidence at all.
publish_failure() {
  local log="$1" stage="$2"
  mkdir -p renders
  {
    echo "FAILED at stage: $stage"
    echo "---- tail of $log ----"
    tail -250 "$log" 2>/dev/null || echo "(no log at $log)"
  } > renders/failure-log.txt
  echo "wrote renders/failure-log.txt"
}

echo "== shared memory =="
df -h /dev/shm 2>&1 | tail -2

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
"$UNITY_BIN" -batchmode -quit -nographics -createProject "$PROJECT" -logFile "$LOG_DIR/create.log" || {
  echo "project creation failed; tail of log:"; tail -60 "$LOG_DIR/create.log"; publish_failure "$LOG_DIR/create.log" "create project"; exit 3; }
echo "created $PROJECT"

echo "== copy project assets =="
mkdir -p "$PROJECT/Assets"
cp -r Assets/. "$PROJECT/Assets/"

echo "== add URP =="
"$UNITY_BIN" -batchmode -quit -projectPath "$PROJECT" -executeMethod AddUrp.Run -nographics -logFile "$LOG_DIR/urp-add.log" || {
  echo "URP add failed; tail:"; tail -60 "$LOG_DIR/urp-add.log"; publish_failure "$LOG_DIR/urp-add.log" "add URP"; exit 4; }
grep -E "URP resolved|URP add failed" "$LOG_DIR/urp-add.log" || true

echo "== add URP-dependent scripts =="
mkdir -p "$PROJECT/Assets/Editor"
cp UrpScripts/*.cs "$PROJECT/Assets/Editor/" && ls "$PROJECT/Assets/Editor/"

echo "== create URP pipeline asset =="
"$UNITY_BIN" -batchmode -quit -projectPath "$PROJECT" -executeMethod UrpSetup.CreateUrpAsset -nographics -logFile "$LOG_DIR/urp-asset.log" || {
  echo "URP asset step failed; tail:"; tail -40 "$LOG_DIR/urp-asset.log"; }
grep -E "URP pipeline asset created|URP asset creation failed" "$LOG_DIR/urp-asset.log" || true

echo "== fetch CC0 sky HDRI =="
bash scripts/fetch-hdri.sh || echo "HDRI fetch failed; sky falls back to procedural"

echo "== fetch CC0 textures =="
bash scripts/fetch-textures.sh || echo "texture fetch had problems; materials fall back to procedural"

if [ -d Assets/Textures ]; then
  mkdir -p "$PROJECT/Assets/Textures"
  cp -r Assets/Textures/. "$PROJECT/Assets/Textures/" && echo "textures copied: $(ls "$PROJECT/Assets/Textures" | tr '\n' ' ')"
fi

if [ "${SIZE_PASS:-}" = "1" ]; then
  echo "== size pass: textures, meshes, stripping =="
  "$UNITY_BIN" -batchmode -quit -nographics -projectPath "$PROJECT" -executeMethod SizePass.Run -logFile "$LOG_DIR/size.log" || {
    echo "size pass failed; tail:"; tail -30 "$LOG_DIR/size.log"; }
  grep -E "^\[SIZE\]" "$LOG_DIR/size.log" || true
fi

echo "== build materials =="
"$UNITY_BIN" -batchmode -quit -nographics -projectPath "$PROJECT" -executeMethod MaterialLibrary.BuildAll -logFile "$LOG_DIR/mats.log" || {
  echo "material build failed; tail:"; tail -40 "$LOG_DIR/mats.log"; }
grep -E "^\[MATS\]" "$LOG_DIR/mats.log" || true

echo "== build scene =="
SCENE_METHOD="SceneBuilder.Build"
if [ "${STATION_SCENE:-}" = "1" ]; then SCENE_METHOD="AlexandriaScene.Build"; fi
# The farm lives in its own scene beside the train, in the same project: the train scene is parked and
# untouched, the pipeline, materials and quality work are shared.
if [ "${FARM_SCENE:-}" = "1" ]; then SCENE_METHOD="FarmScene.Build"; fi
echo "== scene method: $SCENE_METHOD =="
"$UNITY_BIN" -batchmode -quit -nographics -projectPath "$PROJECT" -executeMethod "$SCENE_METHOD" -logFile "$LOG_DIR/scene.log" || {
  echo "scene build failed; tail:"; tail -60 "$LOG_DIR/scene.log"; publish_failure "$LOG_DIR/scene.log" "build scene"; exit 7; }
grep -E "^\[SCENE\]|^\[ALEX\]|^\[LOCO\]" "$LOG_DIR/scene.log" || true
# publish the scene log straight away, so it survives whatever happens to the render step
mkdir -p renders
grep -E "^\[SCENE\]|^\[ALEX\]|^\[LOCO\]|Exception|error CS|NullReference" "$LOG_DIR/scene.log" | tail -400 > renders/scene-log.txt || true

echo "== check the controls drive the train =="
"$UNITY_BIN" -batchmode -quit -nographics -projectPath "$PROJECT" -executeMethod DriveCheck.Run -logFile "$LOG_DIR/drive.log" || {
  echo "drive check failed; tail:"; tail -40 "$LOG_DIR/drive.log"; }
grep -E "^\[CHECK\]" "$LOG_DIR/drive.log" || true

echo "== player shaders: pipeline and always-included list =="
"$UNITY_BIN" -batchmode -quit -nographics -projectPath "$PROJECT" -executeMethod PlayerShaders.Run -logFile "$LOG_DIR/shaders.log" || {
  echo "player shader pass failed; tail:"; tail -40 "$LOG_DIR/shaders.log"; }
grep -E "^\[SHADERS\]" "$LOG_DIR/shaders.log" || true

echo "== look: sky, post, lighting =="
"$UNITY_BIN" -batchmode -quit -nographics -projectPath "$PROJECT" -executeMethod LookSetup.Apply -logFile "$LOG_DIR/look.log" || {
  echo "look setup failed; tail:"; tail -40 "$LOG_DIR/look.log"; }
grep -E "^\[LOOK\]" "$LOG_DIR/look.log" || true

# The look pass above is the station's: it sets the trainshed's daylight. The farm has its own light -
# an HDRI sunrise, a low warm sun, dust in the air - and it has to be applied after that pass or the
# station's daylight replaces it.
if [ "${FARM_SCENE:-}" = "1" ]; then
echo "== farm look: HDRI sunrise, low sun, haze =="
"$UNITY_BIN" -batchmode -quit -nographics -projectPath "$PROJECT" -executeMethod FarmLook.Apply -logFile "$LOG_DIR/farmlook.log" || {
  echo "farm look failed; tail:"; tail -30 "$LOG_DIR/farmlook.log"; }
grep -E "^\[FARMLOOK\]" "$LOG_DIR/farmlook.log" || true

# Tone mapping has to be attached by a script that is compiled after URP is installed, so it runs as
# its own stage here rather than from FarmLook, which is compiled before URP exists.
echo "== farm post: ACES tone mapping on the farm scene =="
"$UNITY_BIN" -batchmode -quit -nographics -projectPath "$PROJECT" -executeMethod FarmPost.Attach -logFile "$LOG_DIR/farm-post.log" || {
  echo "farm post failed; tail:"; tail -20 "$LOG_DIR/farm-post.log"; }
grep -E "^\[FARMPOST\]" "$LOG_DIR/farm-post.log" || true
fi

if [ -n "${SKIP_FRAMES:-}" ]; then
  echo "== frames skipped (SKIP_FRAMES set): going straight to the APK =="
else
echo "== render frames =="
if ! command -v xvfb-run >/dev/null 2>&1; then
  echo "installing xvfb and mesa software GL"
  apt-get update -qq && apt-get install -y -qq xvfb libgl1-mesa-dri libglx-mesa0 libglu1-mesa >/dev/null 2>&1 || echo "xvfb install failed"
fi
# Unity writes to stdout as well as the log file, and when the workflow's log pipe closes
# that write throws EPIPE and kills the capture partway through the frame list. The capture
# keeps its own log file, so its stdout goes nowhere.
xvfb-run -a -s "-screen 0 1280x720x24" "$UNITY_BIN" -batchmode -projectPath "$PROJECT" \
  -executeMethod RenderShots.RenderAll -force-glcore -logFile "$LOG_DIR/render.log" \
  >/dev/null 2>&1 || {
  echo "render step failed; tail:"; tail -40 "$LOG_DIR/render.log"; }
grep -E "^\[RENDER\]" "$LOG_DIR/render.log" || true
mkdir -p renders
# the render log always travels with the frames, so a failed capture answers its own questions
if [ -f "$LOG_DIR/render.log" ]; then
  { grep -E "^\[RENDER\]|^\[CLIP\]|Exception|uncaught|Aborted|Killed|EPIPE|OutOfMemory" "$LOG_DIR/render.log" | tail -80; } > renders/render-log.txt || true
  echo "--- raw tail of render.log ---" >> renders/render-log.txt
  tail -40 "$LOG_DIR/render.log" >> renders/render-log.txt || true
  tail -25 "$LOG_DIR/render.log" >> renders/render-log.txt || true
fi
if [ -d "$PROJECT/renders" ]; then mkdir -p renders && cp "$PROJECT"/renders/* renders/ 2>/dev/null; ls -l renders || true; fi
# the scene log travels with the frames, so a build answers its own questions
if [ -f "$LOG_DIR/scene.log" ]; then
  mkdir -p renders
  grep -E "^\[SCENE\]|^\[ALEX\]|^\[LOCO\]|Exception|error CS" "$LOG_DIR/scene.log" | tail -300 > renders/scene-log.txt || true
  echo "scene-log lines: $(wc -l < renders/scene-log.txt)"
fi

fi   # end of the frames block

# The capture stage above renders on the built-in pipeline and leaves
# GraphicsSettings.defaultRenderPipeline and QualitySettings.renderPipeline as null in the project
# settings, which the editor writes on quit. Every stage after it then draws URP materials with no
# pipeline: the skybox, which is built in, still looks right and everything else is solid magenta.
# Put the project's own pipeline back before the proof frame and the play capture run.
echo "== restore the URP pipeline after the built-in capture =="
"$UNITY_BIN" -batchmode -quit -projectPath "$PROJECT" -executeMethod UrpSetup.Restore -logFile "$LOG_DIR/urp-restore.log" || {
  echo "URP restore failed; tail:"; tail -20 "$LOG_DIR/urp-restore.log"; }
grep -E "^\[SETUP\]" "$LOG_DIR/urp-restore.log" || true

if [ "${FARM_SCENE:-}" = "1" ]; then
echo "== proof frame: the farm's own captures below stand in for the station proof =="
else
echo "== proof frame: the scene rendered with the game's own materials =="
if ! command -v xvfb-run >/dev/null 2>&1; then
  apt-get update -qq && apt-get install -y -qq xvfb libgl1-mesa-dri libglx-mesa0 libglu1-mesa >/dev/null 2>&1 || echo "xvfb install failed"
fi
mkdir -p renders
xvfb-run -a -s "-screen 0 1280x720x24" "$UNITY_BIN" -batchmode -projectPath "$PROJECT" \
  -executeMethod StationShot.Run -force-glcore -logFile "$LOG_DIR/shot.log" >/dev/null 2>&1 || true
grep -E "^\[SHOT\]" "$LOG_DIR/shot.log" || { echo "no [SHOT] lines; tail:"; tail -30 "$LOG_DIR/shot.log"; }
cp "$PROJECT"/renders/station_*.png renders/ 2>/dev/null || echo "no proof frames to copy"
if ! grep -q "\[SHOT\] PASS" "$LOG_DIR/shot.log" 2>/dev/null; then
  echo "the proof frame did not pass; not shipping an APK that might be magenta"
  publish_failure "$LOG_DIR/shot.log" "proof frame"
  exit 9
fi
fi   # end of the station proof frame block

echo "== real map frame: the train at a real station with the network map =="
if ! command -v xvfb-run >/dev/null 2>&1; then
  apt-get update -qq && apt-get install -y -qq xvfb libgl1-mesa-dri libglx-mesa0 libglu1-mesa >/dev/null 2>&1 || echo "xvfb install failed"
fi
xvfb-run -a -s "-screen 0 1280x720x24" "$UNITY_BIN" -batchmode -projectPath "$PROJECT" \
  -executeMethod RealMapShot.Run -force-glcore -logFile "$LOG_DIR/realmap.log" >/dev/null 2>&1 || true
grep -E "^\[REALMAP\]" "$LOG_DIR/realmap.log" || { echo "no [REALMAP] lines; tail:"; tail -30 "$LOG_DIR/realmap.log"; }
mkdir -p renders
cp "$PROJECT"/renders/real_map_*.png renders/ 2>/dev/null || echo "no real map frame to copy"
ls -l renders/real_map_*.png 2>/dev/null || true

echo "== in-app capture: the game's own screen, from play mode =="
if [ "${FARM_SCENE:-}" = "1" ]; then
xvfb-run -a -s "-screen 0 1280x720x24" "$UNITY_BIN" -batchmode -projectPath "$PROJECT" \
  -executeMethod FarmShot.Run -force-glcore -logFile "$LOG_DIR/farm-play.log" >/dev/null 2>&1 || true
grep -E "^\[FARM\]" "$LOG_DIR/farm-play.log" || { echo "no [FARM] lines; tail:"; tail -30 "$LOG_DIR/farm-play.log"; }
cp "$PROJECT"/renders/play_farm_*.png renders/ 2>/dev/null || echo "no farm captures"
else
xvfb-run -a -s "-screen 0 1280x720x24" "$UNITY_BIN" -batchmode -projectPath "$PROJECT" \
  -executeMethod PlayShot.Run -force-glcore -logFile "$LOG_DIR/play.log" >/dev/null 2>&1 || true
grep -E "^\[PLAY\]" "$LOG_DIR/play.log" || { echo "no [PLAY] lines; tail:"; tail -20 "$LOG_DIR/play.log"; }
cp "$PROJECT"/renders/play_*.png renders/ 2>/dev/null || echo "no in-app captures"
fi

# The package export is OFF: the build-log branch is public while the repository is, and the package
# carries his friend's locomotive and its textures. Turn it on only when the repository is private.
if [ "${EXPORT_LOCO_PACKAGE:-0}" = "1" ]; then
echo "== export the locomotive as a unity package, with real materials, and test the import =="
"$UNITY_BIN" -batchmode -quit -nographics -projectPath "$PROJECT" \
  -executeMethod LocoPackage.Export -logFile "$LOG_DIR/package.log" || echo "package export returned non-zero"
grep -E "^\[PKG\]" "$LOG_DIR/package.log" || { echo "no [PKG] lines; tail:"; tail -30 "$LOG_DIR/package.log"; }
cp "$PROJECT"/renders/ge_locomotive.unitypackage renders/ 2>/dev/null || echo "no package to copy"
ls -l renders/ge_locomotive.unitypackage 2>/dev/null || true
fi

if [ "${SKIP_APK:-1}" = "1" ]; then
  echo "== build apk skipped (SKIP_APK=1) =="
  echo "== done: frames only =="
  ls -l renders 2>/dev/null || true
  exit 0
fi

echo "== build apk =="
"$UNITY_BIN" -batchmode -quit -nographics -projectPath "$PROJECT" -executeMethod BuildAndroid.Build -logFile "$LOG_DIR/build.log" || {
  echo "build failed; tail:"; tail -80 "$LOG_DIR/build.log"; exit 5; }
grep -E "^\[BUILD\]" "$LOG_DIR/build.log" || true

if [ ! -f "$PROJECT/build/TrainSlice.apk" ]; then echo "APK missing"; exit 6; fi
mkdir -p build
cp "$PROJECT/build/TrainSlice.apk" build/TrainSlice.apk

# The shaders have to be inside the APK, not only in the editor. A shader name survives in the
# built data as a string, so this is a direct check rather than an assumption.
echo "== proof: the URP shaders are inside the APK =="
for name in "Universal Render Pipeline/Lit" "Universal Render Pipeline/Unlit" "Universal Render Pipeline/Simple Lit"; do
  hits=$(grep -a -o "$name" build/TrainSlice.apk | wc -l)
  echo "[APK] \"$name\": $hits occurrence(s) in the APK"
done
echo "== done =="
ls -l build/TrainSlice.apk
sha256sum build/TrainSlice.apk
