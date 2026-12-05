#!/usr/bin/env python3
"""Shrink the exported graffiti images (gfx.js → data/export/gfx/*.png) ~10×: RGBA → 96-colour palette PNG with alpha
(spray paint on a transparent ground quantises without visible change). Idempotent: palette PNGs are left as they are."""
import os, sys
from PIL import Image
d = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), '..', '..', 'data', 'export', 'gfx')
n = s0 = s1 = 0
for f in sorted(os.listdir(d)):
    if not f.endswith('.png'):
        continue
    p = os.path.join(d, f)
    im = Image.open(p)
    if im.mode == 'P':
        continue
    a = os.path.getsize(p)
    im.convert('RGBA').quantize(colors=96, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE).save(p, 'PNG', optimize=True)
    n += 1; s0 += a; s1 += os.path.getsize(p)
print(f'{n} images: {s0 // 1024} KB -> {s1 // 1024} KB')
