// T4.14 parity vectors for the gun handling (T4.4): the old player.update() with updateWeapons() + fire() on a flat empty
// world, Math.random seeded with the game's own fn(seed), effects stubbed (tracer, flash light, casing sprite, impacts,
// sounds, viewmodel), the hitscan trace replaced by a recorder of the shot direction.
//   node vectors_gun.js -> data/export/vectors/player_gun.json
const { open, write, start } = require('./lib.js');

const SCEN = [
  { id: 'auto_hip', frames: 90, wi: 0, fire: [0, 90] },
  { id: 'auto_hip_touch', frames: 90, wi: 0, fire: [0, 90], touch: 1 },
  { id: 'auto_walk', frames: 90, wi: 0, fire: [0, 90], keys: { KeyW: 1 } },
  { id: 'auto_crouch', frames: 90, wi: 0, fire: [0, 90], crouch: 1 },
  { id: 'auto_prone', frames: 150, wi: 0, fire: [60, 150], prone: 1 },
  { id: 'auto_ads', frames: 90, wi: 0, fire: [20, 90], ads: 1 },
  { id: 'semi_pistol_hold', frames: 60, wi: 1, fire: [0, 60] },
  { id: 'semi_pistol_taps', frames: 90, wi: 1, taps: [0, 12, 24, 36, 48, 60, 72] },
  { id: 'empty_autoreload', frames: 360, wi: 0, mag: 3, fire: [0, 30] },
  { id: 'reload_key', frames: 200, wi: 0, mag: 17, reloadAt: 5 },
  { id: 'switch_fire', frames: 90, wi: 0, switchAt: 2, fire: [10, 90] },
  { id: 'holster_fire', frames: 90, wi: 0, holster: 1, fire: [5, 90] },
  { id: 'jump_fire', frames: 60, wi: 0, fire: [8, 40], jump: 1 },
];

(async () => {
  const { b, p } = await open({ lang: 'az', w: 640, h: 360 });
  if (!(await start(p, 'shusha', 'main', 'std'))) throw new Error('no start');
  await p.waitForTimeout(800);
  const out = await p.evaluate(SCEN => {
    __EXPEVAL(`ve=function(){return 0};ro=function(){return 0};uv=function(){return {dx:0,dz:0,m:0}};Ta=function(){return false};
      zH=function(){return false};Ig=function(){};Ev=function(){return null};oe=function(){};Er=function(){};
      Xa=function(){};oo=function(){};dT=function(){};Fd=function(){};
      vE=function(u,a,t){window.__SHOTS.push([a.x,a.y,a.z]);return {x:u.x+a.x*100,y:u.y+a.y*100,z:u.z+a.z*100}}`);
    const S = __S, P = S.player, W = S.map.world, fn = __EXPEVAL('fn');
    Object.assign(W, { minX: -1e5, maxX: 1e5, minZ: -1e5, maxZ: 1e5 });
    S.vehicleBlock = null; if (S.city) S.city.houses = [];
    S.mode = 'playing'; S.shake = 0;
    P.vmu.shot = () => {}; P.vmu.update = () => {}; P.vmu.muzzleOf = () => ({ getWorldPosition: v => v.set(0, 0, 0) });
    P.vmu.muzzleNDC = () => false; P.vmu.sightNDC = () => false; P.updateLaser = () => {};
    P.muzzleLight = { position: { set() {} }, intensity: 0 };
    P.vmFlash = { position: { copy() {} }, material: { rotation: 0 }, scale: { set() {} } };
    const R = v => Math.round(v * 1e7) / 1e7, dt = 1 / 60, rnd0 = Math.random;
    const res = {};
    for (const sc of SCEN) {
      Math.random = fn(12345);
      S.touch = !!sc.touch;                       // desktop unless the scenario says phone (recoil x.5 there)
      window.__SHOTS = [];
      P.spawn(0, 0, 0);
      P.keys = {}; P.mouse = { l: false, r: false }; P.analog = null; P.crouch = !!sc.crouch; P.prone = !!sc.prone;
      P.crouchT = sc.crouch ? 1 : 0; P.proneT = sc.prone ? 1 : 0; P.adsT = 0; P.leanT = 0; P.lean = 0; P.fatigue = 0; P.bob = 0; P.stepAcc = 0;
      P.holstered = !!sc.holster; P.reloadT = 0; P.switchT = 0; P.knifeT = 0; P.throwT = 0; P.canJump = true; P.landT = 0;
      P.fireCd = 0; P.spreadHeat = 0; P.kick = 0; P.recoilP = 0; P.firedThisPress = false; P.fireLock = false; P.grenReady = null; P.shotN = 0;
      P.pitch = 0; P.yaw = 0; P.pw = 'rifle'; P.wi = sc.wi;
      P.ammo[0] = { mag: 30, reserve: 150 }; P.ammo[1] = { mag: 12, reserve: 60 };
      if (sc.mag != null) P.ammo[sc.wi].mag = sc.mag;
      const frames = [];
      for (let f = 0; f < sc.frames; f++) {
        const k = {};
        if (sc.keys) for (const key of Object.keys(sc.keys)) k[key] = true;
        if (sc.jump && f === sc.jump - 1) k.Space = true;
        P.keys = k;
        P.mouse.r = !!sc.ads;
        P.mouse.l = !!(sc.fire && f >= sc.fire[0] && f < sc.fire[1]) || !!(sc.taps && sc.taps.includes(f));
        if (sc.reloadAt === f) P.startReload();
        if (sc.switchAt === f) P.switchTo(1);
        S.time += dt;
        const n0 = __SHOTS.length;
        P.update(dt);
        frames.push({ f, mag: P.am.mag, res: P.am.reserve, wi: P.wi, cd: R(P.fireCd), rl: R(P.reloadT), sw: R(P.switchT), heat: R(P.spreadHeat),
          rp: R(P.recoilP), pitch: R(P.pitch), yaw: R(P.yaw), hol: P.holstered ? 1 : 0, ads: R(P.adsT),
          shots: __SHOTS.slice(n0).map(a => a.map(R)) });
      }
      res[sc.id] = { input: sc, frames };
    }
    Math.random = rnd0; S.touch = true;
    return res;
  }, SCEN);
  write('vectors/player_gun.json', { dt: 1 / 60, seed: 12345, note: 'old player.update() + fire() on a flat empty world, Math.random = fn(12345) (vectors_gun.js)', scenarios: out });
  for (const [id, r] of Object.entries(out)) { const n = r.frames.reduce((a, f) => a + f.shots.length, 0), l = r.frames[r.frames.length - 1]; console.log(id, 'shots', n, 'mag', l.mag, 'res', l.res, 'pitch', l.pitch); }
  await b.close();
})();
