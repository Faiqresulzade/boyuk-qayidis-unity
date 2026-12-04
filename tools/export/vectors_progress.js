// Progress / unlock test vectors from the old game's own functions (RELEASE page):
//   maps     : structure the rules need (order, flags, side missions, Q3 mission ids)
//   profiles : 60 seeded random bq_done (+ legacy bq_shusha) -> S0(), Px(map, mid) for every map × mission, aw(), V6(map)
// -> data/export/vectors/progress.json      node vectors_progress.js
const { open, write } = require('./lib.js');

(async () => {
  const { b, p } = await open({ lang: 'az', rel: true });
  const r = await p.evaluate(() => {
    const E = __EXP(), X = __EXPEVAL, ts = E.ts, dl = E.dl, Q3 = X('Q3'), S0 = X('S0'), Px = X('Px'), aw = X('aw'), V6 = X('V6');
    const flags = m => ({ special: !!m.special, inf: !!m.inf, xt: !!m.xt, zr: !!m.zr, jet: !!m.jet, br: m.id === 'br' || !!m.br, heli: !!m.heli, tank: !!m.tank, uav: !!m.uav });
    const maps = Object.values(dl).map(m => ({ id: m.id, campaignIndex: ts.indexOf(m), ...flags(m),
      sides: (m.missions || []).map(k => k.id), q3: Q3(m).map(k => k.id) }));
    let seed = 12345; const rnd = () => (seed = (seed * 1103515245 + 12345) & 0x7fffffff) / 0x7fffffff;
    const profiles = [];
    for (let i = 0; i < 60; i++) {
      const D = {}; const k = Math.floor(rnd() * (ts.length + 1));
      ts.forEach((m, j) => {
        if (j < k || rnd() < 0.08) D[m.id] = true;
        for (const s of (m.missions || [])) if ((j < k && rnd() < 0.85) || rnd() < 0.05) D[m.id + ':' + s.id] = true;
      });
      for (const id of Object.keys(dl)) if (dl[id].special) { if (rnd() < 0.3) D[id] = true; for (const s of (dl[id].missions || [])) if (rnd() < 0.3) D[id + ':' + s.id] = true; }
      const legacy = rnd() < 0.15;
      if (legacy) delete D.shusha;
      localStorage.setItem('bq_done', JSON.stringify(D));
      if (legacy) localStorage.setItem('bq_shusha', 'true'); else localStorage.removeItem('bq_shusha');
      const px = {};
      for (const m of Object.values(dl)) for (const id of Q3(m).map(q => q.id)) px[m.id + '|' + id] = Px(m, id);
      const v6 = {}; for (const m of ts) v6[m.id] = V6(m);
      profiles.push({ done: D, legacyShusha: legacy, s0: S0(), px, aw: aw(), v6 });
    }
    localStorage.removeItem('bq_done'); localStorage.removeItem('bq_shusha');
    return { order: ts.map(m => m.id), maps, profiles };
  });
  write('vectors/progress.json', { note: 'old game 2.9.16 release unlock rules (S0, Px, aw, V6, __blk, __sdLeft) on 60 seeded profiles', ...r });
  console.log('maps', r.maps.length, 'profiles', r.profiles.length, 'px per profile', Object.keys(r.profiles[0].px).length,
    'aw sample', r.profiles.slice(0, 6).map(x => x.aw).join(','));
  await b.close();
})();
