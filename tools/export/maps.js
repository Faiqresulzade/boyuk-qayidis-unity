// T1.2 + T1.3: maps and missions of the old game, as the game itself builds them.
//   node maps.js                 -> every map in dl (campaign, special, r1..rN inf regions currently listed)
//   node maps.js shusha mil      -> only these maps
// Output (data/export/maps/<id>/):
//   def_az.json / def_en.json : the map definition (texts, stages, missions, tod, facts...), functions as {$fn}
//   world.json                : built world: houses, walls(+holes), collision boxes, cover points, trees, labels,
//                               minimap rects, spots, posts, loot spots, water/height grid headers, graffiti/damage
//   height.f32                : terrain height grid (zr), little-endian float32, w*d, row = z
//   walk.u8 / water.u8        : walkability grid (pi.block) and water mask on the height grid
//   geo.bin + geo.json        : static geometry of the map group (see geo.js -> glb)
//   mission_<id>[@night|@sniper].json : per mission (campaign main also in the two variants): base spawn units (before __more), crates, items, flags, mines,
//                               wounded, convoy path, stage points, enemies at start, vehicles, air, tod, rain
const fs = require('fs'), path = require('path');
const { open, write, start } = require('./lib.js');

const PAGE_GEO = `window.__GEO=function(root){const meshes=[],bufs=[];let off=0;
 const add=a=>{const b=new Uint8Array(a.buffer,a.byteOffset,a.byteLength);bufs.push(b);const o=off;off+=b.byteLength;const pad=(4-off%4)%4;if(pad){bufs.push(new Uint8Array(pad));off+=pad}return [o,b.byteLength]};
 root.updateMatrixWorld(true);
 root.traverse(m=>{if(!m.isMesh||!m.geometry)return;let hv=false;for(let q=m;q&&q!==root;q=q.parent)if(!q.visible)hv=true;const g=m.geometry,P=g.attributes.position;if(!P)return;
  const rec={name:m.name||'',path:[],n:P.count,inst:0,hidden:hv};let q=m;while(q&&q!==root){rec.path.unshift(q.name||q.type);q=q.parent}
  const toF=a=>{const o=new Float32Array(a.count*a.itemSize);for(let i=0;i<a.count;i++)for(let k=0;k<a.itemSize;k++)o[i*a.itemSize+k]=a.getComponent?a.getComponent(i,k):a.array[i*a.itemSize+k];return o};
  rec.pos=add(toF(P));if(g.attributes.color)rec.col=[...add(toF(g.attributes.color)),g.attributes.color.itemSize];
  if(g.attributes.uv)rec.uv=add(toF(g.attributes.uv));
  if(g.index)rec.idx=add(new Uint32Array(g.index.array));
  rec.mw=Array.from(m.matrixWorld.elements);
  const mats=Array.isArray(m.material)?m.material:[m.material];
  rec.mat=mats.map(t=>t?{type:t.type,name:t.name||'',color:t.color?'#'+t.color.getHexString():null,map:!!t.map,mapName:t.map&&(t.map.name||t.map.image&&t.map.image.src&&t.map.image.src.slice(0,60))||null,vc:!!t.vertexColors,transparent:!!t.transparent,opacity:t.opacity,side:t.side,alphaTest:t.alphaTest||0}:null);
  rec.groups=g.groups&&g.groups.length?g.groups.map(x=>[x.start,x.count,x.materialIndex]):null;
  if(m.isInstancedMesh){rec.inst=m.count;rec.im=add(new Float32Array(m.instanceMatrix.array.slice(0,m.count*16)));
   if(m.instanceColor)rec.ic=add(new Float32Array(m.instanceColor.array.slice(0,m.count*3)))}
  meshes.push(rec)});
 const all=new Uint8Array(off);let o=0;for(const b of bufs){all.set(b,o);o+=b.byteLength}
 let s='';const C=0x8000;for(let i=0;i<all.length;i+=C)s+=String.fromCharCode.apply(null,all.subarray(i,i+C));
 return {meshes,b64:btoa(s)}};`;

const b64buf = s => Buffer.from(s, 'base64');

async function worldOf(p) {
  return p.evaluate(() => {
    const E = __EXP(), S = __S, C = S.city, M = S.mission, W = __SER;
    const boxes = E.wl || [], bid = new Map(boxes.map((b, i) => [b, i]));
    const box = b => b ? bid.has(b) ? bid.get(b) : W(b, 2) : null;
    const houses = (C.houses || []).map(h => { const o = W({ ...h, box: undefined }, 6); o.box = box(h.box); return o; });
    const z = E.zr || {}, pi = E.pi || {};
    // water mask on the height grid
    let water = null;
    if (z.data && z.w) { water = new Uint8Array(z.w * z.d); let any = 0;
      for (let j = 0; j < z.d; j++) for (let i = 0; i < z.w; i++) { const v = __EXPF.water(z.x0 + i, z.z0 + j) ? 1 : 0; water[j * z.w + i] = v; any |= v; }
      if (!any) water = null; }
    const enc = a => { if (!a) return null; const u = new Uint8Array(a.buffer, a.byteOffset, a.byteLength);
      let s = ''; for (let i = 0; i < u.length; i += 0x8000) s += String.fromCharCode.apply(null, u.subarray(i, i + 0x8000)); return btoa(s); };
    const gw = (E.__gw || []).map(r => W({ ...r, mat: r.mat ? (r.mat.name || r.mat.type || 'mat') : null }, 4));
    // graffiti / damage decals live outside the map group
    const deco = []; S.scene.traverse(m => { if (m.isMesh && (m.name === 'gfx' || m.name === 'dmg')) { const g = m.geometry;
      deco.push({ name: m.name, verts: g.attributes.position.count, inst: m.isInstancedMesh ? m.count : 0,
        mat: m.material && (m.material.map && m.material.map.name || m.material.name || '') }); } });
    return {
      id: S.map && S.map.id, hbounds: E.Kr && E.Kr.hbounds ? W(E.Kr.hbounds) : null,
      height: z.data ? { x0: z.x0, z0: z.z0, w: z.w, d: z.d, cs: 1, b64: enc(z.data) } : null,
      walk: pi.block ? { x0: pi.x0, z0: pi.z0, cs: pi.cs, w: pi.w, d: pi.d, b64: enc(pi.block) } : null,
      water: water ? { b64: enc(water) } : null,
      boxes: boxes.map(b => ({ min: [b.minX, b.minY, b.minZ].map(v => +v.toFixed(3)), max: [b.maxX, b.maxY, b.maxZ].map(v => +v.toFixed(3)),
        cover: b.cover || null, solid: !!b.solid, nav: !!b.nav, mat: b.mat || null, house: b.house != null ? (typeof b.house === 'object' ? (C.houses || []).indexOf(b.house) : b.house) : null,
        kids: b.kids ? b.kids.length : 0 })),
      houses, walls: gw,
      cover: (C.coverPoints || []).map(c => ({ x: c.x, z: c.z, nx: c.nx, nz: c.nz, low: !!c.low, px: c.px, pz: c.pz, box: box(c.box) })),
      trees: W(C.trees || []), labels: (C.labels || []).map(l => W({ text: l.text, sub: l.sub, x: l.x, y: l.y, z: l.z, sx: l.sx, sy: l.sy, small: l.small, near: l.near, far: l.far })),
      minimap: W(C.minimap || []), spots: W(C.spots || {}), wire: W(C.wire || [], 4), hogs: W(C.hogs || [], 4),
      lootSpots: W(C.lootSpots || []), posts: W(C.postList || []), clear: W(C.clear || [], 4),
      world: { mtY: S.world.mtY, fogFar: S.world.fogFar, baseFar: S.world.__baseFar },
      deco, coverPointsGame: (S.coverPoints || []).length,
    };
  });
}

async function missionOf(p) {
  return p.evaluate(() => {
    const S = __S, M = S.mission, W = __SER;
    const strip = o => { if (!o || typeof o !== 'object') return o; const r = {};
      for (const [k, v] of Object.entries(o)) { if (v && (v.isObject3D || v.isMaterial)) continue; r[k] = v; } return r; };
    const pts = []; for (let i = 0; i < (M.map.stages || []).length; i++) { try { pts.push(W(M.stagePoint(i))); } catch (e) { pts.push(null); } }
    const enemyOut = e => W({ id: e.id, group: e.group, role: e.role, role2: e.role2, at: e.at, static: e.static, fixedY: e.fixedY,
      garrison: e.garrison, home: e.home, patrol: e.patrol, wave: e.wave, pers: e.pers, pos: e.pos, yaw: e.yaw, health: e.health,
      grenades: e.grenades, mag: e.mag, state: e.state, allyAtk: e.allyAtk }, 5);
    const vehOut = v => { if (!v) return null; const o = {}; for (const k of Object.keys(v)) { const x = v[k];
      if (x == null || typeof x === 'number' || typeof x === 'string' || typeof x === 'boolean') o[k] = x;
      else if (x.isVector3) o[k] = W(x); } return o; };
    return {
      mapId: S.map.id, mid: S.map.mid, variant: S.variant || 'std', diff: S.diffKey,
      tod: S.world.curIdx, rain: S.world.rainAmt, start: W(M.map.start), lend: W(M.map.lend),
      stages: W(M.map.stages, 8), stagePoints: pts, victory: W(M.map.victory),
      units: W((M.units || []).map(u => ({ group: u.group, total: u.total, cx: u.cx, cz: u.cz, r: u.r, spawned: u.spawned, list: u.list, reserve: u.reserve })), 8),
      enemies: S.enemies.map(enemyOut),
      crates: (M.crates || []).map(c => W(strip(c), 5)), items: (M.items || []).map(c => W(strip(c), 4)),
      flags: W((M.flags || []).map(strip), 4), raise: W(M.raise, 4), mines: W((M.mines || []).map(strip), 4),
      wounded: W(M.wounded, 4), depots: W(Object.fromEntries(Object.entries(M.depots || {}).map(([k, v]) => [k, strip(v)])), 4),
      checkpoint: W(M.checkpoint), charges: W((M.charges || []).map(strip), 4), staff: W((M.staff || []).map(strip), 4),
      piles: W((M.piles || []).map(strip), 4), lootMarks: W((M.lootMarks || []).map(strip), 4),
      convoy: M.convoy ? W({ P: M.convoy.P && { L: M.convoy.P.L, pts: M.convoy.P.pts || M.convoy.P.p || null }, s: M.convoy.s, n: M.convoy.n }, 5) : null,
      fsq: M.fsq ? W({ P: M.fsq.P && { L: M.fsq.P.L, pts: M.fsq.P.pts || M.fsq.P.p || null } }, 5) : null,
      timer: M.timer, alarm: M.alarm, q: W(M.q, 3), veh: W(Object.keys(M.veh || {})),
      vehicles: (S.vehicles || []).map(vehOut), air: (S.air || []).map(vehOut),
      squad: S.psq ? S.psq.m.map(a => ({ name: a.name, x: a.x, z: a.z })) : null,
      player: { pos: W(S.player.pos), yaw: S.player.yaw, health: S.player.health, maxHealth: S.player.maxHealth },
    };
  });
}

(async () => {
  const want = process.argv.slice(2);
  const { b, p } = await open({ lang: 'az', w: 960, h: 540 });
  await p.evaluate(PAGE_GEO);
  // __more adds random extra soldiers per difficulty/squad (formula ported to C#): export the base lists.
  const moreOff = await p.evaluate(() => { try { __EXPEVAL('__more=function(U){}'); return true; } catch (e) { return String(e); } });
  const ids = await p.evaluate(() => { try { __EXPEVAL('__infSync()'); } catch (e) {} return Object.keys(__EXP().dl); });
  const list = want.length ? want : ids;
  console.log('maps', list.length, list.join(' '), 'moreOff', moreOff);
  const log = [];
  for (const id of list) {
    const t0 = Date.now();
    const dir = `maps/${id}/`;
    const mis = await p.evaluate(id => { const m = __EXP().dl[id]; return __EXPEVAL('Q3')(m).map(x => x.id); }, id);
    // definition in both languages comes from defs.js (needs the en page); here only az
    if (!process.env.VARIANTS_ONLY) write(dir + 'def_az.json', await p.evaluate(id => __SER(__EXP().dl[id], 14, { colors: 1 }), id));
    let worldDone = !!process.env.VARIANTS_ONLY;
    // campaign maps: the main mission also has the 'night' and 'sniper' variants (__varMap), opened after the main win
    const isCamp = await p.evaluate(id => { const m = __EXP().dl[id]; return !m.special && !m.inf; }, id);
    const runs = (process.env.VARIANTS_ONLY ? [] : mis.map(m => [m, null])).concat(isCamp ? [['main', 'night'], ['main', 'sniper']] : []);
    for (const [mid, variant] of runs) {
      const ok = await start(p, id, mid, variant || 'std');
      if (!ok) { log.push({ id, mid, variant, res: 'no-start', errs: p.errs.slice(-3) }); console.log(id, mid, variant, 'NO START'); continue; }
      await p.waitForTimeout(800);
      if (!worldDone) {
        const w = await worldOf(p);
        const outDir = path.join(require('./lib.js').OUT, dir);
        fs.mkdirSync(outDir, { recursive: true });
        for (const k of ['height', 'walk', 'water']) if (w[k]) { fs.writeFileSync(path.join(outDir, k === 'height' ? 'height.f32' : k + '.u8'), b64buf(w[k].b64)); delete w[k].b64; }
        write(dir + 'world.json', w);
        const g = await p.evaluate(() => __GEO(__S.mapGroup));
        fs.writeFileSync(path.join(outDir, 'geo.bin'), b64buf(g.b64));
        write(dir + 'geo.json', g.meshes);
        await p.screenshot({ path: path.join(outDir, 'shot_start.jpg'), quality: 70 });
        worldDone = true;
      }
      const m = await missionOf(p);
      write(dir + `mission_${mid}${variant ? '@' + variant : ''}.json`, m);
      log.push({ id, mid, variant, res: 'ok', enemies: m.enemies.length, units: m.units.length, stages: (m.stages || []).length });
      console.log(id, mid, variant || '', 'ok', m.enemies.length, 'enemies', (m.stages || []).length, 'stages');
      await p.evaluate(() => { try { __EXPEVAL('Tu()'); } catch (e) {} }); await p.waitForTimeout(500);
    }
    console.log(id, 'done', Math.round((Date.now() - t0) / 1000) + 's');
  }
  write(`maps/_log_${want.length ? want.join('_') : 'all'}.json`, { log, errs: p.errs });
  await b.close();
})();
