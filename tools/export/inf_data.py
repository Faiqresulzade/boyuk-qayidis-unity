#!/usr/bin/env python3
"""Cuts the endless-region code out of the release page, runs its name block in node (inf_names_dump.js), and writes
Assets/_Game/Scripts/Core/Inf/InfData.cs + data/export/vectors/inf_names.json. Run from tools/export."""
import json, os, subprocess
ROOT = os.path.abspath('../..')
s = open('/root/bq/work/game213az.html', encoding='utf-8').read()
a = s.index('/* ===== 2.8.0 "Müharibədən sonra" — names'); b = s.index('/* ===== 2.8.0 campaign screen')
os.makedirs('/root/bq/inf', exist_ok=True)
open('/root/bq/inf/inf.js', 'w').write(s[a:b])
open('/root/bq/inf/head.js', 'w').write('\n'.join(s[a:b].split('\n')[:75]))
subprocess.run(['node', 'inf_names_dump.js'], check=True)
D = json.load(open('/root/bq/inf/data.json'))
def q(x): return json.dumps(x, ensure_ascii=False)
def pairs(a): return "{ " + ", ".join("new[] { %s, %s }" % (q(p[0]), q(p[1])) for p in a) + " }"
L = ["// GENERATED from the old game's endless-region tables (2.9.16, inf block: __IDS __IGF __IPRE __INOUN __ILI __IOPS) by tools/export/inf_data.py.",
     "// Facts are the game's own checked texts; do not edit by hand — regenerate.",
     "namespace BQ.Core.Inf\n{\n    public sealed class District\n    {\n        public string Id; public string[] N; public double Lon, Lat; public string[] Biomes; public string[][] Rivers; public string[][] Facts;\n    }\n",
     "    public static partial class InfData\n    {", "        public static readonly District[] Districts =\n        {"]
for d in D['IDS']:
    L.append("            new District { Id = %s, N = new[] { %s, %s }, Lon = %r, Lat = %r, Biomes = new[] { %s }, Rivers = new string[][] %s, Facts = new string[][] %s }," % (
        q(d['id']), q(d['n'][0]), q(d['n'][1]), d['lon'], d['lat'], ", ".join(q(x) for x in d['b']), pairs(d['riv']) if d['riv'] else "{ }", pairs(d['f'])))
L.append("        };")
for k, name in [('IGF', 'GeneralFacts'), ('IPRE', 'Prefixes'), ('INOUN', 'Nouns'), ('ILI', 'LiWords'), ('IOPS', 'OpNames')]:
    L.append("        public static readonly string[][] %s = %s;" % (name, pairs(D[k]).replace("{ new", "{\n            new").replace("}, new", "},\n            new")))
L.append("    }\n}")
open(ROOT + '/Assets/_Game/Scripts/Core/Inf/InfData.cs', 'w').write("\n".join(L) + "\n")
json.dump({'note': 'node run of the old game inf name block (same V8 code as the page): village list, op-name order, districts 1..60',
           'IVL': D['IVL'], 'IOPO': D['IOPO'], 'dist': D['dist']}, open(ROOT + '/data/export/vectors/inf_names.json', 'w'), ensure_ascii=False)
