#!/usr/bin/env bash
# T4.13: download the CC0 packs of tools/sounds/packs.txt into $1 and cut the game's sounds (pick.txt) into $2.
# Needs internet (CI), 7z, ffmpeg, python3 + numpy. Binaries never go into git.
set -u
packs=${1:-packs}; out=${2:-picked}; here=$(cd "$(dirname "$0")" && pwd)
mkdir -p "$packs" && cd "$packs"
while read -r name url; do
  [ -z "${name:-}" ] && continue; case "$name" in \#*) continue;; esac
  [ -d "$name" ] && [ -n "$(ls -A "$name" 2>/dev/null)" ] && continue
  echo "== $name"
  if [[ "$url" == git:* ]]; then git clone -q --depth 1 "${url#git:}" "$name" || echo "FAILED $name";
  else
    ext="${url##*.}"; mkdir -p "$name"
    if [[ "$ext" == wav || "$ext" == ogg || "$ext" == flac || "$ext" == mp3 ]]; then curl -sSLf -A "Mozilla/5.0" -o "$name/$(basename "${url//%20/_}")" "$url" || echo "FAILED $name";
    else curl -sSLf -A "Mozilla/5.0" -o "$name.pkg" "$url" && (7z x -y -o"$name" "$name.pkg" >/dev/null || echo "UNPACK FAILED $name"); rm -f "$name.pkg"; fi
  fi
done < "$here/packs.txt"
cd - >/dev/null
python3 "$here/pick.py" "$packs" "$here/pick.txt" "$out"
