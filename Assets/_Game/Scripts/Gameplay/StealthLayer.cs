// T6.2 — the stealth stage in the scene (old buildDepot / sabotage / blowDepot): a stack of crates at the stage's spot, the hold
// prompt ([F] 3.5 s), the beeps of the fuse, the blast (R 8: the player 140 · (1 − d / R)^1.3, soldiers too, no vehicles) and the
// points. The rules are the Core runner's (MissionRunner.UpdateStealth); this is what the player sees and hears.
using BQ.Core.Mission;
using UnityEngine;

namespace BQ.Gameplay
{
    public sealed class StealthLayer : MonoBehaviour
    {
        MissionDirector md; PlayerController pc; int stage = -1; GameObject depot; static Material wood, tarp;

        public void Init(MissionDirector director, PlayerController player)
        {
            md = director; pc = player;
            var r = md.Runner;
            r.ChargeBeep += (x, z, left) => { if (pc.sound != null) pc.sound.Oe("click", MapRuntime.ToUnity(x, Ground(x, z) + 1, z)); };
            r.DepotBlown += Blow;
            r.Scored += p => md.AddScore(p);
        }

        double Ground(double x, double z) => md.Map != null && md.Map.World != null ? md.Map.World.Ground(x, z) : 0;

        void Update()
        {
            if (md == null || md.Runner == null) return;
            var r = md.Runner;
            if (r.StageIdx != stage) { stage = r.StageIdx; Build(r); }
            if (r.PromptText != null) md.SetPrompt(r.PromptText, (float)r.PromptProgress);
        }

        void Build(MissionRunner r)
        {
            if (depot != null) Destroy(depot);
            if (!(r.Stage["type"] is Newtonsoft.Json.Linq.JToken t && (string)t == "stealth") || !(r.Stage["at"] is Newtonsoft.Json.Linq.JObject at)) return;
            if (wood == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                wood = new Material(sh) { color = new Color(.36f, .26f, .15f) }; tarp = new Material(sh) { color = new Color(.2f, .25f, .17f) };
            }
            double x = (double)at["x"], z = (double)at["z"], yaw = (double?)r.Stage["atYaw"] ?? 0;
            depot = new GameObject("Depot");
            depot.transform.SetParent(transform, false);
            depot.transform.position = MapRuntime.ToUnity(x, Ground(x, z), z);
            depot.transform.rotation = Quaternion.Euler(0, (float)(-yaw * Mathf.Rad2Deg), 0);
            void Box(Vector3 pos, Vector3 size, Material m, float yawDeg = 0)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.transform.SetParent(depot.transform, false);
                b.transform.localPosition = pos; b.transform.localScale = size; b.transform.localRotation = Quaternion.Euler(0, yawDeg, 0);
                b.GetComponent<Renderer>().sharedMaterial = m;
            }
            Box(new Vector3(-.7f, .45f, 0), new Vector3(1.2f, .9f, 1.2f), wood, 6);
            Box(new Vector3(.6f, .45f, .2f), new Vector3(1.2f, .9f, 1.2f), wood, -8);
            Box(new Vector3(-.1f, 1.3f, .1f), new Vector3(1.2f, .8f, 1.2f), wood, 14);
            Box(new Vector3(0, 1.8f, 0), new Vector3(2.6f, .12f, 2.2f), tarp, 4);
        }

        void Blow(double x, double z)
        {
            if (depot != null) Destroy(depot);
            var at = MapRuntime.ToUnity(x, Ground(x, z) + 1, z);
            if (pc.grenadeFx != null) pc.grenadeFx.Explode(at, false);
            if (pc.sound != null) pc.sound.Oe("explosion", at);
            const float R = 8;
            foreach (var so in Soldier.All.ToArray())
            {
                if (so == null || so.Dead) continue;
                float d = Vector3.Distance(so.transform.position + Vector3.up * .9f, at);
                if (d < R) so.Damage(300 * Mathf.Pow(1 - d / R, 1.3f), at, null, true);
            }
            float pd = Vector3.Distance(pc.transform.position + Vector3.up * .9f, at);
            if (pd < R && !pc.Motor.Dead) { pc.Hit(at, null); pc.Motor.TakeDamage(140 * System.Math.Pow(1 - pd / R, 1.3), null, true); }
            pc.shake = Mathf.Max(pc.shake, Mathf.Clamp01(1.2f - pd / 30f));
        }
    }
}
