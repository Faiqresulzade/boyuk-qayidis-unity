// Source of the old game's rule functions (RELEASE page) (what the C# port must reproduce 1:1) -> data/export/formulas/*.js
// Taken from the running page (Function.toString), so it is exactly the code the release runs.  node formulas.js
const { open, write } = require('./lib.js');

const GROUPS = {
  difficulty: ['Ss', '__Ss0', '__nbD', '__nbMore', '__nbSet', '__lvE', '__lvF', '__sqF', '__wv', '__sqN', '__more'],
  economy: ['__coin', '__shopStats', '__shopGive', '__own', '__vOwn', '__rkLvl', '__rkXP', '__rkAward', '__rkApply', '__rkMig'],
  daily: ['__dyDay', '__dyHash', '__dyPlan', '__dyPool', '__dyMission', '__dyTasks', '__dyTask', '__dyStreakState', '__dyClaimStreak',
    '__dyClaimTask', '__dyCrateLeft', '__dyOpenCrate', '__dyWin', '__dyInit'],
  streaks: ['__ksKill', '__ksReset', '__ksTick', '__ksAir', '__ksUav'],
  revive: ['__frLeft', '__frTry', '__rvStart', '__rvTick', '__rvUp', '__rvDown'],
  ads: ['M3', '__adShow', '__adBtn', '__adTexts'],
  inf: ['__iRng', '__iPick', '__iDistrict', '__iVillageK', '__infRegion', '__infAdd', '__infMissions', '__infRaw', '__infRK', '__infVic',
    '__infDone', '__infProg', '__infSync', '__infFacts', '__iHeight', '__iPath', '__iSeg', '__iSm', '__iLi', '__iLiEn'],
  vo: ['__voK', '__voSay'],
  walls: ['__wlWeek', '__wlS', '__wlCan', '__wlClean', '__wlSection', '__gfxPlace', '__gfxName', '__dmgPlace'],
  save: ['S0', 'S00', 'Px', 'P0', 'rw', 'aw', 'V6', 'Q3'],
  analytics: ['__ev', '__evBase', '__evOnce', '__evEnd', '__evWpn', '__evFps', '__axDay', '__axDays', '__axMission', '__axEnd', '__axS'],
  referral: ['__refCheck', '__refInit', '__refLink', '__refOnline', '__refS', '__refSave', '__refWin', '__gcRedeem'],
  squad: ['__sqArm', '__sqGun', '__sqGet', '__sqOK', '__sqP', '__sqPaidOk', '__sqUse'],
};

(async () => {
  const { b, p } = await open({ lang: 'az', rel: true });   // release rules, not the tester overrides
  const idx = {};
  for (const [g, names] of Object.entries(GROUPS)) {
    const r = await p.evaluate(ns => { const o = {}; for (const n of ns) { try { const f = __EXPEVAL(n); o[n] = typeof f === 'function' ? String(f) : null; } catch (e) { o[n] = null; } } return o; }, names);
    let txt = `// ${g}: source of the old game's functions (2.9.16), read from the running page. Reference for the C# port.\n`;
    for (const [n, s] of Object.entries(r)) { idx[n] = s ? g : 'MISSING'; if (s) txt += `\n// ---- ${n}\n${s}\n`; }
    write(`formulas/${g}.js`, txt);
  }
  write('formulas/_index.json', idx);
  console.log(Object.entries(idx).filter(([, v]) => v === 'MISSING').map(([k]) => k).join(' ') || 'all found');
  await b.close();
})();
