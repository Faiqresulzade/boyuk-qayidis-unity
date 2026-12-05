// T4.14 parity vectors for the hand grenade's flight (T4.6): the old zE() on Shusha after the main mission starts,
// 30 seeded throws (start, stage points, random spots; any direction, the player's throw speeds) stepped at 60 fps,
// positions every 6th frame until the fuse runs out.  node vectors_grenade.js -> data/export/vectors/grenade.json
const { open, write, start } = require('./lib.js');
(async () => {
  const { b, p } = await open({ lang: 'az', w: 640, h: 360 });
  if (!(await start(p, 'shusha', 'main', 'std'))) throw new Error('no start');
  await p.waitForTimeout(800);
  const res = await p.evaluate(() => __EXPEVAL(`(()=>{Dr=function(){};jg=function(){};oe=function(){};Er=function(){};
    const r=fn(777),W=x.map.world,R=v=>Math.round(v*1e6)/1e6,out=[],stub=()=>({position:{set(){}},rotation:{x:0,z:0}});
    const P=[[68,32],[-98.4,-4.2],[-111.8,-27.4],[-91.2,-83.5],[-58.8,-82.3],[2.4,-99],[40.3,-134.3],[52,-197]];
    for(let i=0;i<30;i++){let ox,oz;if(i<16){const q=P[i%P.length];ox=q[0]+(r()-.5)*6;oz=q[1]+(r()-.5)*6}else{ox=W.minX+r()*(W.maxX-W.minX);oz=W.minZ+r()*(W.maxZ-W.minZ)}
      const oy=Z(ox,oz)+1.55,yaw=r()*6.283,pit=(r()-.35)*.9,k=r()<.2?12:17,c=Math.cos(pit),ex=-Math.sin(yaw)*c,ey=Math.sin(pit),ez=-Math.cos(yaw)*c;
      const g={x:ox+ex*.5,y:oy+ey*.5-.1,z:oz+ez*.5,vx:ex*k,vy:ey*k+4,vz:ez*k,fuse:2.8,owner:"player",mesh:stub(),rest:!1,bounces:0,kind:"frag"};
      const s0={x:g.x,y:g.y,z:g.z,vx:g.vx,vy:g.vy,vz:g.vz};x.grenades.length=0;x.grenades.push(g);const path=[];let f=0;
      while(x.grenades.length&&f<400){zE(1/60);f++;if(f%6===0)path.push([R(g.x),R(g.y),R(g.z)])}
      out.push({s:[s0.x,s0.y,s0.z,s0.vx,s0.vy,s0.vz].map(R),frames:f,path,end:[R(g.x),R(g.y),R(g.z)],rest:g.rest,bounces:g.bounces})}
    return out})()`));
  write('vectors/grenade.json', { map: 'shusha', dt: 1 / 60, fuse: 2.8, throws: res });
  console.log('throws', res.length, 'rested', res.filter(t => t.rest).length, 'bounces', res.map(t => t.bounces).join(','));
  await b.close();
})();
