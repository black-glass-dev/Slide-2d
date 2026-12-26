#!/usr/bin/env bash
# Runs INSIDE the GameCI Unity editor container (started by .github/workflows/android-release.yml).
#   1. Takes one Personal seat with the Unity account e-mail and password (no .ulf file needed).
#   2. Builds the Android APK with BuildScript.BuildAndroid (writes build/Android/SlideDeco.apk).
#   3. Always gives the seat back on exit, even if the build fails.
# All logs go to /project/build-logs so the workflow can report them.

set -u

PROJECT=/project
LOG_DIR="$PROJECT/build-logs"
ACT_LOG="$LOG_DIR/activation.log"
BUILD_LOG="$LOG_DIR/unity-build.log"
SUMMARY="$LOG_DIR/failure-summary.txt"
APP_VERSION="${APP_VERSION:-0.1.0}"
APK="$PROJECT/build/Android/SlideDeco.apk"

mkdir -p "$LOG_DIR"
: > "$SUMMARY"

# Never print the e-mail or password. Only the exact values are replaced, so the rest of the log stays readable.
redact() {
  local line
  while IFS= read -r line || [ -n "$line" ]; do
    if [ -n "${UNITY_EMAIL:-}" ]; then line="${line//"$UNITY_EMAIL"/<email>}"; fi
    if [ -n "${UNITY_PASSWORD:-}" ]; then line="${line//"$UNITY_PASSWORD"/<password>}"; fi
    printf '%s\n' "$line"
  done
}

fail() {
  echo "$1" | tee -a "$SUMMARY"
  exit 1
}

LICENSING_CLIENT="$(find /opt/unity -name 'Unity.Licensing.Client' -type f 2>/dev/null | head -n 1)"
UNITY_BIN="$(command -v unity-editor || true)"
if [ -z "$UNITY_BIN" ]; then
  UNITY_BIN="$(find /opt/unity -maxdepth 3 -name Unity -type f 2>/dev/null | head -n 1)"
fi

echo "Licensing client: ${LICENSING_CLIENT:-NOT FOUND}"
echo "Unity binary:     ${UNITY_BIN:-NOT FOUND}"
{
  echo "Licensing client: ${LICENSING_CLIENT:-NOT FOUND}"
  echo "Unity binary: ${UNITY_BIN:-NOT FOUND}"
  echo "Editor version reported by the image:"
  if [ -n "$UNITY_BIN" ]; then "$UNITY_BIN" -version 2>/dev/null | head -n 1 || true; fi
} >> "$LOG_DIR/environment.txt" 2>&1
cat "$LOG_DIR/environment.txt"

[ -n "$LICENSING_CLIENT" ] || fail "Unity licensing client not found inside the image."
[ -n "$UNITY_BIN" ] || fail "Unity editor binary not found inside the image."

seat_taken=0
return_seat() {
  if [ "$seat_taken" = 1 ]; then
    echo "== Returning the Personal seat"
    "$LICENSING_CLIENT" --deactivate-all --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" 2>&1 | redact | tail -n 15
    echo "Seat return finished."
  fi
}
trap return_seat EXIT

echo "== Activating Personal seat"
seat_taken=1
"$LICENSING_CLIENT" --activate-all --include-personal --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" > "$ACT_LOG" 2>&1
act_status=$?
redact < "$ACT_LOG" | tail -n 40
if [ "$act_status" -ne 0 ] || ! grep -q 'Activation processed successfully' "$ACT_LOG"; then
  {
    echo "## Unity activation failed (exit $act_status, $(wc -l < "$ACT_LOG") output lines)"
    echo "Check: account password is set (Google-only accounts have none), the account has no 2FA prompt, and no Personal seat is stuck."
    echo ""
    echo "### Activation output (redacted)"
    redact < "$ACT_LOG" | tail -n 80
  } > "$SUMMARY"
  fail "Activation failed. See the summary."
fi
echo "Activation processed successfully."

echo "== Building Android APK (version $APP_VERSION)"
"$UNITY_BIN" -batchmode -nographics -quit \
  -projectPath "$PROJECT" \
  -buildTarget Android \
  -executeMethod BuildScript.BuildAndroid \
  -appVersion "$APP_VERSION" \
  -logFile "$BUILD_LOG"
build_status=$?

if [ "$build_status" -ne 0 ] || [ ! -f "$APK" ]; then
  {
    echo "## Unity Android build failed (editor exit $build_status, APK present: $([ -f "$APK" ] && echo yes || echo no))"
    echo ""
    echo "### Compiler and build errors"
    grep -E 'error CS|error:|Build failed|FAILED|Exception|BuildFailed|Scripting|Error building' "$BUILD_LOG" | head -n 120 || true
    echo ""
    echo "### Last 150 lines of the Unity log"
    tail -n 150 "$BUILD_LOG"
  } > "$SUMMARY"
  fail "Android build failed. See the summary."
fi

echo "APK built: $APK"
ls -lh "$APK"
