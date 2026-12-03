// T1.8: reference camera points + pictures of the old game (quality 'high', 1280x720, HUD hidden, first person).
// Per map, first run of the main mission (its tod): the start, then every stage point seen from 18 m before it
// (coming from the previous point), eye height 1.65 m, 4 degrees down. The same points (data/export/shots/points.json)
// are used later for the old-vs-Unity side-by-side pictures (T3.10).   node shots.js [mapIds...]
const fs = require('fs'), path = require('path');
const { open, write, start, OUT } = require('./lib.js');

(async () => {
  const want = process.argv.slice(2);
  const { b, p } = await open({ lang: 'az', w: 1280, h: 720, settings: { quality: 'high', view: 'fps' } });
  await p.addStyleTag({ content: '#hud,#touch,.hud,#minimap,#radio,#toast,#hint{display:none!important}' });
  const ids = want.length ? want : await p.evaluate(() => Object.keys(__EXP().dl).filter(k => k !== 'br'));
  const ptsAll = fs.existsSync(path.join(OUT, 'shots/points.json')) ? JSON.parse(fs.readFileSync(path.join(OUT, 'shots/points.json'))) : {};
  for (const id of ids) {
    if (!(await start(p, id, 'main'))) { console.log(id, 'NO START'); continue; }
    await p.waitForTimeout(1500);
    const pts = await p.evaluate(() => {
      const M = __S.mission, out = [], s = M.map.start, Z = __dbg.heightAt;
      const pt = i => { try { return M.stagePoint(i); } catch (e) { return null; } };
      const list = [{ x: s.x, z: s.z, yaw: s.yaw, tag: 'start' }];
      let prev = { x: s.x, z: s.z };
      for (let i = 0; i < (M.map.stages || []).length; i++) {
        const q = pt(i); if (!q || !isFinite(q.x)) continue;
        let dx = q.x - prev.x, dz = q.z - prev.z, L = Math.hypot(dx, dz) || 1; dx /= L; dz /= L;
        const cx = q.x - dx * 18, cz = q.z - dz * 18;
        // game yaw: camera looks along (-sin yaw, -cos yaw) (three.js YXZ, -z forward)
        list.push({ x: +cx.toFixed(2), z: +cz.toFixed(2), yaw: +Math.atan2(-dx, -dz).toFixed(4), tag: 'stage' + (i + 1), look: [+q.x.toFixed(2), +q.z.toFixed(2)] });
        prev = q;
      }
      return list.map(o => ({ ...o, y: +(Z(o.x, o.z) + 1.65).toFixed(2), pitch: -0.07 }));
    });
    const tod = await p.evaluate(() => __S.world.curIdx);
    const dir = path.join(OUT, 'shots', id); fs.mkdirSync(dir, { recursive: true });
    for (const q of pts) {
      await p.evaluate(q => { const S = __S, P = S.player; P.invulnUntil = S.time + 999; P.pos.set(q.x, q.y - 1.65, q.z); P.vel.set(0, 0, 0);
        P.yaw = q.yaw; P.pitch = q.pitch; for (const e of S.enemies) e.awareness = 0; window.__TS = 0.0001; }, q);
      await p.waitForTimeout(1200);
      await p.screenshot({ path: path.join(dir, q.tag + '.jpg'), quality: 82 });
    }
    await p.evaluate(() => { window.__TS = 1; });
    ptsAll[id] = { tod, fov: await p.evaluate(() => __S.camera.fov), points: pts };
    write(`shots/${id}/points.json`, ptsAll[id]);
    console.log(id, pts.length, 'shots, tod', tod);
    await p.evaluate(() => { try { __EXPEVAL('Tu()'); } catch (e) {} }); await p.waitForTimeout(500);
  }
  // merge every map's own points file (lanes may run in parallel)
  for (const d of fs.readdirSync(path.join(OUT, 'shots'))) { const f = path.join(OUT, 'shots', d, 'points.json');
    if (fs.existsSync(f)) ptsAll[d] = JSON.parse(fs.readFileSync(f)); }
  write('shots/points.json', ptsAll);
  await b.close();
})();
