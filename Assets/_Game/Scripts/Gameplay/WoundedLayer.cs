// T6.2 — the rescue stage's wounded fighter in the scene (a placeholder body until the friendly rigs): lying at the stage's spot,
// sitting up once he has had the first aid. The rules are the Core runner's (MissionRunner, phase "reach" → "defend"); the hold
// prompt ([F] 4 s) comes from its PromptText.
using UnityEngine;

namespace BQ.Gameplay
{
    public sealed class WoundedLayer : MonoBehaviour
    {
        MissionDirector md; int stage = -1; GameObject body; bool sat; static Material cloth, skin;

        public void Init(MissionDirector director) { md = director; }

        void Update()
        {
            if (md == null || md.Runner == null) return;
            var r = md.Runner;
            if (r.StageIdx != stage) { stage = r.StageIdx; Build(r); }
            if (body != null && r.Aided && !sat) Sit();
            if (r.PromptText != null) md.SetPrompt(r.PromptText, (float)r.PromptProgress);
        }

        void Build(BQ.Core.Mission.MissionRunner r)
        {
            if (body != null) Destroy(body); sat = false;
            if ((string)r.Stage["type"] != "rescue" || !(r.Stage["at"] is Newtonsoft.Json.Linq.JObject at)) return;
            if (cloth == null) { var sh = Shader.Find("Universal Render Pipeline/Lit"); cloth = new Material(sh) { color = new Color(.25f, .3f, .2f) }; skin = new Material(sh) { color = new Color(.72f, .55f, .42f) }; }
            double x = (double)at["x"], z = (double)at["z"], yaw = (double?)at["yaw"] ?? 0;
            double y = md.Map != null && md.Map.World != null ? md.Map.World.Ground(x, z) : 0;
            body = new GameObject("Wounded"); body.transform.SetParent(transform, false);
            body.transform.position = MapRuntime.ToUnity(x, y, z); body.transform.rotation = Quaternion.Euler(0, (float)(-yaw * Mathf.Rad2Deg), 0);
            Part("torso", PrimitiveType.Capsule, new Vector3(0, .25f, 0), new Vector3(.45f, .45f, .35f), cloth, new Vector3(0, 0, 90));
            Part("head", PrimitiveType.Sphere, new Vector3(.62f, .25f, 0), new Vector3(.22f, .22f, .22f), skin, Vector3.zero);
            Part("helmet", PrimitiveType.Sphere, new Vector3(.62f, .32f, 0), new Vector3(.26f, .18f, .26f), cloth, Vector3.zero);
            Part("legs", PrimitiveType.Capsule, new Vector3(-.7f, .15f, 0), new Vector3(.22f, .45f, .22f), cloth, new Vector3(0, 0, 90));
        }

        void Part(string n, PrimitiveType t, Vector3 pos, Vector3 size, Material m, Vector3 rot)
        {
            var g = GameObject.CreatePrimitive(t); g.name = n; Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(body.transform, false); g.transform.localPosition = pos; g.transform.localScale = size; g.transform.localEulerAngles = rot;
            g.GetComponent<Renderer>().sharedMaterial = m;
        }

        void Sit()
        {
            sat = true;   // propped up on the spot: torso upright, head on top, legs out front
            body.transform.Find("torso").localPosition = new Vector3(0, .55f, 0); body.transform.Find("torso").localEulerAngles = Vector3.zero;
            body.transform.Find("head").localPosition = new Vector3(0, 1.2f, 0); body.transform.Find("helmet").localPosition = new Vector3(0, 1.28f, 0);
            body.transform.Find("legs").localPosition = new Vector3(.5f, .15f, 0);
        }
    }
}
