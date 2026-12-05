// T4.2 — the old rifle reload of the view model (N2.reloadPose in the old code), on the modelled hands: the gun rolls and
// lifts, the left hand goes from the handguard to the magazine, the magazine is rocked out and drops below the view, a new
// one comes up and is rocked in, the hand returns to the handguard — after an empty magazine by way of the charging handle.
// Gun space here = the weapon prefab's (Unity axes: x right, y up, z toward the muzzle; the pistol grip at the origin);
// the old one had z toward the camera, so z and the turns about x flip. Prototyped and checked frame by frame with
// tools/viewmodel (a software render of the same rifle and hands).
using UnityEngine;

namespace BQ.Gameplay
{
    public static class ViewmodelReload
    {
        /// <summary>The magazine turns about the top of its well.</summary>
        static readonly Vector3 Pivot = new Vector3(0, .05f, .14f);
        /// <summary>The left hand's home: the cup round the handguard (tools/viewmodel/vm_hands.py).</summary>
        static readonly Vector3 ForeC = new Vector3(0, .077f, .30f);
        /// <summary>The hand on the magazine (in the magazine's frame): its cup on the lower front, turned forward.</summary>
        static readonly Quaternion OnMagR = Quaternion.AngleAxis(-55, Vector3.right);
        static readonly Vector3 OnMagC = new Vector3(-.004f, -.035f, .205f);
        /// <summary>The hand on the charging handle (right side of the receiver), turned over the top.</summary>
        static readonly Quaternion ChargeR = Quaternion.AngleAxis(-35, Vector3.forward) * Quaternion.AngleAxis(10, Vector3.up);
        static readonly Vector3 ChargeC = new Vector3(.03f, .10f, .215f);

        public struct Pose { public Quaternion R; public Vector3 T; public Pose(Quaternion r, Vector3 t) { R = r; T = t; } }

        public struct State
        {
            /// <summary>Gun offsets in the old (three.js) camera space, added to the sway / bob / recoil ones.</summary>
            public Vector3 OffPos, OffRot;
            /// <summary>The magazine's turn about the pivot and move (gun space); hidden while out of the view.</summary>
            public Pose Mag; public bool MagVisible;
            /// <summary>The left hand's transform in gun space (identity = on the handguard).</summary>
            public Pose Hand;
        }

        static float S(float a, float c, float h) { float d = Mathf.Clamp01((a - c) / (h - c)); return d * d * (3 - 2 * d); }

        static Pose MagMatrix(Vector3 dp, float rx)
        {
            var R = Quaternion.AngleAxis(rx * Mathf.Rad2Deg, Vector3.right);
            return new Pose(R, Pivot + dp - R * Pivot);
        }

        static Pose HandOnMag(Pose m)
        {
            var Rh = m.R * OnMagR; var c = m.R * OnMagC + m.T;
            return new Pose(Rh, c - Rh * ForeC);
        }

        static Pose Lerp(Pose a, Pose b, float u) => new Pose(Quaternion.Slerp(a.R, b.R, u), Vector3.Lerp(a.T, b.T, u));

        /// <summary>The pose at reload progress a (0..1; 0 = not reloading), after an empty magazine or not.</summary>
        public static State At(float a, bool empty)
        {
            var st = new State { Mag = new Pose(Quaternion.identity, Vector3.zero), MagVisible = true, Hand = new Pose(Quaternion.identity, Vector3.zero) };
            if (a <= 0 || a >= 1) return st;
            float O(float c, float h) => S(a, c, h);
            float L(float c, float h, float d, float u) => O(c, h) * (1 - O(d, u));
            float f = L(0, .12f, empty ? .86f : .8f, empty ? .98f : .95f), p = empty ? L(.62f, .7f, .84f, .92f) : 0;
            st.OffRot = new Vector3(f * .16f + p * .06f, f * .06f, -f * .6f * (1 - p) + p * .45f);
            st.OffPos = new Vector3(-f * .07f, f * .07f + p * .01f, f * .02f);

            // the magazine (old space offsets → ours: z and the x-turn flip)
            float dy, dz, rx; bool vis = true;
            if (a < .4f)
            {
                float u = O(.18f, .28f), T = O(.28f, .4f);
                rx = u * .3f + T * T * .6f; dy = -(u * .014f + T * T * .42f); dz = -(u * .012f - T * .03f); vis = T < .97f;
            }
            else
            {
                float u = 1 - O(.4f, .52f), T = O(.52f, .62f);
                rx = u * .55f + (1 - T) * .3f * (1 - u); dy = -(u * .36f + (1 - T) * .014f); dz = -((1 - T) * .012f - u * .04f);
            }
            st.Mag = MagMatrix(new Vector3(0, dy, -dz), -rx); st.MagVisible = vis;

            // the left hand: between the handguard, the magazine and the charging handle
            var fore = new Pose(Quaternion.identity, Vector3.zero);
            var charge = new Pose(ChargeR, ChargeC - ChargeR * ForeC);
            var onMag = HandOnMag(st.Mag);
            if (a < .16f) st.Hand = Lerp(fore, onMag, O(.04f, .16f));
            else if (a < .28f) st.Hand = onMag;
            else if (a < .4f)
                st.Hand = Lerp(HandOnMag(MagMatrix(new Vector3(0, -.014f, .012f), -.3f)), HandOnMag(MagMatrix(new Vector3(0, -.36f, -.04f), -.55f)), O(.28f, .4f));
            else if (a < .62f) st.Hand = onMag;
            else if (empty)
            {
                if (a < .7f) st.Hand = Lerp(onMag, charge, O(.62f, .7f));
                else if (a < .8f) st.Hand = charge;
                else st.Hand = Lerp(charge, fore, O(.8f, .9f));
            }
            else st.Hand = Lerp(onMag, fore, O(.62f, .76f));
            return st;
        }
    }
}
