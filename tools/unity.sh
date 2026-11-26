#!/bin/bash
# Run the Unity editor headless on this project. ONLY ONE Unity may run on the project at a time,
# so every caller must go through this wrapper (it takes a lock and waits for other callers).
#   tools/unity.sh <logname> [extra Unity args...]
# Examples:
#   tools/unity.sh compile -quit                                   # import + compile only
#   tools/unity.sh build -quit -executeMethod HL.EditorTools.ProjectBuilder.BuildAll
#   tools/unity.sh editmode -runTests -testPlatform EditMode -testResults "$PWD/Logs/editmode.xml"
# Add -nographics yourself when no rendering is needed. Prints compile errors and [HL] lines from the log.
PROJ="$(cd "$(dirname "$0")/.." && pwd)"
LOCK="$PROJ/.unity_lock"
UNITY="/Applications/Unity/Hub/Editor/6000.6.8f1/Unity.app/Contents/MacOS/Unity"
[ $# -ge 1 ] || { echo "usage: tools/unity.sh <logname> [unity args]"; exit 2; }
start=$(date +%s)
while ! mkdir "$LOCK" 2>/dev/null; do
  pid=$(cat "$LOCK/pid" 2>/dev/null)
  if [ -n "$pid" ] && ! kill -0 "$pid" 2>/dev/null; then rm -rf "$LOCK"; continue; fi
  if [ $(( $(date +%s) - start )) -gt 5400 ]; then echo "unity.sh: lock timeout (held by pid $pid)"; exit 97; fi
  sleep 5
done
echo $$ > "$LOCK/pid"
trap 'rm -rf "$LOCK"' EXIT
rm -f "$PROJ"/Assets/InitTestScene*.unity "$PROJ"/Assets/InitTestScene*.unity.meta
NAME="$1"; shift
LOG="$PROJ/Logs/$NAME.log"
mkdir -p "$PROJ/Logs"
"$UNITY" -batchmode -projectPath "$PROJ" -logFile "$LOG" "$@"
code=$?
echo "unity exit code: $code   log: $LOG"
grep -E "error CS[0-9]+|warning CS0618|Compilation failed|Scripts have compiler errors|Exception|\[HL\]|another Unity instance" "$LOG" | sort -u | head -80
exit $code
