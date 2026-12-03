// Test vectors for the C# port (BQ.Core), computed by the old game's OWN functions on the release page:
//   difficulty.json : Ss() for every difficulty × map × new-player level × co-op
//   squad.json      : __sqF / __wv / __more count for map kinds × squad sizes × difficulty × new-player level
//   ranks.json      : __rkLvl(xp) at and around every threshold
//   upgrades.json   : weapon stats after __shopStats() for upgrade combinations
// node vectors.js
const { open, write } = require('./lib.js');

(async () => {
  const { b, p } = await open({ lang: 'az', rel: true });
  const r = await p.evaluate(() => {
    const E = __EXP(), S = __S, dl = E.dl, NB = E.__NB, out = { difficulty: [], squad: [], ranks: [], upgrades: [] };
    const Ss = __EXPEVAL('Ss'), sqF = __EXPEVAL('__sqF'), wv = __EXPEVAL('__wv'), nbMore = __EXPEVAL('__nbMore'), rkLvl = __EXPEVAL('__rkLvl');
    const saveMap = S.map, saveCoop = S.coop, saveDiff = S.diffKey, saveLv = NB.lv;
    const pick = d => ({ acc: d.acc, dmg: d.dmg, react: d.react, detect: d.detect, hp: d.hp, atk: d.atk });
    // difficulty
    for (const diff of ['easy', 'normal', 'hard']) for (const id of Object.keys(dl)) for (const lv of [0, 1, 2]) for (const coop of [false, true]) {
      S.diffKey = diff; S.map = dl[id]; S.coop = coop; NB.lv = coop ? 0 : lv; NB.C = {};
      out.difficulty.push({ diff, map: id, order: dl[id].order | 0, nb: lv, coop, r: pick(Ss()) });
    }
    // squad / waves / more
    const kinds = [['campaign', {}], ['heli', { heli: true }], ['tank', { tank: true }], ['uav', { uav: true }], ['sniper', { variant: 'sniper' }]];
    for (const [kind, fl] of kinds) for (const n of [2, 4, 6, 8, 10]) for (const coop of [false, true]) for (const diff of ['easy', 'normal', 'hard']) for (const lv of [0, 1, 2]) {
      S.map = Object.assign(Object.create(dl.shusha), fl); S.coop = coop; S.diffKey = diff; NB.lv = coop ? 0 : lv;   // __nbSet: 0 in co-op
      S.__sqPaid = n > 4 ? { key: (S.map.id) + ':main', n } : null; S.selMap = 'shusha'; S.selMission = 'main';
      try { localStorage.setItem('bq_squadn', String(n <= 4 ? n : 4)); } catch (e) {}
      const F = sqF(), k = ({ easy: .4, normal: .65, hard: .9 }[diff]) * nbMore();
      const lens = [1, 2, 3, 5, 6, 8, 12];
      out.squad.push({ kind, n, coop, diff, nb: lv, sqF: F, wv: [1, 2, 3, 4, 6, 9].map(x => [x, wv(x)]),
        more: lens.map(L => [L, Math.max(0, Math.round(L * ((1 + k) * F - 1)))]) });
    }
    S.__sqPaid = null; localStorage.removeItem('bq_squadn');
    // ranks
    const RK = E.__RK; const xs = new Set([0, 1, 350000, 999999]);
    for (const [, t] of RK) { xs.add(t); xs.add(t - 1); xs.add(t + 1); }
    for (const xp of [...xs].filter(v => v >= 0).sort((a, b) => a - b)) out.ranks.push([xp, rkLvl(xp)]);
    // upgrades: drive the real __shopStats with a shop state
    const shS = __EXPEVAL('__shS'), shopStats = __EXPEVAL('__shopStats'), Hr = E.Hr, PWS = E.PWS;
    const st = shS(), keepUp = JSON.stringify(st.up || {}), keepPi = st.pi;
    const combos = [[0, 0, 0, 0], [1, 1, 1, 1], [2, 3, 1, 0], [5, 5, 5, 5], [0, 3, 0, 0], [3, 0, 4, 2], [4, 2, 2, 5]];
    const grab = o => ({ dmg: o.dmg, magSize: o.magSize, hip: o.hip, ads: o.ads, recoil: o.recoil, reload: o.reload });
    for (const u of combos) {
      st.up = { rifle: u, pistol: u }; for (const k of Object.keys(PWS)) st.up[k] = u; st.pi = 'pistol';
      shopStats();
      const o = { u, rifle: grab(Hr[0]), pistol: grab(Hr[1]) }; for (const k of Object.keys(PWS)) o[k] = grab(PWS[k]);
      out.upgrades.push(o);
    }
    st.up = JSON.parse(keepUp); st.pi = keepPi; shopStats();
    const base = { rifle: grab(shopStats.b.hr[0]), pistol: grab(shopStats.b.hr[1]) }; for (const k of Object.keys(PWS)) base[k] = grab(shopStats.b.pw[k]);
    out.upgradeBase = base;
    S.map = saveMap; S.coop = saveCoop; S.diffKey = saveDiff; NB.lv = saveLv; NB.C = {};
    return out;
  });
  for (const k of ['difficulty', 'squad', 'ranks', 'upgrades']) write(`vectors/${k}.json`, k === 'upgrades' ? { base: r.upgradeBase, cases: r.upgrades } : r[k]);
  console.log('difficulty', r.difficulty.length, 'squad', r.squad.length, 'ranks', r.ranks.length, 'upgrades', r.upgrades.length, p.errs.slice(0, 3));
  await b.close();
})();
