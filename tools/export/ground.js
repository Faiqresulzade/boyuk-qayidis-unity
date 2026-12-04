// T3.3: the old terrain's colouring, sampled from the game's own function (hh: palette grass A/B/C by noise, the map's
// paint() — roads, streets, paths, fields, banks — and rock on slopes) on a 1 m grid over the map bounds.
//   node ground.js [ids...]   -> data/export/maps/<id>/ground_col.png, ground_aux.png, ground.json
// ground_col.png : RGB = ground colour after paint (sRGB, before rock); opaque (canvas alpha would premultiply the colour)
// ground_aux.png : R = rock weight on slopes, G = 0 (free), B = how much paint() changed the colour (all 0..255)
// ground.json    : {x0, z0, w, d, cs (m a cell: 1, or more on maps over 2 km), palette} — row j = z0 + j·cs, column i = x0 + i·cs
const fs = require('fs'), path = require('path');
const { open, write, start, OUT } = require('./lib.js');

function inPage() {
  const K = __EXPEVAL('Kr'), ki = __EXPEVAL('ki'), zn = __EXPEVAL('zn'), Yt = __EXPEVAL('Yt'), C = __EXPEVAL('xt');
  const r = K.palette || {}, b = K.bounds;
  // 1 m cells; very large maps (jet / open fields, > 2 km) coarser so the grid stays ≤ ~2048² (the alphamap's own limit)
  const cs = Math.max(1, Math.ceil(Math.max(b.x1 - b.x0, b.z1 - b.z0) / 2048));
  const x0 = Math.ceil(b.x0), z0 = Math.ceil(b.z0);
  const w = Math.floor((Math.floor(b.x1) - x0) / cs) + 1, d = Math.floor((Math.floor(b.z1) - z0) / cs) + 1;
  const col = new Uint8ClampedArray(w * d * 4), aux = new Uint8ClampedArray(w * d * 4);
  const s = new C(), base = new C(), tmp = new C();
  const H = (x, z) => K.height(x, z);
  for (let j = 0; j < d; j++) for (let i = 0; i < w; i++) {
    const x = x0 + i * cs, z = z0 + j * cs, e = H(x, z);
    const sl = Math.hypot((H(x + 1, z) - H(x - 1, z)) / 2, (H(x, z + 1) - H(x, z - 1)) / 2);
    const a = ki(x * .08, z * .08, 2);
    s.set(r.grassA || '#5b6436').lerp(tmp.set(r.grassB || '#6e6a3c'), a);
    const patch = zn(x * .03 + 9, z * .03) > .62;
    if (patch) s.lerp(tmp.set(r.grassC || '#4c5a33'), .6);
    base.copy(s);
    if (K.paint) K.paint(x, z, e, sl, a, s);
    const o = Yt((sl - (r.rockSlope || .75)) * 2.2);
    const k = (j * w + i) * 4, hx = s.getHex(), hb = base.getHex();
    col[k] = hx >> 16 & 255; col[k + 1] = hx >> 8 & 255; col[k + 2] = hx & 255;
    const dr = Math.abs((hx >> 16 & 255) - (hb >> 16 & 255)), dg = Math.abs((hx >> 8 & 255) - (hb >> 8 & 255)), db = Math.abs((hx & 255) - (hb & 255));
    col[k + 3] = 255;
    aux[k] = (K.noRock && K.noRock(x, z)) ? 0 : Math.round(Math.max(0, Math.min(1, o)) * 255);
    aux[k + 1] = 0; aux[k + 2] = Math.min(255, Math.max(dr, dg, db) * 4); aux[k + 3] = 255;
  }
  const png = arr => { const cv = document.createElement('canvas'); cv.width = w; cv.height = d; const cx = cv.getContext('2d');
    cx.putImageData(new ImageData(arr, w, d), 0, 0); return cv.toDataURL('image/png').split(',')[1]; };
  const pal = {}; for (const k of Object.keys(r)) if (typeof r[k] === 'string' || typeof r[k] === 'number') pal[k] = r[k];
  return { meta: { x0, z0, w, d, cs, palette: pal, paint: !!K.paint }, col: png(col), aux: png(aux) };
}

(async () => {
  const want = process.argv.slice(2);
  const { b, p } = await open({ lang: 'az', w: 320, h: 180 });
  const ids = await p.evaluate(() => { try { __EXPEVAL('__infSync()'); } catch (e) {} return Object.keys(__EXP().dl); });
  for (const id of want.length ? want : ids) {
    const t0 = Date.now();
    const mid = await p.evaluate(id => __EXPEVAL('Q3')(__EXP().dl[id])[0].id, id);
    if (!(await start(p, id, mid, 'std'))) { console.log(id, 'NO START'); continue; }
    // the colour must come from the page's canvas, which keeps the exact bytes (no colour management on ImageData)
    const r = await p.evaluate(`(${inPage.toString()})()`);
    const dir = path.join(OUT, 'maps', id);
    fs.mkdirSync(dir, { recursive: true });
    fs.writeFileSync(path.join(dir, 'ground_col.png'), Buffer.from(r.col, 'base64'));
    fs.writeFileSync(path.join(dir, 'ground_aux.png'), Buffer.from(r.aux, 'base64'));
    write(`maps/${id}/ground.json`, r.meta);
    console.log(id, r.meta.w + 'x' + r.meta.d, 'paint', r.meta.paint, Math.round((Date.now() - t0) / 1000) + 's');
    await p.evaluate(() => { try { __EXPEVAL('Tu()'); } catch (e) {} }); await p.waitForTimeout(300);
  }
  await b.close();
})();
