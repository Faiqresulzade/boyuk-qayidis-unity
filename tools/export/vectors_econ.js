// Economy vectors (release page): __infRK for regions r1..r40 (main + each mission as t.mid), and a fresh shop for
// profiles with 0..20 maps done and rank levels 0..18 (__shS defaults). -> data/export/vectors/economy.json
const { open, write } = require('./lib.js');
(async () => {
  const { b, p } = await open({ lang: 'az', rel: true });
  const r = await p.evaluate(() => {
    const X = __EXPEVAL, add = X('__infAdd'), rk = X('__infRK'), shS = X('__shS'), RK = __EXP().__RK;
    const inf = [];
    for (let k = 1; k <= 40; k++) { const m = add(k); inf.push({ k, infK: m.infK, heavy: !!m.heavy, main: rk(m),
      mids: (m.missions || []).map(q => [q.id, rk(Object.assign(Object.create(m), { mid: q.id, base: m }))]) }); }
    inf.push({ k: 0, campaign: rk(__EXP().dl.shusha) });
    const shops = [];
    for (const d of [0, 1, 5, 15, 20]) for (const lvl of [0, 3, 4, 8, 9, 18]) {
      const D = {}; for (let i = 0; i < d; i++) D['m' + i] = true;
      localStorage.setItem('bq_done', JSON.stringify(D)); localStorage.removeItem('bq_shop');
      localStorage.setItem('bq_rank', JSON.stringify({ xp: RK[lvl][1], v: 2 }));
      shS.s = null; const s = shS(); shops.push({ done: d, lvl, c: s.c, own: Object.keys(s.own), eq: s.eq.slice() });
    }
    localStorage.removeItem('bq_done'); localStorage.removeItem('bq_shop'); localStorage.removeItem('bq_rank'); shS.s = null;
    return { inf, shops };
  });
  write('vectors/economy.json', r);
  console.log(r.inf.slice(0, 6).map(x => JSON.stringify(x)).join('\n'), '\n', r.shops.slice(0, 8).map(x => JSON.stringify(x)).join('\n'));
  await b.close();
})();
