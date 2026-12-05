"""Procedural first-person hands + sleeves for the AK-74M, in the gun's local space (Unity axes: x right, y up,
z toward the muzzle; the pistol grip's centre at the origin). Writes a JSON mesh the Unity editor turns into an asset.
Submesh 0 = glove, 1 = sleeve (camo atlas UVs)."""
import numpy as np, json, sys

def nrm(v): v = np.asarray(v, float); return v / np.linalg.norm(v)

class M:
    def __init__(s): s.v=[]; s.n=[]; s.uv=[]; s.t=[[],[]]
    def add(s, v, n, uv, tris, sub):
        o = len(s.v); s.v += list(v); s.n += list(n); s.uv += list(uv); s.t[sub] += [[a+o, b+o, c+o] for a, b, c in tris]

def frames(P):
    T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None]
    ref = np.array([0, 1, 0.]) if abs(T[0][1]) < .9 else np.array([1, 0, 0.])
    N = [nrm(np.cross(np.cross(T[0], ref), T[0]))]
    for i in range(1, len(P)):
        n = N[-1] - T[i] * np.dot(N[-1], T[i]); N.append(nrm(n))
    N = np.array(N); Bn = np.cross(T, N); return T, N, Bn

def tube(m, P, R, sub, seg=12, caps=(True, True), uvbox=None, flat=None, roll=0.0):
    """A swept circle (ellipse when flat=(sx,sy)) along P with radii R; hemispherical caps."""
    P = np.asarray(P, float); R = np.asarray(R, float)
    if len(R) != len(P): R = np.interp(np.linspace(0, 1, len(P)), np.linspace(0, 1, len(R)), R)
    T, N, Bn = frames(P)
    sx, sy = flat or (1, 1)
    rings = []
    def ring(c, t, n, b, r, k):
        out = []
        for j in range(seg + 1):
            a = 2 * np.pi * j / seg + roll
            d = n * np.cos(a) * sx + b * np.sin(a) * sy
            nn = nrm(n * np.cos(a) / sx + b * np.sin(a) / sy)
            out.append((c + d * r, nn, j / seg))
        return out
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
    allp = []
    if caps[0]:
        for k in range(3, 0, -1):
            ph = k / 3 * np.pi / 2
            c = P[0] - T[0] * R[0] * np.sin(ph); rr = R[0] * np.cos(ph) + 1e-5
            rg = ring(c, T[0], N[0], Bn[0], rr, 0)
            rg = [(p, nrm(nn * np.cos(ph) - T[0] * np.sin(ph)), u) for p, nn, u in rg]
            allp.append((rg, -R[0] * np.sin(ph)))
    for i in range(len(P)): allp.append((ring(P[i], T[i], N[i], Bn[i], R[i], i), L[i]))
    if caps[1]:
        for k in range(1, 4):
            ph = k / 3 * np.pi / 2
            c = P[-1] + T[-1] * R[-1] * np.sin(ph); rr = R[-1] * np.cos(ph) + 1e-5
            rg = ring(c, T[-1], N[-1], Bn[-1], rr, 0)
            rg = [(p, nrm(nn * np.cos(ph) + T[-1] * np.sin(ph)), u) for p, nn, u in rg]
            allp.append((rg, L[-1] + R[-1] * np.sin(ph)))
    V = []; Nn = []; UV = []; tris = []
    tot = max(1e-6, allp[-1][1] - allp[0][1])
    for i, (rg, l) in enumerate(allp):
        for p, nn, u in rg:
            V.append(p); Nn.append(nn)
            if uvbox:
                u0, v0, u1, v1 = uvbox; UV.append((u0 + (u1 - u0) * u, v0 + (v1 - v0) * (l - allp[0][1]) / tot))
            else: UV.append((u, l))
    w = seg + 1
    for i in range(len(allp) - 1):
        for j in range(seg):
            a = i * w + j; b = a + 1; c = a + w; d = c + 1
            tris += [[a, c, b], [b, c, d]]
    m.add(V, Nn, UV, tris, sub)

def blob(m, C, A, sub, exp=.5, nu=14, nv=10):
    """A superellipsoid: centre C, semi-axis vectors A[0..2] (columns), squareness exp (1 = ellipsoid)."""
    C = np.asarray(C, float); A = [np.asarray(a, float) for a in A]
    def f(w, e): return np.sign(w) * np.abs(w) ** e
    V = []; Nn = []; UV = []; tris = []
    Minv = np.linalg.inv(np.array(A).T)
    for i in range(nv + 1):
        th = -np.pi / 2 + np.pi * i / nv
        for j in range(nu + 1):
            ph = 2 * np.pi * j / nu
            x = f(np.cos(th), exp) * f(np.cos(ph), exp); y = f(np.cos(th), exp) * f(np.sin(ph), exp); z = f(np.sin(th), exp)
            p = C + A[0] * x + A[1] * y + A[2] * z
            # normal of the implicit |x|^(2/e)+... : gradient, mapped through the inverse-transpose
            e2 = 2 / exp
            g = np.array([np.sign(x) * abs(x) ** (e2 - 1), np.sign(y) * abs(y) ** (e2 - 1), np.sign(z) * abs(z) ** (e2 - 1)])
            nn = Minv.T @ g
            if np.linalg.norm(nn) < 1e-9: nn = A[2] * np.sign(z or 1)
            V.append(p); Nn.append(nrm(nn)); UV.append((j / nu, i / nv))
    w = nu + 1
    for i in range(nv):
        for j in range(nu):
            a = i * w + j; b = a + 1; c = a + w; d = c + 1
            tris += [[a, b, c], [b, d, c]]
    m.add(V, Nn, UV, tris, sub)

def fix_winding(m):
    """Every triangle facing along its vertices' normals (the shader culls back faces)."""
    V = np.array(m.v); N = np.array(m.n)
    for s in (0, 1):
        for t in m.t[s]:
            a, b, c = t; fn = np.cross(V[b] - V[a], V[c] - V[a])
            if np.dot(fn, N[a] + N[b] + N[c]) < 0: t[1], t[2] = t[2], t[1]

GLOVE, SLEEVE = 0, 1
CAMO = (0.47, 0.32, 0.74, 0.55)   # a clean camo patch of the soldier's second atlas (u0, v0, u1, v1)

def arc_pts(center, e1, e2, hw, hh, th0, th1, z0, z1, axis, off, n=7, ex=4):
    """Points round a rounded-rectangle section (half sizes hw on e1, hh on e2) from angle th0 to th1, offset outward."""
    out = []
    for k in range(n):
        u = k / (n - 1); th = np.radians(th0 + (th1 - th0) * u)
        c, s = np.cos(th), np.sin(th)
        x = np.sign(c) * abs(c) ** (2 / ex) * (hw + off); y = np.sign(s) * abs(s) ** (2 / ex) * (hh + off)
        out.append(center + e1 * x + e2 * y + axis * (z0 + (z1 - z0) * u))
    return np.array(out)

def finger(m, pts, r0, r1):
    P = np.asarray(pts)
    tube(m, P, np.linspace(r0, r1, len(P)), GLOVE, seg=10)

def left_hand(m):
    # the handguard (Forend): x ±.021, y .053–.103, z .221–.394. The support hand cups it from below: the palm under it,
    # the wrist down to the left, the fingers' roots at its lower right rising up its right side, the thumb along its left
    C = np.array([0, .077, 0]); e1 = np.array([1., 0, 0]); e2 = np.array([0, 1., 0]); ax = np.array([0, 0, 1.])
    hw, hh = .021, .025
    zs = [.338, .318, .298, .279]; rf = [.0088, .0092, .0088, .0078]
    wraps = [(-64, 38), (-66, 44), (-68, 38), (-70, 26)]
    roots = []
    for z, r, (a0, a1) in zip(zs, rf, wraps):
        P = arc_pts(C, e1, e2, hw, hh, a0, a1, z, z + .003, ax, r * .95, n=8)
        roots.append(P[0]); finger(m, P, r, r * .82)
    Kn = np.mean(roots, axis=0)
    Wr = C + np.array([-.045, -.062, .262])
    long = (Kn - Wr) / 2; wide = ax * .041
    thick = nrm(np.cross(long, wide)); thick = thick if thick[1] < 0 else -thick
    blob(m, (Kn + Wr) / 2 + thick * .004, [long * 1.08, wide, thick * .0145], GLOVE, exp=.55)
    # the thumb from the heel of the hand up the left side, pointing forward
    thumb = [C + np.array([-.036, -.036, .284]), C + np.array([-.036, -.014, .303]), C + np.array([-.032, .003, .322]),
             C + np.array([-.030, .010, .338])]
    tube(m, np.array(thumb), [.0135, .0115, .0102, .009], GLOVE, seg=10)
    # the ball of the thumb filling the heel of the hand
    tb = C + np.array([-.036, -.045, .278]); ta = nrm(np.array(thumb[1]) - tb)
    blob(m, tb, [ta * .026, ax * .022 - ta * ta[2] * .022, nrm(np.cross(ta, ax)) * .015], GLOVE, exp=.8)
    # wrist, cuff, sleeve to the elbow (off screen, lower left)
    d = nrm([-.68, -.66, -.33]); E = Wr + d * .34
    tube(m, [Wr - d * .03, Wr + d * .02, Wr + d * .05], [.024, .025, .027], GLOVE, seg=14, caps=(False, False))
    tube(m, [Wr + d * .04, Wr + d * .07, Wr + d * .2, E], [.037, .040, .044, .049], SLEEVE, seg=16, caps=(True, False), uvbox=CAMO)

def right_hand(m):
    # the pistol grip: centre at the origin, its long axis (bottom → top) (0, .96, .28); half thickness ~.021, half width ~.014
    up = nrm([0, .96, .28]); fw = nrm(np.cross(np.array([1., 0, 0]), up)); fw = fw if fw[2] > 0 else -fw
    ex = np.array([1., 0, 0])
    hw, hh = .0135, .02
    # three fingers round the front, tips on the left side
    for s, r, a1 in [(.004, .0093, 200), (-.016, .009, 205), (-.035, .008, 200)]:
        P = arc_pts(np.zeros(3) + up * s, ex, fw, hw, hh, 5, a1, 0, 0, up, r * .9, n=9)
        finger(m, P, r, r * .82)
    # the trigger finger: from the grip's top front onto the trigger (trigger: x ±.005, y .027–.064, z .047–.069)
    I0 = up * .028 + ex * (hw + .008) + fw * .006
    tube(m, [I0, I0 + np.array([.0, .006, .022]), np.array([.009, .05, .056]), np.array([.004, .044, .068])], [.0092, .0088, .0082, .0076], GLOVE, seg=10)
    # the palm on the right / back of the grip
    K = up * .0 + ex * (hw + .013) - fw * .002
    back = -fw
    blob(m, K + back * .016 + ex * .002 + up * -.004, [up * .05, back * .035, ex * .015], GLOVE, exp=.55)
    # the thumb over the top of the grip onto the left of the receiver
    tube(m, [np.array([.03, .035, -.045]), np.array([.018, .062, -.05]), np.array([-.006, .072, -.032]), np.array([-.021, .068, -.008]), np.array([-.024, .064, .012])],
         [.012, .011, .01, .0092, .0085], GLOVE, seg=10)
    # wrist and sleeve: back, right and down
    W = K + back * .05 + up * -.01 + ex * .01
    E = W + nrm([.35, -.55, -.76]) * .34
    tube(m, [K + back * .03, W, W + (E - W) * .08], [.025, .026, .028], GLOVE, seg=14, caps=(False, False))
    tube(m, [W + (E - W) * .06, W + (E - W) * .12, W + (E - W) * .55, E], [.04, .042, .046, .052], SLEEVE, seg=16,
         caps=(True, False), uvbox=CAMO)

def build(part=None):
    m = M()
    if part in (None, 'left'): left_hand(m)
    if part in (None, 'right'): right_hand(m)
    fix_winding(m); return m

def dump(m):
    return {"v": np.round(np.array(m.v), 5).ravel().tolist(), "n": np.round(np.array(m.n), 4).ravel().tolist(),
            "uv": np.round(np.array(m.uv), 4).ravel().tolist(), "glove": np.array(m.t[0]).ravel().tolist(), "sleeve": np.array(m.t[1]).ravel().tolist()}

if __name__ == '__main__':
    out = {"left": dump(build('left')), "right": dump(build('right'))}
    json.dump(out, open(sys.argv[1] if len(sys.argv) > 1 else 'hands.json', 'w'), separators=(',', ':'))
    print(sum(len(v['v']) // 3 for v in out.values()), 'verts')
