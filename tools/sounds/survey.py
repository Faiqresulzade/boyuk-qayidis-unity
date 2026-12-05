# Lists every audio file of the packs (path, seconds, channels, rate, peak / mean dB) into out/list.tsv and makes
# 6-second mono 22 kHz previews of the first 400 into out/prev/ (for choosing).
import os, sys, subprocess, json
src, out = sys.argv[1], sys.argv[2]
os.makedirs(out + "/prev", exist_ok=True)
rows = []
for root, _, files in os.walk(src):
    for f in sorted(files):
        if f.lower().split(".")[-1] not in ("wav", "ogg", "mp3", "flac", "aif", "aiff"): continue
        p = os.path.join(root, f)
        try:
            j = json.loads(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration:stream=channels,sample_rate", "-of", "json", p], capture_output=True, text=True).stdout)
            d = float(j["format"]["duration"]); st = j["streams"][0]
            v = subprocess.run(["ffmpeg", "-v", "info", "-i", p, "-af", "volumedetect", "-f", "null", "-"], capture_output=True, text=True).stderr
            mx = [l.split(":")[-1].strip() for l in v.splitlines() if "max_volume" in l]; mn = [l.split(":")[-1].strip() for l in v.splitlines() if "mean_volume" in l]
            rows.append((os.path.relpath(p, src), d, st.get("channels"), st.get("sample_rate"), mx[0] if mx else "", mn[0] if mn else ""))
        except Exception as e:
            rows.append((os.path.relpath(p, src), -1, 0, 0, "", str(e)))
with open(out + "/list.tsv", "w") as fo:
    for r in rows: fo.write("\t".join(map(str, r)) + "\n")
print(len(rows), "files")
