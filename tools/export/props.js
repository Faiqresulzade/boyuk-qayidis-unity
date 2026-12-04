// T3.5: every visual piece and collision box of an old map, tagged with the builder that made it (its "kind").
//   node props.js                -> every map in dl
//   node props.js shusha fuzuli  -> only these maps
// Needs the export pages with the prop hooks (python3 mkpage.py). Output: data/export/maps/<id>/props.json
//   kinds : builder names, from the old builder's own table (let ui={house:W,sandbags:ft,...}): minified name -> kind
//   boxes : one per world.json box (same order): {k: kind (innermost builder), c: context (outermost builder), s: src}
//           rocks also carry their ellipsoid ray {x,y,z,rx,ry,rz}; house volumes their pieces: kids [[minX,minY,minZ,maxX,maxY,maxZ,solid]]
//   props : batch adds in build order: {b: batch, k, c, s, g: geometry type, p: geometry params, n: verts, bb: local bbox,
//           x,y,z, col, rx,ry,rz (Euler XYZ), sx,sy,sz, grad}; geometry that is not its canonical primitive (pre-rotated,
//           edited, custom BufferGeometry) also carries v (local positions, flat xyz) and ix (index) — except houses,
//           house interiors and bags (rebuilt from their own data / shape).
//           b = "mdl": an embedded small model (m = barrel|barrel2|jerry|crate|tyre|barrier), rotation ry, scale sx;
//           mdl: those models' bounds in the old game {m: {mn, sz}} (to fit real models to the same size).
//           b = "water": a water plane x,z → x1,z1 at height y, colour col.
// "map" kind = made by the map's own build code (landmarks...), s = its frame "name@line:col".
const fs = require('fs'), path = require('path');
const { open, write, start, PAGES } = require('./lib.js');

const HELPERS = new Set(['THREE', 'addBox', 'addBoxC', 'group', 'scene', 'B', 'R', 'rr', 'out', 'gMin', 'mm', 'freeAt', 'postOK',
  'treeOK', 'setTreeColors', 'pickTreeCol', 'label']);

function kindTable(html) {
  const i = html.indexOf('let ui={THREE:');
  const body = html.slice(i + 8, html.indexOf('}', i));
  const map = {};
  for (const pair of body.split(',')) {
    const [k, v] = pair.split(':');
    if (!k || !v || HELPERS.has(k) || !/^[A-Za-z_$][\w$]*$/.test(v)) continue;
    map[v] = k;
  }
  return map;
}

function inPage(KT) {
  const KIND = new Set(Object.values(KT));
  const frames = st => {
    const out = [];
    for (const line of String(st || '').split('\n').slice(1)) {
      const t = line.trim(), m = /^at (?:async )?(?:new )?([\w$.<>]+)(?: \[as ([\w$]+)\])? \(.*:(\d+):(\d+)\)$/.exec(t);
      if (m) { out.push([m[1], m[3] + ':' + m[4], m[2] || null]); continue; }
      const a = /^at (?:async )?.*:(\d+):(\d+)$/.exec(t);
      if (a) out.push(['?', a[1] + ':' + a[2], null]);
    }
    return out;
  };
  // kind = innermost builder of the old table (by minified name or V8's "[as alias]"); the map's own build code
  // ("Object.xx [as build]") and the game's extra passes (__props, mission staging Q2.*, wrecks z7) keep their frame as src.
  const kindOf = x => { const n = x[0].replace(/^Object\./, ''); return KT[n] || (x[2] && KIND.has(x[2]) ? x[2] : null); };
  const tag = st => {
    const f = frames(st);
    const kinds = f.map(kindOf).filter(Boolean);
    const r = { k: kinds.length ? kinds[0] : 'map', c: kinds.length ? kinds[kinds.length - 1] : 'map' };
    const src = f.find(x => x[2] === 'build' || /^(__\w+|Q2\.\w+|z7)$/.test(x[0]));
    if (!kinds.length || (src && src[2] !== 'build')) {
      if (src && src[2] !== 'build') r.k = r.c = src[0].replace(/^Q2\./, '');
      r.s = src ? src[0] + '@' + src[1] : f.slice(0, 4).map(x => x[0] + '@' + x[1]).join('<');
    }
    return r;
  };
  const R4 = x => Math.round(x * 1e4) / 1e4;
  const E = __EXP(), W = __SER;
  const boxes = (E.wl || []).map(b => {
    const t = tag(__KSTM.get(b));
    if (b.ray && b.ray.k === 2) t.ray = W({ x: b.ray.x, y: b.ray.y, z: b.ray.z, rx: b.ray.rx, ry: b.ray.ry, rz: b.ray.rz }, 4);
    // a house volume's own pieces (walls, floors, stairs): the collision queries use them instead of the volume
    if (b.kids && b.kids.length) t.kids = b.kids.map(q => [q.minX, q.minY, q.minZ, q.maxX, q.maxY, q.maxZ].map(R4).concat([q.solid === false ? 0 : 1]));
    return t;
  });
  const props = (window.__PROPS || []).map(r => {
    const o = Object.assign({ b: r.b }, tag(r.st));
    if (r.b === 'mdl') o.m = r.m;
    if (r.b === 'water') { o.x1 = R4(+r.x1); o.z1 = R4(+r.z1); }
    const G = r.G;
    if (G) {
      o.g = G.type; o.p = G.parameters ? W(G.parameters, 4) : null; o.n = G.attributes.position.count;
      try { G.boundingBox || G.computeBoundingBox(); o.bb = [G.boundingBox.min.toArray().map(R4), G.boundingBox.max.toArray().map(R4)]; } catch (e) {}
      if (o.k !== 'house' && r.b !== 'inner' && r.b !== 'bag') {
        let same = false;
        try {
          if (G.parameters) {
            const C = new G.constructor(...Object.values(G.parameters)), A = C.attributes.position.array, B = G.attributes.position.array;
            same = A.length === B.length;
            for (let k = 0; same && k < A.length; k++) if (Math.abs(A[k] - B[k]) > 1e-4) same = false;
            C.dispose();
          }
        } catch (e) { same = false; }
        if (!same && o.n <= 20000) { o.v = Array.from(G.attributes.position.array, R4); if (G.index) o.ix = Array.from(G.index.array); }
      }
    }
    o.x = R4(+r.x); o.y = R4(+r.y); o.z = R4(+r.z); o.col = r.c;
    for (const k of ['rx', 'ry', 'rz']) if (r.o[k]) o[k] = Math.round(r.o[k] * 1e5) / 1e5;
    for (const k of ['sx', 'sy', 'sz']) if (r.o[k] !== undefined && r.o[k] !== 1) o[k] = Math.round(r.o[k] * 1e5) / 1e5;
    if (r.o.grad) o.grad = r.o.grad;
    return o;
  });
  window.__PROPS = null; window.__KSTM = null;
  return { boxes, props };
}

(async () => {
  const want = process.argv.slice(2);
  const html = fs.readFileSync(path.join(PAGES, 'game213expaz.html'), 'utf8');
  if (!html.includes('window.__KSTM&&__KSTM.set') || !html.includes('b:"mdl",m:key')) throw new Error('export page has no prop hooks: run python3 mkpage.py');
  const KT = kindTable(html);
  const { b, p } = await open({ lang: 'az', w: 640, h: 360 });
  const ids = await p.evaluate(() => { try { __EXPEVAL('__infSync()'); } catch (e) {} return Object.keys(__EXP().dl); });
  const list = want.length ? want : ids;
  console.log('maps', list.length, 'kinds', Object.keys(KT).length);
  for (const id of list) {
    const t0 = Date.now();
    const mid = await p.evaluate(id => __EXPEVAL('Q3')(__EXP().dl[id])[0].id, id);
    await p.evaluate(() => { window.__PROPS = []; window.__KSTM = new WeakMap(); Error.stackTraceLimit = 60; });
    const ok = await start(p, id, mid, 'std');
    if (!ok) { console.log(id, 'NO START'); continue; }
    await p.waitForTimeout(500);
    const { boxes, props } = await p.evaluate(`(${inPage.toString()})(${JSON.stringify(KT)})`);
    const count = a => a.reduce((m, x) => (m[x.k] = (m[x.k] || 0) + 1, m), {});
    const mdl = await p.evaluate(() => window.__MDL ? Object.fromEntries(Object.entries(__MDL).map(([k, v]) => [k, { mn: v.mn, sz: v.sz }])) : {});
    write(`maps/${id}/props.json`, JSON.stringify({ id, kinds: KT, mdl, boxes, props }));   // compact: ~1-2 MB a map
    console.log(id, 'boxes', boxes.length, JSON.stringify(count(boxes)), 'props', props.length, JSON.stringify(count(props)),
      'withVerts', props.filter(x => x.v).length, Math.round((Date.now() - t0) / 1000) + 's');
    await p.evaluate(() => { try { __EXPEVAL('Tu()'); } catch (e) {} }); await p.waitForTimeout(300);
  }
  await b.close();
})();
