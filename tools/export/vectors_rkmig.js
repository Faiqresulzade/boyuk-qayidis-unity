// __rkMig (old 11-rank XP -> 2.9.x 19-rank XP) test vectors from the release page -> data/export/vectors/rkmig.json
const { open, write } = require('./lib.js');
(async () => {
  const { b, p } = await open({ lang: 'az', rel: true });
  const r = await p.evaluate(() => {
    const mig = __EXPEVAL('__rkMig'), E = __EXP(), xs = new Set([0, 1, 50, 99, 100, 101]);
    for (const t of E.__RKO) { xs.add(t); xs.add(t - 1); xs.add(t + 1); xs.add(t + 777); }
    for (let x = 0; x < 200000; x += 3137) xs.add(x);
    const cases = [...xs].filter(x => x >= 0).sort((a, b) => a - b).map(xp => [xp, mig({ xp }).xp]);
    return { RKO: E.__RKO, RKOM: E.__RKOM, cases, v2: mig({ xp: 1234, v: 2 }) };
  });
  write('vectors/rkmig.json', r);
  console.log(r.cases.length, 'cases', r.RKO.length, 'old ranks');
  await b.close();
})();
