#!/usr/bin/env python3
"""Top view of an exported map (T1.2 acceptance): hillshaded height grid + geo.glb triangles (read back from the
glb, so this also validates it) + collision boxes, houses, stage points, spawns and the player start.
    python3 topview.py            -> every map with world.json
    python3 topview.py shusha     -> one map
Output: data/export/maps/<id>/top.png   (1 px = 0.5 m, north = -z up, as in the old minimap)"""
import json, struct, sys, os, math
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../data/export/maps')
PX = 2.0  # pixels per metre


def read_glb(path):
    b = open(path, 'rb').read()
    jl = struct.unpack_from('<I', b, 12)[0]
    G = json.loads(b[20:20 + jl])
    binoff = 20 + jl + 8
    def acc(i):
        a = G['accessors'][i]; v = G['bufferViews'][a['bufferView']]
        n = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
        dt = {5126: np.float32, 5125: np.uint32}[a['componentType']]
        o = binoff + v.get('byteOffset', 0) + a.get('byteOffset', 0)
        return np.frombuffer(b, dtype=dt, count=a['count'] * n, offset=o).reshape(-1, n) if n > 1 else \
            np.frombuffer(b, dtype=dt, count=a['count'], offset=o)
    out = []
    def walk(ni, M):
        n = G['nodes'][ni]
        L = np.array(n['matrix'], dtype=np.float64).reshape(4, 4).T if 'matrix' in n else np.eye(4)
        W = M @ L
        if 'mesh' in n:
            for pr in G['meshes'][n['mesh']]['primitives']:
                P = acc(pr['attributes']['POSITION']).astype(np.float64)
                P = (np.c_[P, np.ones(len(P))] @ W.T)[:, :3]
                I = acc(pr['indices']).reshape(-1, 3) if 'indices' in pr else np.arange(len(P)).reshape(-1, 3)
                col = G['materials'][pr['material']]['pbrMetallicRoughness']['baseColorFactor']
                C = acc(pr['attributes']['COLOR_0'])[:, :3] if 'COLOR_0' in pr['attributes'] else None
                out.append((P, I, col, C, G['meshes'][n['mesh']]['name']))
        for c in n.get('children', []): walk(c, W)
    for r in G['scenes'][0]['nodes']: walk(r, np.eye(4))
    return out


def lin2srgb(c):
    c = np.clip(c, 0, 1); return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(c, 1 / 2.4) - 0.055)


def render(mid):
    d = os.path.join(ROOT, mid)
    W = json.load(open(os.path.join(d, 'world.json')))
    h = W['height']
    H = np.fromfile(os.path.join(d, 'height.f32'), dtype='<f4').reshape(h['d'], h['w'])
    x0, z0 = h['x0'], h['z0']; w, dd = h['w'], h['d']
    gy, gx = np.gradient(H)
    shade = np.clip(0.75 + (gx * -0.5 + gy * -0.5) * 0.35, 0.3, 1.2)
    hn = (H - H.min()) / max(1e-6, H.max() - H.min())
    base = np.stack([0.35 + 0.35 * hn, 0.42 + 0.25 * hn, 0.30 + 0.2 * hn], -1) * shade[..., None]
    img = Image.fromarray((np.clip(base, 0, 1) * 255).astype(np.uint8)).resize((int(w * PX), int(dd * PX)), Image.BILINEAR).convert('RGBA')
    if os.path.exists(os.path.join(d, 'water.u8')):
        wm = np.fromfile(os.path.join(d, 'water.u8'), dtype=np.uint8).reshape(dd, w)
        ov = np.zeros((dd, w, 4), np.uint8); ov[wm > 0] = (40, 90, 160, 170)
        img.alpha_composite(Image.fromarray(ov).resize(img.size))
    dr = ImageDraw.Draw(img, 'RGBA')
    T = lambda x, z: ((x - x0) * PX, (z - z0) * PX)
    glb = os.path.join(d, 'geo.glb')
    if os.path.exists(glb):
        meshes = read_glb(glb)
        # terrain first (vertex colours), then everything else sorted by height so roofs end on top
        tris = []
        for P, I, col, C, name in meshes:
            terr = 'terrain' in name or (C is not None and len(P) > 3000 and name == '')
            for t in I[::1 if len(I) < 400000 else 2]:
                p = P[t]
                if terr:
                    if C is None: continue
                    c = lin2srgb(C[t].mean(0)); a = 255
                else:
                    c = lin2srgb(np.array(col[:3]) * (C[t].mean(0) if C is not None else 1)); a = 235
                tris.append((p[:, 1].mean(), [T(q[0], q[2]) for q in p], (*(c * 255).astype(int).tolist(), a)))
        tris.sort(key=lambda t: t[0])
        for _, pts, c in tris: dr.polygon(pts, fill=c)
    for bx in W['boxes']:
        a, b = T(bx['min'][0], bx['min'][2]), T(bx['max'][0], bx['max'][2])
        if b[0] - a[0] < 1 or b[1] - a[1] < 1: continue
        dr.rectangle([a, b], outline=(255, 255, 255, 60) if bx['house'] is None else (255, 210, 120, 140))
    for hs in W['houses']:
        a, b = T(hs['x0'], hs['z0']), T(hs['x1'], hs['z1'])
        dr.rectangle([a, b], outline=(255, 150, 40, 255), width=2)
    for c in W['cover'][::3]:
        p = T(c['x'], c['z']); dr.point(p, fill=(80, 255, 255, 200))
    # missions: stage points (numbers), spawns (red), start (green)
    for f in sorted(os.listdir(d)):
        if not f.startswith('mission_'): continue
        M = json.load(open(os.path.join(d, f)))
        for u in M.get('units') or []:
            for e in u.get('list') or []:
                if isinstance(e, dict) and isinstance(e.get('x'), (int, float)):
                    p = T(e['x'], e['z']); dr.ellipse([p[0] - 2, p[1] - 2, p[0] + 2, p[1] + 2], fill=(230, 30, 30, 230))
        for i, sp in enumerate(M.get('stagePoints') or []):
            if sp and isinstance(sp.get('x'), (int, float)):
                p = T(sp['x'], sp['z']); dr.ellipse([p[0] - 6, p[1] - 6, p[0] + 6, p[1] + 6], outline=(255, 255, 0, 255), width=2)
                dr.text((p[0] + 7, p[1] - 6), f"{M['mid'] if M.get('mid') else ''}{i + 1}", fill=(255, 255, 0, 255))
        s = M.get('start') or {}
        if isinstance(s.get('x'), (int, float)):
            p = T(s['x'], s['z']); dr.rectangle([p[0] - 4, p[1] - 4, p[0] + 4, p[1] + 4], fill=(40, 255, 80, 255))
    img.convert('RGB').save(os.path.join(d, 'top.png'), optimize=True)
    return img.size


if __name__ == '__main__':
    ids = sys.argv[1:] or sorted(x for x in os.listdir(ROOT) if os.path.exists(os.path.join(ROOT, x, 'world.json')))
    for i in ids:
        try: print(i, render(i))
        except Exception as e: print(i, 'ERR', e)
