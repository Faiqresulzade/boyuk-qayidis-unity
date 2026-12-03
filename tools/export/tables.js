// T1.4 / T1.5: every module-scope table of the old game -> data/export/tables/*.json (az + en strings).
// node tables.js
const { open, write } = require('./lib.js');

(async () => {
  for (const lang of ['az', 'en']) {
    const { b, p } = await open({ lang, rel: true });   // release page (tester forces coins)
    const r = await p.evaluate(() => {
      const E = __EXP(), out = {}, kinds = {};
      for (const [k, v] of Object.entries(E)) {
        if (['dl', 'ts', 'Kr', 'pi', 'zr', 'wl'].includes(k)) continue;   // maps / grids go to maps.js
        kinds[k] = v == null ? 'null' : Array.isArray(v) ? 'array' : typeof v;
        if (typeof v === 'function') continue;
        out[k] = __SER(v, 10, { colors: 1 });
      }
      return { out, kinds };
    });
    write(`tables/all_${lang}.json`, r.out);
    write(`tables/_kinds_${lang}.json`, r.kinds);
    // A few named files the Unity importers read directly.
    const pick = (f, ks) => { const o = {}; for (const k of ks) if (k in r.out) o[k] = r.out[k]; write(`tables/${f}_${lang}.json`, o); };
    pick('weapons', ['Hr', 'PWS', 'PWM', '__ARMS', '__ARMS_T', '__ZAF', '__SL', '__GRIP', '__SH']);
    pick('enemies', ['yg', '__NB', '__LVE']);
    pick('tod', ['dc']);
    pick('ads', ['IH', '__AD_TX', '__AD_LBL']);
    pick('vehicles', ['__TKK', '__JTK', '__TKL', '__TKL0', '__TKT', '__jtL', '__hcLD', '__DRL', '__btDL', '__BTL', '__BTT']);
    pick('ranks', ['__RK', '__RKC', '__RKO', '__RKOM']);
    pick('squad', ['__SQ_OPTS', '__SQ']);
    pick('walls', ['__NAMES', '__GLY', '__gfxWords', '__WL', '__wlBad']);
    pick('daily', ['__DY', '__dyREW', '__dyT', '__dyL']);
    pick('skins', ['__SKB', '__SKD', '__SKK', '__SKFR', '__SKGL', '__UNIK', '__KS']);
    pick('inf', ['__INF', '__IBASE', '__IDS', '__IGF', '__ILI', '__INOUN', '__IOPO', '__IOPS', '__IPRE', '__IVL']);
    console.log(lang, Object.keys(r.out).length, 'tables', p.errs.length, 'errors', p.errs.slice(0, 3));
    await b.close();
  }
})();
