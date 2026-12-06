"""Q33 — the CC0 Makarov (3dmodelscc0 "Free CC0 Guns & Explosives Pack") for our silenced pistol: the grip panels carry
a star medallion (in the normal / height / roughness maps) — no emblems on our weapons (the old game's rule: no brands
or logos), so each medallion is covered by a patch of the same panel's checkering from below it, feathered.

usage: python tools/weapons/makarov_textures.py <folder with Makarov_*.png> <out folder>
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFilter

# medallion centres on the 2048² maps (the two grip panels) and the radius covering the star and its ring
MEDALLIONS = [(741, 248), (773, 661)]
R = 40
SRC_OFFSET = (0, 96)        # the checkering below the medallion on the same panel
MAPS = ["Base_Color", "Normal", "Height", "Roughness", "Metallic"]


def patch(img: Image.Image) -> Image.Image:
    mode = img.mode
    im = img.convert("RGBA") if mode in ("P", "RGB", "RGBA") else img.convert("L")
    w, h = im.size
    s = w / 2048.0
    for cx, cy in MEDALLIONS:
        cx, cy, r = int(cx * s), int(cy * s), int(R * s)
        ox, oy = int(SRC_OFFSET[0] * s), int(SRC_OFFSET[1] * s)
        box = (cx - r - 4, cy - r - 4, cx + r + 4, cy + r + 4)
        src = im.crop((box[0] + ox, box[1] + oy, box[2] + ox, box[3] + oy))
        mask = Image.new("L", src.size, 0)
        ImageDraw.Draw(mask).ellipse((4, 4, src.size[0] - 4, src.size[1] - 4), fill=255)
        mask = mask.filter(ImageFilter.GaussianBlur(2.5 * s))
        im.paste(src, box[:2], mask)
    return im.convert("RGB") if mode in ("P", "RGB", "RGBA") and im.mode == "RGBA" else im


def main(src_dir: str, out_dir: str) -> None:
    os.makedirs(out_dir, exist_ok=True)
    for m in MAPS:
        p = os.path.join(src_dir, f"Makarov_{m}.png")
        if not os.path.exists(p):
            print("no", p)
            continue
        patch(Image.open(p)).save(os.path.join(out_dir, f"Makarov_PB_{m}.png"), optimize=True)
        print("ok", m)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
