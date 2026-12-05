// T4.11 parity vectors for the sound synthesis (Core/Audio/SoundSynth): the old game made every sound in a Web Worker
// at start-up; its source is a template string inside main.js. This runs that worker in node for both device rates
// (desktop 44100, phone 32000) and keeps, per sound and variant, the rate, the length, the sum of |sample| and 16 samples.
//   node vectors_sound.js [path/to/old/main.js]  -> data/export/vectors/sounds.json
const fs = require('fs'), path = require('path');
const main = process.argv[2] || (process.env.OLD || '/home/claude/boyuk-qayidis') + '/workspace/h/main.js';
const src = fs.readFileSync(main, 'utf8');
const a = src.indexOf('(()=>{var b=44100;'); const z = src.indexOf('`', a);
if (a < 0 || z < 0) throw new Error('sound worker not found in ' + main);
const code = src.slice(a, z);
const out = {};
for (const rate of [44100, 32000]) {
  const msgs = []; const self = { postMessage: m => msgs.push(m) };
  new Function('self', code)(self);
  const jobs = [...code.matchAll(/(\w+):\{n:(\d+)/g)].map(m => [m[1], +m[2]]);
  self.onmessage({ data: { rate, jobs } });
  const R = v => Math.round(v * 1e7) / 1e7, res = {};
  for (const m of msgs) {
    if (m.done) continue;
    const d = m.data; let s = 0; for (let i = 0; i < d.length; i++) s += Math.abs(d[i]);
    const pick = []; for (let k = 0; k < 16; k++) { const i = Math.floor((k + .5) / 16 * d.length); pick.push([i, R(d[i])]); }
    (res[m.name] || (res[m.name] = []))[m.v] = { sr: m.sr, n: d.length, abs: R(s), pick };
  }
  out[rate] = res;
  console.log(rate, Object.keys(res).length, 'sounds');
}
fs.writeFileSync(path.join(__dirname, '../../data/export/vectors/sounds.json'), JSON.stringify(out));
