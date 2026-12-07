// Builds Assets/_Game/Resources/Lang/en.json (the az → en table BQ.Core.Loc loads) from the old game's own tables
// (data/export/strings: base_pairs, dom_pairs, defs_pairs) and the new game's lines (data/lang/en_extra.json, which win).
// Pairs whose two sides are the same are left out. Run: node tools/lang/build.js
const fs = require('fs'), path = require('path');
const root = path.join(__dirname, '..', '..');
const read = f => JSON.parse(fs.readFileSync(path.join(root, f), 'utf8'));
const out = {};
let n = 0;
for (const f of ['base', 'dom', 'defs']) {
  const p = read(`data/export/strings/${f}_pairs.json`);
  for (const k in p) {
    // base: az → en; dom / defs: element / JSON path → { az, en }
    let a = k, v = p[k];
    if (v && typeof v === 'object') { a = v.az; v = v.en; }
    if (typeof a !== 'string' || typeof v !== 'string' || !a.trim() || a.trim() === v.trim()) continue;
    out[a.trim()] = v.trim(); n++;
  }
}
const extra = read('data/lang/en_extra.json');
for (const k in extra) if (k !== '_') out[k] = extra[k];
const dst = path.join(root, 'Assets/_Game/Resources/Lang');
fs.mkdirSync(dst, { recursive: true });
fs.writeFileSync(path.join(dst, 'en.json'), JSON.stringify(out));
console.log(`en.json: ${Object.keys(out).length} pairs (${n} from the old tables, ${Object.keys(extra).length - 1} new)`);
