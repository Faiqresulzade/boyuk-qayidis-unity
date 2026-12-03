#!/usr/bin/env python3
"""Download the Poly Haven assets listed in tools/assets/polyhaven.json into the Unity project (stdlib only).

    python3 tools/assets/fetch_polyhaven.py [--res 2k] [--only textures|hdris|models] [--project .]

Layout (binaries git-ignored, .meta files committed):
    Assets/_Game/Art/PolyHaven/Textures/<id>/<id>_{diff,nor_gl,rough,ao}_<res>.jpg
    Assets/_Game/Art/PolyHaven/HDRI/<id>_<res>.hdr
    Assets/_Game/Art/PolyHaven/Models/<id>/<id>_<res>.gltf (+ .bin + textures/)
Writes Assets/_Game/Art/PolyHaven/polyhaven_manifest.json (what was fetched, md5, licence) — committed.
Already-present files with the right size are skipped, so CI can restore a cache and only fetch what is new.
"""
import argparse, hashlib, json, os, sys, time, urllib.request, urllib.error

API = 'https://api.polyhaven.com'
UA = {'User-Agent': 'boyuk-qayidis-unity asset fetch (github.com/Faiqresulzade/boyuk-qayidis-unity)'}
TEX_MAPS = {'Diffuse': 'diff', 'nor_gl': 'nor_gl', 'Rough': 'rough', 'AO': 'ao'}


def get(url, tries=4):
    for i in range(tries):
        try:
            with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=120) as r:
                return r.read()
        except (urllib.error.URLError, TimeoutError) as e:
            if i == tries - 1: raise
            time.sleep(2 + 3 * i)


def save(url, path, size=None, md5=None):
    if os.path.exists(path) and (size is None or os.path.getsize(path) == size):
        return False
    os.makedirs(os.path.dirname(path), exist_ok=True)
    data = get(url)
    if md5 and hashlib.md5(data).hexdigest() != md5:
        raise RuntimeError(f'md5 mismatch {url}')
    tmp = path + '.part'
    with open(tmp, 'wb') as f: f.write(data)
    os.replace(tmp, path)
    return True


def pick(node, res):
    """files[...][res] with a fallback to the nearest smaller/larger resolution."""
    order = [res, '2k', '1k', '4k']
    for r in order:
        if r in node: return r, node[r]
    raise KeyError(f'no resolution in {list(node)}')


def texture(aid, res, root, log):
    files = json.loads(get(f'{API}/files/{aid}'))
    out = {}
    for key, short in TEX_MAPS.items():
        if key not in files: continue
        r, n = pick(files[key], res)
        f = n['jpg']
        p = os.path.join(root, 'Textures', aid, f'{aid}_{short}_{r}.jpg')
        log['downloaded' if save(f['url'], p, f['size'], f.get('md5')) else 'cached'] += 1
        out[short] = os.path.relpath(p, root)
    return out


def hdri(aid, res, root, log):
    files = json.loads(get(f'{API}/files/{aid}'))
    r, n = pick(files['hdri'], res)
    f = n['hdr']
    p = os.path.join(root, 'HDRI', f'{aid}_{r}.hdr')
    log['downloaded' if save(f['url'], p, f['size'], f.get('md5')) else 'cached'] += 1
    return {'hdr': os.path.relpath(p, root)}


def model(aid, res, root, log):
    files = json.loads(get(f'{API}/files/{aid}'))
    r, n = pick(files['gltf'], res)
    g = n['gltf']
    d = os.path.join(root, 'Models', aid)
    p = os.path.join(d, f'{aid}_{r}.gltf')
    log['downloaded' if save(g['url'], p, g['size'], g.get('md5')) else 'cached'] += 1
    for rel, inc in (g.get('include') or {}).items():
        log['downloaded' if save(inc['url'], os.path.join(d, rel), inc.get('size'), inc.get('md5')) else 'cached'] += 1
    return {'gltf': os.path.relpath(p, root)}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--project', default=os.path.join(os.path.dirname(os.path.abspath(__file__)), '../..'))
    ap.add_argument('--res', default=None)
    ap.add_argument('--only', choices=['textures', 'hdris', 'models'])
    a = ap.parse_args()
    man = json.load(open(os.path.join(a.project, 'tools/assets/polyhaven.json')))
    res = a.res or man.get('res', '2k')
    root = os.path.join(a.project, 'Assets/_Game/Art/PolyHaven')
    log = {'downloaded': 0, 'cached': 0}
    out = {'licence': 'CC0 (Poly Haven)', 'res': res, 'textures': {}, 'hdris': {}, 'models': {}}
    failed = []
    for kind, fn in (('textures', texture), ('hdris', hdri), ('models', model)):
        if a.only and a.only != kind: continue
        for group, ids in man[kind].items():
            for aid in ids:
                try:
                    out[kind][aid] = {'group': group, **fn(aid, res, root, log)}
                    print(f'ok   {kind:8} {aid}', flush=True)
                except Exception as e:
                    failed.append(f'{kind}/{aid}: {e}')
                    print(f'FAIL {kind:8} {aid}: {e}', flush=True)
    # prune what the manifest no longer lists (a restored cache may hold removed assets)
    import shutil
    keep = {'Textures': set(out['textures']), 'Models': set(out['models'])}
    for sub, ids in keep.items():
        d = os.path.join(root, sub)
        for name in (os.listdir(d) if os.path.isdir(d) else []):
            if name not in ids and not name.endswith('.meta'):
                shutil.rmtree(os.path.join(d, name), ignore_errors=True); print('pruned', sub, name)
    hd = os.path.join(root, 'HDRI')
    for name in (os.listdir(hd) if os.path.isdir(hd) else []):
        if name.endswith('.hdr') and name.rsplit('_', 1)[0] not in out['hdris']:
            os.remove(os.path.join(hd, name)); print('pruned HDRI', name)
    os.makedirs(root, exist_ok=True)
    with open(os.path.join(root, 'polyhaven_manifest.json'), 'w') as f:
        json.dump(out, f, indent=1, sort_keys=True)
    print(f"downloaded {log['downloaded']}, cached {log['cached']}, failed {len(failed)}")
    for x in failed: print('  ', x)
    return 1 if failed else 0


if __name__ == '__main__':
    sys.exit(main())
