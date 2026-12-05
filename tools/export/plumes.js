// T3.8 the far smoke plumes: the old map builder put e.plumes (default 4) burning columns on a ring 15–45 m outside the
// playable area, at seeded random places (Ee.plumes), and fed them with far smoke puffs (tE): one puff every
// (touch 1.4 / desktop .9) / w s, rising 3.2–4.7 m/s, 22 s life, size 6·w growing 2.6·w, grey .16–.22, alpha .62.
// Also the near burning wrecks / ruins (Ee.emitters). From the real page after the main mission starts:
// maps/<id>/plumes.json { plumes: [[x, y, z, w], ...], emitters: [[x, y, z, fire, smoke, big, rate], ...] }.
// Usage: node plumes.js [mapId ...]
const { open, start, write } = require('./lib.js');
(async () => {
  const want = process.argv.slice(2);
  const { b, p } = await open({ lang: 'az', w: 640, h: 360 });
  const ids = await p.evaluate(() => { try { __EXPEVAL('__infSync()'); } catch (e) {} return Object.keys(__EXP().dl); });
  const R = v => Math.round(v * 1e3) / 1e3;
  for (const id of want.length ? want : ids) {
    const mid = await p.evaluate(id => __EXPEVAL('Q3')(__EXP().dl[id])[0].id, id);
    if (!(await start(p, id, mid, 'std'))) { console.log(id, 'NO START'); continue; }
    const pl = await p.evaluate(() => __EXPEVAL('(Ee.plumes||[]).map(e=>[e.x,e.y,e.z,e.w])'));
    // and the near fires / smokes (Ee.emitters: burning wrecks and ruins): [x, y, z, fire, smoke, big, rate]
    const em = await p.evaluate(() => __EXPEVAL('(Ee.emitters||[]).map(e=>[e.x,e.y,e.z,e.fire?1:0,e.smoke?1:0,e.big?1:0,e.rate||1])'));
    write(`maps/${id}/plumes.json`, JSON.stringify({ plumes: pl.map(a => a.map(R)), emitters: em.map(a => a.map(R)) }));
    console.log(id, pl.length, em.length);
  }
  await b.close();
})();
