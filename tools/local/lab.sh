#!/usr/bin/env bash
# Q33 — the player lab on your own computer (minutes, not the CI's hour): PlayMode test PlayerLab (and the mission tour
# with ALL=1) in batch mode, then the frames → Shots/play_lab_fuzuli.mp4 (ffmpeg). Run tools/local/setup.sh once before.
set -u
ROOT=$(cd "$(dirname "$0")/../.." && pwd); cd "$ROOT"
. "$ROOT/tools/local/env.sh"
VER=$(grep -oE 'm_EditorVersion: \S+' ProjectSettings/ProjectVersion.txt | cut -d' ' -f2)
for u in "/Applications/Unity/Hub/Editor/$VER/Unity.app/Contents/MacOS/Unity" "/c/Program Files/Unity/Hub/Editor/$VER/Editor/Unity.exe" \
         "${HUBDIR:-/nonexistent}/$VER/Editor/Unity.exe" \
         "C:/Program Files/Unity/Hub/Editor/$VER/Editor/Unity.exe" "$HOME/Unity/Hub/Editor/$VER/Editor/Unity"; do [ -z "${UNITY:-}" ] && [ -x "$u" ] && UNITY=$u; done
FILTER=${ALL:+PlayTour|PlayerLab}; FILTER=${FILTER:-PlayerLab}
mkdir -p ci-logs
"$UNITY" -batchmode -projectPath "$ROOT" -runTests -testPlatform PlayMode -testFilter "$FILTER" \
  -testResults ci-logs/play.xml -logFile ci-logs/4c_play.log
grep -E "\[BQ-PLAY\]|Exception|error CS" ci-logs/4c_play.log | head -40
grep -oE 'total="[0-9]+" passed="[0-9]+" failed="[0-9]+"' ci-logs/play.xml | head -1
for d in Shots/play/*/; do m=$(basename "$d"); ls "$d"f_*.jpg >/dev/null 2>&1 || continue
  ffmpeg -loglevel error -y -framerate 15 -i "$d"f_%04d.jpg -c:v libx264 -pix_fmt yuv420p -crf 23 -preset veryfast "Shots/play_$m.mp4" && echo "video: Shots/play_$m.mp4"
done
