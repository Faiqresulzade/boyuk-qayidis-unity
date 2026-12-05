// T4.14 parity vectors for the bullet ray (T4.4): the old ao() — boxes (X_), rock ellipsoids, tree trunks, terrain march —
// on Shusha after the main mission starts, 400 seeded rays from eye height at the start and every stage point plus random
// map points, in all directions, 300 m.  node vectors_bullet.js -> data/export/vectors/bullet_ray.json
const { open, write, start } = require('./lib.js');
(async () => {
  const { b, p } = await open({ lang: 'az', w: 640, h: 360 });
  if (!(await start(p, 'shusha', 'main', 'std'))) throw new Error('no start');
  await p.waitForTimeout(800);
  const rays = await p.evaluate(() => __EXPEVAL(`(()=>{const r=fn(4242),W=x.map.world,out=[],R=v=>Math.round(v*1e6)/1e6;
    for(let i=0;i<400;i++){const ox=W.minX+r()*(W.maxX-W.minX),oz=W.minZ+r()*(W.maxZ-W.minZ),oy=Z(ox,oz)+.3+r()*2.2;
      const yaw=r()*6.283,pit=(r()-.6)*.5,c=Math.cos(pit),dx=-Math.sin(yaw)*c,dy=Math.sin(pit),dz=-Math.cos(yaw)*c;
      const h=ao(ox,oy,oz,dx,dy,dz,300);
      out.push({o:[R(ox),R(oy),R(oz)],d:[R(dx),R(dy),R(dz)],hit:h?{t:R(h.t),terrain:!!h.terrain,n:h.n.map(R),mat:h.terrain?null:(h.box&&h.box.mat)||null,ray:!!(h.box&&h.box.ray)}:null})}
    return out})()`));
  write('vectors/bullet_ray.json', { map: 'shusha', len: 300, rays });
  const hit = rays.filter(r => r.hit), ter = hit.filter(r => r.hit.terrain).length, ry = hit.filter(r => r.hit.ray).length;
  console.log('rays', rays.length, 'hit', hit.length, 'terrain', ter, 'box', hit.length - ter, 'of them rock/tree', ry);
  await b.close();
})();
