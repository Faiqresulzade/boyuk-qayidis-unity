// T4.12 stand-ins — the guns without a model yet (PKM, SVD, the shop's guns, RPG-7, İqla) drawn as boxes and cylinders in the hands:
// while the held gun is not the AK (nor the pistol), the AK model's renderers are switched off — in the first-person view model and
// on the third-person body — and a stand-in of the gun's shape is built along the barrel (the AK's muzzle direction): a belt-fed
// machine gun with its box, a long rifle with a scope, a short SMG, a shotgun, the RPG's tube with its warhead, İqla's long tube.
// WHEN THE MODELS COME: Build() is the one place to replace (load the model instead of the boxes).
using System.Collections.Generic;
using BQ.Core.Player;
using UnityEngine;

namespace BQ.Gameplay
{
    [DefaultExecutionOrder(10000)]   // after the view model / the body have shown their pieces this frame
    public sealed class WeaponStandIns : MonoBehaviour
    {
        PlayerController pc;
        string shownKey;
        GameObject vmStand, tpStand;
        readonly List<Renderer> vmAk = new List<Renderer>(), tpAk = new List<Renderer>();
        static Material dark, olive, steel;

        void Awake() { pc = GetComponent<PlayerController>(); }

        /// <summary>The stand-in to show for the held gun (null: the AK / the pistol keep their models).</summary>
        static string KeyOf(Gunner g)
        {
            if (g == null || g.Wi == 1) return null;
            var d = g.Gun; if (d.Id == "rifle" && d.Name == "AK-74M") return null;
            return Arsenal.Shape(d) + ":" + d.Name;
        }

        void LateUpdate()
        {
            if (pc == null) return;
            string key = KeyOf(pc.Gun);
            if (key != shownKey) { shownKey = key; Rebuild(); }
            // the view model hides / shows its own pieces every frame: keep the AK off while a stand-in is up
            if (key != null) { foreach (var r in vmAk) if (r != null && r.enabled) r.enabled = false; foreach (var r in tpAk) if (r != null && r.enabled) r.enabled = false; }
        }

        void Rebuild()
        {
            if (vmStand != null) Destroy(vmStand); if (tpStand != null) Destroy(tpStand);
            foreach (var r in vmAk) if (r != null) r.enabled = true; foreach (var r in tpAk) if (r != null) r.enabled = true;
            vmAk.Clear(); tpAk.Clear();
            if (shownKey == null) return;
            string shape = shownKey.Substring(0, shownKey.IndexOf(':'));
            var vm = pc.viewmodel;
            if (vm != null && vm.gun != null)
            {
                foreach (var r in vm.gun.GetComponentsInChildren<Renderer>(true)) if (!UnderHands(r.transform, vm)) vmAk.Add(r);
                // the FPS arms model (LokitoBlu) carries its own AK mesh among the arms' meshes: every one that is not an arm / a glove / the camo sleeve
                if (vm.arms != null) foreach (var r in vm.arms.GetComponentsInChildren<Renderer>(true)) if (!vmAk.Contains(r) && IsGunMesh(r)) vmAk.Add(r);
                vmStand = Build(shape, vm.gun, vm.muzzle, ViewmodelRig.Layer);
            }
            var body = pc.body;
            if (body != null && body.gun != null)
            {
                foreach (var r in body.gun.GetComponentsInChildren<Renderer>(true)) tpAk.Add(r);
                tpStand = Build(shape, body.gun, body.muzzle, body.gun.gameObject.layer);
            }
        }

        static bool IsGunMesh(Renderer r)
        {
            var m = r.sharedMaterial; string n = m != null ? m.name.ToLowerInvariant() : "";
            return !(n.Contains("arm") || n.Contains("organic") || n.Contains("camo") || n.Contains("glove") || n.Contains("sleeve") || n.Contains("skin"));
        }

        static bool UnderHands(Transform t, ViewmodelRig vm)
        {
            for (var p = t; p != null; p = p.parent) if (p == vm.handL || p == vm.hands || p == vm.arms) return true;
            return false;
        }

        static void Mats()
        {
            if (dark != null) return;
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            dark = new Material(sh) { color = new Color(.1f, .1f, .095f) }; olive = new Material(sh) { color = new Color(.27f, .31f, .2f) }; steel = new Material(sh) { color = new Color(.32f, .33f, .34f) };
        }

        /// <summary>The gun's stand-in under the AK's transform, its length along the AK's barrel (grip at the origin, muzzle forward).</summary>
        static GameObject Build(string shape, Transform gun, Transform muzzle, int layer)
        {
            Mats();
            var root = new GameObject("StandIn_" + shape); root.layer = layer;
            root.transform.SetParent(gun, false);
            // the barrel's direction and length in the gun's space (the AK's muzzle), the stand-in lies along it
            Vector3 fwd = muzzle != null ? gun.InverseTransformPoint(muzzle.position) : Vector3.forward * .6f;
            float akLen = Mathf.Max(.3f, fwd.magnitude); fwd = fwd.sqrMagnitude > 1e-6f ? fwd.normalized : Vector3.forward;
            root.transform.localRotation = Quaternion.LookRotation(fwd, Vector3.up);
            float s = akLen / .62f;   // the AK's grip-to-muzzle ≈ .62 m: the stand-ins in the same scale as the model
            void P(PrimitiveType t, Vector3 pos, Vector3 size, Material m, Vector3 rot = default)
            {
                var g = GameObject.CreatePrimitive(t); Object.Destroy(g.GetComponent<Collider>()); g.layer = layer;
                g.transform.SetParent(root.transform, false); g.transform.localPosition = pos * s; g.transform.localScale = size * s; g.transform.localRotation = Quaternion.Euler(rot);
                var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            switch (shape)
            {
                case "rpg":   // the tube over the shoulder, the warhead in front, the grips under it
                    P(PrimitiveType.Cylinder, new Vector3(0, .04f, .15f), new Vector3(.08f, .5f, .08f), olive, new Vector3(90, 0, 0));
                    P(PrimitiveType.Sphere, new Vector3(0, .04f, .72f), new Vector3(.12f, .12f, .2f), olive);
                    P(PrimitiveType.Cylinder, new Vector3(0, .04f, .62f), new Vector3(.05f, .08f, .05f), dark, new Vector3(90, 0, 0));
                    P(PrimitiveType.Cube, new Vector3(0, -.06f, .05f), new Vector3(.03f, .12f, .04f), dark);
                    break;
                case "sam":   // a long tube, the grip-stock unit under it
                    P(PrimitiveType.Cylinder, new Vector3(0, .05f, .3f), new Vector3(.075f, .8f, .075f), olive, new Vector3(90, 0, 0));
                    P(PrimitiveType.Cube, new Vector3(0, -.04f, .1f), new Vector3(.05f, .1f, .16f), dark);
                    P(PrimitiveType.Cube, new Vector3(.05f, .06f, .2f), new Vector3(.04f, .05f, .1f), dark);
                    break;
                case "mg":   // a long receiver and barrel, the ammo box under it, a bipod
                    P(PrimitiveType.Cube, new Vector3(0, 0, .12f), new Vector3(.06f, .09f, .5f), dark);
                    P(PrimitiveType.Cylinder, new Vector3(0, .01f, .62f), new Vector3(.025f, .26f, .025f), steel, new Vector3(90, 0, 0));
                    P(PrimitiveType.Cube, new Vector3(0, -.09f, .1f), new Vector3(.07f, .1f, .12f), olive);
                    P(PrimitiveType.Cube, new Vector3(0, -.02f, -.15f), new Vector3(.04f, .08f, .2f), dark);
                    break;
                case "sniper":   // a long thin rifle with a scope on top
                    P(PrimitiveType.Cube, new Vector3(0, 0, .1f), new Vector3(.045f, .07f, .55f), dark);
                    P(PrimitiveType.Cylinder, new Vector3(0, .01f, .62f), new Vector3(.02f, .24f, .02f), steel, new Vector3(90, 0, 0));
                    P(PrimitiveType.Cylinder, new Vector3(0, .08f, .1f), new Vector3(.04f, .14f, .04f), dark, new Vector3(90, 0, 0));
                    P(PrimitiveType.Cube, new Vector3(0, -.06f, .2f), new Vector3(.03f, .1f, .04f), dark);
                    P(PrimitiveType.Cube, new Vector3(0, -.01f, -.2f), new Vector3(.04f, .09f, .22f), olive);
                    break;
                case "smg":
                    P(PrimitiveType.Cube, new Vector3(0, 0, .1f), new Vector3(.05f, .08f, .3f), dark);
                    P(PrimitiveType.Cylinder, new Vector3(0, .01f, .33f), new Vector3(.02f, .08f, .02f), steel, new Vector3(90, 0, 0));
                    P(PrimitiveType.Cube, new Vector3(0, -.08f, .12f), new Vector3(.025f, .14f, .035f), dark);
                    break;
                case "shotgun":
                    P(PrimitiveType.Cube, new Vector3(0, 0, .08f), new Vector3(.05f, .07f, .4f), dark);
                    P(PrimitiveType.Cylinder, new Vector3(0, .015f, .5f), new Vector3(.028f, .22f, .028f), steel, new Vector3(90, 0, 0));
                    P(PrimitiveType.Cylinder, new Vector3(0, -.025f, .4f), new Vector3(.03f, .14f, .03f), olive, new Vector3(90, 0, 0));   // the pump
                    P(PrimitiveType.Cube, new Vector3(0, -.01f, -.22f), new Vector3(.04f, .09f, .22f), olive);
                    break;
                default:   // another rifle
                    P(PrimitiveType.Cube, new Vector3(0, 0, .1f), new Vector3(.05f, .08f, .42f), dark);
                    P(PrimitiveType.Cylinder, new Vector3(0, .01f, .5f), new Vector3(.02f, .16f, .02f), steel, new Vector3(90, 0, 0));
                    P(PrimitiveType.Cube, new Vector3(0, -.09f, .15f), new Vector3(.03f, .13f, .05f), dark);
                    P(PrimitiveType.Cube, new Vector3(0, -.01f, -.2f), new Vector3(.04f, .09f, .2f), olive);
                    break;
            }
            return root;
        }
    }
}
