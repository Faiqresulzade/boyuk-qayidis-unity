// T2.6: map importer v1 — data/export/maps/<id> (Faz 1) -> Assets/_Game/Maps/<id>/<id>.unity (blockout) + MapInfo.
// The plan is the old game's exactly (Q11): terrain from the height grid, house walls with every door/window opening,
// floor/roof slabs, the old collision boxes, trees, and per mission the start, stage points and enemy spawns.
// Art comes later (Faz 3/7) on top of this layout.
//
// Axes: old (x east, y up, z south) -> Unity (x, y, -z); old yaw a -> Unity yaw -a (data/export/README.md).
// Which maps: env BQ_MAPS ("shusha", "shusha murovdag", "all"); default "shusha" (T2.6 acceptance).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BQ.Data;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BQ.EditorTools
{
    public static class MapImporter
    {
        public const string MapsDir = "Assets/_Game/Maps";
        const string MatDir = "Assets/_Game/Settings/Blockout";
        const float FloorH = 3.5f, WallT = 0.25f;

        static Vector3 U(double x, double y, double z) => new Vector3((float)x, (float)y, (float)-z);

        [MenuItem("Böyük Qayıdış/3. Xəritələri import et (BQ_MAPS və ya Şuşa)")]
        public static void ImportFromEnv()
        {
            string env = Environment.GetEnvironmentVariable("BQ_MAPS");
            var all = Directory.GetDirectories(Path.Combine(DataImporter.ExportDir, "maps"))
                .Where(d => File.Exists(Path.Combine(d, "world.json"))).Select(Path.GetFileName).OrderBy(s => s).ToList();
            var ids = string.IsNullOrWhiteSpace(env) ? new List<string> { "shusha" }
                : env.Trim() == "all" ? all : env.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            foreach (var id in ids)
            {
                if (!all.Contains(id)) { Debug.LogError("[BQ] Xəritə tapılmadı: " + id); continue; }
                Import(id);
            }
        }

        public static void Import(string id)
        {
            var t0 = DateTime.Now;
            string src = Path.Combine(DataImporter.ExportDir, "maps", id);
            string dst = $"{MapsDir}/{id}";
            Directory.CreateDirectory(dst + "/Data");
            var world = JObject.Parse(File.ReadAllText(Path.Combine(src, "world.json")));
            var def = JObject.Parse(File.ReadAllText(Path.Combine(src, "def_az.json")));
            var tables = AssetDatabase.LoadAssetAtPath<GameTables>(DataImporter.TablesAsset);
            EnsureMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Map_" + id);

            // ---- terrain
            var terrain = BuildTerrain(id, src, dst, (JObject)world["height"], out var grassW);
            terrain.transform.SetParent(root.transform, true);

            // ---- houses (T3.2): textured walls with framed openings, plank floors, hip roofs — HouseBuilder
            var housesGo = Child(root, "Houses");
            HouseBuilder.Build(id, world, housesGo.transform, $"{dst}/{id}_Houses.asset", M);

            // ---- props (T3.5): every other piece of the old builder rebuilt in PBR + real models, collision = the old boxes
            //      (PropBuilder, from props.json); a map exported without props.json keeps the blockout cubes below
            bool propsBuilt = PropBuilder.Build(id, src, world, terrain, root.transform, $"{dst}/{id}_Props.asset");
            var boxesGo = Child(root, "Boxes");
            int nb = 0;
            if (!propsBuilt) foreach (JObject b in (JArray)world["boxes"])
            {
                if (b["house"] != null && b["house"].Type != JTokenType.Null) continue;
                var mn = (JArray)b["min"]; var mx = (JArray)b["max"];
                Vector3 a = U((double)mn[0], (double)mn[1], (double)mn[2]), c = U((double)mx[0], (double)mx[1], (double)mx[2]);
                var size = new Vector3(Mathf.Abs(c.x - a.x), Mathf.Abs(c.y - a.y), Mathf.Abs(c.z - a.z));
                if (size.x < 0.01f || size.y < 0.01f || size.z < 0.01f) continue;
                string mat = (string)b["mat"] ?? "plain";
                var go = Cube(boxesGo.transform, $"Box_{nb++:0000}_{mat}_{(string)b["cover"] ?? "none"}", (a + c) * 0.5f, size, M(mat));
                if (b["solid"] != null && !(bool)b["solid"]) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            }

            // ---- grass clumps on the grass layer (T3.4), off houses / boxes / water
            GroundPainter.Grass(terrain, grassW, world, src);

            // ---- trees: as the old renderer drew them (trees.json: broadleaf / conifer / burnt, drawn size, yaw, tilt,
            //      colour); without it the planted list [x, z, scale, colour, keep] as broadleaf trees
            var treesGo = Child(root, "Trees");
            List<GameObject> Pf(params string[] patterns) => Directory.Exists(LicensedSetup.PrefabDir)
                ? patterns.SelectMany(p => Directory.GetFiles(LicensedSetup.PrefabDir, p)).Distinct().OrderBy(f => f).Select(f => AssetDatabase.LoadAssetAtPath<GameObject>(f.Replace('\\', '/'))).Where(g => g != null).ToList()
                : new List<GameObject>();
            // T3.4: licensed trees — conifers: pine + fir packs (Scots pines as fallback); broadleaf: oak, linden, maple, poplar
            var pines = Pf("Veg_pine_pack_Pine_big*.prefab", "Veg_pine_pack_Pine_large*.prefab", "Veg_pine_pack_Pine_medium*.prefab", "Veg_pine_pack_Pine_small*.prefab", "Veg_fir_pack_Large*.prefab", "Veg_fir_pack_Medium*.prefab");
            if (pines.Count == 0) pines = Pf("Pine_*.prefab");
            var broad = Pf("Veg_oak_pack_Big*.prefab", "Veg_oak_pack_Large*.prefab", "Veg_oak_pack_Medium*.prefab", "Veg_oak_pack_Small*.prefab", "Veg_linden.prefab",
                           "Veg_poplar.prefab");
            var hgt = pines.Concat(broad).Distinct().ToDictionary(g => g, PrefabHeight);
            Debug.Log($"[BQ] ağac prefabları: {pines.Count} iynəyarpaq ({Range(pines, hgt)}), {broad.Count} enliyarpaq ({Range(broad, hgt)})");
            var treeList = new List<OldTree>();
            string treesPath = Path.Combine(src, "trees.json");
            if (File.Exists(treesPath))
            {
                var tj = JObject.Parse(File.ReadAllText(treesPath));
                float UnitH(string k) => tj["unit"]?[k] is JArray u ? (float)(double)u[4] : 5f;
                foreach (var (k, kind) in new[] { ("dec", 0), ("con", 1), ("brn", 2) })
                    foreach (JArray q in (JArray)tj[k] ?? new JArray())
                        treeList.Add(new OldTree { x = (float)q[0], z = (float)q[2], h = UnitH(k) * (float)q[4], ry = (float)q[5], tilt = (float)q[6], col = "#" + (string)q[8], kind = kind });
            }
            else
                foreach (JArray tr in (JArray)world["trees"])
                    treeList.Add(new OldTree { x = (float)(double)tr[0], z = (float)(double)tr[1], h = 5.75f * (float)(double)tr[2], col = tr.Count > 3 && tr[3].Type == JTokenType.String ? (string)tr[3] : null });
            int[] made = new int[3];
            foreach (var t in treeList)
            {
                float y = terrain.SampleHeight(U(t.x, 0, t.z)) + terrain.transform.position.y;
                var set = t.kind == 1 ? pines : broad;
                if (set.Count > 0)
                {
                    // height = the old drawn height; one of the 3 variants whose own height is closest (natural proportions,
                    // scale 0.6–1.6), picked by a hash of the position; the old yaw and tilt
                    float target = t.h;
                    var near = set.Where(g => hgt[g] > 0.5f).OrderBy(g => Mathf.Abs(Mathf.Log(hgt[g] / target))).Take(3).ToList();
                    if (near.Count == 0) near = set;
                    var pf = near[(int)(Mathf.Abs(t.x * 7.13f + t.z * 3.71f)) % near.Count];
                    var pi = (GameObject)PrefabUtility.InstantiatePrefab(pf, treesGo.transform);
                    float ph = hgt[pf];
                    pi.name = (t.kind == 2 ? "Burnt_" : "") + pf.name;
                    pi.transform.position = U(t.x, y - 0.1f, t.z);
                    pi.transform.rotation = Quaternion.Euler(-t.tilt * Mathf.Rad2Deg, -t.ry * Mathf.Rad2Deg, t.tilt * Mathf.Rad2Deg);
                    pi.transform.localScale = Vector3.one * (ph > 0.5f ? Mathf.Clamp(target / ph, 0.6f, 1.6f) : 1f);
                    foreach (var r in pi.GetComponentsInChildren<Renderer>())
                    {
                        var ms = r.sharedMaterials; bool ch = false;
                        for (int i = 0; i < ms.Length; i++)
                        {
                            // burnt: no leaves, charred bark; broadleaf: the old autumn yellow / orange / red-brown
                            var a = t.kind == 2 ? (LicensedSetup.IsLeaf(ms[i]) ? Invisible() : Charred(ms[i])) : t.kind == 0 && t.col != null ? LicensedSetup.Autumn(ms[i], t.col) : ms[i];
                            if (a != ms[i]) { ms[i] = a; ch = true; }
                        }
                        if (ch) r.sharedMaterials = ms;
                        if (t.kind == 2) r.shadowCastingMode = ShadowCastingMode.On;
                    }
                    GameObjectUtility.SetStaticEditorFlags(pi, StaticEditorFlags.BatchingStatic);
                    made[t.kind]++;
                    continue;
                }
                bool con = t.kind == 1;
                Prim(PrimitiveType.Cylinder, treesGo.transform, "Tree", U(t.x, y + t.h * 0.25f, t.z), new Vector3(0.35f, t.h * 0.25f, 0.35f), M("wood"));
                if (t.kind != 2)
                    Prim(con ? PrimitiveType.Capsule : PrimitiveType.Sphere, treesGo.transform, "Crown", U(t.x, y + t.h * 0.7f, t.z),
                        con ? new Vector3(t.h * 0.3f, t.h * 0.45f, t.h * 0.3f) : new Vector3(t.h * 0.75f, t.h * 0.6f, t.h * 0.75f), M("leaves"), true);
            }
            if (treeList.Count > 0) Debug.Log($"[BQ] ağaclar ({(File.Exists(treesPath) ? "trees.json" : "world.json")}): {made[0]} enliyarpaq, {made[1]} iynəyarpaq, {made[2]} yanmış");

            // ---- labels (old 3D names), minimap rects are kept in data
            var labelsGo = Child(root, "Labels");
            foreach (JObject l in (JArray)world["labels"])
            {
                var go = new GameObject("Label_" + (string)l["text"]);
                go.transform.SetParent(labelsGo.transform, false);
                go.transform.position = U((double)l["x"], (double)l["y"], (double)l["z"]);
            }

            // ---- lighting from the main mission's time of day
            var missionFiles = Directory.GetFiles(src, "mission_*.json").OrderBy(f => f).ToList();
            int mainTod = 0;
            var mainFile = missionFiles.FirstOrDefault(f => Path.GetFileName(f) == "mission_main.json");
            if (mainFile != null) mainTod = DataImporter.I(JObject.Parse(File.ReadAllText(mainFile))["tod"]);
            var tod = ApplyTod(tables, mainTod, $"{dst}/{id}_Sky.mat");

            // ---- far mountains around the map (T3.3), in the time-of-day colours, fog-free like the old rings
            Backdrop(id, terrain, root.transform, $"{dst}/{id}_Backdrop.asset", tod);
            // ---- post-processing (T3.6): one global volume per map, tuned to its main time of day
            PostFx(id, root.transform, $"{dst}/{id}_PostFx.asset", mainTod);

            // ---- missions: markers + MapInfo
            var info = AssetDatabase.LoadAssetAtPath<MapInfo>($"{dst}/{id}_Info.asset");
            if (info == null) { info = ScriptableObject.CreateInstance<MapInfo>(); AssetDatabase.CreateAsset(info, $"{dst}/{id}_Info.asset"); }
            info.id = id; info.nameAz = (string)def["name"]; info.order = DataImporter.I(def["order"]);
            info.kind = def["special"] != null && def["special"].Type == JTokenType.Boolean && (bool)def["special"] ? MapKind.Special
                : def["inf"] != null && def["inf"].Type == JTokenType.Boolean && (bool)def["inf"] ? MapKind.Endless : MapKind.Campaign;
            info.coords = (string)def["coords"]; info.date = (string)def["date"]; info.occupied = (string)def["occupied"]; info.liberated = (string)def["liberated"];
            info.heli = Flag(def, "heli"); info.tank = Flag(def, "tank"); info.uav = Flag(def, "uav"); info.xt = Flag(def, "xt"); info.jet = Flag(def, "jet"); info.br = Flag(def, "br");
            info.defJson = CopyText(Path.Combine(src, "def_az.json"), $"{dst}/Data/def_az.json");
            info.worldJson = CopyText(Path.Combine(src, "world.json"), $"{dst}/Data/world.json");
            // runtime collision world (T4.1): BoxWorld's own compact form + the height grid and water mask as bytes
            {
                var pjPath = Path.Combine(src, "props.json");
                var tjPath = Path.Combine(src, "trees.json");
                var col = BQ.Core.Player.BoxWorld.CollisionJson(world, File.Exists(pjPath) ? JObject.Parse(File.ReadAllText(pjPath)) : null, def,
                                                                File.Exists(tjPath) ? JObject.Parse(File.ReadAllText(tjPath)) : null);
                File.WriteAllText($"{dst}/Data/collision.json", col.ToString(Newtonsoft.Json.Formatting.None));
                AssetDatabase.ImportAsset($"{dst}/Data/collision.json");
                info.collisionJson = AssetDatabase.LoadAssetAtPath<TextAsset>($"{dst}/Data/collision.json");
                File.Copy(Path.Combine(src, "height.f32"), $"{dst}/Data/height.bytes", true);
                AssetDatabase.ImportAsset($"{dst}/Data/height.bytes");
                info.heightBytes = AssetDatabase.LoadAssetAtPath<TextAsset>($"{dst}/Data/height.bytes");
                if (File.Exists(Path.Combine(src, "water.u8")))
                {
                    File.Copy(Path.Combine(src, "water.u8"), $"{dst}/Data/water.bytes", true);
                    AssetDatabase.ImportAsset($"{dst}/Data/water.bytes");
                    info.waterBytes = AssetDatabase.LoadAssetAtPath<TextAsset>($"{dst}/Data/water.bytes");
                }
                if (File.Exists(Path.Combine(src, "walk.u8")))
                {
                    File.Copy(Path.Combine(src, "walk.u8"), $"{dst}/Data/walk.bytes", true);
                    AssetDatabase.ImportAsset($"{dst}/Data/walk.bytes");
                    info.walkBytes = AssetDatabase.LoadAssetAtPath<TextAsset>($"{dst}/Data/walk.bytes");
                }
            }
            info.missions.Clear();
            var misGo = Child(root, "Missions");
            // enemy soldiers at their spawns (targets until the AI of Faz 5): the armoured enemy model, rifle idle, rifle in hands
            GameObject LP(string n) => AssetDatabase.LoadAssetAtPath<GameObject>($"{LicensedSetup.PrefabDir}/{n}.prefab");
            var enemyPf = LP("Char_enemy_armored") ?? LP("Char_soldier_olive"); var gunPf = LP("Weapon_ak74m");
            var idleCtl = EnemySetup.Controller();
            int nEnemies = 0;
            Vector3? start0 = null;
            foreach (var f in missionFiles)
            {
                string mid = Path.GetFileNameWithoutExtension(f).Substring("mission_".Length);
                var m = JObject.Parse(File.ReadAllText(f));
                var mi = new MissionInfo
                {
                    id = mid, tod = DataImporter.I(m["tod"]), rain = DataImporter.F(m["rain"]),
                    stageCount = (m["stages"] as JArray)?.Count ?? 0,
                    enemySpawns = (m["units"] as JArray)?.Sum(u => (u["list"] as JArray)?.Count ?? 0) ?? 0,
                    json = CopyText(f, $"{dst}/Data/{Path.GetFileName(f).Replace('@', '_')}"),
                };
                var title = (m["stages"] as JArray)?.FirstOrDefault()?["title"];
                mi.title = title != null ? (string)title : mid;
                info.missions.Add(mi);
                if (mid.Contains("@")) continue;                         // variants share the base layout markers
                var mg = Child(misGo, "Mission_" + mid);
                mg.SetActive(mid == "main");
                if (m["start"] is JObject st && st["x"] != null)
                {
                    var s = Marker(mg.transform, "Start", Ground(terrain, (double)st["x"], (double)st["z"]), M("m_start"), 1.2f);
                    start0 = s.transform.position;
                    s.transform.rotation = Quaternion.Euler(0, -(float)(double)(st["yaw"] ?? 0) * Mathf.Rad2Deg, 0);
                }
                int si = 0;
                foreach (var sp in (JArray)m["stagePoints"] ?? new JArray())
                {
                    si++;
                    if (sp is JObject p && p["x"] != null) Marker(mg.transform, $"Stage_{si}", Ground(terrain, (double)p["x"], (double)p["z"]), M("m_stage"), 1.5f);
                }
                foreach (JObject u in (JArray)m["units"] ?? new JArray())
                {
                    var ug = Child(mg, "Group_" + (string)u["group"]);
                    foreach (var e in (JArray)u["list"] ?? new JArray())
                        if (e is JObject o && o["x"] != null && o["x"].Type != JTokenType.Null)
                        {
                            var em = Marker(ug.transform, "Enemy_" + ((string)o["role"] ?? "rifle"), Ground(terrain, (double)o["x"], (double)o["z"]), M("m_enemy"), 0.6f);
                            if (enemyPf != null) nEnemies += EnemyAt(em.transform, enemyPf, gunPf, idleCtl, start0, o, (int?)u["group"] ?? 0);
                        }
                }
            }
            EditorUtility.SetDirty(info);
            if (nEnemies > 0) Debug.Log($"[BQ] düşmən əsgərlər: {nEnemies} (missiya qrupları üzrə)");
            // the main mission's start staging (PropBuilder) belongs to that mission's group
            var staging = root.transform.Find("Staging"); var mainMis = misGo.transform.Find("Mission_main");
            if (staging != null && mainMis != null) staging.SetParent(mainMis, true);
            // graffiti (T3.8): the old game's sprayed names and words, per mission (tools/export/gfx.js)
            string gfxPath = Path.Combine(src, "gfx.json");
            if (File.Exists(gfxPath))
                Debug.Log($"[BQ] qraffiti: {GraffitiBuilder.Build(JObject.Parse(File.ReadAllText(gfxPath)), misGo.transform)} (missiyalar üzrə)");
            // the main mission's rain (BQ.World.RainFx follows the camera at run time)
            float mainRain = info.missions.Where(mm => mm.id == "main").Select(mm => mm.rain).FirstOrDefault();
            var rainPf = AssetDatabase.LoadAssetAtPath<GameObject>(FxBuilder.RainPrefabPath);
            if (rainPf != null && mainRain > 0.01f && rainPf.GetComponent<BQ.World.RainFx>() != null)
            {
                var rg = (GameObject)PrefabUtility.InstantiatePrefab(rainPf);
                rg.transform.SetParent(mainMis != null ? mainMis : root.transform, false);
                rg.GetComponent<BQ.World.RainFx>().amount = Mathf.Clamp01(mainRain);
            }
            // the far smoke columns (old Ee.plumes, read from the page: plumes.json)
            string plPath = Path.Combine(src, "plumes.json");
            var plPf = AssetDatabase.LoadAssetAtPath<GameObject>(FxBuilder.PlumePrefabPath);
            if (plPf != null && File.Exists(plPath))
            {
                var pj = JObject.Parse(File.ReadAllText(plPath));
                var arr = (JArray)pj["plumes"] ?? new JArray(); var ems = (JArray)pj["emitters"] ?? new JArray();
                var pg = (GameObject)PrefabUtility.InstantiatePrefab(plPf); pg.transform.SetParent(root.transform, false);
                var fx = pg.GetComponent<BQ.World.PlumeFx>();
                fx.plumes = arr.OfType<JArray>().Select(a => new Vector4((float)(double)a[0], (float)(double)a[1], -(float)(double)a[2], (float)(double)a[3])).ToArray();
                // near burning wrecks / ruins: x, y, z (Unity), flags (1 fire, 2 smoke, 4 big), rate
                fx.emitters = ems.OfType<JArray>().Select(a => new BQ.World.PlumeFx.Emitter
                {
                    pos = new Vector3((float)(double)a[0], (float)(double)a[1], -(float)(double)a[2]),
                    fire = (double)a[3] > 0, smoke = (double)a[4] > 0, big = (double)a[5] > 0, rate = (float)(double)a[6],
                }).ToArray();
                Debug.Log($"[BQ] uzaq tüstü sütunları: {arr.Count}, yanan yer: {ems.Count}");
            }

            // ---- runtime: the map's collision world (MapRuntime) and the player at the main start (T4.1/T4.2);
            //      without the Player prefab a plain camera stands there
            var rt = root.AddComponent<BQ.Gameplay.MapRuntime>(); rt.info = info;
            root.AddComponent<BQ.Gameplay.MissionDirector>();   // T6.1: the main mission runs (groups spawn by stage / distance)
            var start = misGo.transform.Find("Mission_main/Start");
            var playerPf = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerSetup.PrefabPath);
            if (playerPf != null)
            {
                var pl = (GameObject)PrefabUtility.InstantiatePrefab(playerPf);
                if (start != null) pl.transform.SetPositionAndRotation(start.position, start.rotation);
                pl.GetComponent<BQ.Gameplay.PlayerController>().map = rt;
            }
            else
            {
                var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                if (start != null) { cam.transform.position = start.position + Vector3.up * 1.65f; cam.transform.rotation = start.rotation; }
                cam.GetComponent<Camera>().farClipPlane = 4000;   // the far mountains reach ~3 km
            }

            string scenePath = $"{dst}/{id}.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            info.scenePath = scenePath;
            AssetDatabase.SaveAssets();
            Debug.Log($"[BQ] Xəritə {id}: {((JArray)world["walls"]).Count} divar, {((JArray)world["houses"]).Count} ev, {nb} qutu, {((JArray)world["trees"]).Count} ağac, {info.missions.Count} missiya — {(DateTime.Now - t0).TotalSeconds:0.0} s");
        }

        // ------------------------------------------------------------------ terrain
        static Terrain BuildTerrain(string id, string src, string dst, JObject h, out float[,] grassW)
        {
            int w = (int)h["w"], d = (int)h["d"]; double x0 = (double)h["x0"], z0 = (double)h["z0"];
            var raw = File.ReadAllBytes(Path.Combine(src, "height.f32"));
            var H = new float[w * d];
            Buffer.BlockCopy(raw, 0, H, 0, Math.Min(raw.Length, H.Length * 4));
            float hmin = H.Min(), hmax = H.Max(), range = Mathf.Max(1f, hmax - hmin);
            int n = Math.Max(w, d) - 1, res = 33;
            while (res - 1 < n && res < 4097) res = (res - 1) * 2 + 1;
            float sizeX = w - 1, sizeZ = d - 1;
            var heights = new float[res, res];
            for (int r = 0; r < res; r++)
            {
                // Unity row r -> unity z = -(z0+d-1) + r/(res-1)*sizeZ -> old z = (z0+d-1) - r/(res-1)*sizeZ
                double oz = (d - 1) - (double)r / (res - 1) * sizeZ;      // grid row (old z - z0)
                for (int c = 0; c < res; c++)
                {
                    double ox = (double)c / (res - 1) * sizeX;
                    heights[r, c] = (Bilinear(H, w, d, ox, oz) - hmin) / range;
                }
            }
            var td = new TerrainData { heightmapResolution = res };
            td.size = new Vector3(sizeX, range, sizeZ);
            td.SetHeights(0, 0, heights);
            string tdPath = $"{dst}/{id}_Terrain.asset";
            AssetDatabase.DeleteAsset(tdPath);
            AssetDatabase.CreateAsset(td, tdPath);
            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "Terrain";
            go.transform.position = new Vector3((float)x0, hmin, (float)-(z0 + d - 1));
            var t = go.GetComponent<Terrain>();
            t.materialTemplate = M("terrain");
            // the terrain is created fully static (lightmap static): with nothing baked its indirect light came from an empty
            // lightmap — slopes facing away from the moon (the Shusha cliff) were black. Ambient from the probe instead.
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            t.lightmapIndex = -1;
            grassW = GroundPainter.Paint(td, src, h);   // T3.3: the old ground colours → grass / dirt / road / rock layers
            return t;
        }

        static string Range(List<GameObject> set, Dictionary<GameObject, float> h) =>
            set.Count == 0 ? "-" : $"{set.Min(g => h[g]):0.#}–{set.Max(g => h[g]):0.#} m";

        sealed class OldTree { public float x, z, h, ry, tilt; public string col; public int kind; }   // kind: 0 broadleaf, 1 conifer, 2 burnt

        static Material invisibleMat;
        /// <summary>Draws nothing (leaf slots of the burnt trees).</summary>
        static Material Invisible()
        {
            if (invisibleMat != null) return invisibleMat;
            const string path = "Assets/_Game/Art/Generated/Trees/Invisible.mat";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            invisibleMat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (invisibleMat == null) { invisibleMat = new Material(Shader.Find("BQ/Invisible")); AssetDatabase.CreateAsset(invisibleMat, path); }
            return invisibleMat;
        }

        static readonly Dictionary<Material, Material> CharredCache = new Dictionary<Material, Material>();
        /// <summary>The bark of a burnt tree: the same material, dark charcoal.</summary>
        static Material Charred(Material m)
        {
            if (m == null) return null;
            if (CharredCache.TryGetValue(m, out var c) && c != null) return c;
            string path = $"Assets/_Game/Art/Generated/Trees/Charred_{new string(m.name.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray())}.mat";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            c = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (c == null) { c = new Material(m); AssetDatabase.CreateAsset(c, path); } else c.CopyPropertiesFromMaterial(m);
            if (c.HasProperty("_BaseColor")) c.SetColor("_BaseColor", new Color(0.2f, 0.18f, 0.16f));
            if (c.HasProperty("baseColorFactor")) c.SetColor("baseColorFactor", new Color(0.2f, 0.18f, 0.16f));
            if (c.HasProperty("_Smoothness")) c.SetFloat("_Smoothness", 0.1f);
            EditorUtility.SetDirty(c);
            return CharredCache[m] = c;
        }

        /// <summary>Height of a prefab asset from its meshes (Renderer.bounds is not reliable on assets outside a scene).</summary>
        public static float PrefabHeight(GameObject pf) => PrefabBounds(pf).size.y;

        public static Bounds PrefabBounds(GameObject pf)
        {
            var b = new Bounds(); bool first = true;
            var root = pf.transform.worldToLocalMatrix;
            foreach (var mf in pf.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.GetComponent<Renderer>() == null) continue;
                var mb = mf.sharedMesh.bounds; var m = root * mf.transform.localToWorldMatrix;
                for (int k = 0; k < 8; k++)
                {
                    var c = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
                    if (first) { b = new Bounds(c, Vector3.zero); first = false; } else b.Encapsulate(c);
                }
            }
            return b;
        }

        static float Bilinear(float[] H, int w, int d, double x, double z)
        {
            x = Math.Max(0, Math.Min(w - 1, x)); z = Math.Max(0, Math.Min(d - 1, z));
            int i = Math.Min(w - 2, (int)x), j = Math.Min(d - 2, (int)z);
            double fx = x - i, fz = z - j;
            double a = H[j * w + i], b = H[j * w + i + 1], c = H[(j + 1) * w + i], e = H[(j + 1) * w + i + 1];
            return (float)((a * (1 - fx) + b * fx) * (1 - fz) + (c * (1 - fx) + e * fx) * fz);
        }

        static Vector3 Ground(Terrain t, double x, double z)
        {
            var p = U(x, 0, z);
            p.y = t.SampleHeight(p) + t.transform.position.y;
            return p;
        }

        // ------------------------------------------------------------------ walls with openings
        // Wall record: centre (cx,cz), outward normal (nx,nz), along (ux,uz), length L, base Y, top; ha = [u0,u1,y0,y1]
        // with u measured from the wall start = centre - along*L/2 (old k(at,u,y,off)).
        static void BuildWall(JObject w, Transform parent)
        {
            double cx = (double)w["cx"], cz = (double)w["cz"], nx = (double)w["nx"], nz = (double)w["nz"], ux = (double)w["ux"], uz = (double)w["uz"];
            double L = (double)w["L"], Y = (double)w["Y"], top = (double)w["top"];
            var holes = ((JArray)w["ha"] ?? new JArray()).Select(a => new[] { (double)a[0], (double)a[1], (double)a[2], (double)a[3] }).ToList();
            var go = new GameObject("Wall");
            go.transform.SetParent(parent, false);
            var mat = M((string)w["mat"] == "stone" ? "stone" : "plaster");
            foreach (var r in BQ.Core.WallOpenings.SolidRects(L, Y, top, holes))
            {
                double um = (r[0] + r[1]) / 2, ym = (r[2] + r[3]) / 2, off = -WallT / 2;   // wall thickness inwards
                var centre = U(cx + ux * (um - L / 2) + nx * off, ym, cz + uz * (um - L / 2) + nz * off);
                var piece = Cube(go.transform, "Piece", centre, new Vector3((float)(r[1] - r[0]), (float)(r[3] - r[2]), WallT), mat);
                // local x along the wall, local z along the normal (Unity axes: along = (ux, -uz))
                piece.transform.rotation = Quaternion.LookRotation(new Vector3((float)nx, 0, (float)-nz), Vector3.up);
                piece.transform.localScale = new Vector3((float)(r[1] - r[0]), (float)(r[3] - r[2]), WallT);
            }
        }

        static void Slab(Transform parent, double x0, double x1, double z0, double z1, float y, float thick, Material m)
        {
            Cube(parent, "Slab", U((x0 + x1) / 2, y - thick / 2, (z0 + z1) / 2), new Vector3((float)(x1 - x0), thick, (float)(z1 - z0)), m);
        }

        // ------------------------------------------------------------------ lighting
        static TodPreset ApplyTod(GameTables tables, int idx, string skyPath)
        {
            TodPreset used = null;
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            var tods = tables != null && tables.tod != null && tables.tod.Count > 0 ? tables.tod : DataImporter.LoadTod();
            Debug.Log($"[BQ] işıq: vaxt preseti {idx} ({(tables != null && tables.tod != null && tables.tod.Count > 0 ? "GameTables" : "export")}), {tods.Count} preset");
            if (idx >= 0 && idx < tods.Count)
            {
                var p = tods[idx]; used = p;
                float k = LightScale(idx), ka = AmbientScale(idx);
                sun.color = p.sunColor; sun.intensity = p.sun * k;
                sun.shadowStrength = k < 1f ? 0.72f : 0.9f;   // night: moon shadows were nearly black against the old frames
                var dir = p.SunDirUnity.normalized;
                sunGo.transform.rotation = Quaternion.LookRotation(-dir, Vector3.up);
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = p.hemiSky * p.hemi * 0.5f * ka;
                // the old had only a hemisphere light: a wall (normal sideways) gets half sky + half ground, not the horizon / fog
                // colour (that left the Shusha cliff and house walls near black at night)
                RenderSettings.ambientEquatorColor = (p.hemiSky + p.hemiGround) * 0.5f * p.hemi * ka;   // old hemisphere strength on walls (the debug ray: the Shusha cliff is gray_rocks facing away from the moon — ambient only)
                RenderSettings.ambientGroundColor = p.hemiGround * p.hemi * 0.5f * ka;
                var ml = sunGo.AddComponent<BQ.World.MapLighting>();
                ml.sky = RenderSettings.ambientSkyColor; ml.equator = RenderSettings.ambientEquatorColor; ml.ground = RenderSettings.ambientGroundColor;
                ml.reflections = Mathf.Clamp01(k);
                // the view model's lights follow the world as in the old game (old intensities: hemi × 1.38, sun × 2.2)
                ml.vmHemi = p.hemiSky; ml.vmHemiI = Mathf.Max(1f, p.hemi * 1.38f * .8f);
                ml.vmKey = p.sunColor; ml.vmKeyI = Mathf.Max(.9f, p.sun * 2.2f * 1.1f);
                ml.vmLight = Mathf.Clamp01(p.sun * 2.2f / 2.6f);
                if (idx == 0 || idx == 1 || idx == 14) { ml.vmHemiI *= BQ.World.TodLook.NightArms; ml.vmKeyI *= BQ.World.TodLook.NightArms; }
                ml.Apply();
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = p.fog; RenderSettings.fogStartDistance = p.far * 0.3f; RenderSettings.fogEndDistance = p.far * (k < .5f ? 4f : 2.4f);   // day: the old haze is close
            }
            else sunGo.transform.rotation = Quaternion.Euler(50, -30, 0);
            RenderSettings.sun = sun;
            var sky = PolyHavenSetup.Sky(SkyFor(idx));
            if (sky != null)
            {
                // the map's own copy: the HDRI's brightness is matched to the old preset (night skies are much darker)
                AssetDatabase.DeleteAsset(skyPath);
                var m = new Material(sky);
                m.SetFloat("_Exposure", SkyExposure(idx));
                // the old sky was the preset's own gradient (sky → horizon): tint the photo sky toward the old horizon hue
                // (Füzuli's warm dusty horizon read blue-grey with the plain HDRI); 0.5 grey is no tint for Skybox/Panoramic
                if (used != null && m.HasProperty("_Tint"))
                {
                    Color h = Color.Lerp(used.horizon, used.sky, .3f); float lum = Mathf.Max(.05f, h.r * .2126f + h.g * .7152f + h.b * .0722f);
                    var hue = new Color(h.r / lum, h.g / lum, h.b / lum);
                    m.SetColor("_Tint", Color.Lerp(new Color(.5f, .5f, .5f), hue * .5f, .7f));
                }
                AssetDatabase.CreateAsset(m, skyPath);
                RenderSettings.skybox = m;
            }
            return used;
        }

        // ------------------------------------------------------------------ post-processing
        /// <summary>Neutral tonemapping (keeps the old frames' brightness), soft bloom, a little contrast, a light vignette;
        /// night: cooler white balance, less saturation. The quality tiers decide HDR / SSAO; this only sets the look.</summary>
        static void PostFx(string id, Transform parent, string path, int tod)
        {
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            bool night = tod == 0 || tod == 1 || tod == 14;
            var tm = profile.Add<UnityEngine.Rendering.Universal.Tonemapping>(); tm.mode.Override(UnityEngine.Rendering.Universal.TonemappingMode.Neutral);
            var bl = profile.Add<UnityEngine.Rendering.Universal.Bloom>();
            bl.threshold.Override(0.95f); bl.intensity.Override(night ? 0.35f : 0.22f); bl.scatter.Override(0.65f);
            var ca = profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>();
            ca.contrast.Override(night ? 6f : 10f); ca.saturation.Override(night ? -12f : 6f); ca.postExposure.Override(night ? 0.15f : 0f);
            var vg = profile.Add<UnityEngine.Rendering.Universal.Vignette>(); vg.intensity.Override(0.2f); vg.smoothness.Override(0.45f);
            if (night) { var wb = profile.Add<UnityEngine.Rendering.Universal.WhiteBalance>(); wb.temperature.Override(-12f); }
            foreach (var c in profile.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, profile); }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            var go = new GameObject("PostFX");
            go.transform.SetParent(parent, false);
            var vol = go.AddComponent<UnityEngine.Rendering.Volume>();
            vol.isGlobal = true; vol.priority = 0; vol.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ far mountains
        /// <summary>A square of hills (6 km, 60 m cells) around the playable terrain: under the terrain inside it, from the
        /// terrain's own edge height outward, rising to fBm mountains (up to ~420 m) past ~700 m. BQ/Backdrop shader.</summary>
        static void Backdrop(string id, Terrain t, Transform parent, string assetPath, TodPreset p)
        {
            var sh = Shader.Find("BQ/Backdrop");
            if (sh == null) { Debug.LogWarning("[BQ] BQ/Backdrop şeyderi yoxdur — uzaq dağlar buraxıldı"); return; }
            var tp = t.transform.position; var sz = t.terrainData.size;
            float x0 = tp.x, x1 = tp.x + sz.x, z0 = tp.z, z1 = tp.z + sz.z, cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
            float half = Mathf.Max(sz.x, sz.z) / 2 + 2800f, cell = 60f;
            int n = Mathf.CeilToInt(2 * half / cell) + 1;
            var v = new Vector3[n * n];
            int hs = 17; foreach (char ch in id) hs = hs * 31 + ch;                    // deterministic per map
            float seed = (hs & 1023) * 0.37f, hmin = float.MaxValue, hmax = float.MinValue;
            // the floor of the valley around the map: below the lowest playable ground (rivers, lakes stay visible)
            float tMin = float.MaxValue;
            { var hm = t.terrainData.GetHeights(0, 0, t.terrainData.heightmapResolution, t.terrainData.heightmapResolution);
              foreach (var hv in hm) tMin = Mathf.Min(tMin, hv); tMin = tMin * sz.y + tp.y; }
            float Fbm(float x, float z)
            {
                float a = 0, amp = 1, f = 1 / 900f, norm = 0;
                for (int o = 0; o < 5; o++) { a += amp * Mathf.PerlinNoise(x * f + seed, z * f - seed); norm += amp; amp *= 0.5f; f *= 2.03f; }
                return a / norm;
            }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = cx - half + i * cell, z = cz - half + j * cell;
                    float qx = Mathf.Clamp(x, x0, x1), qz = Mathf.Clamp(z, z0, z1);
                    float d = Mathf.Sqrt((x - qx) * (x - qx) + (z - qz) * (z - qz));
                    float edge = t.SampleHeight(new Vector3(qx, 0, qz)) + tp.y;
                    float y;
                    if (d <= 0) y = tp.y - 40f;                                            // under the playable terrain
                    else
                    {
                        // the old game: low land beyond the edge, mountain rings ~0.5–0.7 km out (≤ ~250 m) seen as silhouettes
                        float m = Mathf.Pow(Fbm(x, z), 1.6f) * 1.9f;                      // 0 … ~1.4, ridged a little
                        float floorY = Mathf.Min(edge, tMin) - 14f;
                        y = Mathf.Lerp(edge, floorY, Mathf.SmoothStep(0, 1, d / 140f)) + m * 210f * Mathf.SmoothStep(0, 1, (d - 260f) / 700f);
                    }
                    v[j * n + i] = new Vector3(x, y, z);
                    if (d > 0) { hmin = Mathf.Min(hmin, y); hmax = Mathf.Max(hmax, y); }
                }
            var tri = new List<int>();
            for (int j = 0; j < n - 1; j++)
                for (int i = 0; i < n - 1; i++)
                {
                    int a = j * n + i, b = a + 1, c = a + n, d = c + 1;
                    tri.AddRange(new[] { a, c, b, b, c, d });
                }
            var mesh = new Mesh { name = id + "_Backdrop", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            // facing up: the winding above gives normals pointing up in Unity (clockwise seen from above)
            if (mesh.normals.Length > 0 && mesh.normals[n * n / 2].y < 0) { tri.Reverse(); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); }
            AssetDatabase.DeleteAsset(assetPath);
            AssetDatabase.CreateAsset(mesh, assetPath);
            string mp = Path.ChangeExtension(assetPath, null) + "_Mat.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, mp); }
            mat.shader = sh;
            var det = PolyHavenSetup.Mat("aerial_rocks_02") ?? PolyHavenSetup.Mat(GroundPainter.GrassL);
            if (det != null) mat.SetTexture("_BaseMap", det.GetTexture("_BaseMap"));
            // the old rings' colours: the near ring fog × .8, the far one lerp(horizon, sky, .25) × .72
            Color fog = p != null ? p.fog : new Color(0.6f, 0.65f, 0.7f), sky = p != null ? p.sky : new Color(0.5f, 0.6f, 0.75f);
            Color hor = p != null ? p.horizon : Color.Lerp(fog, sky, 0.5f);
            Color low = fog * 0.55f, high = Color.Lerp(hor, sky, 0.25f) * 0.6f;   // the old rings ×.8 / ×.72, darker here (no fog on them, the old frames read darker) low.a = high.a = 1;
            mat.SetColor("_Low", low); mat.SetColor("_High", high);
            mat.SetVector("_H", new Vector4(hmin, Mathf.Max(hmin + 50, hmax), 0, 0));
            mat.SetFloat("_Detail", 0.3f); mat.SetFloat("_Tile", 180f);
            EditorUtility.SetDirty(mat);
            var go = new GameObject("Backdrop");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            Debug.Log($"[BQ] uzaq dağlar: {n}×{n} tor, hündürlük {hmin:0}–{hmax:0} m");
        }

        /// <summary>Which Poly Haven sky stands in for an old time-of-day preset (dc index): night, dawn, rain, clear, midday,
        /// overcast, sunset. Look only — the old colours still drive sun, ambient and fog.</summary>
        /// <summary>Light calibration against the old frames (Shots luma, old vs Unity at the same camera points). Night (0, 1, 14)
        /// measured on Shusha with the real preset (4.12): sun 0.3 / ambient 0.3 gave mean 0.144 vs old 0.156 with black shadows → sun 0.4, ambient 0.6. Other presets: 1 until measured on a day map.</summary>
        public static float LightScale(int tod) => tod == 0 || tod == 1 || tod == 14 ? 0.4f : 0.62f;   // day: Füzuli (9) 0.445 vs old 0.275 at 1 → .62
        /// <summary>Ambient part of the same calibration: shadows were black at 0.3 (start frame 0.085 vs old 0.171).</summary>
        public static float AmbientScale(int tod) => tod == 0 || tod == 1 || tod == 14 ? 0.7f : 0.7f;

        public static float SkyExposure(int tod) => tod == 0 || tod == 1 || tod == 14 ? 0.12f : tod == 2 || tod == 3 || tod == 15 ? 0.6f : tod == 4 || tod == 5 ? 0.55f : tod == 11 ? 0.8f : tod == 9 || tod == 13 ? 0.55f : 1f;

        public static string SkyFor(int tod)
        {
            switch (tod)
            {
                case 0: case 1: case 14: return "clarens_night_02";
                case 2: case 3: case 15: return "bell_park_dawn";
                case 4: case 5: return "approaching_storm";
                case 6: case 7: case 10: return "drakensberg_solitary_mountain_puresky";
                case 8: return "fouriesburg_mountain_midday";
                case 9: case 13: return "fouriesburg_mountain_cloudy";
                case 11: return "farmland_overcast";
                case 12: return "hilly_terrain_01_puresky";
                default: return "fouriesburg_mountain_midday";
            }
        }

        // ------------------------------------------------------------------ helpers
        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        static readonly Dictionary<string, Color> MatColors = new Dictionary<string, Color>
        {
            { "plaster", new Color(0.86f, 0.82f, 0.74f) }, { "stone", new Color(0.66f, 0.6f, 0.5f) }, { "brick", new Color(0.6f, 0.33f, 0.25f) },
            { "wood", new Color(0.42f, 0.3f, 0.2f) }, { "metal", new Color(0.45f, 0.47f, 0.5f) }, { "plain", new Color(0.55f, 0.55f, 0.55f) },
            { "bag", new Color(0.62f, 0.55f, 0.38f) }, { "floor", new Color(0.5f, 0.45f, 0.4f) }, { "roof", new Color(0.55f, 0.3f, 0.22f) },
            { "leaves", new Color(0.24f, 0.36f, 0.18f) }, { "terrain", new Color(0.4f, 0.45f, 0.3f) },
            { "m_start", new Color(0.1f, 1f, 0.3f) }, { "m_stage", new Color(1f, 0.9f, 0.1f) }, { "m_enemy", new Color(0.9f, 0.1f, 0.1f) },
        };

        static void EnsureMaterials()
        {
            Directory.CreateDirectory(MatDir);
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var shT = Shader.Find("Universal Render Pipeline/Terrain/Lit") ?? sh;
            foreach (var kv in MatColors)
            {
                string p = $"{MatDir}/BO_{kv.Key}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(kv.Key == "terrain" ? shT : sh); AssetDatabase.CreateAsset(m, p); }
                m.color = kv.Value;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", kv.Value);
                EditorUtility.SetDirty(m);
                Mats[kv.Key] = m;
            }
        }

        static Material M(string key) => Mats.TryGetValue(key ?? "plain", out var m) ? m : Mats["plain"];

        static GameObject Child(GameObject parent, string name)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent.transform, false);
            return g;
        }

        static GameObject Cube(Transform parent, string name, Vector3 centre, Vector3 size, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.position = centre;
            g.transform.localScale = size;
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);   // no ContributeGI: nothing is baked, a lightmap-static surface lost the ambient
            return g;
        }

        static GameObject Prim(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Material m, bool noCollider = false)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent, true);
            g.transform.position = pos;
            g.transform.localScale = scale;
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
            if (noCollider) UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        /// <summary>A mission point: an empty object on the ground with a scene-view icon (nothing drawn in the game —
        /// the old game showed these as HUD markers and soldiers, not as world geometry).</summary>
        static GameObject Marker(Transform parent, string name, Vector3 pos, Material m, float size)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, true);
            g.transform.position = pos;
            string icon = name.StartsWith("Enemy") ? "sv_icon_dot6_pix16_gizmo" : name.StartsWith("Stage") ? "sv_icon_dot4_pix16_gizmo" : "sv_icon_dot3_pix16_gizmo";
            try { if (EditorGUIUtility.IconContent(icon)?.image is Texture2D tex) EditorGUIUtility.SetIconForObject(g, tex); } catch (Exception) { }
            return g;
        }

        /// <summary>An enemy soldier model standing at a spawn marker, facing the mission start, rifle idle, rifle in hands.</summary>
        static int EnemyAt(Transform marker, GameObject pf, GameObject gunPf, RuntimeAnimatorController ctl, Vector3? face, JObject o, int group)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, marker);
            g.transform.localPosition = Vector3.zero;
            if (o["yaw"] != null && o["yaw"].Type != JTokenType.Null) g.transform.rotation = Quaternion.Euler(0, -(float)(double)o["yaw"] * Mathf.Rad2Deg, 0);   // old yaw → −yaw
            else if (face.HasValue) { var d = face.Value - marker.position; d.y = 0; if (d.sqrMagnitude > .01f) g.transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up); }
            string role = (string)o["role"] ?? "rifle"; bool mg = role == "mg";
            var an = g.GetComponent<Animator>();
            if (an != null && ctl != null) { an.runtimeAnimatorController = ctl; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms; an.applyRootMotion = false; }
            var clip = PlayerSetup.RifleIdleAim();
            if (an != null && clip != null && ShotCapture.Pose(an, clip, Mathf.Min(.5f, clip.length * .5f)) && gunPf != null)
            {
                var gun = (GameObject)PrefabUtility.InstantiatePrefab(gunPf);
                PlayerSetup.PutGunInHands(an, gun.transform);
                PlayerSetup.AddGunHold(an, gun.transform);   // the left hand stays on the handguard while walking / running
            }
            var so = g.AddComponent<BQ.Gameplay.Soldier>(); so.mg = mg; so.role = role; so.group = group;
            if (o["y"] != null && o["y"].Type != JTokenType.Null) { so.fixedY = (float)(double)o["y"]; g.transform.position = new Vector3(marker.position.x, so.fixedY, marker.position.z); }
            so.isStatic = o["static"] != null && o["static"].Type == JTokenType.Boolean && (bool)o["static"];
            if (o["garrison"] is JObject gar && gar["house"]?["windows"] is JArray wins)
            {
                int fl = (int?)gar["floor"] ?? 0;
                so.windows = wins.OfType<JObject>().Where(q => ((int?)q["f"] ?? 0) == fl).SelectMany(q => new[] { (float)(double)q["x"], (float)(double)q["z"], (float)(double)q["nx"], (float)(double)q["nz"] }).ToArray();
            }
            if (o["patrol"] is JArray pa) so.patrol = pa.OfType<JArray>().SelectMany(p => new[] { (float)(double)p[0], (float)(double)p[1] }).ToArray();
            return 1;
        }

        static bool Flag(JObject o, string k) => o[k] != null && o[k].Type == JTokenType.Boolean && (bool)o[k];

        static TextAsset CopyText(string from, string to)
        {
            File.Copy(from, to, true);
            AssetDatabase.ImportAsset(to);
            return AssetDatabase.LoadAssetAtPath<TextAsset>(to);
        }
    }
}
