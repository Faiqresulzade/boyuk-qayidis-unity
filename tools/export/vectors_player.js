// T4.14 parity vectors for the player's movement (T4.1): the old player's own update() on a flat, empty world.
//   node vectors_player.js -> data/export/vectors/player_motor.json
// The world functions the old update() calls are replaced for the run (flat ground at 0, no boxes, no water / wire,
// no slopes, no walls for lean), so the numbers are the motor alone: speeds, acceleration, eye heights, jump, gravity,
// fall damage, regen, ADS / crouch / prone factors. dt = 1/60; frames are sampled every 3rd frame.
const { open, write, start } = require('./lib.js');

const SCEN = [
  { id: 'walk', frames: 150, keys: { KeyW: 1 } },
  { id: 'back', frames: 90, keys: { KeyS: 1 } },
  { id: 'strafe_stop', frames: 120, keys: { KeyD: 1 }, release: 60 },
  { id: 'diag', frames: 120, keys: { KeyW: 1, KeyD: 1 } },
  { id: 'sprint', frames: 150, keys: { KeyW: 1, ShiftLeft: 1 } },
  { id: 'crouch', frames: 150, keys: { KeyW: 1 }, crouch: 1 },
  { id: 'prone', frames: 240, keys: { KeyW: 1 }, prone: 1 },
  { id: 'ads', frames: 120, keys: { KeyW: 1 }, ads: 1 },
  { id: 'holster', frames: 120, keys: { KeyW: 1 }, holster: 1 },
  { id: 'analog', frames: 120, analog: { x: 0.3, y: 0.4, mag: 0.5 } },
  { id: 'yaw', frames: 120, keys: { KeyW: 1 }, yaw: 0.7 },
  { id: 'jump', frames: 60, jump: 1 },
  { id: 'jump_run', frames: 90, keys: { KeyW: 1 }, jump: 20 },
  { id: 'fall12', frames: 120, fall: 12 },
  { id: 'fall6', frames: 90, fall: 6 },
  { id: 'regen', frames: 600, hurt: 70 },
];

(async () => {
  const { b, p } = await open({ lang: 'az', w: 640, h: 360 });
  if (!(await start(p, 'shusha', 'main', 'std'))) throw new Error('no start');
  await p.waitForTimeout(800);
  const out = await p.evaluate(SCEN => {
    // a flat, empty world for the motor alone
    __EXPEVAL(`ve=function(){return 0};ro=function(){return 0};uv=function(){return {dx:0,dz:0,m:0}};Ta=function(){return false};
      zH=function(){return false};Ig=function(){};Ev=function(){return null};oe=function(){};Er=function(){}`);
    const S = __S, P = S.player, W = S.map.world;
    Object.assign(W, { minX: -1e5, maxX: 1e5, minZ: -1e5, maxZ: 1e5 });
    S.vehicleBlock = null; if (S.city) S.city.houses = [];
    S.mode = 'playing';
    const R = v => Math.round(v * 1e6) / 1e6, dt = 1 / 60;
    const res = {};
    for (const sc of SCEN) {
      P.spawn(0, 0, sc.yaw || 0);
      P.keys = {}; P.mouse = { l: false, r: false }; P.analog = null; P.crouch = !!sc.crouch; P.prone = !!sc.prone;
      P.crouchT = 0; P.proneT = 0; P.adsT = 0; P.leanT = 0; P.lean = 0; P.fatigue = 0; P.bob = 0; P.stepAcc = 0;
      P.holstered = !!sc.holster; P.reloadT = 0; P.switchT = 0; P.knifeT = 0; P.throwT = 0; P.canJump = true; P.landT = 0;
      P.invulnUntil = -1; P.health = P.maxHealth;
      if (sc.hurt) { P.health = P.maxHealth - sc.hurt; P.lastDmg = S.time; }
      if (sc.fall) { P.pos.y = sc.fall; P.onGround = false; P.fallStartY = sc.fall; P.vel.y = 0; }
      const frames = [];
      for (let f = 0; f < sc.frames; f++) {
        const k = {};
        if (sc.keys && !(sc.release && f >= sc.release)) for (const key of Object.keys(sc.keys)) k[key] = true;
        if (sc.jump && f === sc.jump - 1) k.Space = true;
        P.keys = k;
        P.mouse.r = !!sc.ads;
        if (sc.analog) P.analog = { x: sc.analog.x, y: sc.analog.y, mag: sc.analog.mag };
        S.time += dt;
        P.update(dt);
        if (f % 3 === 2 || f === sc.frames - 1)
          frames.push({ f, x: R(P.pos.x), y: R(P.pos.y), z: R(P.pos.z), vx: R(P.vel.x), vy: R(P.vel.y), vz: R(P.vel.z),
            eye: R(P.eyeH), g: P.onGround ? 1 : 0, sp: P.sprinting ? 1 : 0, hp: R(P.health), ads: R(P.adsT), cr: R(P.crouchT), pr: R(P.proneT),
            bob: R(P.bob), fat: R(P.fatigue || 0) });
      }
      res[sc.id] = { input: sc, frames };
    }
    return res;
  }, SCEN);
  write('vectors/player_motor.json', { dt: 1 / 60, note: 'old player.update() on a flat empty world (vectors_player.js)', scenarios: out });
  for (const [id, r] of Object.entries(out)) { const l = r.frames[r.frames.length - 1]; console.log(id, 'end', l.x, l.y, l.z, 'hp', l.hp, 'eye', l.eye); }
  await b.close();
})();
