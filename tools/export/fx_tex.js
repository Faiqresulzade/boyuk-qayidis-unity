// T3.8 the old particle textures that are drawn in code (canvas): qf() smoke (plumes and near smoke), Eg() fire, Yo() glow — written as PNG to
// data/export/fx/. Usage: node fx_tex.js
const fs = require('fs'), path = require('path');
const { open } = require('./lib.js');
(async () => {
  const { b, p } = await open({ lang: 'az', w: 320, h: 200 });
  const out = path.resolve(__dirname, '../../data/export/fx'); fs.mkdirSync(out, { recursive: true });
  for (const [name, expr] of [['smoke_far', 'qf()'], ['fire', 'Eg()'], ['glow', 'Yo("rgba(255,255,255,1)","rgba(255,255,255,0)")']]) {
    const url = await p.evaluate(e => { const t = __EXPEVAL(e); const im = t.image; const c = im.getContext ? im : (() => { const c = document.createElement('canvas'); c.width = im.width; c.height = im.height; c.getContext('2d').drawImage(im, 0, 0); return c })(); return c.toDataURL('image/png'); }, expr);
    fs.writeFileSync(path.join(out, name + '.png'), Buffer.from(url.split(',')[1], 'base64'));
    console.log(name, url.length);
  }
  await b.close();
})();
