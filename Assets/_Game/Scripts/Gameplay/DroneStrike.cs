// T6.8 — the support strikes from the drone's view, the old G2 / bp / YE / __artFire:
//  • PUA [B]: the drone goes up (135 m, looking down on a point 45 m ahead that WASD slides, within 170 m of the player), a click /
//    [Space] confirms the target (not within 20 m of the player), 3.2 s of beeps, then the missile: the blast R 10 — soldiers
//    420 · (1 − d / R)^1.3, vehicles 3500 · (1 − d / R), the player 160 — and the view returns after 1.8 s.
//  • ART [N]: the same view (out to 250 m), the coordinates at least 30 m off; seven seconds later six shells fall 0.5–0.9 s apart,
//    each within 9 m of the point (R 9: soldiers 380, the player 150, vehicles 2500); the view returns after 1.4 s.
//  • HAVA [K] (the 10-kill streak, old __ksAir): no drone — the player's own crosshair on the ground (25–300 m); three seconds
//    later a Su-25 lays five bombs along the line of sight, 7.5 m apart, 0.16 s apart (R 10: soldiers 420, the player 150, vehicles 3000).
// While the view is up the player's own input is dead (PlayerController.ReadDevices).
using BQ.Core.Mission;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BQ.Gameplay
{
    public sealed class DroneStrike : MonoBehaviour
    {
        public const float Alt = 135, MaxRange = 170, ArtRange = 250, MinRange = 20, ArtMin = 30, Fuse = 3.2f, R = 10;
        public static bool Active { get; private set; }
        /// <summary>Drone strikes left (the old player.drones; the maps' "drones": 1 each).</summary>
        public static int Left = 1;
        /// <summary>Artillery strikes left (the old player.arty: the 15-kill streak, …).</summary>
        public static int ArtyLeft;
        /// <summary>Air strikes left (the old player.air: the 10-kill streak).</summary>
        public static int AirLeft;
        // the jet run on its way: the aim point, the direction of the line, the 3 s, the bombs left, the gap, the whistle played
        double airX, airZ, airUx, airUz; float airT, airNext; int airN; bool airWhistle;
        public bool AirInbound => airN > 0;
        public static bool ArtMode { get; private set; }

        MissionDirector md; PlayerController pc; Camera dcam;
        double tx, tz, yaw; float t, fuse = -1, beep, exitT; bool fired;
        // the artillery on its way: the point, the 7 s before the first shell, the shells left, the gap to the next
        double ax, az; float artT, artNext; int artN;
        bool touchFireWas;
        public bool Striking => fuse >= 0;
        public bool ArtyFiring => artN > 0;
        public double TargetX => tx; public double TargetZ => tz;

        public void Init(MissionDirector director, PlayerController player) { md = director; pc = player; Left = 1; ArtyLeft = 0; AirLeft = 0; airN = 0; Active = false; }
        void OnDestroy() { Active = false; if (dcam != null) Destroy(dcam.gameObject); }

        void Update()
        {
            if (md == null || pc == null || !pc.Spawned) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (artN > 0) TickArty(dt);
            if (airN > 0) TickAir(dt);
            if (pc.touch != null) pc.touch.SetAir(AirLeft > 0 && airN == 0);
            var kb = Keyboard.current; var ms = Mouse.current;
            var tc = pc.touch != null && pc.touch.Active ? pc.touch : null;
            bool b = (kb != null && kb.bKey.wasPressedThisFrame) || (tc != null && tc.DronePressed), n = (kb != null && kb.nKey.wasPressedThisFrame) || (tc != null && tc.ArtPressed);
            if (!Active && ((kb != null && kb.kKey.wasPressedThisFrame) || (tc != null && tc.AirPressed)) && Time.timeScale > 0 && !pc.Motor.Dead) Air();
            if (!Active) { if ((b || n) && Time.timeScale > 0 && !pc.Motor.Dead) Enter(n); return; }
            t += dt;
            if (pc.Motor.Dead) { Leave(); return; }
            if ((b || n) && fuse < 0 && exitT <= 0) { Leave(); return; }

            bool touchFire = tc != null && tc.Fire && !touchFireWas; touchFireWas = tc != null && tc.Fire;
            if (fuse < 0 && exitT <= 0 && (kb != null || tc != null))
            {
                double mx = kb == null ? 0 : (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), my = kb == null ? 0 : (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
                if (tc != null && tc.StickActive) { mx += tc.Stick.x; my += tc.Stick.y; }   // touch: the move stick slides the crosshair, ATƏŞ fires
                double sp = 38 * dt, c = System.Math.Cos(yaw), s = System.Math.Sin(yaw);
                tx += (c * mx - s * my) * sp; tz += (-s * mx - c * my) * sp; Clamp();
                if ((kb != null && kb.spaceKey.wasPressedThisFrame) || (ms != null && ms.leftButton.wasPressedThisFrame) || touchFire) Fire();
            }
            if (fuse >= 0) Tick(dt);
            if (exitT > 0) { exitT -= dt; if (exitT <= 0) Leave(); }
            Place();
            double dx = tx - pc.Motor.X, dz = tz - pc.Motor.Z, dist = System.Math.Sqrt(dx * dx + dz * dz);
            if (ArtMode)
                md.Status($"ARTİLLERİYA · KOORDİNAT · MƏSAFƏ {dist:0} m · ZƏRBƏ: {ArtyLeft}" + (artN > 0 ? " · MƏRMİLƏR YOLDADIR" : dist < ArtMin ? "  · ÇOX YAXINDIR" : "  (WASD hədəf · klik/Boşluq atəş · N çıxış)"), .2f);
            else
                md.Status($"PUA · HÜNDÜRLÜK {Alt:0} m · MƏSAFƏ {dist:0} m · ZƏRBƏ: {Left}" + (Striking ? $" · RAKET YOLDADIR {System.Math.Max(0, fuse):0.0} s" : "  (WASD hədəf · klik/Boşluq atəş · B çıxış)"), .2f);
        }

        /// <summary>Up with the drone (art: the artillery's coordinates).</summary>
        public void Enter(bool art = false)
        {
            if (Active) return;
            if (art) { if (artN > 0) { md.Say("Artilleriya artıq atəş açır", 2); return; } if (ArtyLeft <= 0) { md.Say("Artilleriya zərbəsi qalmayıb", 2); return; } }
            else { if (Striking) { md.Say("PUA zərbəsi artıq yoldadır", 2); return; } if (Left <= 0) { md.Say("PUA zərbəsi qalmayıb", 2.5f); return; } }
            ArtMode = art; Active = true; t = 0; fuse = -1; exitT = 0; fired = false;
            yaw = pc.Motor.Yaw;
            tx = pc.Motor.X - System.Math.Sin(yaw) * 45; tz = pc.Motor.Z - System.Math.Cos(yaw) * 45; Clamp();
            if (dcam == null)
            {
                var go = new GameObject("DroneCam"); go.transform.SetParent(transform, false);
                dcam = go.AddComponent<Camera>(); dcam.fieldOfView = 40; dcam.nearClipPlane = 1; dcam.farClipPlane = 1500;
                dcam.depth = (pc.cam != null ? pc.cam.depth : 0) + 5; dcam.clearFlags = CameraClearFlags.Skybox;
            }
            dcam.enabled = true; Place();
            if (pc.sound != null) pc.sound.Oe("radioStatic");
        }

        void Leave() { Active = false; fuse = -1; exitT = 0; if (dcam != null) dcam.enabled = false; }

        void Clamp()
        {
            double max = ArtMode ? ArtRange : MaxRange;
            double dx = tx - pc.Motor.X, dz = tz - pc.Motor.Z, d = System.Math.Sqrt(dx * dx + dz * dz);
            if (d > max) { tx = pc.Motor.X + dx / d * max; tz = pc.Motor.Z + dz / d * max; }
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
            if (!Active) return false;
            double dx = tx - pc.Motor.X, dz = tz - pc.Motor.Z, d = System.Math.Sqrt(dx * dx + dz * dz);
            if (ArtMode)
            {
                if (artN > 0 || ArtyLeft <= 0) return false;
                if (d < ArtMin) { md.Say("Çox yaxındır — özündən ən azı 30 m uzaq seç", 2.5f); if (pc.sound != null) pc.sound.Oe("beep"); return false; }
                ArtyLeft--; ax = tx; az = tz; artT = 7; artN = 6; artNext = 0;
                md.Say($"Artilleriya: koordinat qəbul edildi, {d:0} m. Yeddi saniyəyə atəş!", 5); md.Toast("Artilleriya zərbəsi", "7 saniyə");
                exitT = 1.4f; return true;
            }
            if (Striking) return false;
            if (d < MinRange) { md.Say("Çox yaxındır — öz mövqeyinizə zərbə endirmək olmaz!", 2.5f); if (pc.sound != null) pc.sound.Oe("click"); return false; }
            Left--; fuse = Fuse; beep = 0; fired = false;
            md.Toast("PUA zərbəsi", "hədəf təsdiqləndi");
            return true;
        }

        void Tick(float dt)
        {
            fuse -= dt; beep -= dt;
            if (beep <= 0 && fuse > .4f) { beep = 1; if (pc.sound != null) pc.sound.Oe("beep"); }
            if (fuse <= .45f && !fired) fired = true;
            if (fuse <= 0) { Blast(tx, tz, R, 420, 160, 3500); fuse = -1; if (Active) exitT = 1.8f; }
        }

        /// <summary>The air strike on the ground the crosshair rests on (the old __ksAir: the view ray stepped 2 m at a time against the ground).</summary>
        public bool Air()
        {
            if (airN > 0) { md.Say("Hava zərbəsi artıq yoldadır", 2); return false; }
            if (AirLeft <= 0) return false;
            var m = pc.Motor; var w = md.Map != null ? md.Map.World : null; if (w == null) return false;
            double cp = System.Math.Cos(m.Pitch), dx = -System.Math.Sin(m.Yaw) * cp, dy = System.Math.Sin(m.Pitch), dz = -System.Math.Cos(m.Yaw) * cp;
            double hx = 0, hz = 0, hd = -1;
            for (double d = 4; d < 300; d += 2) { double px = m.HeadX + dx * d, py = m.HeadY + dy * d, pz = m.HeadZ + dz * d; if (w.Ground(px, pz) >= py) { hx = px; hz = pz; hd = d; break; } }
            if (hd < 0) { md.Say("Hədəf tapılmadı — nişanı yerə tut", 2.5f); return false; }
            if (hd < 25) { md.Say("Çox yaxındır — ən azı 25 m uzağa nişan al", 2.5f); return false; }
            double l = System.Math.Sqrt(dx * dx + dz * dz); if (l < 1e-6) l = 1;
            AirLeft--; airX = hx; airZ = hz; airUx = dx / l; airUz = dz / l; airT = 3; airN = 5; airNext = 0; airWhistle = false;
            md.Say($"Su-25: hədəf qəbul edildi, {hd:0} m. Üç saniyə!", 4); md.Toast("Hava zərbəsi", "3 saniyə");
            if (pc.sound != null) pc.sound.Oe("radioStatic");
            return true;
        }

        void TickAir(float dt)
        {
            airT -= dt;
            if (airT <= 1.2f && !airWhistle) { airWhistle = true; if (pc.sound != null) pc.sound.Oe("seek", MapRuntime.ToUnity(airX, (md.Map.World != null ? md.Map.World.Ground(airX, airZ) : 0) + 30, airZ)); }
            if (airT > 0) return;
            airNext -= dt; if (airNext > 0) return;
            int i = 5 - airN; double o = (i - 2) * 7.5;
            Blast(airX + airUx * o + Random.Range(-1.5f, 1.5f), airZ + airUz * o + Random.Range(-1.5f, 1.5f), 10, 420, 150, 3000);
            airN--; airNext = .16f;
        }

        void TickArty(float dt)
        {
            if (artT > 0) { artT -= dt; return; }
            artNext -= dt; if (artNext > 0) return;
            double sx = ax + Random.Range(-9f, 9f), sz = az + Random.Range(-9f, 9f);
            Blast(sx, sz, 9, 380, 150, 2500);
            artN--; artNext = Random.Range(.5f, .9f);
        }

        /// <summary>A blast at (x, z) on the ground: soldiers dmg · (1 − d / r)^1.3, vehicles vdmg · (1 − d / r), the player pdmg · (1 − d / r)^1.3.</summary>
        /// <summary>A strike's blast (old coordinates, radius): the squad takes it too (SquadLayer).</summary>
        public static event System.Action<double, double, double, double> Blasted;

        void Blast(double x, double z, float r, float dmg, float pdmg, double vdmg)
        {
            var w = md.Map != null ? md.Map.World : null; double gy = (w != null ? w.Ground(x, z) : 0) + .5;
            Blasted?.Invoke(x, gy, z, r);
            var at = MapRuntime.ToUnity(x, gy, z);
            if (pc.grenadeFx != null) pc.grenadeFx.Explode(at, false);
            if (pc.sound != null) pc.sound.Oe("explosion", at);
            foreach (var so in Soldier.All.ToArray())
            {
                if (so == null || so.Dead) continue;
                float d = Vector3.Distance(so.transform.position + Vector3.up * .9f, at);
                if (d < r) so.Damage(dmg * Mathf.Pow(1 - d / r, 1.3f), at, null, true);
            }
            if (md.Runner != null) foreach (var v in md.Runner.Veh.Values) v.Blast(x, z, r, vdmg);
            double pd = System.Math.Sqrt((pc.Motor.X - x) * (pc.Motor.X - x) + (pc.Motor.Z - z) * (pc.Motor.Z - z));
            if (pd < r && !pc.Motor.Dead) { pc.Hit(at, null); pc.Motor.TakeDamage(pdmg * System.Math.Pow(1 - pd / r, 1.3), null, true); }
            pc.shake = Mathf.Max(pc.shake, Mathf.Clamp01(1.2f - (float)pd / 40f));
        }
    }
}
