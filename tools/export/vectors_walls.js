// "Your name on the wall" vectors (release page): __wlWeek (ISO week key — shared Firebase path with the old game),
// __wlClean (name rules + bad-word filter). -> data/export/vectors/walls.json
const { open, write } = require('./lib.js');
(async () => {
  const { b, p } = await open({ lang: 'az', rel: true });
  const r = await p.evaluate(() => {
    const W = __EXPEVAL('__wlWeek'), C = __EXPEVAL('__wlClean'), bad = __EXPEVAL('__wlBad');
    const weeks = [];
    const d0 = new Date(2024, 0, 1);
    for (let i = 0; i < 365 * 6; i += 1) { const d = new Date(d0); d.setDate(d0.getDate() + i); d.setHours(i % 24, (i * 7) % 60, 0, 0);
      const key = d.getFullYear() + '-' + String(d.getMonth() + 1).padStart(2, '0') + '-' + String(d.getDate()).padStart(2, '0');
      weeks.push([key, W(d.getTime())]); }
    const names = ['', 'a', 'ab', '  ab  ', 'Faiq', 'İlqar', 'ŞƏHİD', 'Ağa_Kərim', 'x.y-z', 'a  b   c', 'abcdefghijklmnopqrstu', '12345',
      'Əli🙂Vəli', 'Tom & Jerry', 'Ü', 'Igor', 'ıııı', 'İİ', 'a\tb', 'Ç@#$ç', 'Mehdi 007'];
    // add samples built from the bad-word list so the filter path is exercised
    const src = bad.source, words = (src.match(/[a-zəöüışçğ]{3,}/g) || []).slice(0, 25);
    for (const w of words) { names.push(w); names.push(w.toUpperCase()); names.push(w.replace(/o/g, '0').replace(/i/g, '1').replace(/a/g, '4')); names.push('x' + w + 'x'); }
    return { bad: { source: src, flags: bad.flags }, weeks, clean: names.map(n => [n, C(n)]) };
  });
  write('vectors/walls.json', r);
  console.log('flags', JSON.stringify(r.bad.flags), 'src len', r.bad.source.length, 'weeks', r.weeks.length, 'names', r.clean.length);
  console.log(r.clean.slice(0, 22).map(x => JSON.stringify(x)).join('\n'));
  await b.close();
})();
