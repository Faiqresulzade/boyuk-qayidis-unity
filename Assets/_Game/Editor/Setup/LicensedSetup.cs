// Licensed assets (private repo boyuk-qayidis-assets, Q31; CI copies them to Assets/_Game/Art/Licensed): import rules and
// first prefabs.
//   characters/<name>/<name>.fbx  Mixamo, textures next to it (moved out of the FBX by tools/fbx_strip.py) → Humanoid, prefab
//   animations/<set>/*.fbx         Mixamo clips on the SWAT rig → Humanoid (avatar copied from characters/swat), loops by name
//   vegetation/scots_pine          Sketchfab CC BY → foliage textures packed (colour + separate alpha → RGBA), cutout material,
//                                  one prefab per tree in the set (Prefabs/Pine_<n>)
//   weapons/<id>/**/*.gltf          glTF guns (glTFast) → Weapon_<id>.prefab: real size, muzzle +Z, pivot = grip, hand marks
// Binaries never go to the public repo (.gitignore); generated textures go to Licensed/_Gen (ignored), materials/prefabs are
// committed (references only).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace BQ.EditorTools
{
    public sealed class LicensedImportRules : AssetPostprocessor
    {
        static bool Lic(string p) => p.Replace('\\', '/').StartsWith(LicensedSetup.Root + "/", StringComparison.Ordinal);

        void OnPreprocessTexture()
        {
            if (!Lic(assetPath)) return;
            var ti = (TextureImporter)assetImporter;
            string n = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            if (n.Contains("normal")) ti.textureType = TextureImporterType.NormalMap;
            if (n.Contains("gloss") || n.Contains("specular") || n.Contains("roughness") || n.Contains("metallic") || n.EndsWith("_ao") || n.Contains("alpha"))
                ti.sRGBTexture = false;
            ti.maxTextureSize = 2048;
            ti.mipmapEnabled = true;
            if (assetPath.Contains("/_Gen/")) { ti.alphaIsTransparency = true; ti.isReadable = false; }
        }

        void OnPreprocessModel()
        {
            if (!Lic(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            string p = assetPath.Replace('\\', '/');
            mi.importBlendShapes = false; mi.importCameras = false; mi.importLights = false;
            if (p.Contains("/characters/"))
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            }
            else if (p.Contains("/animations/"))
            {
                mi.animationType = ModelImporterAnimationType.Human;
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(LicensedSetup.Root + "/characters/swat/swat.fbx");
                var av = src != null ? AssetDatabase.LoadAllAssetsAtPath(LicensedSetup.Root + "/characters/swat/swat.fbx").OfType<Avatar>().FirstOrDefault() : null;
                // the action clips (tools/mixamo) come from another Mixamo export: bones without the "mixamorig:" prefix —
                // they get an avatar of their own (humanoid retargeting carries them onto our soldiers)
                if (av != null && !p.Contains("/animations/actions/")) { mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; mi.sourceAvatar = av; }
                else mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = true;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
            }
            else
            {
                mi.animationType = ModelImporterAnimationType.None;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            }
        }

        void OnPreprocessAnimation()
        {
            if (!Lic(assetPath) || !assetPath.Contains("/animations/")) return;
            var mi = (ModelImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            bool loop = LicensedSetup.IsLoop(name);
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = name;
                c.loopTime = loop; c.loopPose = loop;
                c.lockRootRotation = true; c.keepOriginalOrientation = true;
                c.lockRootHeightY = true; c.keepOriginalPositionY = true;
                c.lockRootPositionXZ = false;   // locomotion keeps its forward motion (root motion), the controller decides
            }
            mi.clipAnimations = clips;
        }
    }

    public static class LicensedSetup
    {
        public const string Root = "Assets/_Game/Art/Licensed";
        public const string Gen = Root + "/_Gen";
        public const string PrefabDir = "Assets/_Game/Art/Prefabs/Licensed";

        public static bool Available => Directory.Exists(Root + "/characters") || Directory.Exists(Root + "/vegetation");

        public static bool IsLoop(string clip)
        {
            string n = clip.ToLowerInvariant();
            if (n.Contains("death") || n.Contains("turn") || n.Contains("jump") || n.Contains("to kneel") || n.Contains("to stand") || n.Contains("put") || n.Contains("grab")
                || n.Contains("reload") || n.Contains("grenade") || n.Contains("stab") || n.Contains("holster") || n.Contains("to prone") || n.Contains("to crouch")) return false;
            return n.Contains("idle") || n.Contains("walk") || n.Contains("run") || n.Contains("sprint") || n.Contains("strafe") || n.Contains("crawl") || n.Contains("loop");
        }

        public static void Run()
        {
            if (!Available) { Debug.LogWarning("[BQ] Lisenziyalı assetlər yoxdur (ASSETS_TOKEN / boyuk-qayidis-assets) — buraxıldı"); return; }
            Directory.CreateDirectory(Gen); Directory.CreateDirectory(PrefabDir);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            // the SWAT avatar must exist before the animation clips copy it: reimport animations after the characters
            if (Directory.Exists(Root + "/animations"))
                foreach (var f in Directory.GetFiles(Root + "/animations", "*.fbx", SearchOption.AllDirectories))
                    AssetDatabase.ImportAsset(f.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
            int nv = VegetationPacks();
            int nc = Characters(), np = Pines(), nw = Weapons(), na = Directory.Exists(Root + "/animations") ? Directory.GetFiles(Root + "/animations", "*.fbx", SearchOption.AllDirectories).Length : 0;
            AssetDatabase.SaveAssets();
            Debug.Log($"[BQ] Lisenziyalı: {nc} personaj, {na} animasiya, {np} şam prefabı, {nv} bitki prefabı (GLB paketlər), {nw} silah.");
        }

        static int Characters()
        {
            if (!Directory.Exists(Root + "/characters")) return 0;
            int n = 0;
            foreach (var dir in Directory.GetDirectories(Root + "/characters"))
            {
                string id = Path.GetFileName(dir), fbx = $"{Root}/characters/{id}/{id}.fbx";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
                if (model == null) { Debug.LogWarning("[BQ] personaj yüklənmədi: " + fbx); continue; }
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
                var anim = inst.GetComponent<Animator>() ?? inst.AddComponent<Animator>();
                anim.applyRootMotion = false;
                foreach (var r in inst.GetComponentsInChildren<Renderer>())
                    foreach (var m in r.sharedMaterials) if (m != null && m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", Mathf.Min(m.GetFloat("_Smoothness"), 0.35f));
                PrefabUtility.SaveAsPrefabAsset(inst, $"{PrefabDir}/Char_{id}.prefab");
                UnityEngine.Object.DestroyImmediate(inst);
                n++;
            }
            return n;
        }

        // ---------------------------------------------------------------- weapons (glTF, glTFast) → Weapon_<id>.prefab
        // Real size (the packs come in cm), muzzle along +Z, upright, pivot = the pistol grip; empty children mark the hands
        // and the muzzle: Grip (right hand, origin), Fore (left hand on the handguard), Muzzle (barrel tip), Sight (rear sight).
        static readonly Dictionary<string, float> WeaponLength = new Dictionary<string, float> { { "ak74m", 0.943f } };

        static int Weapons()
        {
            string d = Root + "/weapons";
            if (!Directory.Exists(d)) return 0;
            int n = 0;
            foreach (var dir in Directory.GetDirectories(d))
            {
                string id = Path.GetFileName(dir);
                var file = Directory.GetFiles(dir, "*.gltf", SearchOption.AllDirectories).Concat(Directory.GetFiles(dir, "*.glb", SearchOption.AllDirectories)).FirstOrDefault();
                // Q33: an FBX gun with loose PBR maps (<stem>_Base_Color / _Normal / _Metallic / _Roughness.png): the pistol
                bool fbx = false;
                if (file == null) { file = Directory.GetFiles(dir, "*.fbx", SearchOption.AllDirectories).FirstOrDefault(); fbx = file != null; }
                if (file == null) continue;
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(file.Replace('\\', '/'));
                if (model == null) { Debug.LogWarning("[BQ] silah yüklənmədi (glTFast?): " + file); continue; }
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var rs = inst.GetComponentsInChildren<Renderer>();
                Bounds B(IEnumerable<Renderer> list) { var l = list.ToList(); var b = l[0].bounds; foreach (var r in l) b.Encapsulate(r.bounds); return b; }
                Renderer[] Part(params string[] keys) => rs.Where(r => keys.Any(k => r.name.StartsWith(k, StringComparison.OrdinalIgnoreCase))).ToArray();
                var all = B(rs);
                float len = Mathf.Max(all.size.x, all.size.y, all.size.z);
                float want = WeaponLength.TryGetValue(id, out var L) ? L : len > 10 ? len * 0.01f : len;
                inst.transform.localScale *= want / len;
                var barrel = Part("Barrel_", "Barrel"); var grip = Part("Handle_", "Grip", "Handle"); var fore = Part("Forend_", "Forend", "Handguard");
                bool magGrip = false;
                if (grip.Length == 0) { grip = Part("Magazine"); magGrip = grip.Length > 0; }   // a pistol: the magazine is in the grip
                var sight = Part("SightBlock_", "Sight");
                if (barrel.Length == 0 || grip.Length == 0) { Debug.LogWarning($"[BQ] {id}: lülə/tutacaq hissələri tapılmadı — prefab yoxdur"); UnityEngine.Object.DestroyImmediate(inst); continue; }
                // muzzle → +Z (turn about the grip), then the grip to the origin
                Vector3 gc = B(grip).center, bc = B(barrel).center, f = bc - gc; f.y = 0;
                inst.transform.RotateAround(gc, Vector3.up, Vector3.SignedAngle(f, Vector3.forward, Vector3.up));
                gc = B(grip).center;
                if (magGrip) { var gb = B(grip); gc += Vector3.up * gb.size.y * .22f; }   // the hand round the grip's upper half
                var root = new GameObject("Weapon_" + id);
                inst.transform.SetParent(root.transform, true);
                inst.transform.position -= gc;
                Transform Mark(string name, Vector3 at) { var t = new GameObject(name).transform; t.SetParent(root.transform, false); t.position = at; return t; }
                var bb = B(barrel);
                Mark("Grip", Vector3.zero);
                var sup = Part("Suppressor");   // a silenced gun: the flash and the shot leave the suppressor's end
                Mark("Muzzle", new Vector3(bb.center.x, bb.center.y, sup.Length > 0 ? Mathf.Max(bb.max.z, B(sup).max.z) : bb.max.z));
                if (fore.Length > 0) Mark("Fore", B(fore).center);
                if (sight.Length > 0) { var sb = B(sight); Mark("Sight", new Vector3(sb.center.x, sb.max.y, sb.center.z)); }
                else if (Part("Slide").Length > 0) { var sl = B(Part("Slide")); Mark("Sight", new Vector3(bb.center.x, sl.max.y, sl.min.z + .012f)); }   // the pistol's rear sight
                var lit = new Dictionary<Material, Material>();
                foreach (var r in rs)
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true;
                    r.sharedMaterials = fbx ? r.sharedMaterials.Select(m => LitFromMaps(m, file, id, lit)).ToArray()
                                            : r.sharedMaterials.Select(m => LitFromGltf(m, id, lit)).ToArray();
                }
                PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Weapon_{id}.prefab");
                var fb = B(rs);
                Debug.Log($"[BQ] Weapon_{id}: {fb.size.z:0.000} m uzun, {rs.Length} renderer, lülə ucu z={bb.max.z:0.00}");
                UnityEngine.Object.DestroyImmediate(root);
                n++;
            }
            return n;
        }

        /// <summary>A glTF (glTFast) material as URP Lit. glTF packs occlusion / roughness / metal in R / G / B; URP Lit wants
        /// metal in R and smoothness in A (and its occlusion map in G): the packed map is rewritten once into
        /// Licensed/_Mat/&lt;id&gt;_&lt;mat&gt;_metallicGloss.png. (The glTFast shader as-is showed the third-person AK-74M as
        /// white-blue chrome; the first-person copy goes through the view-model shader and was right.)</summary>
        static Material LitFromGltf(Material src, string id, Dictionary<Material, Material> done)
        {
            if (src == null) return null;
            if (done.TryGetValue(src, out var have)) return have;
            string dir = Root + "/_Mat"; Directory.CreateDirectory(dir);
            string safe = new string(src.name.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
            string path = $"{dir}/{id}_{safe}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else m.shader = sh;
            var names = src.GetTexturePropertyNames();
            Texture T(string key) { foreach (var n in names) if (n.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0 && src.GetTexture(n) != null) return src.GetTexture(n); return null; }
            float F(string key, float def) => src.HasProperty(key) ? src.GetFloat(key) : def;
            var bc = T("baseColorTexture") ?? T("_BaseMap") ?? T("_MainTex");
            var nr = T("normalTexture") ?? T("_BumpMap");
            var mr = T("metallicRoughnessTexture");
            var oc = T("occlusionTexture");
            Color col = src.HasProperty("baseColorFactor") ? src.GetColor("baseColorFactor") : src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white;
            m.SetTexture("_BaseMap", bc); m.SetColor("_BaseColor", col);
            if (nr != null) { m.SetTexture("_BumpMap", nr); m.SetFloat("_BumpScale", 1); m.EnableKeyword("_NORMALMAP"); }
            float metal = F("metallicFactor", 1), rough = F("roughnessFactor", 1);
            var packed = mr != null ? PackMetallicGloss(mr, oc == mr, metal, rough, $"{dir}/{id}_{safe}_metallicGloss.png") : null;
            if (packed != null)
            {
                m.SetTexture("_MetallicGlossMap", packed); m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_Metallic", 1); m.SetFloat("_Smoothness", 1); m.SetFloat("_SmoothnessTextureChannel", 0);
                if (oc == mr) { m.SetTexture("_OcclusionMap", packed); m.SetFloat("_OcclusionStrength", 1); m.EnableKeyword("_OCCLUSIONMAP"); }
            }
            else { m.SetFloat("_Metallic", mr == null ? metal : 0); m.SetFloat("_Smoothness", 1 - rough); }
            m.doubleSidedGI = src.doubleSidedGI;
            if (src.HasProperty("_Cull")) m.SetFloat("_Cull", src.GetFloat("_Cull"));
            EditorUtility.SetDirty(m);
            return done[src] = m;
        }

        /// <summary>An FBX gun's material as URP Lit from the loose maps next to the FBX (<stem>_Base_Color, _Normal,
        /// _Metallic, _Roughness .png; metal + roughness packed to URP's metallic / smoothness map). A material with no
        /// maps of its own name (the pistol's "Suppressor") keeps its colour: plain dark matte metal.</summary>
        static Material LitFromMaps(Material src, string fbxPath, string id, Dictionary<Material, Material> done)
        {
            if (src == null) return null;
            if (done.TryGetValue(src, out var have)) return have;
            string dir = Root + "/_Mat"; Directory.CreateDirectory(dir);
            string safe = new string(src.name.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
            string path = $"{dir}/{id}_{safe}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); } else m.shader = sh;
            string fd = Path.GetDirectoryName(fbxPath).Replace('\\', '/'), stem = Path.GetFileNameWithoutExtension(fbxPath);
            Texture2D Map(string sfx) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{fd}/{stem}_{sfx}.png");
            if (src.name.IndexOf("Suppressor", StringComparison.OrdinalIgnoreCase) >= 0 || Map("Base_Color") == null)
            {
                m.SetTexture("_BaseMap", null); m.SetColor("_BaseColor", new Color(.035f, .036f, .038f));
                m.SetFloat("_Metallic", .6f); m.SetFloat("_Smoothness", .42f);
            }
            else
            {
                m.SetTexture("_BaseMap", Map("Base_Color")); m.SetColor("_BaseColor", Color.white);
                var nrm = Map("Normal");
                if (nrm != null)
                {
                    var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(nrm));
                    if (ti != null && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
                    m.SetTexture("_BumpMap", nrm); m.SetFloat("_BumpScale", 1); m.EnableKeyword("_NORMALMAP");
                }
                var mt = Map("Metallic"); var rg = Map("Roughness");
                var packed = mt != null && rg != null ? PackMetalRough(AssetDatabase.GetAssetPath(mt), AssetDatabase.GetAssetPath(rg), $"{dir}/{id}_metallicGloss.png") : null;
                if (packed != null)
                {
                    m.SetTexture("_MetallicGlossMap", packed); m.EnableKeyword("_METALLICSPECGLOSSMAP");
                    m.SetFloat("_Metallic", 1); m.SetFloat("_Smoothness", 1); m.SetFloat("_SmoothnessTextureChannel", 0);
                }
                else { m.SetFloat("_Metallic", .8f); m.SetFloat("_Smoothness", .4f); }
            }
            EditorUtility.SetDirty(m);
            return done[src] = m;
        }

        /// <summary>Separate metal and roughness maps → URP (R metal, A smoothness = 1 − roughness).</summary>
        static Texture2D PackMetalRough(string metalPath, string roughPath, string outPath)
        {
            var a = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); var b = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            if (!a.LoadImage(File.ReadAllBytes(metalPath)) || !b.LoadImage(File.ReadAllBytes(roughPath))) return null;
            if (a.width != b.width || a.height != b.height) { Debug.LogWarning("[BQ] metal / roughness ölçüləri fərqlidir"); return null; }
            var pm = a.GetPixels32(); var pr = b.GetPixels32();
            for (int i = 0; i < pm.Length; i++) pm[i] = new Color32(pm[i].r, 255, 0, (byte)(255 - pr[i].r));
            var o = new Texture2D(a.width, a.height, TextureFormat.RGBA32, false, true); o.SetPixels32(pm); o.Apply();
            File.WriteAllBytes(outPath, o.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(a); UnityEngine.Object.DestroyImmediate(b); UnityEngine.Object.DestroyImmediate(o);
            AssetDatabase.ImportAsset(outPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(outPath);
            if (ti != null && ti.sRGBTexture) { ti.sRGBTexture = false; ti.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        /// <summary>glTF ORM (R occlusion, G roughness, B metal) → URP (R metal, G occlusion, A smoothness), the factors
        /// baked in. Reads the source PNG from disk (the import need not be readable).</summary>
        static Texture2D PackMetallicGloss(Texture src, bool occlusionInR, float metal, float rough, string outPath)
        {
            string sp = AssetDatabase.GetAssetPath(src);
            if (!sp.EndsWith(".png", StringComparison.OrdinalIgnoreCase) && !sp.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
            {
                // glTFast keeps the textures as sub-assets of the .gltf: the file of that name next to it
                string d = Path.GetDirectoryName(sp) ?? "";
                sp = Directory.GetFiles(d, src.name + ".*", SearchOption.AllDirectories).FirstOrDefault(f => f.EndsWith(".png") || f.EndsWith(".jpg"));
                if (sp == null) { Debug.LogWarning("[BQ] metal/roughness faylı tapılmadı: " + src.name); return null; }
            }
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            if (!t.LoadImage(File.ReadAllBytes(sp))) return null;
            var px = t.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                var p = px[i];
                byte mt = (byte)Mathf.Clamp(p.b * metal, 0, 255), sm = (byte)Mathf.Clamp(255 - p.g * rough, 0, 255), ao = occlusionInR ? p.r : (byte)255;
                px[i] = new Color32(mt, ao, 0, sm);
            }
            var o = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false, true); o.SetPixels32(px); o.Apply();
            File.WriteAllBytes(outPath, o.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t); UnityEngine.Object.DestroyImmediate(o);
            AssetDatabase.ImportAsset(outPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(outPath);
            if (ti != null && ti.sRGBTexture) { ti.sRGBTexture = false; ti.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        // ---------------------------------------------------------------- GLB tree / bush packs (glTFast) → one prefab per variant with a LODGroup
        static readonly string[] SkipNodes = { "ground", "man ref", "seasons example", "back", "ref_plane", "plane", "13" };

        static int VegetationPacks()
        {
            string vd = Root + "/vegetation";
            if (!Directory.Exists(vd)) return 0;
            int n = 0;
            foreach (var glb in Directory.GetFiles(vd, "*.glb", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).OrderBy(f => f))
            {
                string pack = Path.GetFileNameWithoutExtension(glb);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(glb);
                if (model == null) { Debug.LogWarning("[BQ] GLB yüklənmədi (glTFast?): " + glb); continue; }
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                // the variant level: walk down single-child chains
                var lvl = inst.transform;
                while (lvl.childCount == 1 && lvl.GetChild(0).GetComponent<Renderer>() == null) lvl = lvl.GetChild(0);
                var variants = lvl.Cast<Transform>().Where(t => !SkipNodes.Contains(t.name.ToLowerInvariant()) && t.GetComponentInChildren<Renderer>() != null).ToList();
                bool single = variants.Count == 0 || variants.All(v => v.GetComponent<Renderer>() != null);   // one tree split into parts (bark / branch)
                if (single) variants = new List<Transform> { lvl };
                foreach (var v in variants)
                {
                    string vn = single ? pack : $"{pack}_{Safe(v.name)}";
                    // Instantiate keeps the world position/rotation but only the LOCAL scale: the packs' root carries the
                    // unit scale (cm → m, Sketchfab 0.01), so the variant gets its world (lossy) scale back.
                    var go = UnityEngine.Object.Instantiate(v.gameObject);
                    go.name = vn;
                    go.transform.SetPositionAndRotation(Vector3.zero, v.rotation);
                    go.transform.localScale = v.lossyScale;
                    var rs = go.GetComponentsInChildren<Renderer>();
                    // LODs by name (…LOD0…, _LOD1, …); without names: everything is LOD0
                    var byLod = rs.GroupBy(r => LodOf(r.transform)).OrderBy(g => g.Key).ToList();
                    var lod0 = byLod.First().ToArray();
                    var b = lod0[0].bounds; foreach (var r in lod0) b.Encapsulate(r.bounds);
                    var root = new GameObject(vn);
                    go.transform.SetParent(root.transform, true);
                    go.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
                    foreach (var r in rs)
                    {
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true;
                        // leaves / needles / billboards come alpha-blended (no shadows, sorting, overdraw): URP Lit cutout instead
                        var ms = r.sharedMaterials;
                        for (int i = 0; i < ms.Length; i++) if (IsLeaf(ms[i])) ms[i] = LeafCutout(pack, ms[i]);
                        r.sharedMaterials = ms;
                    }
                    if (byLod.Count > 1)
                    {
                        var lg = root.AddComponent<LODGroup>();
                        float[] h = { 0.30f, 0.10f, 0.035f, 0.012f };
                        lg.SetLODs(byLod.Select((g, i) => new LOD(h[Math.Min(i, h.Length - 1)] * (i == byLod.Count - 1 ? 0.4f : 1f), g.ToArray())).ToArray());
                        lg.RecalculateBounds();
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Veg_{vn}.prefab");
                    Debug.Log($"[BQ] Veg_{vn}: {b.size.y:0.0} m, LOD {byLod.Count}, {rs.Length} renderer");
                    UnityEngine.Object.DestroyImmediate(root);
                    n++;
                }
                UnityEngine.Object.DestroyImmediate(inst);
            }
            return n;
        }

        static int LodOf(Transform t)
        {
            // billboard cards (the packs' far impostors) are the last LOD, never LOD0: as LOD0 they stood as big flat
            // cards next to the camera
            for (var p = t; p != null; p = p.parent)
                if (p.name.IndexOf("billboard", StringComparison.OrdinalIgnoreCase) >= 0) return 9;
            for (var p = t; p != null; p = p.parent)
            {
                var m = System.Text.RegularExpressions.Regex.Match(p.name, @"LOD_?(\d)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (m.Success) return int.Parse(m.Groups[1].Value);
            }
            return 0;
        }

        // ---------------------------------------------------------------- leaf materials (cutout, autumn tints)
        static readonly System.Text.RegularExpressions.Regex LeafRx = new System.Text.RegularExpressions.Regex(
            "cluster|brunch|branch|leaf|leaves|foliage|billboard|needle|crown", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        public static bool IsLeaf(Material m) => m != null && LeafRx.IsMatch(m.name);
        static readonly Dictionary<string, Material> LeafCache = new Dictionary<string, Material>();

        static Texture FindTex(Material m, params string[] keys)
        {
            foreach (var n in m.GetTexturePropertyNames())
                if (keys.Any(k => n.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) && m.GetTexture(n) != null) return m.GetTexture(n);
            return null;
        }

        static Material LeafCutout(string pack, Material src)
        {
            string key = $"VegMat_{Safe(pack)}_{Safe(src.name)}";
            if (LeafCache.TryGetValue(key, out var m) && m != null) return m;
            string path = $"{PrefabDir}/{key}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            var bc = FindTex(src, "baseColor", "_BaseMap", "_MainTex", "diffuse", "albedo");
            var nr = FindTex(src, "normal", "_BumpMap");
            m.SetTexture("_BaseMap", bc); m.SetColor("_BaseColor", Color.white);
            if (nr != null) { m.SetTexture("_BumpMap", nr); m.EnableKeyword("_NORMALMAP"); }
            m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", 0.42f); m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Surface", 0); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.SetFloat("_Cull", 0); m.doubleSidedGI = true;
            m.SetFloat("_Smoothness", 0.18f); m.SetFloat("_Metallic", 0f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return LeafCache[key] = m;
        }

        /// <summary>The old trees' colours (Shusha in November: a third autumn-coloured) as leaf tints: green → none,
        /// olive-yellow, ochre-orange, red-brown. Returns the tinted copy of a leaf material (cached asset).</summary>
        public static Material Autumn(Material leaf, string oldHex)
        {
            if (leaf == null || !IsLeaf(leaf) || !ColorUtility.TryParseHtmlString(oldHex ?? "", out var c)) return leaf;
            Color.RGBToHSV(c, out float h, out float sat, out _);
            string tag; Color tint;
            float hd = h * 360f;
            if (hd >= 75f || sat < 0.25f) return leaf;                                     // green / grey-green: as modelled
            if (hd >= 50f) { tag = "y"; tint = new Color(1.12f, 1.02f, 0.55f); }
            else if (hd >= 34f) { tag = "o"; tint = new Color(1.25f, 0.82f, 0.42f); }
            else { tag = "r"; tint = new Color(1.15f, 0.62f, 0.38f); }
            string key = leaf.name + "__" + tag;
            if (LeafCache.TryGetValue(key, out var m) && m != null) return m;
            string path = $"{PrefabDir}/{Safe(leaf.name)}__{tag}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(leaf); AssetDatabase.CreateAsset(m, path); } else m.CopyPropertiesFromMaterial(leaf);
            m.SetColor("_BaseColor", tint);
            EditorUtility.SetDirty(m);
            return LeafCache[key] = m;
        }

        static string Safe(string n) => new string(n.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray()).Trim('_');

        // ---------------------------------------------------------------- Scots pine (colour + alpha → RGBA, cutout, prefabs)
        static int Pines()
        {
            string d = Root + "/vegetation/scots_pine";
            string fbx = $"{d}/source/1234.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (model == null) return 0;
            Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{d}/textures/{n}.jpeg");
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            Material Mat(string name, Texture2D col, Texture2D nor, bool leaves)
            {
                string p = $"{PrefabDir}/M_Pine_{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
                m.SetTexture("_BaseMap", col); m.SetColor("_BaseColor", Color.white);
                if (nor != null) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); }
                m.SetFloat("_Smoothness", 0.1f);
                if (leaves)
                {
                    m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", 0.45f); m.EnableKeyword("_ALPHATEST_ON");
                    m.SetFloat("_Cull", 0); m.doubleSidedGI = true;
                }
                m.enableInstancing = true;
                EditorUtility.SetDirty(m);
                return m;
            }
            var trunk = Mat("Trunk", Tex("Trunk_Diffuse"), Tex("Trunk_Normal"), false);
            var f1 = Mat("Foliage1", Pack("Foliage_1", Tex("Foliage_1_Duffuse"), Tex("Foliage_1_Alpha")), Tex("Foliage_1_Normal"), true);
            var f2 = Mat("Foliage2", Pack("Foliage_2", Tex("Foliage_2_Duffuse"), Tex("Foliage_2_Alpha")), Tex("Foliage_2_Normal"), true);
            Material For(Material orig)
            {
                string n = orig != null ? orig.name.ToLowerInvariant() : "";
                if (n.Contains("trunk") || n.Contains("bark") || n.Contains("wood")) return trunk;
                if (n.Contains("2")) return f2;
                return n.Contains("foliage") || n.Contains("leaf") || n.Contains("needle") || n.Contains("branch") ? f1 : trunk;
            }
            // one prefab per top-level child (the set holds several trees); the whole set as a fallback
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var mats = new List<string>();
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                mats.AddRange(r.sharedMaterials.Where(m => m != null).Select(m => m.name));
                r.sharedMaterials = r.sharedMaterials.Select(For).ToArray();
            }
            Debug.Log("[BQ] şam materialları: " + string.Join(", ", mats.Distinct()));
            int n = 0;
            var kids = inst.transform.Cast<Transform>().Where(t => t.GetComponentInChildren<Renderer>() != null).ToList();
            if (kids.Count <= 1) { PrefabUtility.SaveAsPrefabAsset(inst, $"{PrefabDir}/Pine_0.prefab"); n = 1; }
            else
                foreach (var k in kids)
                {
                    var go = UnityEngine.Object.Instantiate(k.gameObject);
                    go.transform.position = Vector3.zero; go.transform.rotation = k.rotation; go.transform.localScale = k.lossyScale;
                    var b = new Bounds(); bool first = true;
                    foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                    var root = new GameObject($"Pine_{n}");
                    go.transform.SetParent(root.transform, true);
                    go.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);   // pivot at the base of the trunk
                    PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/Pine_{n}.prefab");
                    Debug.Log($"[BQ] Pine_{n}: hündürlük {b.size.y:0.0} m, en {Mathf.Max(b.size.x, b.size.z):0.0} m");
                    UnityEngine.Object.DestroyImmediate(root);
                    n++;
                }
            UnityEngine.Object.DestroyImmediate(inst);
            return n;
        }

        static Texture2D Pack(string name, Texture2D col, Texture2D alpha)
        {
            if (col == null) return null;
            string p = $"{Gen}/{name}_RGBA.png";
            var c = Readable(col); var a = alpha != null ? Readable(alpha) : null;
            var o = new Texture2D(c.width, c.height, TextureFormat.RGBA32, true);
            var px = c.GetPixels32();
            if (a != null)
            {
                var ap = a.width == c.width && a.height == c.height ? a.GetPixels32() : Resize(a, c.width, c.height).GetPixels32();
                for (int i = 0; i < px.Length; i++) px[i].a = ap[i].r;
            }
            o.SetPixels32(px); o.Apply();
            File.WriteAllBytes(p, o.EncodeToPNG());
            AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        /// <summary>The texture's file decoded on the CPU (no GPU needed in batch mode).</summary>
        static Texture2D Readable(Texture2D t)
        {
            var o = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            o.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(t)));
            return o;
        }

        static Texture2D Resize(Texture2D t, int w, int h)
        {
            var o = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = t.GetPixelBilinear((x + .5f) / w, (y + .5f) / h);
            o.SetPixels32(px); o.Apply();
            return o;
        }
    }
}
