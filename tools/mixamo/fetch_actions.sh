#!/usr/bin/env bash
# T4.2b: the third-person action clips the old game used (its mixamo/make_tpanim.sh): Mixamo motion capture — reloads,
# grenade throws, the knife stab, holstering, the prone crawl and the stance changes — from the public Unity copy of the
# Mixamo library (github.com/S-N-D-R/UnityMixamoLibrary, Git LFS: pointer via git, data via media.githubusercontent.com,
# sha256-checked). Mixamo animations are free to use in games; the files are not kept in git (Art/Licensed is ignored).
# usage: fetch_actions.sh OUTDIR   (CI; needs internet)
set -u
OUT=${1:?outdir}; mkdir -p "$OUT"
R=/tmp/uml; P=Assets/MixamoAnimations
[ -d $R/.git ] || GIT_LFS_SKIP_SMUDGE=1 git clone -q --filter=blob:none --no-checkout https://github.com/S-N-D-R/UnityMixamoLibrary $R || { echo "FAILED clone"; exit 0; }
# library path | our name (the import rules and EnemySetup read the name)
while IFS='|' read -r f name; do
  f=$(echo "$f" | xargs); name=$(echo "$name" | xargs); [ -z "$f" ] && continue
  o="$OUT/$name.fbx"
  ptr=$(git -C $R cat-file -p "HEAD:$P/$f.fbx" 2>/dev/null) || { echo "NOPTR $f"; continue; }
  oid=$(echo "$ptr" | sed -n 's/^oid sha256://p')
  if [ -s "$o" ] && [ "$(sha256sum "$o" | cut -d' ' -f1)" = "$oid" ]; then echo "ok(cached) $name"; continue; fi
  u="https://media.githubusercontent.com/media/S-N-D-R/UnityMixamoLibrary/master/$P/$(python3 -c 'import sys,urllib.parse;print(urllib.parse.quote(sys.argv[1]))' "$f").fbx"
  curl -sS -L --max-time 120 -o "$o" "$u"
  if [ "$(sha256sum "$o" | cut -d' ' -f1)" = "$oid" ]; then echo "ok $(stat -c %s "$o") $name"; else echo "BAD $f"; rm -f "$o"; fi
done <<'LIST'
Weapons/rifle_aim_reload | aim reload
Weapons/rifle_aim_walk_reload | aim walk reload
Weapons/rifle_crouch_aim_reload | crouch aim reload
Weapons/rifle_prone_reload | prone reload
Weapons/rifle_aim_grenade | aim grenade
Weapons/rifle_aim_walk_grenade | aim walk grenade
Weapons/rifle_crouch_grenade | crouch grenade
Weapons/rifle_prone_grenade | prone grenade
Weapons/dualwield_attack_stab_right | knife stab
Weapons/rifle_holster_shoulder | holster shoulder
Weapons/rifle_unholster_shoulder | unholster shoulder
Weapons/rifle_prone_idle | prone idle
Weapons/rifle_prone_crawl_2 | prone crawl forward
Weapons/rifle_prone_crawl_back_1 | prone crawl backward
Weapons/rifle_prone_strafe_right | prone strafe right
Weapons/rifle_crouch_to_prone | crouch to prone
Weapons/rifle_prone_to_crouch | prone to crouch
Weapons/rifle_prone_death | prone death
LIST
ls "$OUT" | wc -l
