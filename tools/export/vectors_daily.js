// Daily system test vectors, from the old game's own functions with a fake clock (Date replaced in the page):
//   hash      : __dyHash for sample strings (UTF-16 code units, Azerbaijani letters included)
//   tasks     : __dyTasks() ids for 120 days, new player (<3 maps done) and experienced (>=3)
//   missions  : __dyMission() pick for 120 days with the pool of a fresh profile and of a full profile (tester page)
//   streak    : __dyStreakState() for (got, today, streak) cases
// -> data/export/vectors/daily.json     node vectors_daily.js
const { open, write } = require('./lib.js');

async function run(rel) {
  const { b, p } = await open({ lang: 'az', rel });
  const r = await p.evaluate(() => {
    const RealDate = Date; let FIXED = 0;
    window.Date = class extends RealDate { constructor(...a) { super(...(a.length ? a : [FIXED])); } static now() { return FIXED; } };
    const setDay = s => { const [y, m, d] = s.split('-').map(Number); FIXED = new RealDate(y, m - 1, d, 12, 0, 0).getTime(); };
    const E = __EXPEVAL, S = E('__dyS'), tasks = E('__dyTasks'), mission = E('__dyMission'), pool = E('__dyPool'), streak = E('__dyStreakState'),
      hash = E('__dyHash'), done = E('__dyDone');
    const days = []; { const d0 = new RealDate(2026, 11, 1); for (let i = 0; i < 120; i++) { const d = new RealDate(d0); d.setDate(d0.getDate() + i);
      days.push(d.getFullYear() + '-' + String(d.getMonth() + 1).padStart(2, '0') + '-' + String(d.getDate()).padStart(2, '0')); } }
    const out = { hash: [], tasks: [], missions: [], streak: [], taskDefs: E('__dyT').map(q => ({ id: q.id, n: q.n, c: q.c })), rewards: E('__dyREW') };
    for (const s of ['', 'a', '2026-12-04t', '2026-12-04m', 'Şuşa', 'İƏÖÜĞŞÇ', 'xt:main', 'test123']) out.hash.push([s, hash(s)]);
    const setDone = n => { const D = {}; const ids = ['murovdag', 'mercanli', 'talis', 'suqovusan', 'cebrayil', 'hadrut'];
      for (let i = 0; i < n; i++) D[ids[i]] = true; localStorage.setItem('bq_done', JSON.stringify(D)); };
    for (const dn of [0, 2, 3, 6]) {
      setDone(dn);
      for (const d of days) { setDay(d); const s = S(); s.tk = null; out.tasks.push({ day: d, done: done(), ids: tasks().ids.slice() }); }
    }
    for (const dn of [0, 1, 3]) {
      setDone(dn);
      const P = pool();
      for (const d of days) { setDay(d); const s = S(); s.dm = null; const m = mission(); out.missions.push({ day: d, done: done(), pool: P.length, m: m && m.m, k: m && m.k }); }
      out['pool_' + dn] = P;
    }
    const cases = [['', '2026-12-04', 0], ['2026-12-04', '2026-12-04', 3], ['2026-12-03', '2026-12-04', 3], ['2026-12-03', '2026-12-04', 7],
      ['2026-12-02', '2026-12-04', 5], ['2026-11-30', '2026-12-04', 2], ['2026-12-31', '2027-01-01', 6], ['2027-02-28', '2027-03-01', 1], ['2028-02-28', '2028-02-29', 4]];
    for (const [got, today, st] of cases) { setDay(today); const s = S(); s.got = got; s.streak = st; out.streak.push({ got, today, streak: st, r: JSON.parse(JSON.stringify(streak())) }); }
    window.Date = RealDate;
    return out;
  });
  await b.close();
  return r;
}

(async () => {
  const rel = await run(true), all = await run(false);
  write('vectors/daily.json', { note: 'old game 2.9.16 daily functions with a fake clock; release = real unlock rules, tester = everything unlocked',
    release: rel, tester: { missions: all.missions, pool_0: all.pool_0, pool_1: all.pool_1, pool_3: all.pool_3 } });
  console.log('hash', rel.hash.length, 'tasks', rel.tasks.length, 'missions', rel.missions.length, all.missions.length, 'streak', rel.streak.length,
    'pool release', rel.pool_0.length, rel.pool_3.length, 'tester', all.pool_0.length);
})();
