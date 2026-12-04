// Endless-region generator vectors (release page, az + en): the parts of __infRegion(k) that are not in
// inf/expected_*.json because they are functions or internal — canonical layout C, world points P, the transform,
// roads, sight-line points, terrain height on a 21×21 grid (+ the landmarks), water, noise helpers.
// -> data/export/vectors/inf_region.json
const { open, write } = require('./lib.js');
const K = 30;
(async () => {
  const out = { note: 'old game 2.9.16 release page; heights h[i][j] at x = -300 + 30·j, z = -300 + 30·i', noise: null, regions: {} };
  for (const lang of ['az', 'en']) {
    const { b, p } = await open({ lang, rel: true });
    const r = await p.evaluate((K) => {
      const X = __EXPEVAL, reg = X('__infRegion'), rng = X('__iRng');
      const res = [];
      for (let k = 1; k <= K; k++) {
        const g = reg(k), t = g.terrain, h = [], w = [];
        for (let i = 0; i <= 20; i++) { const hr = [], wr = []; for (let j = 0; j <= 20; j++) { const x = -300 + 30 * j, z = -300 + 30 * i; hr.push(t.height(x, z)); wr.push(t.isWater ? (t.isWater(x, z) ? 1 : 0) : 0); } h.push(hr); w.push(wr); }
        const C = {}; for (const q in g.C) C[q] = g.C[q];
        res.push({ k, biome: g.infBiome, district: g.infDistrict, name: g.name, opTitle: g.opTitle, coords: g.coords, names: g.names,
          C, P: g.P, HV: g.HV, NEST: g.NEST, G1: g.G1, G2: g.G2, GR: g.GR, EB: g.EB, RD: g.RD,
          h, water: t.isWater ? w : null, lmH: g.landmarks.map(l => [l.id, t.height(l.x, l.z)]),
          noRock: [[g.P.B.x, g.P.B.z, t.noRock(g.P.B.x, g.P.B.z)], [0, 0, t.noRock(0, 0)]] });
      }
      const s = rng(12345), seq = []; for (let i = 0; i < 8; i++) seq.push(s());
      const zn = X('zn'), ki = X('ki'), fi = X('fi'), Nn = X('Nn'), pts = [[0, 0], [1.5, 2.25], [-3.7, 8.1], [123.456, -78.9], [0.3, 0.7], [-0.5, -0.5]];
      const noise = { rng12345: seq, zn: pts.map(([a, c]) => [a, c, zn(a, c)]), ki3: pts.map(([a, c]) => [a, c, ki(a, c)]), ki4: pts.map(([a, c]) => [a, c, ki(a, c, 4)]),
        fi: [[3, 4, 0, 0, 10, 5, fi(3, 4, 0, 0, 10, 5)], [30, 4, 0, 0, 10, 5, fi(30, 4, 0, 0, 10, 5)]],
        Nn: [[7, 3, 4, 0, 0, 10, 2, .9, Nn(7, 3, 4, 0, 0, 10, 2, .9)], [7, 3, 4, 0, 0, 10, 2, 1, Nn(7, 3, 4, 0, 0, 10, 2)]] };
      return { res, noise };
    }, K);
    out.regions[lang] = r.res; out.noise = r.noise;
    await b.close();
  }
  write('vectors/inf_region.json', out);
  const a = out.regions.az[0]; console.log(a.k, a.biome, a.name, a.coords, a.h[10][10], JSON.stringify(out.noise.rng12345.slice(0, 2)));
})();
