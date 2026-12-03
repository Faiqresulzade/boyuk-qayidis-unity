// geo.json + geo.bin (from maps.js) -> geo.glb : the old map's static geometry as a reference blockout for Unity
// (glTFast imports it). One node per mesh (matrixWorld), one per instance for instanced meshes; vertex colors kept;
// materials = base colour only. Terrain chunks are included (their vertex colours = the old ground paint).
//   node geo.js            -> every data/export/maps/*/geo.json
//   node geo.js shusha     -> one map
const fs = require('fs'), path = require('path');
const ROOT = path.resolve(__dirname, '../../data/export/maps');

function hex(c) { if (!c) return [0.8, 0.8, 0.8, 1]; const n = parseInt(c.slice(1), 16);
  const s = v => { v /= 255; return v <= 0.04045 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4); };
  return [s(n >> 16 & 255), s(n >> 8 & 255), s(n & 255), 1]; }

function convert(dir) {
  const meshes = JSON.parse(fs.readFileSync(path.join(dir, 'geo.json'))), bin = fs.readFileSync(path.join(dir, 'geo.bin'));
  const G = { asset: { version: '2.0', generator: 'boyuk-qayidis export geo.js' }, scene: 0, scenes: [{ nodes: [] }], nodes: [], meshes: [],
    materials: [], accessors: [], bufferViews: [], buffers: [{ byteLength: 0 }] };
  const chunks = []; let off = 0;
  const view = (buf, target) => { const pad = (4 - off % 4) % 4; if (pad) { chunks.push(Buffer.alloc(pad)); off += pad; }
    chunks.push(buf); G.bufferViews.push({ buffer: 0, byteOffset: off, byteLength: buf.length, ...(target ? { target } : {}) }); off += buf.length; return G.bufferViews.length - 1; };
  const sl = ([o, n]) => bin.subarray(o, o + n);
  const matKey = new Map();
  const mat = m => { const k = JSON.stringify(m); if (matKey.has(k)) return matKey.get(k);
    G.materials.push({ name: (m && (m.name || m.mapName || m.type)) || 'mat', pbrMetallicRoughness: { baseColorFactor: hex(m && m.color), metallicFactor: 0, roughnessFactor: 0.9 },
      doubleSided: !!(m && m.side === 2), ...(m && m.transparent ? { alphaMode: 'BLEND' } : {}) });
    matKey.set(k, G.materials.length - 1); return G.materials.length - 1; };
  const root = { name: path.basename(dir), children: [] }; G.nodes.push(root); G.scenes[0].nodes.push(0);
  for (const r of meshes) {
    const P = new Float32Array(sl(r.pos).buffer.slice(sl(r.pos).byteOffset, sl(r.pos).byteOffset + r.pos[1]));
    let mn = [1e9, 1e9, 1e9], mx = [-1e9, -1e9, -1e9];
    for (let i = 0; i < P.length; i += 3) for (let k = 0; k < 3; k++) { mn[k] = Math.min(mn[k], P[i + k]); mx[k] = Math.max(mx[k], P[i + k]); }
    if (!isFinite(mn[0])) continue;
    G.accessors.push({ bufferView: view(Buffer.from(P.buffer), 34962), componentType: 5126, count: r.n, type: 'VEC3', min: mn, max: mx });
    const attr = { POSITION: G.accessors.length - 1 };
    if (r.col) { const isz = r.col[2]; G.accessors.push({ bufferView: view(sl(r.col), 34962), componentType: 5126, count: r.n, type: isz === 4 ? 'VEC4' : 'VEC3' }); attr.COLOR_0 = G.accessors.length - 1; }
    if (r.uv) { G.accessors.push({ bufferView: view(sl(r.uv), 34962), componentType: 5126, count: r.n, type: 'VEC2' }); attr.TEXCOORD_0 = G.accessors.length - 1; }
    const prims = [];
    let idxView = null; if (r.idx) idxView = view(sl(r.idx), 34963);
    const total = r.idx ? r.idx[1] / 4 : r.n;
    const groups = r.groups && r.groups.length ? r.groups : [[0, total, 0]];
    for (const [s, c, mi] of groups) {
      const cnt = Math.min(c, total - s); if (cnt <= 0) continue;
      const pr = { attributes: attr, material: mat(r.mat[mi] || r.mat[0]), mode: 4 };
      if (r.idx) { G.accessors.push({ bufferView: idxView, byteOffset: s * 4, componentType: 5125, count: cnt, type: 'SCALAR' }); pr.indices = G.accessors.length - 1; }
      prims.push(pr);
    }
    if (!prims.length) continue;
    G.meshes.push({ name: r.name || r.path.join('/'), primitives: prims });
    const mi = G.meshes.length - 1, nm = (r.path.join('/') || r.name || 'mesh');
    if (r.inst) {
      const M = new Float32Array(sl(r.im).buffer.slice(sl(r.im).byteOffset, sl(r.im).byteOffset + r.im[1]));
      const grp = { name: nm + ' x' + r.inst, matrix: r.mw, children: [] }; G.nodes.push(grp); root.children.push(G.nodes.length - 1);
      for (let i = 0; i < r.inst; i++) { G.nodes.push({ mesh: mi, matrix: Array.from(M.subarray(i * 16, i * 16 + 16)) }); grp.children.push(G.nodes.length - 1); }
    } else { G.nodes.push({ name: nm, mesh: mi, matrix: r.mw }); root.children.push(G.nodes.length - 1); }
  }
  const binAll = Buffer.concat(chunks); G.buffers[0].byteLength = binAll.length;
  for (const n of G.nodes) if (n.matrix && n.matrix.every((v, i) => v === (i % 5 === 0 ? 1 : 0))) delete n.matrix;
  let js = Buffer.from(JSON.stringify(G)); const jp = (4 - js.length % 4) % 4; js = Buffer.concat([js, Buffer.alloc(jp, 0x20)]);
  const bp = (4 - binAll.length % 4) % 4, bb = Buffer.concat([binAll, Buffer.alloc(bp)]);
  const head = Buffer.alloc(12); head.writeUInt32LE(0x46546C67, 0); head.writeUInt32LE(2, 4); head.writeUInt32LE(12 + 8 + js.length + 8 + bb.length, 8);
  const ch = (t, b) => { const h = Buffer.alloc(8); h.writeUInt32LE(b.length, 0); h.writeUInt32LE(t, 4); return Buffer.concat([h, b]); };
  fs.writeFileSync(path.join(dir, 'geo.glb'), Buffer.concat([head, ch(0x4E4F534A, js), ch(0x004E4942, bb)]));
  return { meshes: G.meshes.length, nodes: G.nodes.length, bytes: 12 + 16 + js.length + bb.length };
}

const want = process.argv.slice(2);
for (const id of (want.length ? want : fs.readdirSync(ROOT))) {
  const d = path.join(ROOT, id); if (!fs.existsSync(path.join(d, 'geo.json'))) continue;
  console.log(id, convert(d));
}
