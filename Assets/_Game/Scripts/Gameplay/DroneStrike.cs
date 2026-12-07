// T6.8 — the PUA (drone) strike, the old G2 / bp / YE: [B] sends the drone up (135 m, looking down on a point 45 m ahead that
// WASD slides, within 170 m of the player), a click / [Space] confirms the target (not within 20 m of the player), 3.2 s of
// beeps, then the missile: the blast R 10 — soldiers 420 · (1 − d / R)^1.3, vehicles 3500 · (1 − d / R), the player 160 —
// and the view returns after 1.8 s. While it is up the player's own input is dead (PlayerController.ReadDevices).
using BQ.Core.Mission;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BQ.Gameplay
{
    public sealed class DroneStrike : MonoBehaviour
    {
        public const float Alt = 135, MaxRange = 170, MinRange = 20, Fuse = 3.2f, R = 10;
        public static bool Active { get; private set; }
        /// <summary>Strikes left (the old player.drones; the maps' "drones": 1 each).</summary>
        public static int Left = 1;

        MissionDirector md; PlayerController pc; Camera dcam;
        double tx, tz, yaw; float t, fuse = -1, beep, exitT; bool fired;
        public bool Striking => fuse >= 0;
        public double TargetX => tx; public double TargetZ => tz;

        public void Init(MissionDirector director, PlayerController player) { md = director; pc = player; Left = 1; Active = false; }
        void OnDestroy() { Active = false; if (dcam != null) Destroy(dcam.gameObject); }

        void Update()
        {
            if (md == null || pc == null || !pc.Spawned) return;
            var kb = Keyboard.current; var ms = Mouse.current;
            bool b = kb != null && kb.bKey.wasPressedThisFrame;
            if (!Active) { if (b && Time.timeScale > 0 && !pc.Motor.Dead) Enter(); return; }
            float dt = Mathf.Min(Time.deltaTime, .05f); t += dt;
            if (pc.Motor.Dead) { Leave(); return; }
            if (b && fuse < 0) { Leave(); return; }

            if (fuse < 0 && kb != null)
            {
                double ax = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), ay = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
                double sp = 38 * dt, c = System.Math.Cos(yaw), s = System.Math.Sin(yaw);
                tx += (c * ax - s * ay) * sp; tz += (-s * ax - c * ay) * sp; Clamp();
                if (kb.spaceKey.wasPressedThisFrame || (ms != null && ms.leftButton.wasPressedThisFrame)) Fire();
            }
            if (fuse >= 0) Tick(dt);
            if (exitT > 0) { exitT -= dt; if (exitT <= 0) Leave(); }
            Place();
            double dx = tx - pc.Motor.X, dz = tz - pc.Motor.Z;
            md.Status($"PUA · HÜNDÜRLÜK {Alt:0} m · MƏSAFƏ {System.Math.Sqrt(dx * dx + dz * dz):0} m · ZƏRBƏ: {Left}" + (Striking ? $" · RAKET YOLDADIR {System.Math.Max(0, fuse):0.0} s" : "  (WASD hədəf · klik/Boşluq atəş · B çıxış)"), .2f);
        }

        public void Enter()
        {
            if (Active) return;
            if (Left <= 0) { md.Say("PUA zərbəsi qalmayıb", 2.5f); return; }
            Active = true; t = 0; fuse = -1; exitT = 0; fired = false;
            yaw = pc.Motor.Yaw;
            tx = pc.Motor.X - System.Math.Sin(yaw) * 45; tz = pc.Motor.Z - System.Math.Cos(yaw) * 45; Clamp();
            if (dcam == null)
            {
                var go = new GameObject("DroneCam"); go.transform.SetParent(transform, false);
                dcam = go.AddComponent<Camera>(); dcam.fieldOfView = 40; dcam.nearClipPlane = 1; dcam.farClipPlane = 1500;
                dcam.depth = (pc.cam != null ? pc.cam.depth : 0) + 5; dcam.clearFlags = CameraClearFlags.Skybox;
            }
            dcam.enabled = true; Place();
            if (pc.sound != null) pc.sound.Oe("click");
        }

        void Leave() { Active = false; fuse = -1; exitT = 0; if (dcam != null) dcam.enabled = false; }

        void Clamp()
        {
            double dx = tx - pc.Motor.X, dz = tz - pc.Motor.Z, d = System.Math.Sqrt(dx * dx + dz * dz);
            if (d > MaxRange) { tx = pc.Motor.X + dx / d * MaxRange; tz = pc.Motor.Z + dz / d * MaxRange; }
            var w = md.Map != null ? md.Map.World : null;
            if (w != null) { tx = System.Math.Max(w.MinX, System.Math.Min(w.MaxX, tx)); tz = System.Math.Max(w.MinZ, System.Math.Min(w.MaxZ, tz)); }
        }

        void Place()
        {
            var w = md.Map != null ? md.Map.World : null; double gy = w != null ? w.Ground(tx, tz) : 0;
            double r = yaw + System.Math.Sin(t * .15) * .25;
            dcam.transform.position = MapRuntime.ToUnity(tx + System.Math.Sin(r) * 42, gy + Alt, tz + System.Math.Cos(r) * 42);
            dcam.transform.LookAt(MapRuntime.ToUnity(tx, gy, tz));
        }

        /// <summary>Puts the crosshair on a point (the tests; the player slides it with WASD).</summary>
        public void Aim(double x, double z) { tx = x; tz = z; if (Active) { Clamp(); Place(); } }

        public bool Fire()
        {
            if (!Active || Striking) return false;
            double dx = tx - pc.Motor.X, dz = tz - pc.Motor.Z;
            if (System.Math.Sqrt(dx * dx + dz * dz) < MinRange) { md.Say("Çox yaxındır — öz mövqeyinizə zərbə endirmək olmaz!", 2.5f); if (pc.sound != null) pc.sound.Oe("click"); return false; }
            Left--; fuse = Fuse; beep = 0; fired = false;
            md.Toast("PUA zərbəsi", "hədəf təsdiqləndi");
            return true;
        }

        void Tick(float dt)
        {
            fuse -= dt; beep -= dt;
            if (beep <= 0 && fuse > .4f) { beep = 1; if (pc.sound != null) pc.sound.Oe("click"); }
            if (fuse <= .45f && !fired) fired = true;
            if (fuse <= 0) { Blast(); fuse = -1; if (Active) exitT = 1.8f; }
        }

        void Blast()
        {
            var w = md.Map != null ? md.Map.World : null; double gy = (w != null ? w.Ground(tx, tz) : 0) + .5;
            var at = MapRuntime.ToUnity(tx, gy, tz);
            if (pc.grenadeFx != null) pc.grenadeFx.Explode(at, false);
            if (pc.sound != null) pc.sound.Oe("explosion", at);
            foreach (var so in Soldier.All.ToArray())
            {
                if (so == null || so.Dead) continue;
                float d = Vector3.Distance(so.transform.position + Vector3.up * .9f, at);
                if (d < R) so.Damage(420 * Mathf.Pow(1 - d / R, 1.3f), at, null, true);
            }
            if (md.Runner != null) foreach (var v in md.Runner.Veh.Values) v.Blast(tx, tz, R, 3500);
            double pd = System.Math.Sqrt((pc.Motor.X - tx) * (pc.Motor.X - tx) + (pc.Motor.Z - tz) * (pc.Motor.Z - tz));
            if (pd < R && !pc.Motor.Dead) { pc.Hit(at, null); pc.Motor.TakeDamage(160 * System.Math.Pow(1 - pd / R, 1.3), null, true); }
        }
    }
}
