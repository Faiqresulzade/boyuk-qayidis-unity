// T3.8 graffiti as the old game placed and drew them (__gfxPlace): per mission, on house walls facing the start and the
// stages, the mission's names (__NAMES) first, then the spray words (GENCE, ISI 052 …); each a canvas texture on a
// plane. This starts every mission, reads the placed planes (__gfxM) and their canvases (downscaled to ≤ 512 px wide)
// and writes maps/<id>/gfx.json { missionId: [{ word, x, y, z, ry, w, h, png }] } (old coordinates; plane w × h m,
// facing rotation.y = ry, centre at x, y, z) + the images once each under gfx/<hash>.png.
// Usage: node gfx.js [mapId ...]
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const { open, start, write, OUT } = require('./lib.js');

(async () => {
  const want = process.argv.slice(2);
  const { b, p } = await open({ lang: 'az', w: 640, h: 360 });
  const ids = await p.evaluate(() => { try { __EXPEVAL('__infSync()'); } catch (e) {} return Object.keys(__EXP().dl); });
  const list = want.length ? want : ids;
  fs.mkdirSync(path.join(OUT, 'gfx'), { recursive: true });
  let nImg = 0, nNew = 0;
  for (const id of list) {
    const mids = await p.evaluate(id => __EXPEVAL('Q3')(__EXP().dl[id]).map(m => m.id), id);
    const out = {};
    for (const mid of mids) {
      const ok = await start(p, id, mid, 'std');
      if (!ok) { console.log(id, mid, 'NO START'); continue; }
      const g = await p.evaluate(() => __EXPEVAL(`(()=>{const M=typeof __gfxM!=='undefined'?__gfxM:[];return M.map(m=>{
          const img=m.material&&m.material.map&&m.material.map.image;let png=null;
          if(img&&img.width){const k=Math.min(1,512/img.width),c=document.createElement('canvas');c.width=Math.max(1,Math.round(img.width*k));
            c.height=Math.max(1,Math.round(img.height*k));c.getContext('2d').drawImage(img,0,0,c.width,c.height);png=c.toDataURL('image/png')}
          return {word:m.userData.word,x:m.position.x,y:m.position.y,z:m.position.z,ry:m.rotation.y,
                  w:m.geometry.parameters.width,h:m.geometry.parameters.height,png}})})()`));
      out[mid] = g.map(e => {
        let file = null;
        if (e.png) {
          const buf = Buffer.from(e.png.split(',')[1], 'base64');
          file = crypto.createHash('sha1').update(buf).digest('hex').slice(0, 12) + '.png';
          const fp = path.join(OUT, 'gfx', file);
          if (!fs.existsSync(fp)) { fs.writeFileSync(fp, buf); nNew++; }
          nImg++;
        }
        const R = v => Math.round(v * 1e4) / 1e4;
        return { word: e.word, x: R(e.x), y: R(e.y), z: R(e.z), ry: R(e.ry), w: R(e.w), h: R(e.h), png: file };
      });
      console.log(id, mid, out[mid].length, 'graffiti');
      await p.evaluate(() => { try { __EXPEVAL('Tu()'); } catch (e) {} }); await p.waitForTimeout(300);
    }
    write(`maps/${id}/gfx.json`, JSON.stringify(out));
  }
  console.log('images', nImg, 'new files', nNew);
  await b.close();
})();
