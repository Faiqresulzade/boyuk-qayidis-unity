// T4.1 / T4.2 — the player: the old movement (BQ.Core.Player.PlayerMotor, parity-tested) in the old collision world
// (MapRuntime.World), keyboard + mouse + gamepad as the old bindings (W A S D, Shift sprint, Space jump / stand up,
// C crouch toggle, Ctrl hold crouch, Z prone toggle, Q / E lean, X holster, right mouse aim); touch comes with T4.10.
// The camera follows the motor's eye (lean, bob, landing dip, roll, FOV). Old coordinates → Unity (x, y, −z), yaw → −yaw.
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
        /// <summary>Tests / bots: when set, the devices are ignored and this input is used each frame.</summary>
        public bool useSimulated; public MotorInput simulated; public Vector2 simulatedLook;
        public bool crouchToggle, proneToggle;
        public bool Spawned { get; private set; }

        void Start()
        {
            if (map == null) map = MapRuntime.Current ?? FindAnyObjectByType<MapRuntime>();
            if (cam == null) cam = GetComponentInChildren<Camera>();
            Spawn(transform.position, transform.eulerAngles.y);
            if (!Application.isMobilePlatform && !useSimulated) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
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
        }

        void Update()
        {
            if (!Spawned || map == null || map.World == null) return;
            var w = map.World;
            double dt = Mathf.Min(Time.deltaTime, 0.05f);
            var inp = useSimulated ? simulated : ReadDevices(out _);
            Vector2 look = useSimulated ? simulatedLook : lastLook;
            Motor.Look(look.x, look.y, sensitivity, sensitivityAds, weaponZoom, invertY);
            Motor.Update(dt, inp, w);
            Motor.UpdateCamera(dt, w, cam != null ? cam.aspect : 16f / 9f, weaponZoom);
            Apply(dt);
        }

        Vector2 lastLook;

        MotorInput ReadDevices(out bool any)
        {
            var kb = Keyboard.current; var ms = Mouse.current; var gp = Gamepad.current;
            var inp = new MotorInput { CanAim = true, CanFire = true };
            any = false; lastLook = Vector2.zero;
            if (kb != null)
            {
                inp.Forward = (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0);
                inp.Right = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                inp.Sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                inp.Jump = kb.spaceKey.isPressed;
                if (kb.cKey.wasPressedThisFrame) { if (proneToggle) { proneToggle = false; crouchToggle = true; } else crouchToggle = !crouchToggle; }
                if (kb.zKey.wasPressedThisFrame) { proneToggle = !proneToggle; if (proneToggle) crouchToggle = false; }
                if (kb.xKey.wasPressedThisFrame) Motor.Holstered = !Motor.Holstered;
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
                lastLook += gp.rightStick.ReadValue() * new Vector2(12f, -9f);
            }
            if (Motor.Sprinting) { crouchToggle = false; Motor.Lean = 0; }
            return inp;
        }

        void Apply(double dt)
        {
            transform.SetPositionAndRotation(MapRuntime.ToUnity(Motor.X, Motor.Y, Motor.Z), Quaternion.Euler(0, (float)(-Motor.Yaw * Mathf.Rad2Deg), 0));
            if (cam == null) return;
            var ct = cam.transform;
            if (dt <= 0) { Motor.UpdateCamera(0, map.World, cam.aspect, weaponZoom); }
            ct.SetPositionAndRotation(MapRuntime.ToUnity(Motor.CamX, Motor.CamY, Motor.CamZ),
                Quaternion.Euler((float)(-Motor.Pitch * Mathf.Rad2Deg), (float)(-Motor.Yaw * Mathf.Rad2Deg), (float)(Motor.CamRoll * Mathf.Rad2Deg)));
            cam.fieldOfView = (float)Motor.Fov;
        }
    }
}
