// T3.4 trees as the old game drew them: world.json keeps the planted list [x, z, scale, colour, keep], but the old
// renderer (m_) decides per tree — seeded by the map — whether it is a broadleaf, a conifer (coniferP, scale < 2.2)
// or a burnt one, and gives it a drawn size (sx width, sy height factor), a yaw, a small tilt and a varied colour.
// This reads that decision from the real page (mkpage.py hook → window.__TREES) and writes maps/<id>/trees.json:
//   { unit: { dec|con|brn: [minX, minY, minZ, maxX, maxY, maxZ] (the unit model, quality 1) },
//     dec|con|brn: [[x, y, z, sx, sy, ry, rx, rz, "rrggbb"], ...] }   (old coordinates, metres, radians)
// Usage: node trees.js [mapId ...]
const fs = require('fs'), path = require('path');
const { open, start, write, PAGES } = require('./lib.js');

(async () => {
  const want = process.argv.slice(2);
  const html = fs.readFileSync(path.join(PAGES, 'game213expaz.html'), 'utf8');
  if (!html.includes('window.__TREEREC&&')) throw new Error('export page has no tree hook: run python3 mkpage.py');
  const { b, p } = await open({ lang: 'az', w: 640, h: 360 });
  const ids = await p.evaluate(() => { try { __EXPEVAL('__infSync()'); } catch (e) {} return Object.keys(__EXP().dl); });
  const list = want.length ? want : ids;
  const unit = await p.evaluate(() => __EXPEVAL(`(()=>{const f=g=>{g.computeBoundingBox();const b=g.boundingBox;
      return [b.min.x,b.min.y,b.min.z,b.max.x,b.max.y,b.max.z].map(v=>Math.round(v*1e4)/1e4)};
      return {dec:f(__treeDec(1)),con:f(__treeCon(1)),brn:f(EL())}})()`));
  console.log('maps', list.length, 'unit', JSON.stringify(unit));
  const R = v => Math.round(v * 1e3) / 1e3;
  for (const id of list) {
    const mid = await p.evaluate(id => __EXPEVAL('Q3')(__EXP().dl[id])[0].id, id);
    await p.evaluate(() => { window.__TREEREC = true; window.__TREES = null; });
    const ok = await start(p, id, mid, 'std');
    if (!ok) { console.log(id, 'NO START'); continue; }
    const t = await p.evaluate(() => window.__TREES);
    if (!t) { console.log(id, 'no trees'); continue; }
    const out = { unit };
    for (const k of ['dec', 'con', 'brn']) out[k] = t[k].map(a => a.map((v, i) => i === 8 ? v : R(v)));
    write(`maps/${id}/trees.json`, JSON.stringify(out));
    console.log(id, 'dec', out.dec.length, 'con', out.con.length, 'brn', out.brn.length);
    await p.evaluate(() => { window.__TREEREC = false; try { __EXPEVAL('Tu()'); } catch (e) {} }); await p.waitForTimeout(300);
  }
  await b.close();
})();
