// T1.6 save keys + L3 analytics events, from the RELEASE page:
//   fresh profile -> menu -> win murovdag:main and mercanli:main (driven like the old qa/sweep.js) -> dump localStorage
//   every __ev(name, params) call is recorded (name, param names, example).
// Output: data/export/save/localStorage_{fresh,after}.json, save/keys.json, analytics/events.json
const { open, write, start } = require('./lib.js');

async function drive(p, maxSteps = 160) {
  await p.evaluate(() => { window.__TS = 3; });
  for (let step = 0; step < maxSteps; step++) {
    const st = await p.evaluate(() => {
      const S = __S, M = S.mission, P = S.player; if (!M || S.mode !== 'playing') return S.mode;
      P.invulnUntil = S.time + 999; P.health = P.maxHealth;
      const s = M.stage || {}, gs = s.groups || (s.group != null ? [s.group] : null);
      for (const e of S.enemies) if (!e.dead && !e.gone && (!gs || gs.includes(e.group) || e.wave)) e.damage(5e3, { byPlayer: !0, kind: 'bullet' });
      try { for (const v of M.targetsLeft(s) || []) v && !v.dead && v.damage && v.damage(5e4, { byPlayer: !0 }); } catch (e) {}
      let pt = null; try { pt = M.stagePoint(M.stageIdx); } catch (e) {}
      if (M.phase === 'hold' && M.holdLeft > 1) M.holdLeft = 1;
      if (M.phase === 'raise' && M.raise && M.raise[M.stageIdx]) { const r = M.raise[M.stageIdx]; pt = { x: r.x + 1.2, z: r.z + 1.2 }; }
      if ((s.type === 'stealth' || s.type === 'reach' || s.type === 'recon') && s.at) pt = { x: s.at.x, z: s.at.z };
      if ((M.phase === 'exfil' || s.type === 'minefield') && s.exit) pt = { x: s.exit.x, z: s.exit.z };
      if (s.type === 'rescue' && M.wounded && M.wounded[M.stageIdx]) { const w = M.wounded[M.stageIdx]; pt = { x: w.x + .8, z: w.z + .8 }; }
      for (const c of [M.convoy, M.fsq]) if (c && c.P && c.s != null && !c.done()) c.s = Math.min(c.P.L, c.s + 25);
      if (pt && isFinite(pt.x)) { const Z = __dbg.heightAt; P.pos.x += (pt.x - P.pos.x) * .7; P.pos.z += (pt.z - P.pos.z) * .7; P.pos.y = Z(P.pos.x, P.pos.z) + .05; P.vel && P.vel.set(0, 0, 0); }
      try { for (let k = 0; k < 3; k++) M.interact(!0, 5); } catch (e) {}
      return 'playing';
    });
    if (st !== 'playing') { await p.waitForTimeout(7000); return st; }
    await p.waitForTimeout(700);
  }
  return 'timeout';
}

(async () => {
  const { b, p } = await open({ lang: 'az', rel: true });
  // fresh profile as the release game writes it on first start (our init script set bq_settings/bq_tut/bq_dy)
  const dump = () => p.evaluate(() => { const o = {}; for (let i = 0; i < localStorage.length; i++) { const k = localStorage.key(i); o[k] = localStorage.getItem(k); } return o; });
  await p.evaluate(() => { window.__EVLOG = []; const f = __EXPEVAL('__ev'); __EXPEVAL('__ev=function(n,o){try{window.__EVLOG.push([n,JSON.parse(JSON.stringify(o||{}))])}catch(e){}return __EXPEVAL_ORIG(n,o)}'.replace('__EXPEVAL_ORIG', 'window.__EVORIG')); window.__EVORIG = f; });
  write('save/localStorage_fresh.json', await dump());
  const res = {};
  for (const [m, k] of [['murovdag', 'main'], ['murovdag', 'yargan'], ['murovdag', 'eks'], ['mercanli', 'main'], ['murovdag', 'endless']]) {
    const ok = await start(p, m, k);
    res[m + ':' + k] = ok ? await drive(p) : 'no-start';
    console.log(m, k, res[m + ':' + k]);
    await p.evaluate(() => { try { __EXPEVAL('Tu()'); } catch (e) {} });
    await p.waitForTimeout(1500);
  }
  const after = await dump();
  write('save/localStorage_after.json', after);
  const keys = {};
  for (const [k, v] of Object.entries(after)) { let j = null; try { j = JSON.parse(v); } catch (e) {}
    keys[k] = { type: j == null ? 'string' : Array.isArray(j) ? 'array' : typeof j, fields: j && typeof j === 'object' && !Array.isArray(j) ? Object.keys(j) : null, example: v.length > 400 ? v.slice(0, 400) + '…' : v }; }
  write('save/keys.json', { note: 'Keys written by the release game (2.9.16) after a fresh start, all of Murovdag and Mercanli main. Other keys exist in code paths not hit here: see save/keys_static.json.', results: res, keys });
  const ev = await p.evaluate(() => window.__EVLOG);
  const evs = {}; for (const [n, o] of ev) { const e = evs[n] || (evs[n] = { count: 0, params: {}, example: o }); e.count++; for (const k of Object.keys(o)) e.params[k] = typeof o[k]; }
  write('analytics/events_seen.json', evs);
  console.log('keys', Object.keys(after).length, 'events', Object.keys(evs).length, p.errs.slice(0, 3));
  await b.close();
})();
