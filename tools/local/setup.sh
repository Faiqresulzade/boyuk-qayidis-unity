#!/usr/bin/env bash
# Q33 — the CI (unity.yml) on your own computer: assets into the project, then the Unity setup in batch mode.
# macOS / Linux / Windows (Git Bash). Unity 6000.3.30f1 from Unity Hub; close the Unity Editor first (batch mode needs the
# project unlocked). Usage:  bash tools/local/setup.sh            (maps: shusha fuzuli)
#                            BQ_MAPS="all" bash tools/local/setup.sh
# Env: BQ_ASSETS (default ../boyuk-qayidis-assets), UNITY (the editor executable; found automatically otherwise).
set -u
ROOT=$(cd "$(dirname "$0")/../.." && pwd); cd "$ROOT"
. "$ROOT/tools/local/env.sh"
ASSETS=${BQ_ASSETS:-$ROOT/../boyuk-qayidis-assets}
VER=$(grep -oE 'm_EditorVersion: \S+' ProjectSettings/ProjectVersion.txt | cut -d' ' -f2)
find_unity() {
  for u in "/Applications/Unity/Hub/Editor/$VER/Unity.app/Contents/MacOS/Unity" \
           "/c/Program Files/Unity/Hub/Editor/$VER/Editor/Unity.exe" "C:/Program Files/Unity/Hub/Editor/$VER/Editor/Unity.exe" \
           "${HUBDIR:-/nonexistent}/$VER/Editor/Unity.exe" "$HOME/Unity/Hub/Editor/$VER/Editor/Unity"; do [ -x "$u" ] && { echo "$u"; return; }; done
}
UNITY=${UNITY:-$(find_unity)}
[ -n "$UNITY" ] || { echo "Unity $VER tapılmadı — Unity Hub-dan qur və ya UNITY=... ver"; exit 1; }
echo "Unity: $UNITY"; mkdir -p ci-logs

echo "== 1) lisenziyalı assetlər ($ASSETS)"
[ -d "$ASSETS" ] || git clone -q https://github.com/Faiqresulzade/boyuk-qayidis-assets "$ASSETS"
git -C "$ASSETS" pull -q || true
mkdir -p Assets/_Game/Art/Licensed
for d in characters animations vegetation weapons props fps; do [ -d "$ASSETS/$d" ] && cp -R "$ASSETS/$d" Assets/_Game/Art/Licensed/; done
cp "$ASSETS/CREDITS.md" Assets/_Game/Art/Licensed/CREDITS.txt
echo "== 2) Poly Haven (CC0)"; python3 tools/assets/fetch_polyhaven.py || echo "!! Poly Haven alınmadı"
echo "== 3) səslər (CC0; 7z, ffmpeg, numpy lazımdır)"; bash tools/sounds/fetch.sh "${TMPDIR:-/tmp}/bq_sndpacks" Assets/_Game/Audio/Resources/Sounds | tail -5 || echo "!! səslər alınmadı"
echo "== 4) Mixamo TPS klipləri"; bash tools/mixamo/fetch_actions.sh Assets/_Game/Art/Licensed/animations/actions | tail -3

run() { n=$1; shift; echo "== $n"; "$UNITY" -batchmode -nographics -projectPath "$ROOT" "$@" -logFile "ci-logs/$n.log"; c=$?
  grep -E "\[BQ|error CS|Exception" "ci-logs/$n.log" | tail -40; [ $c -eq 0 ] || { echo "!!! $n uğursuz ($c) — ci-logs/$n.log"; exit $c; }; }
run 1_packages -executeMethod BQ.EditorBootstrap.CiEntry.InstallPackages
export BQ_MAPS=${BQ_MAPS:-"shusha fuzuli"}
run 4_setup -executeMethod BQ.EditorTools.ProjectSetup.RunAllBatch
echo "Hazırdır. Oyunçu laboratoriyası: bash tools/local/lab.sh"
