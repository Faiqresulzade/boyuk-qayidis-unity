# data/export — the old game as data (Faz 1)

Everything the Unity version needs from the old WebView game (2.9.16, versionCode 96), read from the **running game**
(headless Chromium) — not retyped. Produced by `tools/export/` (`run_all.sh` rebuilds all of it; ~25 min).
What is in it: [SUMMARY.md](SUMMARY.md).

Units: metres, radians. Axes as in the old game (three.js): **x east, y up, z south** (north = −z). Unity is left-handed
(x right, y up, **z forward**): the importer maps old `(x, y, z)` → Unity `(x, y, -z)` and old yaw `a` → Unity yaw
`−a` (old camera looks along `(−sin a, −cos a)` in xz; after z → −z that is `(−sin a, cos a)` = Unity's `(sin θ, cos θ)`
with θ = −a). Old pitch `p` (up positive) → Unity pitch `−p` (Unity x-rotation is down-positive). Keep the old coordinates in data, convert only in the importer.

## Determinism
Maps are built from fixed seeds: `world.json`, `height.f32`, `walk.u8`, `water.u8`, `geo.*`, `def_az.json` are
byte-identical between runs. `mission_*.json` differ only in per-enemy random personality (`pers`), runtime ids/stamps,
squad positions after spawn and flag animation phase — the Unity port randomises those the same way (see `formulas/`).

## Layout
| Path | What |
|---|---|
| `maps/<id>/def_az.json` | Map definition as the game holds it (`dl[id]`): name, dates, coords, facts, landmarks (+ text), brief, stages, missions, tod, menu camera, war damage params, victory texts. Functions appear as `{"$fn": name}` (their logic is in code: `formulas/`, or rebuilt from the built world below). English texts: `strings/defs_pairs.json` (same JSON paths). |
| `maps/<id>/world.json` | The built world: `houses` (rect, ground floor `gf`, `top`, `floors`, `door`, `windows`, `stair`, `dmg`, `part`, `box` = index into `boxes`), `walls` (house wall segments: centre, normal, along-vector, length `L`, base `Y`, `top`, material, tint, door/window `holes` [u0,u1] at ground level and `ha` all [u0,u1,y0,y1]), `boxes` (every collision box: min/max, `cover` tall/low, `solid`, `nav`, `mat` stone/brick/wood/metal/…, `house`), `cover` (cover points: pos, normal, low, side dir, box), `trees` ([x, z, scale, colour, conifer]), `labels` (3D name labels), `minimap` (rects with `kind`), `spots`, `posts`, `lootSpots`, `wire`, `hogs` (hedgehogs), `clear`, `height`/`walk`/`water` grid headers, `hbounds`, `world` (mountain ring height, fog distances), `deco` (graffiti / war-damage meshes present). |
| `maps/<id>/height.f32` | Terrain height grid, float32 LE, `w × d` row-major (row = z), cell 1 m, origin `world.height.x0/z0`. Bilinear between samples = the old `heightAt`. |
| `maps/<id>/walk.u8` | Walkability grid (`pi.block`), uint8, `w × d`, cell `cs` m (1.5), origin `world.walk.x0/z0`; 0 = walkable. |
| `maps/<id>/water.u8` | Water mask on the height grid (1 = water), only where the map has water. |
| `maps/<id>/mission_<mid>.json` | One mission as started by the game (difficulty normal, squad 4): `start`, `lend` (loadout), `stages` (type + every parameter), `stagePoints` (where each stage happens), `units` (enemy groups with their **base** spawn lists — patrol routes, roles, garrison house/floor, static, fixedY — before `__more` adds the difficulty/squad extras), `enemies` (spawned at start, with role/home/patrol/pers), `crates` (+ items), `items` (collectibles), `flags`, `raise`, `mines`, `wounded`, `depots`, `charges`, `staff`, `piles`, `lootMarks`, `convoy` / `fsq` paths, `vehicles`, `air`, `tod` (index into `tables/tod_*.json` `dc`), `rain`, `victory`. `mission_main@night.json` / `@sniper.json` = the variants of the campaign main missions (opened after the main win). |
| `maps/<id>/top.png` | Top view for checking (hillshade + geometry + boxes + houses + spawns red + stage points yellow + start green). 2 px per metre, north up. |
| `maps/<id>/shot_start.jpg` | First frame at mission start. |
| `maps/<id>/geo.glb` (+ `geo.bin`, `geo.json`) | **Not in git** (≈250 MB, rebuilt by `maps.js` + `geo.js`). Static geometry of the map as the old game draws it — blockout/reference for Unity (glTFast). |
| `maps/<id>/props.json` | (`props.js`) Every piece the old builder drew and every collision box, tagged with the builder that made it. `kinds` (minified name → builder: house, ruin, sandbags, bagWall, crate, trench, watchtower, bunker, checkpoint, car, truck, concrete, lowWall, minaret, mausoleum, caravanserai, bridge, fortRuin, mosqueHall, flagpole, townGrid, block, finalize…), `boxes` (same order as `world.boxes`: `k` innermost builder, `c` outermost, `s` source frame for the map's own code / `__props` / mission staging / wrecks `z7`; rocks carry their ellipsoid `ray`), `props` (batch adds in build order: batch `b` plain/stone/brick/facade/roof/bag/plug/inner, `k`, geometry `g` + three.js `p` params, local `bb`, position, `col`, Euler XYZ `rx/ry/rz`, scale `sx/sy/sz`; non-canonical geometry also `v` + `ix` local vertices; `b:"mdl"` small embedded models `m` barrel/barrel2/jerry/crate/tyre/barrier; `b:"water"` planes x,z→x1,z1 at y), `mdl` (those models' old bounds). |
| `maps/<id>/ground_col.png`, `ground_aux.png`, `ground.json` | (`ground.js`) The old terrain colour on a grid (`cs` m, 1 up to 2 km maps): col RGB = palette grass + the map's `paint()` (streets, roads, paths, craters, banks), before rock; aux R = rock weight on slopes, B = how much `paint()` changed the colour. PNG row 0 = `z0`, column 0 = `x0`. |
| `maps/<id>/trees.json` | (`trees.js`) The trees as the old renderer drew them (`m_`): `dec` broadleaf, `con` conifer (the map's `coniferP`, seeded), `brn` burnt — each `[x, y, z, sx, sy, ry, rx, rz, "rrggbb"]` (width / height factors of the unit model, yaw, tilt, varied colour); `unit` = the unit models' bounds `[minX, minY, minZ, maxX, maxY, maxZ]` (quality 1). `world.json` `trees` is only the planted list `[x, z, scale, colour, keep]` (the 5th value protects a tree from the clear zones; it is not a conifer flag). |
| `maps/<id>/gfx.json`, `gfx/<hash>.png` | (`gfx.js`, `gfx_pack.py`) The graffiti each mission sprays (`__gfxPlace`: house walls facing the start and the stages; the mission's names first, then the spray words): `{ missionId: [{ word, x, y, z, ry, w, h, png }] }` — plane centre, size in metres, facing `rotation.y`; the canvas pictures once each (≤ 512 px wide, 96-colour palette PNG with alpha). |
| `tables/all_{az,en}.json` | Every module-level table of the game (200), from the **release** page. Named extracts: `weapons_*` (`Hr` base guns, `PWS` shop guns, `PWM` optics/handling, `__ARMS` 2.9.15 guns, `__ZAF`, `__SL`, `__SH` shop/prices), `enemies_*` (`yg` difficulty), `tod_*` (`dc` 16 presets — values as the game runs them, i.e. after the 2.6.1 lighting lift), `ads_*` (`IH` limits per mission), `vehicles_*`, `ranks_*`, `squad_*`, `walls_*` (`__NAMES`, `__GLY` spray glyphs), `daily_*`, `skins_*`, `inf_*`. `_kinds_*` = type of every exported name. |
| `formulas/*.js` | Source of the rule functions (difficulty `Ss`/`__nbD`/`__lvE`/`__sqF`/`__more`, economy, daily, streaks, revive, ads, inf generator, vo key, walls, save/unlock, analytics, referral, squad) from the **release** page — what the C# port must reproduce. `_index.json` lists them. |
| `strings/` | `dom_pairs.json` (365 UI texts az/en by element path), `defs_pairs.json` (7 486 map/mission/radio/fact texts az/en by JSON path), `base_pairs.json` (1 791 az→en pairs of the 1.9.2 translation table). |
| `save/` | `keys_static.json` (every localStorage key + meaning), `keys.json` + `localStorage_{fresh,after}.json` (real values after a fresh start and winning Murovdağ ×3 + Mərcanlı). |
| `analytics/` | `events_static.json` (62 event names + param names from the source), `events_seen.json` (events fired in the save run, with examples). |
| `inf/expected_{az,en}.json` | `__infRegion(k)` for k = 1…30: name, district, biome, heavy, seed, missions, stages, points — test vectors for the C# generator. |
| `shots/<id>/*.jpg`, `shots/points.json` | Reference pictures (quality high, 1280×720, first person, HUD hidden) from the start and 18 m before every stage point of the main mission; `points.json` has the exact camera (x, y, z, yaw, pitch, fov, tod) for the same pictures in Unity. |
| `audio/vo/*.mp3`, `audio/vo_lines.json` | The 90 recorded radio lines (ElevenLabs "Arif") and all 256 radio lines; file name = `__voK(text)` (fnv1a32 of the normalised text, `formulas/vo.js`). |

## Things to know (found during the export)
- **Tester vs release.** The tester page forces coins to 999 999 and opens every map (`S0`, `Px`, `__blk`, `__vOwn`
  overridden). Maps/missions are exported from the tester page (everything reachable); tables, formulas and save keys
  from the release page (real rules).
- **`__more`** adds random extra soldiers per group at mission start: `n = round(len·((1+k)·F − 1))`, `k` = 0.4/0.65/0.9
  by difficulty × new-player factor, `F = __sqF()`. The export switches it off, so `units` are the designed lists.
- **Variants** (`__varMap`): `night` = all tod → 14 (night) + suppressed rifle; `sniper` = squad 1, `__sqF` = 1 and the
  map's own sniper spawns.
- `__gw` (house wall records) is reset on every map build; `walls` belong to that map only.
- Inf regions r1…r8 are the ones a fresh profile lists; any `r<k>` is built by `__infAdd(k)`.
