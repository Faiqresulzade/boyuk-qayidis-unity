// Upgraded weapon stats (__shopStats, release page): 40 random upgrade sets over the rifle, pistol / Zəfər and all
// shop weapons. -> data/export/vectors/shopstats.json
const { open, write } = require('./lib.js');
(async () => {
  const { b, p } = await open({ lang: 'az', rel: true });
  const r = await p.evaluate(() => {
    const X = __EXPEVAL, shS = X('__shS'), st = X('__shopStats'), Hr = X('Hr'), PWS = X('PWS');
    let seed = 7; const rnd = () => (seed = (seed * 1103515245 + 12345) % 2147483648) / 2147483648;
    const F = ['dmg', 'magSize', 'hip', 'ads', 'recoil', 'reload', 'name', 'noise', 'rate', 'reserveMax'];
    const pick = o => Object.fromEntries(F.map(f => [f, o[f]]));
    const out = [];
    for (let c = 0; c < 40; c++) {
      const S = shS(), up = {};
      for (const k of ['rifle', 'pistol', 'zafar', ...Object.keys(PWS)]) if (rnd() < .8) up[k] = [0, 1, 2, 3].map(() => Math.floor(rnd() * 6));
      S.up = up; S.pi = rnd() < .5 ? 'zafar' : 'pistol'; S.own = rnd() < .5 ? { zafar: 1 } : {};
      st();
      out.push({ up, pi: S.pi, ownZafar: !!S.own.zafar, hr: [pick(Hr[0]), pick(Hr[1])], pw: Object.fromEntries(Object.keys(PWS).map(k => [k, pick(PWS[k])])) });
    }
    return out;
  });
  write('vectors/shopstats.json', r);
  console.log(r.length, JSON.stringify(r[0].hr));
  await b.close();
})();
