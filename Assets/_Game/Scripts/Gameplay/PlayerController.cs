// T4.1 / T4.2 / T4.4 — the player: the old movement (BQ.Core.Player.PlayerMotor) and the old gun handling
// (BQ.Core.Player.Gunner), both parity-tested, in the old collision world (MapRuntime.World); keyboard + mouse + gamepad
// as the old bindings (W A S D, Shift sprint, Space jump / stand up, C crouch toggle, Ctrl hold crouch, Z prone toggle,
// Q / E lean, X holster, left mouse fire, right mouse aim, R reload, 1 / 2 rifle / pistol); touch comes with T4.10.
// The camera follows the motor's eye (lean, bob, landing dip, roll, FOV); the view model (ViewmodelRig) gets the look
// sway and the shot kicks. Shots: a ray from the eye through the old spread (Unity physics for now; the old bullet
// world, penetration and damage come with the enemies). Old coordinates → Unity (x, y, −z), yaw → −yaw.
using System;
using BQ.Core.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BQ.Gameplay
{
    [DefaultExecutionOrder(-50)]
    public sealed class PlayerController : MonoBehaviour
    {
        public Camera cam;
        public MapRuntime map;
        [Header("Settings (old defaults)")]
        public float sensitivity = 1f, sensitivityAds = 0.55f;
        public bool invertY;
        public float mouseScale = 1f;            // pixels → the old "mouse movement" units
        [Tooltip("The weapon's zoom (old table: AK-74M 52; FOV × zoom / 75 when aiming)")]
        public double weaponZoom = 52;

        public readonly PlayerMotor Motor = new PlayerMotor();
        /// <summary>The slots (the old wi): 0 the primary (the AK, or a picked / bought gun — tap 1 again), 1 the pistol, 2 RPG-7, 3 İqla.</summary>
        public readonly Gunner Gun = new Gunner(GunDef.Ak74m(), GunDef.Pistol(), GunDef.Rpg(), GunDef.Sam());
        /// <summary>The player's rockets in flight (RocketLayer flies and draws them).</summary>
        public readonly Projectiles Rockets = new Projectiles();
        public readonly Grenades Nades = new Grenades();
        public GrenadeFx grenadeFx;
        /// <summary>The camera shake of blasts (old x.shake), decays.</summary>
        public float shake;
        public ViewmodelRig viewmodel;
        [Header("View (T4.2): third person by default, first person in the settings (F5 switches)")]
        public TpsBody body;

        /// <summary>The saved settings (GameSettings): the look sensitivities, the inverted Y, the camera, the volume / quality.</summary>
        public void ApplySettings()
        {
            sensitivity = GameSettings.Sens; sensitivityAds = GameSettings.SensAds; invertY = GameSettings.InvertY;
            GameSettings.Apply();
            bool tps = GameSettings.ThirdPerson; if (!Spawned || tps != TpsOn) SetView(tps);
        }

        /// <summary>For frames and videos rendered into a texture (the lab, the tour): the HUD and the touch buttons are drawn by
        /// the camera — an overlay canvas is not part of a camera's texture.</summary>
        public void UiForCapture()
        {
            foreach (var h in GetComponentsInChildren<Hud>(true)) h.UseCamera(cam);
            if (touch != null) touch.UseCamera(cam);
        }

        /// <summary>The last hit's source (world) and body part ("head", null = blast / fall): the third-person death clip
        /// falls away from it.</summary>
        public void Hit(Vector3 from, string part) { if (body != null) { body.hitFrom = from; body.hitPart = part; body.hitAt = Motor.Time; } }
        public bool thirdPerson = true;
        public const string ViewPref = "bq.view.tps";
        /// <summary>The old __TP.k: 1 = over the shoulder, 0 = the eye; aiming down the sights goes to the first-person
        /// sight (k falls with the ADS blend) and back.</summary>
        public float TpsK { get; private set; }
        /// <summary>Q34: the third-person aim blend (0 hip … 1 aiming over the shoulder).</summary>
        public float TpsAds { get; private set; }
        /// <summary>The body is the view (old __TP.on: k > .35): the shots bend to the crosshair, the cases fly from it.</summary>
        public bool TpsOn { get; private set; }
        float shoulder = 1, side = float.NaN, deadT;
        bool shownTps;
        public ShotFx shotFx;
        public CasingFx casings;
        public TouchControls touch;
        [Tooltip("What the bullets hit (the view model's layer is never hit)")]
        public LayerMask shotMask = ~(1 << ViewmodelRig.Layer);
        public float shotRange = 600f;
        /// <summary>Every bullet: from, to (the hit point or the range), the hit (if any) and the gun.</summary>
        public event Action<Vector3, Vector3, RaycastHit?, GunDef> ShotHit;
        /// <summary>A soldier was hit (head?): the hit marker.</summary>
        public event Action<Soldier, bool> SoldierHit;
        readonly IRandom rnd = new SysRandom(Environment.TickCount);
        /// <summary>Tests / bots: when set, the devices are ignored and this input is used each frame.</summary>
        public bool useSimulated; public MotorInput simulated; public Vector2 simulatedLook;
        public bool crouchToggle, proneToggle;
        public bool Spawned { get; private set; }

        void Start()
        {
            if (map == null) map = MapRuntime.Current ?? FindAnyObjectByType<MapRuntime>();
            if (cam == null) cam = GetComponentInChildren<Camera>();
            if (viewmodel == null) viewmodel = GetComponentInChildren<ViewmodelRig>(true);
            if (touch == null) touch = GetComponentInChildren<TouchControls>(true);
            Gun.Touch = Application.isMobilePlatform;
            Gun.Fired += OnFired;
            if (grenadeFx == null) { grenadeFx = gameObject.AddComponent<GrenadeFx>(); grenadeFx.fx = shotFx; }
            if (GetComponent<RocketLayer>() == null) gameObject.AddComponent<RocketLayer>();
            if (GetComponent<WeaponStandIns>() == null) gameObject.AddComponent<WeaponStandIns>();
            Nades.Exploded += OnBlast;
            WireSounds();
            if (body == null) body = GetComponentInChildren<TpsBody>(true);
            ApplySettings();
            Spawn(transform.position, transform.eulerAngles.y);
            if (!Application.isMobilePlatform && !useSimulated && (touch == null || !touch.forceShow)) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        }

        /// <summary>Third person (the body seen, the camera over the shoulder) or first person (the view model).</summary>
        public void SetView(bool tps)
        {
            thirdPerson = tps && body != null;
            Motor.Tps = thirdPerson;
            side = float.NaN;
            ShowTps(thirdPerson && TpsK > .35f, true);
        }

        void ShowTps(bool on, bool force = false)
        {
            if (on == shownTps && !force) return;
            shownTps = on; TpsOn = on;
            if (viewmodel != null) viewmodel.SetVisible(!on);
            if (body != null) body.Show(on);
        }

        /// <summary>The view switch on screen (phones, or with the cursor free); keyboard: F5.</summary>
        void OnGUI()
        {
            if (!Spawned || useSimulated || body == null) return;
            if (!Application.isMobilePlatform && Cursor.lockState == CursorLockMode.Locked) return;
            float h = Screen.height, bw = h * .14f;
            if (GUI.Button(new Rect(Screen.width - bw - h * .02f, h * .1f, bw, h * .06f), thirdPerson ? "FPS" : "TPS")) ToggleView();
        }

        /// <summary>The settings switch: saved for the next game.</summary>
        public void ToggleView()
        {
            SetView(!thirdPerson);
            PlayerPrefs.SetInt(ViewPref, thirdPerson ? 1 : 0); PlayerPrefs.Save();
        }

        /// <summary>Puts the player at a Unity position / yaw (degrees) on the ground.</summary>
        public void Spawn(Vector3 at, float yawDeg)
        {
            var w = map != null ? map.Load() : null;
            if (w == null) return;
            MapRuntime.ToOld(at, out double x, out _, out double z);
            Motor.Spawn(x, z, -yawDeg * Mathf.Deg2Rad, w);
            Spawned = true;
            Apply(0);
            if (Soldier.All.Count > 0 && GetComponent<EnemyDirector>() == null) gameObject.AddComponent<EnemyDirector>().player = this;
        }

        void Update()
        {
            if (!Spawned || map == null || map.World == null) return;
            var w = map.World;
            double dt = Mathf.Min(Time.deltaTime, 0.05f);
            var inp = useSimulated ? simulated : ReadDevices(out _);
            Vector2 look = useSimulated ? simulatedLook : lastLook;
            weaponZoom = Gun.Gun.Zoom;
            // touch: the crosshair on an enemy slows the look (old ×.55 with auto-fire, ×.7 without) and, with auto-fire, pulls the trigger
            bool onTouch = !useSimulated && touch != null && touch.Active;
            AimOnEnemy = onTouch && CrosshairOnEnemy();
            if (AimOnEnemy) look *= GameSettings.AutoFire ? .55f : .7f;
            if (onTouch && AimOnEnemy && GameSettings.AutoFire) inp.Fire = true;
            if (Time.timeScale > 0) Motor.Look(look.x, look.y, sensitivity, sensitivityAds, weaponZoom, invertY);   // (paused: the menu's mouse does not turn the view)
            if (onTouch && Time.timeScale > 0) Gyro(dt);
            if (viewmodel != null) viewmodel.Look(look.x, look.y);
            inp.CanAim = Gun.ReloadT <= 0 && Gun.SwitchT <= 0;
            inp.CanFire = Gun.ReloadT <= 0 && (Gun.Am.Mag > 0 || Motor.Holstered);
            if (knifeT > 0) { inp.CanFire = false; inp.CanAim = false; float k0 = knifeT; knifeT -= (float)dt; if (k0 > .28f && knifeT <= .28f) KnifeHit(); }
            Motor.Update(dt, inp, w);
            Gun.Update(dt, Motor, inp.Fire, rnd);
            if (Nades.UpdateThrow(dt, Motor) != null && sound != null) sound.Oe("throw");
            Nades.Update(dt, w);
            if (grenadeFx != null) grenadeFx.Sync(Nades, (float)dt);
            Motor.UpdateCamera(dt, w, cam != null ? cam.aspect : 16f / 9f, weaponZoom);
            Apply(dt);
            if (shake > 0.001f && cam != null)
            {
                cam.transform.rotation *= Quaternion.Euler((UnityEngine.Random.value - .5f) * shake * 2.5f, (UnityEngine.Random.value - .5f) * shake * 2.5f, 0);
                shake = Mathf.Max(0, shake - (float)dt * 1.6f);
            }
            if (viewmodel != null) viewmodel.Tick(Motor, Gun, (float)dt);
            if (body != null) body.Sync(Motor, Gun, Nades, knifeT, (float)dt);
            if (sound != null)
            {
                if (rain == null && Time.frameCount % 60 == 0) rain = FindAnyObjectByType<BQ.World.RainFx>();
                var dir = GetComponent<EnemyDirector>();
                bool combat = false;
                if (dir != null) foreach (var b in dir.Brains) if (!b.Dead && b.State == "combat") { combat = true; break; }
                if (Time.frameCount % 30 == 0) sound.env = AcousticEnv(Motor.X, Motor.Z);
                sound.Ambient(rain != null && rain.isActiveAndEnabled ? rain.amount : 0, combat, false, dt);
            }
        }

        /// <summary>A grenade went off (old Dr for the player): FX, the shake by distance, the player's damage if near
        /// (own frag 150, enemy 110, × (1 − d/R)^1.3, × .25 behind cover).</summary>
        void OnBlast(Grenade g)
        {
            var at = MapRuntime.ToUnity(g.X, g.Y, g.Z);
            if (grenadeFx != null) grenadeFx.Explode(at, g.Smoke);
            if (g.Smoke) return;
            double dx = Motor.X - g.X, dy = Motor.Y + 1 - g.Y, dz = Motor.Z - g.Z, d = System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
            float l = Mathf.Max(0, 1.2f - (float)d / (30 + (float)Grenades.Radius * 2));
            if (d < 20) shake = Mathf.Max(shake, l);
            if (d < Grenades.Radius && map.World != null)
            {
                double len = d, nx = -dx / len, ny = -dy / len, nz = -dz / len;
                bool covered = map.World.Bullet(Motor.X, Motor.Y + 1, Motor.Z, nx, ny, nz, System.Math.Max(0, len - .4), out _);
                Hit(at, null);
                Motor.TakeDamage(Grenades.Damage(d, true, g.ByPlayer, covered), null, true);
            }
        }

        public SoundBank sound;

        /// <summary>T4.6: the old knife (melee / knifeHit): .5 s swing, the blow lands at .22 s; the nearest enemy within 2.4 m
        /// in front (cos > .6, height within 2 m) — from behind or unaware a silent kill, else 60.</summary>
        public float knifeT;
        public void Melee()
        {
            if (knifeT > 0 || Nades.ThrowT > 0 || Motor.Dead) return;
            knifeT = .5f; Gun.ReloadT = 0;
            if (sound != null) sound.Oe("knife");
        }
        void KnifeHit()
        {
            double fx = -System.Math.Sin(Motor.Yaw), fz = -System.Math.Cos(Motor.Yaw);
            Soldier best = null; double bd = 2.4;
            foreach (var so in Soldier.All)
            {
                if (so.Dead || so.Brain == null) continue;
                var b = so.Brain; double o = b.X - Motor.X, l = b.Z - Motor.Z, c = System.Math.Sqrt(o * o + l * l);
                if (c > 2.4 || System.Math.Abs(b.Y - Motor.Y) > 2 || (o * fx + l * fz) / (c == 0 ? 1 : c) < .6) continue;
                if (c < bd) { bd = c; best = so; }
            }
            if (best == null) return;
            var e = best.Brain;
            double s = System.Math.Atan2(Motor.X - e.X, Motor.Z - e.Z);
            bool behind = System.Math.Abs((s - e.Yaw + System.Math.PI * 3) % (System.Math.PI * 2) - System.Math.PI) > 1.9, unaware = e.State != "combat";
            best.Damage(behind || unaware ? 999 : 60, MapRuntime.ToUnity(Motor.X, Motor.Y, Motor.Z), "head");
            if (sound != null) sound.Oe("hit", head: true);
            SoldierHit?.Invoke(best, true);
        }

        /// <summary>T4.7: the old medical kits (__bqxMed): two per mission, each gives back 60 % of the full health.</summary>
        public int medkits = 2;
        public event System.Action<string> Notice;
        public bool UseMedkit()
        {
            if (Motor.Dead) return false;
            if (medkits <= 0) { Notice?.Invoke("Tibbi çanta qalmayıb"); return false; }
            if (Motor.Health >= Motor.MaxHealth - 1) { Notice?.Invoke("Canın doludur"); return false; }
            medkits--; Motor.Health = System.Math.Min(Motor.MaxHealth, Motor.Health + Motor.MaxHealth * .6);
            if (sound != null) sound.Oe("pickup");
            Notice?.Invoke("Tibbi çanta — can bərpa olundu");
            return true;
        }

        /// <summary>T4.11: the player's sounds by the old events (oe).</summary>
        void WireSounds()
        {
            if (sound == null) sound = GetComponent<SoundBank>() ?? gameObject.AddComponent<SoundBank>();
            sound.listener = () => (Motor.HeadX, Motor.HeadY, Motor.HeadZ, Motor.Yaw);
            Gun.Fired += s => { if (lastSnd != Time.frameCount) { lastSnd = Time.frameCount; sound.Oe(s.Gun.Id == "pistol" ? "pistol" : s.Gun.Projectile ? "sniper" : s.Gun.Suppressed ? "rifleSup" : s.Gun.Sound == "mg" ? "mg" : s.Gun.Scope == "pso" ? "sniper" : "rifle"); } };
            Gun.Sound += n => sound.Oe(n);
            Motor.Step += (vol, radius) => sound.Oe("step", MapRuntime.ToUnity(Motor.X, Motor.Y, Motor.Z), vol, Surface(Motor.X, Motor.Z, Motor.Y));
            Motor.Damaged += _ => sound.Oe("hurt");
            Nades.Bounced += g => sound.Oe("bounce", MapRuntime.ToUnity(g.X, g.Y, g.Z));
            Nades.Exploded += g => sound.Oe(g.Smoke ? "smokePop" : "explosion", MapRuntime.ToUnity(g.X, g.Y, g.Z));
            SoldierHit += (so, head) => { sound.Oe("hit", head: head); if (so.Dead) sound.Oe("kill"); };
            if (casings != null)
                casings.ground = (x, z, y) => { var w = map != null ? map.World : null; return w == null ? float.NegativeInfinity : (float)w.Support(x, -z, y - .4, .02); };
            if (casings != null) casings.Struck += (p, k) => { MapRuntime.ToOld(p, out double x, out double y, out double z); sound.Oe("casing", p, .6 + .4 * k, Surface(x, z, y)); };
        }
        int lastSnd = -1;

        BQ.World.RainFx rain;

        /// <summary>The old hA(): "city" with 3+ big solid blocks (> 2.5 m tall, > 8 m²) within 20 m, "hills" when the ground
        /// 90–260 m around spans more than 45 m, else "open" — which shot tail plays.</summary>
        public string AcousticEnv(double n, double t)
        {
            var w = map != null ? map.World : null; if (w == null) return "open";
            var ids = new System.Collections.Generic.List<int>(); w.Query(n - 20, t - 20, n + 20, t + 20, ids, false);
            int i = 0;
            foreach (int id in ids) { var l = w.Boxes[id]; if (l.Solid && l.MaxY - l.MinY > 2.5 && (l.MaxX - l.MinX) * (l.MaxZ - l.MinZ) > 8) i++; }
            if (i >= 3) return "city";
            double s = 1e9, r = -1e9;
            for (int o = 0; o < 8; o++)
            {
                double l = o * .785;
                for (int c = 90; c <= 260; c += 85) { double h = w.Ground(n + System.Math.Cos(l) * c, t + System.Math.Sin(l) * c); if (h < s) s = h; if (h > r) r = h; }
            }
            double a = w.Ground(n, t); if (a < s) s = a; if (a > r) r = a;
            return r - s > 45 ? "hills" : "open";
        }

        /// <summary>The old player.surface(): a box top's material, else water / dirt on the ground.</summary>
        public string Surface(double x, double z, double y)
        {
            var w = map != null ? map.World : null; if (w == null) return "dirt";
            return w.TopMat(x, z, y) ?? (w.Water(x, z) ? "water" : "dirt");
        }

        void OnFired(Shot s)
        {
            if (TpsOn && cam != null && map != null && map.World != null) Converge(ref s);
            if (s.Gun.Projectile)   // RPG-7 / İqla: a rocket from just in front of the eye (İqla unguided until the enemy aircraft, T8)
            {
                Rockets.Fire(s.Gun.Id == "sam" ? "sam" : "rocket", s.Ox + s.Dx * .8, s.Oy + s.Dy * .8 - .05, s.Oz + s.Dz * .8, s.Dx, s.Dy, s.Dz);
                shake = Mathf.Max(shake, .3f); return;
            }
            Vector3 from = MapRuntime.ToUnity(s.Ox, s.Oy, s.Oz), dir = new Vector3((float)s.Dx, (float)s.Dy, (float)-s.Dz);
            // the old bullet world (ao: boxes, rocks, trunks, terrain, 300 m) — where the old bullet stopped, this one stops
            if (map != null && map.World != null)
            {
                bool bh = map.World.Bullet(s.Ox, s.Oy, s.Oz, s.Dx, s.Dy, s.Dz, 300, out var b);
                // a soldier nearer than the wall takes the bullet (old vE)
                double maxT = bh ? b.T : 300; Soldier hitS = null; int part = -1;
                foreach (var so in Soldier.All)
                {
                    int pi = so.Hit(s.Ox, s.Oy, s.Oz, s.Dx, s.Dy, s.Dz, maxT, out double st);
                    if (pi >= 0 && st < maxT) { maxT = st; hitS = so; part = pi; }
                }
                if (targets == null) targets = FindAnyObjectByType<TargetLayer>();
                if (targets != null && targets.Shoot(from, dir, (float)maxT, s.Gun.Dmg, out float vt))
                {
                    var vp = from + dir * vt;
                    ShotHit?.Invoke(from, vp, null, s.Gun);
                    if (shotFx != null) shotFx.Play(vp, -dir, "metal");
                    if (sound != null) sound.Oe("impact", vp, kind: "metal", near: vt < 6);
                    goto kick;
                }
                if (hitS != null)
                {
                    var hp = from + dir * (float)maxT;
                    hitS.Damage(SoldierHits.Damage(s.Gun.Dmg, part, maxT), from, part == 0 ? "head" : null);
                    ShotHit?.Invoke(from, hp, null, s.Gun);
                    if (shotFx != null) shotFx.Blood(hp, -dir);
                    if (sound != null) sound.Oe("impact", hp, kind: "flesh");
                    SoldierHit?.Invoke(hitS, part == 0);
                    goto kick;
                }
                var at = bh ? from + dir * (float)b.T : from + dir * 300f;
                ShotHit?.Invoke(from, at, null, s.Gun);
                if (bh && sound != null && b.Mat != "water") sound.Oe("impact", at, kind: b.Terrain ? "dirt" : b.Mat, near: b.T < 6);
                if (bh && shotFx != null) shotFx.Play(at, new Vector3((float)b.Nx, (float)b.Ny, (float)-b.Nz), b.Mat == "wood" || b.Mat == "metal" || b.Mat == "water" || b.Mat == "dirt" ? b.Mat : "stone");
            }
            else
            {
                bool hit = Physics.Raycast(from, dir, out var h, shotRange, shotMask, QueryTriggerInteraction.Ignore);
                ShotHit?.Invoke(from, hit ? h.point : from + dir * shotRange, hit ? h : (RaycastHit?)null, s.Gun);
                if (hit && shotFx != null) shotFx.Play(h.point, h.normal, ShotFx.SurfaceOf(h.collider));
            }
            kick:
            if (s.Gun != null && lastKick != Time.frameCount)
            {
                if (viewmodel != null) viewmodel.Shot(s.Gun.Id, s.Gun.Suppressed);
                var vel = new Vector3((float)Motor.Vx, 0, (float)-Motor.Vz);
                if (TpsOn && body != null && body.eject != null)
                {
                    if (casings != null) casings.EjectAt(body.eject.position, body.Held.right, body.Held.forward, vel, s.Gun.Id == "pistol" ? .5f : 1f);
                    if (shotFx != null && body.muzzle != null) shotFx.Muzzle(body.muzzle.position, body.muzzle.forward, s.Gun.Suppressed);
                }
                else if (casings != null && cam != null) casings.Eject(cam.transform, vel, s.Gun.Id == "pistol" ? .5f : 1f);
                lastKick = Time.frameCount;
            }
        }
        TargetLayer targets;
        /// <summary>The centre of the view rests on a live enemy within 120 m (touch aim assist / auto-fire).</summary>
        public bool AimOnEnemy { get; private set; }
        int aimCheckFrame; bool aimCheck;
        bool CrosshairOnEnemy()
        {
            if (Time.frameCount - aimCheckFrame < 3) return aimCheck;   // every third frame is enough
            aimCheckFrame = Time.frameCount; aimCheck = false;
            double cp = System.Math.Cos(Motor.Pitch), dx = -System.Math.Sin(Motor.Yaw) * cp, dy = System.Math.Sin(Motor.Pitch), dz = -System.Math.Cos(Motor.Yaw) * cp;
            double maxT = 120;
            if (map != null && map.World != null && map.World.Bullet(Motor.HeadX, Motor.HeadY, Motor.HeadZ, dx, dy, dz, 120, out var b)) maxT = b.T;
            foreach (var so in Soldier.All) { if (so == null || so.Dead) continue; if (so.Hit(Motor.HeadX, Motor.HeadY, Motor.HeadZ, dx, dy, dz, maxT, out _) >= 0) { aimCheck = true; break; } }
            return aimCheck;
        }

        /// <summary>The gyroscope (touch, the old cS): its turn rate moves the view, while aiming or always (settings).</summary>
        void Gyro(double dt)
        {
            int mode = GameSettings.Gyro; if (mode == 0 || (mode == 1 && Motor.AdsT < .5)) return;
            var g = UnityEngine.InputSystem.Gyroscope.current; if (g == null) return;
            if (!g.enabled) UnityEngine.InputSystem.InputSystem.EnableDevice(g);
            var w = g.angularVelocity.ReadValue();   // rad/s, the device's axes; landscape: y turns the view sideways, x up / down
            double k = GameSettings.SensGyro * (Motor.AdsT > .5 ? .8 : 1) * dt;
            Motor.Yaw += w.y * k; Motor.Pitch = System.Math.Max(-1.5, System.Math.Min(1.5, Motor.Pitch + w.x * k));
        }
        int lastKick = -1;   // one kick per trigger pull (pellets share it)

        /// <summary>Third person: the shot leaves the eye but must land on what the crosshair (the camera's centre ray)
        /// is on — each pellet turned by the turn from the view axis to the eye → that point (the spread kept).</summary>
        void Converge(ref Shot s)
        {
            var ct = cam.transform; var f = ct.forward;
            MapRuntime.ToOld(ct.position, out double cx, out double cy, out double cz);
            float t = map.World.Bullet(cx, cy, cz, f.x, f.y, -f.z, 300, out var h) ? (float)h.T : 300f;
            foreach (var so in Soldier.All)
            {
                if (so.Dead) continue;
                if (so.Hit(cx, cy, cz, f.x, f.y, -f.z, t, out double st) >= 0 && st < t) t = (float)st;
            }
            var target = ct.position + f * t;
            var from = MapRuntime.ToUnity(s.Ox, s.Oy, s.Oz);
            // old: bent only when the point is ahead of the head (not between the head and the camera) and over 1.2 m off
            var want = target - from; float L = want.magnitude; if (L < 1.2f || Vector3.Dot(want, f) <= .5f * L) return;
            var q = Quaternion.FromToRotation(f, want.normalized);
            var d = q * new Vector3((float)s.Dx, (float)s.Dy, (float)-s.Dz);
            s.Dx = d.x; s.Dy = d.y; s.Dz = -d.z;
        }

        Vector2 lastLook;

        MotorInput ReadDevices(out bool any)
        {
            var kb = Keyboard.current; var ms = Mouse.current; var gp = Gamepad.current;
            var inp = new MotorInput { CanAim = true, CanFire = true };
            any = false; lastLook = Vector2.zero;
            if (DroneStrike.Active || Hud.BagOpen) return new MotorInput { CanAim = false, CanFire = false };   // the drone view: the soldier stands still
            if (kb != null)
            {
                inp.Forward = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
                inp.Right = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                inp.Sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                inp.Jump = kb.spaceKey.isPressed;
                if (kb.cKey.wasPressedThisFrame) { if (proneToggle) { proneToggle = false; crouchToggle = true; } else crouchToggle = !crouchToggle; }
                if (kb.zKey.wasPressedThisFrame) { proneToggle = !proneToggle; if (proneToggle) crouchToggle = false; }
                if (kb.xKey.wasPressedThisFrame) Gun.SetHolster(Motor, !Motor.Holstered);
                if (kb.rKey.wasPressedThisFrame) Gun.StartReload(Motor);
                if (kb.digit1Key.wasPressedThisFrame) { if (Gun.Wi == 0) Gun.CyclePrimary(Motor); else Gun.SwitchTo(Motor, 0); }   // the slot again: the next primary gun
                if (kb.digit3Key.wasPressedThisFrame) Gun.SwitchTo(Motor, 2);
                if (kb.digit4Key.wasPressedThisFrame) Gun.SwitchTo(Motor, 3);
                if (kb.digit2Key.wasPressedThisFrame) Gun.SwitchTo(Motor, 1);
                if (kb.hKey.wasPressedThisFrame) UseMedkit();
                if (kb.vKey.wasPressedThisFrame) Melee();
                if (kb.gKey.wasPressedThisFrame) Nades.StartThrow(false);
                if (kb.tKey.wasPressedThisFrame) Nades.StartThrow(true);
                if (kb.f5Key.wasPressedThisFrame) ToggleView();
                if (kb.yKey.wasPressedThisFrame) shoulder = -shoulder;   // third person: the other shoulder ([B] drone, [N] artillery, [H] medkit)
                Motor.Lean = (kb.qKey.isPressed ? -1 : 0) + (kb.eKey.isPressed ? 1 : 0);
                // Space while down: stand up (the jump is used up), as the old main loop
                if (inp.Jump && (proneToggle || crouchToggle)) { proneToggle = crouchToggle = false; inp.Jump = false; Motor.CanJump = false; }
                Motor.Prone = proneToggle;
                Motor.Crouch = !Motor.Prone && (crouchToggle || kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed);
            }
            if (ms != null)
            {
                inp.Aim = ms.rightButton.isPressed; inp.Fire = ms.leftButton.isPressed;
                lastLook = ms.delta.ReadValue() * mouseScale;
                lastLook.y = -lastLook.y;   // the old dy grows downward (screen pixels)
            }
            if (gp != null)
            {
                var ls = gp.leftStick.ReadValue();
                if (ls.magnitude > 0.08f) { inp.HasAnalog = true; inp.AnalogX = ls.x; inp.AnalogY = ls.y; inp.AnalogMag = Mathf.Min(1, ls.magnitude); }
                inp.Sprint |= gp.leftStickButton.isPressed; inp.Jump |= gp.buttonSouth.isPressed;
                inp.Aim |= gp.leftTrigger.isPressed; inp.Fire |= gp.rightTrigger.isPressed;
                if (gp.buttonWest.wasPressedThisFrame) Gun.StartReload(Motor);
                if (gp.buttonNorth.wasPressedThisFrame) Gun.SwitchTo(Motor, Gun.NextSlot());
                lastLook += gp.rightStick.ReadValue() * new Vector2(12f, -9f);
            }
            if (touch != null && touch.isActiveAndEnabled)
            {
                if (touch.StickActive) { inp.HasAnalog = true; inp.AnalogX = touch.Stick.x; inp.AnalogY = touch.Stick.y; inp.AnalogMag = Mathf.Min(1, touch.Stick.magnitude); }
                inp.Sprint |= touch.Sprint; inp.Fire |= touch.Fire; inp.Aim |= touch.Aim;
                lastLook += touch.LookDelta;
                if (touch.CrouchPressed) { if (proneToggle) { proneToggle = false; crouchToggle = true; } else crouchToggle = !crouchToggle; }
                if (touch.PronePressed) { proneToggle = !proneToggle; if (proneToggle) crouchToggle = false; }
                if (touch.JumpPressed) { if (proneToggle || crouchToggle) { proneToggle = crouchToggle = false; Motor.CanJump = false; } else inp.Jump = true; }
                if (touch.ReloadPressed) Gun.StartReload(Motor);
                if (touch.GrenadePressed) Nades.StartThrow(false);
                if (touch.SwapPressed) Gun.SwitchTo(Motor, Gun.NextSlot());
                if (touch.MedPressed) UseMedkit();
                Motor.Prone = proneToggle; Motor.Crouch = !Motor.Prone && crouchToggle;
            }
            if (Motor.Sprinting) { crouchToggle = false; Motor.Lean = 0; }
            if (touch != null && touch.isActiveAndEnabled) touch.SetToggles(crouchToggle, proneToggle);
            return inp;
        }

        void Apply(double dt)
        {
            transform.SetPositionAndRotation(MapRuntime.ToUnity(Motor.X, Motor.Y, Motor.Z), Quaternion.Euler(0, (float)(-Motor.Yaw * Mathf.Rad2Deg), 0));
            if (cam == null) return;
            var ct = cam.transform;
            if (dt <= 0) { Motor.UpdateCamera(0, map.World, cam.aspect, weaponZoom); }
            var eye = MapRuntime.ToUnity(Motor.CamX, Motor.CamY, Motor.CamZ);
            var look = Quaternion.Euler((float)(-Motor.Pitch * Mathf.Rad2Deg), (float)(-Motor.Yaw * Mathf.Rad2Deg), 0);
            // the old __tpCam: the camera over the right shoulder (3 m back, .8 m right, .1 m up; crouching / prone 2.6 m
            // and .06 m), a wall at the right shoulder → the left one, pulled in front of walls, never under the ground.
            // Q34: aiming stays in the third person — the camera comes in over the shoulder (1.35 m back, .55 m right;
            // low 1.2 m) and the FOV narrows with the weapon's zoom; the body and the rifle stay in view
            float k = thirdPerson ? 1 : 0;
            float ads = thirdPerson ? Mathf.Clamp01(((float)Motor.AdsT - .05f) / .6f) : 0; ads = ads * ads * (3 - 2 * ads);
            TpsK = k; TpsAds = ads;
            ShowTps(thirdPerson && (k > .35f || Motor.Dead));
            if (thirdPerson && Motor.Dead)
            {
                // dead: behind the falling body, rising
                deadT += (float)dt; float u = Mathf.Min(1, deadT / 2);
                var feet = MapRuntime.ToUnity(Motor.X, Motor.Y, Motor.Z);
                var fwd = look * Vector3.forward; fwd.y = 0; fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward;
                var at = feet - fwd * 3.2f + Vector3.up * (2.2f + u * 1.5f);
                ct.position = Vector3.Lerp(ct.position, at, .05f);
                ct.rotation = Quaternion.LookRotation(feet + Vector3.up * .6f - ct.position);
                cam.fieldOfView = (float)Motor.Fov;
                return;
            }
            deadT = 0;
            if (thirdPerson && k > .001f)
            {
                var w = map.World;
                bool low = Motor.CrouchT > .5 || Motor.ProneT > .5;
                float dist = Mathf.Lerp(low ? 2.6f : 3f, low ? 1.2f : 1.35f, ads), sideO = Mathf.Lerp(.8f, .55f, ads), upO = Mathf.Lerp(low ? .06f : .1f, .05f, ads);
                var head = MapRuntime.ToUnity(Motor.HeadX, Motor.HeadY, Motor.HeadZ);
                var p = head + Vector3.up * upO;
                var right = look * Vector3.right; right.y = 0; right = right.sqrMagnitude > 1e-4f ? right.normalized * shoulder : Vector3.right;
                MapRuntime.ToOld(p, out double px, out double py, out double pz);
                float Free(Vector3 dv) => w.Bullet(px, py, pz, dv.x, 0, -dv.z, sideO + .25f, out var hh) ? Mathf.Max(0, (float)hh.T - .25f) : sideO;
                float rr = Free(right), wantSide = rr;
                if (rr < sideO * .55f) { float ll = Free(-right); if (ll > rr) wantSide = -ll; }
                side = float.IsNaN(side) ? wantSide : Mathf.Lerp(side, wantSide, Mathf.Min(1, (float)dt * 6));
                float sd = wantSide >= 0 ? Mathf.Min(side, rr) : Mathf.Max(side, wantSide);
                p += right * sd;
                var back = look * Vector3.back;
                MapRuntime.ToOld(p, out px, out py, out pz);
                float d = w.Bullet(px, py, pz, back.x, back.y, -back.z, dist + .3f, out var bh) ? Mathf.Max(.15f, (float)bh.T - .3f) : dist;
                p += back * d;
                MapRuntime.ToOld(p, out px, out _, out pz);
                float gy = (float)w.Ground(px, pz) + .25f; if (p.y < gy) p.y = gy;
                ct.SetPositionAndRotation(p, look);
                cam.fieldOfView = (float)Motor.Fov;
                return;
            }
            ct.SetPositionAndRotation(eye, look * Quaternion.Euler(0, 0, (float)(Motor.CamRoll * Mathf.Rad2Deg)));
            cam.fieldOfView = (float)Motor.Fov;
        }
    }
}
