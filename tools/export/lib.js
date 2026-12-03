// Shared helpers for the old-game export (Faz 1). Node + playwright-core + headless Chromium (SwiftShader).
// Paths can be overridden: PW_CORE (playwright-core dir), PW_CHROME (chrome binary), BQ_PAGES (dir with game213exp*.html).
const fs = require('fs'), path = require('path');

function findPw() {
  const c = [process.env.PW_CORE, '/opt/node-tools/node_modules/playwright-core', '/opt/npm-tools/node_modules/playwright-core',
    path.join(process.env.HOME || '', '.npm-global/lib/node_modules/@playwright/mcp/node_modules/playwright-core')];
  for (const p of c) if (p && fs.existsSync(p)) return require(p);
  throw new Error('playwright-core not found (set PW_CORE)');
}
function findChrome() {
  if (process.env.PW_CHROME) return process.env.PW_CHROME;
  const root = '/opt/pw-browsers';
  for (const d of fs.existsSync(root) ? fs.readdirSync(root) : []) {
    const p = path.join(root, d, 'chrome-linux64/chrome');
    if (/^chromium-\d+$/.test(d) && fs.existsSync(p)) return p;
  }
  throw new Error('chromium not found (set PW_CHROME)');
}
const PAGES = process.env.BQ_PAGES || '/root/bq/t2';
const OUT = process.env.BQ_OUT || path.resolve(__dirname, '../../data/export');

async function open({ lang = 'az', w = 640, h = 360, settings = {}, rel = false } = {}) {
  const pw = findPw();
  const b = await pw.chromium.launch({ executablePath: findChrome(),
    args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const ctx = await b.newContext({ viewport: { width: w, height: h } });
  await ctx.addInitScript(st => {
    localStorage.setItem('bq_settings', JSON.stringify(Object.assign({ quality: 'low', v: 9, marks: false }, st)));
    localStorage.setItem('bq_tut', '1');
    localStorage.setItem('bq_dy', JSON.stringify({ v: 1, streak: 1, got: new Date().toISOString().slice(0, 10) }));
  }, settings);
  const p = await ctx.newPage();
  p.errs = [];
  p.on('pageerror', e => p.errs.push(String(e.message).slice(0, 200)));
  await p.goto('file://' + path.join(PAGES, `game213${rel ? 'rel' : 'exp'}${lang}.html`));
  for (let i = 0; i < 180 && !(await p.evaluate(() => !!(window.__S && __S.player && window.__EXP))); i++) await p.waitForTimeout(1000);
  await p.addStyleTag({ content: '#dy-box,#dy-toast{display:none!important}' });
  await p.evaluate(SER_SRC);
  return { b, ctx, p };
}

// Serializer that runs in the page: plain data only. Functions -> {"$fn":name}, THREE objects / DOM skipped,
// typed arrays -> arrays, Map/Set -> objects/arrays, cycles -> {"$ref":path}.
const SER_SRC = `window.__SER=function(v,maxD,opt){opt=opt||{};const seen=new Map();maxD=maxD||12;
 const skip=o=>o&&(o.isObject3D||o.isMaterial||o.isTexture||o.isBufferGeometry||o.isBufferAttribute||o.isColor&&!opt.colors||
  (typeof Node!=='undefined'&&o instanceof Node)||(typeof Window!=='undefined'&&o instanceof Window)||o instanceof CanvasRenderingContext2D||
  (typeof AudioNode!=='undefined'&&o instanceof AudioNode)||(typeof AudioBuffer!=='undefined'&&o instanceof AudioBuffer)||
  (typeof HTMLCanvasElement!=='undefined'&&o instanceof HTMLCanvasElement));
 const r4=x=>typeof x==='number'?(isFinite(x)?Math.round(x*1e4)/1e4:String(x)):x;
 const f=(o,d,p)=>{if(o==null||typeof o==='boolean'||typeof o==='string')return o;if(typeof o==='number')return r4(o);
  if(typeof o==='function')return opt.fnSrc?{$fn:o.name||'',src:String(o).slice(0,opt.fnSrc)}:{$fn:o.name||''};
  if(typeof o!=='object')return String(o);
  if(o.isColor)return '#'+o.getHexString();
  if(skip(o))return {$skip:o.constructor&&o.constructor.name||'obj',name:o.name||undefined};
  if(seen.has(o))return {$ref:seen.get(o)};if(d>maxD)return {$deep:1};seen.set(o,p);
  if(ArrayBuffer.isView(o))return Array.from(o,r4);
  if(o instanceof Map){const r={};for(const[k,v]of o)r[String(k)]=f(v,d+1,p+'.'+k);return {$map:r}}
  if(o instanceof Set)return {$set:[...o].map((v,i)=>f(v,d+1,p+'['+i+']'))};
  if(Array.isArray(o))return o.map((v,i)=>f(v,d+1,p+'['+i+']'));
  if(o.isVector3)return {x:r4(o.x),y:r4(o.y),z:r4(o.z)};if(o.isVector2)return {x:r4(o.x),y:r4(o.y)};
  const r={};for(const k of Object.keys(o)){try{r[k]=f(o[k],d+1,p+'.'+k)}catch(e){r[k]={$err:String(e).slice(0,80)}}}return r};
 return f(v,0,'$')};`;

function write(rel, obj) {
  const p = path.join(OUT, rel);
  fs.mkdirSync(path.dirname(p), { recursive: true });
  fs.writeFileSync(p, typeof obj === 'string' || Buffer.isBuffer(obj) ? obj : JSON.stringify(obj, null, 1));
  return p;
}

// Start a mission through the game's own entry (__play), click through the brief, wait for "playing".
async function start(p, map, mis, variant) {
  await p.evaluate(([m, k, v]) => { if (v) __S.variant = v; __play(m, k); }, [map, mis, variant || null]);
  for (let i = 0; i < 240; i++) {
    await p.waitForTimeout(500);
    const m = await p.evaluate(() => { const b = document.getElementById('brief-go');
      if (b && !document.getElementById('s-brief').hidden) { b.click(); return 'brief'; } return __S.mode; });
    if (m === 'playing') return true;
  }
  return false;
}

async function toMenu(p) {
  await p.evaluate(() => { try { __bqBack && __bqBack(); } catch (e) {} });
}

module.exports = { open, write, start, toMenu, OUT, PAGES };
