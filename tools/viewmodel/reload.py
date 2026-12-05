import numpy as np, sys
from PIL import Image
import render as r, vm_hands as hands
from ak import P, B

def sstep(a, c, h):
    d = np.clip((a - c) / (h - c), 0, 1); return d * d * (3 - 2 * d)
S = np.diag([1, 1, -1.])
def Rx(t): return r.R([1, 0, 0], t)

# the magazine in gun space: its pivot at the top of the mag well
mmin, mmax = B(['Magazine_'])
PIV = np.array([0, .05, .14])
C_FORE = np.array([0, .077, .30])

def mag_pose(a, empty):
    """old reloadPose (rifle): the magazine's offset (dpos in gun space, tilt about x) at reload progress a"""
    o = lambda c, h: sstep(a, c, h)
    dp = np.zeros(3); rx = 0.; vis = True
    if a <= 0: return dp, rx, vis
    if a < .4:
        _ = o(.18, .28); T = o(.28, .4)
        rx = _ * .3 + T * T * .6; dp[1] -= _ * .014 + T * T * .42; dp[2] -= _ * .012 - T * .03; vis = T < .97
    else:
        _ = 1 - o(.4, .52); T = o(.52, .62)
        rx = _ * .55 + (1 - T) * .3 * (1 - _); dp[1] -= _ * .36 + (1 - T) * .014; dp[2] -= (1 - T) * .012 - _ * .04
    # old space (z toward the camera) → ours (z toward the muzzle): z and the x-turn flip
    return np.array([dp[0], dp[1], -dp[2]]), -rx, vis

def mag_matrix(dp, rx):
    """gun-space transform of the magazine: turn about the pivot, then move"""
    R = Rx(rx); t = PIV + dp - R @ PIV
    return R, t

# the left hand on the magazine (relative to the magazine's own frame): hand cup centre on the mag's lower front
HM_R = Rx(np.radians(-55)); HM_C = np.array([-.004, -.035, .205])
def hand_on_mag(R, t):
    Rh = R @ HM_R; c = R @ HM_C + t
    return Rh, c - Rh @ C_FORE
# the hand on the charging handle (gun space): turned over the top toward the right side
CH_R = r.R([0, 0, 1], np.radians(-35)) @ r.R([0, 1, 0], np.radians(10)); CH_C = np.array([.03, .10, .215])
CHARGE = (CH_R, CH_C - CH_R @ C_FORE)
FORE = (np.eye(3), np.zeros(3))

def qlerp(A, Bm, u):
    from scipy.spatial.transform import Rotation as Ro, Slerp
    rots = Ro.from_matrix([A[0], Bm[0]]); s = Slerp([0, 1], rots)(u).as_matrix()
    return s, A[1] * (1 - u) + Bm[1] * u

def state(a, empty=False):
    o = lambda c, h: sstep(a, c, h)
    l = lambda c, h, d, u: o(c, h) * (1 - o(d, u))
    rr = a > 0
    f = l(0, .12, .86 if empty else .8, .98 if empty else .95) if rr else 0
    p = l(.62, .7, .84, .92) if rr and empty else 0
    off = dict(rz=-f * .6 * (1 - p) + p * .45, rx=f * .16 + p * .06, ry=f * .06, y=f * .07 + p * .01, x=-f * .07, z=f * .02)
    dp, mrx, vis = mag_pose(a, empty)
    MR, Mt = mag_matrix(dp, mrx)
    mag = lambda: hand_on_mag(MR, Mt)
    m, g, y, att = FORE, FORE, 0, False
    if rr:
        if a < .16: m, g, y = FORE, 'mag', o(.04, .16)
        elif a < .28: att = True
        elif a < .4:
            # from the magazine just unlatched to the magazine well below the view
            R1, t1 = mag_matrix(np.array([0, -.014, .012]), -.3); R2, t2 = mag_matrix(np.array([0, -.36, -.04]), -.55)
            m, g, y = hand_on_mag(R1, t1), hand_on_mag(R2, t2), o(.28, .4)
        elif a < .62: att = True
        elif empty:
            if a < .7: m, g, y = 'mag', CHARGE, o(.62, .7)
            elif a < .8: m = g = CHARGE; y = 0
            else: m, g, y = CHARGE, FORE, o(.8, .9)
        else: m, g, y = 'mag', FORE, o(.62, .76)
    if att: hand = mag()
    else:
        A = mag() if m == 'mag' else m; Bm = mag() if g == 'mag' else g
        hand = qlerp(A, Bm, y)
    return off, (MR, Mt, vis), hand

def scene(a, empty, path):
    off, (MR, Mt, vis), (HR, Ht) = state(a, empty)
    Rg, t = r.pose(0)
    q = r.euler3(np.array([off['rx'], off['ry'], off['rz']]))
    Rg = S @ q @ S @ Rg; t = t + np.array([off['x'], off['y'], -off['z']])
    # keep the muzzle where it was: the rig turns the gun root about itself
    T = lambda v: v @ Rg.T + t
    tris = []; cols = []
    for k, l in P.items():
        for v, ix in l:
            if k.startswith('Magazine'):
                if not vis: continue
                v = v @ MR.T + Mt
            vv = T(v)
            for a_, b_, c_ in ix: tris.append((vv[a_], vv[b_], vv[c_])); cols.append(((.16, .16, .17),))
    for part, (PR, Pt) in (('left', (HR, Ht)), ('right', (np.eye(3), np.zeros(3)))):
        m = hands.build(part); V = T(np.array(m.v) @ PR.T + Pt)
        for s, col in ((0, (.45, .43, .37)), (1, (.45, .5, .3))):
            for a_, b_, c_ in m.t[s]: tris.append((V[a_], V[b_], V[c_])); cols.append(col)
    r.render(tris, cols, path=path)

if __name__ == '__main__':
    ims = []
    ph = [0, .1, .2, .33, .45, .6, .68, .75, .9]
    for i, a in enumerate(ph):
        scene(a, True, f'r{i}.jpg'); ims.append(Image.open(f'r{i}.jpg').crop((320, 180, 1280, 720)).resize((480, 270)))
    g = Image.new('RGB', (1440, 810))
    for i, im in enumerate(ims): g.paste(im, ((i % 3) * 480, (i // 3) * 270))
    g.save('reload.jpg')
