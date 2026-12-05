# Cuts the game's sounds out of the CC0 packs by tools/sounds/pick.txt:
#   name | path in packs (glob) | options
# options (space separated): as=a,b,c (slices named a_0, b_0 …), slice=N (N single shots found by their onsets; skip=K first ones left out), len=SECONDS,
# lp=HZ hp=HZ (filters), rate=X (pitch / speed), start=S (whole-file cut start), loop=1 (crossfaded loop), gain=DB.
# Output: <out>/<name>_<k>.ogg — mono, 44.1 kHz, peak −1 dB, a short fade at the end.
import os, sys, glob, subprocess, numpy as np
packs, pick, out = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(out, exist_ok=True)
SR = 44100

def load(path, af):
    cmd = ["ffmpeg", "-v", "error", "-i", path, "-ac", "1", "-ar", str(SR)]
    if af: cmd += ["-af", ",".join(af)]
    cmd += ["-f", "f32le", "-"]
    return np.frombuffer(subprocess.run(cmd, capture_output=True).stdout, dtype=np.float32).copy()

def save(x, path, gain_db=0):
    pk = float(np.max(np.abs(x))) or 1.0
    x = x / pk * (10 ** ((-1 + gain_db) / 20))
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "6", path], input=x.astype(np.float32).tobytes())

def onsets(x, n, skip):
    env = np.abs(x); thr = 0.35 * env.max(); gap = int(0.22 * SR); res = []; last = -10 ** 9
    for i in np.flatnonzero(env > thr):
        if i - last > gap: res.append(i)
        last = i
    return [max(0, i - int(0.004 * SR)) for i in res[skip:skip + n]]

made = 0
count = {}
for line in open(pick):
    line = line.strip()
    if not line or line.startswith("#"): continue
    name, rel, opt = [p.strip() for p in (line.split("|") + ["", ""])[:3]]
    o = dict(kv.split("=") for kv in opt.split() if "=" in kv)
    files = sorted(glob.glob(os.path.join(packs, rel), recursive=True))
    if not files: print("MISSING", name, rel); continue
    af = []
    if "hp" in o: af.append(f"highpass=f={o['hp']}")
    if "lp" in o: af.append(f"lowpass=f={o['lp']}")
    if "rate" in o: af.append(f"asetrate={int(SR * float(o['rate']))},aresample={SR}")
    ln = float(o.get("len", 1.0)); g = float(o.get("gain", 0)); k = count.get(name, 0); k0 = k
    if "slice" in o:
        x = load(files[0], af)
        for on in onsets(x, int(o["slice"]), int(o.get("skip", 0))):
            y = x[on:on + int(ln * SR)].copy(); f = int(len(y) * .3); y[-f:] *= np.linspace(1, 0, f) ** 2
            names = o.get("as", "").split(",") if "as" in o else None
            save(y, f"{out}/{names[k]}_0.ogg" if names and k < len(names) else f"{out}/{name}_{k}.ogg", g); k += 1
    else:
        for path in files[: int(o.get("n", 99))]:
            x = load(path, af); st = int(float(o.get("start", 0)) * SR); y = x[st: st + int(ln * SR)] if "len" in o else x[st:]
            if o.get("loop") == "1" and len(y) > SR * 2:
                c = SR; y = y.copy(); y[:c] = y[:c] * np.linspace(0, 1, c) + y[-c:] * np.linspace(1, 0, c); y = y[:-c]
            else:
                f = min(len(y) // 4, int(.03 * SR)); y = y.copy()
                if f > 0: y[-f:] *= np.linspace(1, 0, f)
            save(y, f"{out}/{name}_{k}.ogg", g); k += 1
    count[name] = k
    print(name, k - k0, "←", rel); made += k - k0
print("made", made)
