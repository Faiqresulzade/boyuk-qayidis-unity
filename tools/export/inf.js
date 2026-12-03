// T1.7: "Müharibədən sonra" endless regions. The generator (__infRegion, seeded PRNG) must give the same region k
// in C#: same name, district, biome, seed, missions, stages, layout points. This writes the expected results for
// k = 1..N (default 30) in both languages -> data/export/inf/expected_{az,en}.json (the C# port's test vectors).
// Full built worlds of r1..r8 are in maps/r*/ (maps.js).   node inf.js [N]
const { open, write } = require('./lib.js');
const N = +process.argv[2] || 30;

(async () => {
  for (const lang of ['az', 'en']) {
    const { b, p } = await open({ lang });
    const r = await p.evaluate(N => {
      const add = __EXPEVAL('__infAdd'), out = [];
      for (let k = 1; k <= N; k++) {
        const m = add(k), o = {};
        for (const key of Object.keys(m)) { const v = m[key]; if (typeof v !== 'function') o[key] = v; }
        out.push(__SER(o, 10, { colors: 1 }));
      }
      return out;
    }, N);
    write(`inf/expected_${lang}.json`, { note: `__infRegion(k) for k=1..${N}, old game 2.9.16 (${lang}). Functions dropped.`, regions: r });
    console.log(lang, r.length, r.slice(0, 12).map(x => x.id + ' ' + x.name + ' [' + x.infBiome + (x.heavy ? ' heavy' : '') + '] ' + (x.missions || []).map(m => m.id).join(',')).join(' | '));
    await b.close();
  }
})();
