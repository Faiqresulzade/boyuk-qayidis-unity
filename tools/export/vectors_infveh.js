// Vehicle versions of the endless-region armour missions (old game vehV(own), for a player who owns the vehicle),
// regions 1..80, both vehicle keys, az + en. -> data/export/vectors/inf_vehicle.json
const { open, write } = require('./lib.js');
(async () => {
  const out = { note: 'old game 2.9.16 release page: __infRegion(k).missions[i].vehV(own), spawns are functions', az: [], en: [] };
  for (const lang of ['az', 'en']) {
    const { b, p } = await open({ lang, rel: true });
    out[lang] = await p.evaluate(() => {
      const reg = __EXPEVAL('__infRegion'), o = [];
      for (let k = 1; k <= 80; k++) { const g = reg(k);
        g.missions.forEach((m, i) => { if (m.vown) for (const own of m.vown) o.push({ k, i, id: m.id, own, v: __SER(m.vehV(own), 10, {}) }); }); }
      return o;
    });
    await b.close();
  }
  write('vectors/inf_vehicle.json', out);
  console.log(out.az.length, out.az.map(x => x.k + x.id + ':' + x.own).join(' '));
})();
