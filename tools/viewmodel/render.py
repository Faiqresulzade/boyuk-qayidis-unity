import numpy as np, sys
from PIL import Image
from ak import P, B
import vm_hands as hands

def R(axis, a):
    axis = np.asarray(axis, float); x, y, z = axis; c, s = np.cos(a), np.sin(a); C = 1 - c
    return np.array([[c + x*x*C, x*y*C - z*s, x*z*C + y*s], [y*x*C + z*s, c + y*y*C, y*z*C - x*s], [z*x*C - y*s, z*y*C + x*s, c + z*z*C]])
def euler3(r): return R([1,0,0], r[0]) @ R([0,1,0], r[1]) @ R([0,0,1], r[2])

HipPos = np.array([.135, -.155, -.55]); HipRot = np.array([.05, .08, -.1]); Ahead = .485
bmin, bmax = B(['Barrel']); muzzle = np.array([(bmin[0]+bmax[0])/2, (bmin[1]+bmax[1])/2, bmax[2]])
smin, smax = B(['SightBlock_']); sight = np.array([(smin[0]+smax[0])/2, smax[1], (smin[2]+smax[2])/2])

def pose(ads=0., extra=np.zeros(3)):
    q = euler3(HipRot * (1 - ads) + extra)
    m = HipPos + q @ np.array([0, 0, -Ahead]); f = q @ np.array([0, 0, -1.]); u = q @ np.array([0, 1., 0])
    mp = np.array([m[0], m[1], -m[2]]); f = np.array([f[0], f[1], -f[2]]); u = np.array([u[0], u[1], -u[2]])
    z = f / np.linalg.norm(f); x = np.cross(u, z); x /= np.linalg.norm(x); y = np.cross(z, x)
    # Unity LookRotation(f,u): columns x, y, z with x = up × forward (left-handed ⇒ cross(u,z) numerically)
    Rg = np.c_[x, y, z]
    hip = mp - Rg @ muzzle
    adsRoot = np.array([0, 0, .35]) - sight
    if ads > 0:
        Rg = np.eye(3) * ads + Rg * (1 - ads) if ads >= 1 else Rg  # crude
        return np.eye(3) if ads >= 1 else Rg, hip * (1 - ads) + adsRoot * ads
    return Rg, hip

def render(tris_world, colors, W=1280, H=720, fov=56, path='out.jpg', bg=None):
    img = np.zeros((H, W, 3)) + (np.array([40, 52, 70]) / 255 if bg is None else 0)
    zb = np.full((H, W), np.inf)
    f = 1 / np.tan(np.radians(fov) / 2)
    L = np.array([-.4, .8, -.45]); L /= np.linalg.norm(L)
    for (a, b, c), col in zip(tris_world, colors):
        n = np.cross(b - a, c - a); ln = np.linalg.norm(n)
        if ln < 1e-12: continue
        n /= ln
        zs = np.array([a[2], b[2], c[2]])
        if zs.min() < .01: continue
        # Unity left-handed: front face when cross(b-a,c-a) points toward the camera (dot with the view ray < 0)
        two = isinstance(col[0], tuple)
        if not two and np.dot(n, a) > 0: continue
        if two and np.dot(n, a) > 0: n = -n
        sh = .35 + .75 * max(0, np.dot(n, L))
        cc = np.array(col if not two else col[0]) * sh
        P2 = np.array([[W/2 + p[0]/p[2]*f*H/2, H/2 - p[1]/p[2]*f*H/2] for p in (a, b, c)])
        x0, y0 = np.floor(P2.min(0)).astype(int); x1, y1 = np.ceil(P2.max(0)).astype(int)
        x0 = max(x0, 0); y0 = max(y0, 0); x1 = min(x1, W - 1); y1 = min(y1, H - 1)
        if x1 < x0 or y1 < y0: continue
        xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + .5, np.arange(y0, y1 + 1) + .5)
        (ax, ay), (bx, by), (cx, cy) = P2
        d = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(d) < 1e-9: continue
        w0 = ((by - cy) * (xs - cx) + (cx - bx) * (ys - cy)) / d; w1 = ((cy - ay) * (xs - cx) + (ax - cx) * (ys - cy)) / d; w2 = 1 - w0 - w1
        m = (w0 >= 0) & (w1 >= 0) & (w2 >= 0)
        if not m.any(): continue
        z = 1 / (w0 / zs[0] + w1 / zs[1] + w2 / zs[2])
        sub = zb[y0:y1+1, x0:x1+1]; im = img[y0:y1+1, x0:x1+1]
        m &= z < sub
        sub[m] = z[m]; im[m] = cc
    Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)).save(path, quality=88)

def scene(ads=0., extra=np.zeros(3), path='out.jpg', crop=None):
    Rg, t = pose(ads, extra)
    T = lambda v: v @ Rg.T + t
    tris = []; cols = []
    for k, l in P.items():
        for v, ix in l:
            vv = T(v)
            for a, b, c in ix: tris.append((vv[a], vv[b], vv[c])); cols.append(((.16, .16, .17),))
    m = hands.build()
    V = T(np.array(m.v))
    camo = np.asarray(Image.open('Ch49_1002_Diffuse.jpg').convert('RGB')) / 255.
    for s, col in ((0, (.32, .31, .27)), (1, None)):
        for a, b, c in m.t[s]:
            tris.append((V[a], V[b], V[c]))
            if col: cols.append(col)
            else:
                u, v = np.mean([m.uv[a], m.uv[b], m.uv[c]], axis=0)
                cols.append(tuple(camo[int((1 - v) * 511) % 512, int(u * 511) % 512] * 1.3))
    render(tris, cols, path=path)

if __name__ == '__main__':
    scene(0, path=sys.argv[1] if len(sys.argv) > 1 else 'hip.jpg')

def zoom(path, ads=0., extra=np.zeros(3)):
    import render as r
    r_W = 2560
    Rg, t = pose(ads, extra)
    scene(ads, extra, path='_big.jpg') if False else None
