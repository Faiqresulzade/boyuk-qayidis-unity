#!/bin/bash
# Faz 1: full export of the old game (2.9.16) into data/export/. Deterministic: map layouts, heights, walk/water grids,
# geometry and tables come out byte-identical on every run (checked 3 Dec 2026); only per-enemy random personality,
# runtime counters and flag animation phases differ in mission_*.json.
#
# Needs: the old repo cloned at $OLD (default /home/claude/boyuk-qayidis), Node 18+, playwright-core + Chromium
# (paths: see lib.js; PW_CORE / PW_CHROME to override), Python 3 + numpy + Pillow (topview.py).
# Time: ~25 min on the cloud session (3 lanes for maps).
set -e
OLD=${OLD:-/home/claude/boyuk-qayidis}
cd "$(dirname "$0")"

# 1. build the old game pages, then the export pages (tester + release, with the __EXP hook)
if [ ! -f /root/bq/work/game213testaz.html ]; then
  bash "$OLD/workspace/restore_bq.sh" && bash "$OLD/workspace/work/b213.sh"
fi
python3 mkpage.py

# 2. tables, formulas, strings, save keys + analytics, inf regions
node tables.js
node formulas.js
node strings.js "$OLD"
node savekeys.js
node inf.js 30

# 3. maps + missions (3 lanes), then campaign variants (night / sniper)
node maps.js murovdag mercanli talis suqovusan cebrayil hadrut xocavend fuzuli xudaferin zengilan &
node maps.js mincivan agbend qubadli shusha azix agdam gedebey r1 r2 r3 r4 &
node maps.js hava mil ter araz xt at zr jt br r5 r6 r7 r8 &
wait
VARIANTS_ONLY=1 node maps.js murovdag mercanli talis suqovusan cebrayil hadrut xocavend fuzuli xudaferin zengilan \
  mincivan agbend qubadli shusha azix agdam gedebey

# 4. geometry -> glb, props (every builder piece + box kinds, water), ground colour map, top views, reference shots
#    (serial: shots/points.json is shared)
node geo.js
node props.js
node ground.js
node trees.js
node gfx.js && python3 gfx_pack.py
python3 topview.py
node shots.js

# 5. radio voice files and lines
mkdir -p ../../data/export/audio/vo
cp "$OLD"/app/src/main/assets/vo/*.mp3 ../../data/export/audio/vo/
cp "$OLD"/workspace/vo/lines.json ../../data/export/audio/vo_lines.json
python3 summary.py
