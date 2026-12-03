// T1.5: texts in both languages. Collects, for az and en pages:
//   dom   : every visible UI text and placeholder/title/aria-label, keyed by element path (#id > tag:n ...)
//   defs  : every map definition (dl) incl. missions/stages/radio/facts, keyed by JSON path
// then pairs az/en by key -> data/export/strings/{dom,defs}_pairs.json, and adds the 1.9.2 i18n table
// (old repo workspace/i18n: cand.json + t*.json) and extra.json -> base_pairs.json.  node strings.js [oldRepo]
const fs = require('fs'), path = require('path');
const { open, write } = require('./lib.js');
const OLD = process.argv[2] || '/home/claude/boyuk-qayidis';

async function grab(lang) {
  const { b, p } = await open({ lang });
  const r = await p.evaluate(() => {
    const dom = {};
    const key = el => { const parts = []; let e = el;
      while (e && e !== document.body) { if (e.id) { parts.unshift('#' + e.id); break; }
        const par = e.parentElement; const i = par ? [...par.children].indexOf(e) : 0; parts.unshift(e.tagName.toLowerCase() + ':' + i); e = par; }
      return parts.join('>'); };
    for (const el of document.body.querySelectorAll('*')) {
      if (el.closest('script,style,svg,canvas')) continue;
      const own = [...el.childNodes].filter(n => n.nodeType === 3).map(n => n.textContent.trim()).filter(Boolean).join(' ');
      if (own) dom[key(el)] = own;
      for (const a of ['placeholder', 'title', 'aria-label']) if (el.getAttribute(a)) dom[key(el) + '@' + a] = el.getAttribute(a);
    }
    const E = __EXP(), defs = {};
    const walk = (o, p, d) => { if (d > 12 || o == null) return; if (typeof o === 'string') { if (/[A-Za-zƏəĞğİıÖöÜüŞşÇç]{2}/.test(o) && o.length < 4000) defs[p] = o; return; }
      if (typeof o !== 'object' || o.isObject3D || o.isMaterial) return;
      if (Array.isArray(o)) o.forEach((v, i) => walk(v, p + '[' + i + ']', d + 1)); else for (const k of Object.keys(o)) walk(o[k], p + '.' + k, d + 1); };
    for (const [id, m] of Object.entries(E.dl)) { walk(m, id, 0); try { __EXPEVAL('Q3')(m).forEach((x, i) => walk(x, id + '.Q3[' + i + ']', 1)); } catch (e) {} }
    return { dom, defs, title: document.title };
  });
  await b.close();
  return r;
}

(async () => {
  const az = await grab('az'), en = await grab('en');
  const pair = (A, B) => { const o = {}; for (const k of Object.keys(A)) if (k in B) o[k] = { az: A[k], en: B[k] }; else o[k] = { az: A[k], en: null };
    for (const k of Object.keys(B)) if (!(k in A)) o[k] = { az: null, en: B[k] }; return o; };
  const dom = pair(az.dom, en.dom), defs = pair(az.defs, en.defs);
  write('strings/dom_pairs.json', dom);
  write('strings/defs_pairs.json', defs);
  // 1.9.2 translation table of the base game
  const I = path.join(OLD, 'workspace/i18n'), base = {};
  try {
    const cand = JSON.parse(fs.readFileSync(path.join(I, 'cand.json')));
    for (const f of fs.readdirSync(I).filter(f => /^t\d+\.json$/.test(f))) {
      const t = JSON.parse(fs.readFileSync(path.join(I, f)));
      for (const [i, en] of Object.entries(t)) if (cand[+i] != null) base[cand[+i]] = en;
    }
    Object.assign(base, JSON.parse(fs.readFileSync(path.join(I, 'extra.json'))));
  } catch (e) { console.log('i18n table:', e.message); }
  write('strings/base_pairs.json', base);
  const n = o => Object.keys(o).length, miss = o => Object.values(o).filter(v => !v.az || !v.en).length;
  console.log('dom', n(dom), 'unpaired', miss(dom), '| defs', n(defs), 'unpaired', miss(defs), '| base', n(base));
})();
