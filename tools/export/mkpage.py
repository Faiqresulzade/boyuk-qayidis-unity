#!/usr/bin/env python3
"""Build the export pages of the old game (Faz 1, T1.1).

Takes the old game's tester and release pages (built by the old repo: workspace/work/b213.sh ->
/root/bq/work/game213test{az,en}.html) and injects one hook right after `window.__MAPS=ts;`:

    window.__EXP = () => ({ name: value, ... })   // module-scope internals, read lazily

Nothing else changes, so the export reads exactly what the release game computes.
Usage: python3 mkpage.py [src_dir] [out_dir]
"""
import re, sys, os

SRC = sys.argv[1] if len(sys.argv) > 1 else '/root/bq/work'
OUT = sys.argv[2] if len(sys.argv) > 2 else '/root/bq/t2'
ANCHOR = 'window.__MAPS=ts;'

# Minified module-scope names (see docs/KOHNE_OYUN.md and HO "Game internals cheat-sheet").
MINI = {
    'dl': 'maps by id (campaign + special + inf)', 'ts': 'campaign map order',
    'PWS': 'shop weapon stats', 'PWM': 'shop weapon optics/handling', 'Hr': 'base weapons (AK, pistol)',
    'yg': 'enemy difficulty table', 'dc': '16 time-of-day presets', 'IH': 'rewarded-ad limits',
    'pi': 'walkability grid', 'zr': 'terrain height grid', 'Kr': 'current map', 'wl': 'collision boxes',
}


_REC = ('window.__PROPS&&(this.__rec||(this.__rec=[])).push({G:t,x:e,y:i,z:s,'
        'c:typeof r==="string"?r:r&&r.getHexString?"#"+r.getHexString():String(r),'
        'o:{rx:a.rx||0,ry:a.ry||0,rz:a.rz||0,sx:a.sx||1,sy:a.sy||1,sz:a.sz||1,grad:a.grad||0},st:new Error().stack});')
PROP_HOOKS = [
    ('wl.push(o);for(let l=Math.floor(n/$o)', 'wl.push(o);window.__KSTM&&__KSTM.set(o,new Error().stack);for(let l=Math.floor(n/$o)'),
    ('add(t,e=0,i=0,s=0,r="#ffffff",a={}){', 'add(t,e=0,i=0,s=0,r="#ffffff",a={}){' + _REC),
    ('for(let J of Object.keys(r)){let pt=r[J].build(J!=="plug");',
     'for(let J of Object.keys(r)){window.__PROPS&&r[J].__rec&&r[J].__rec.forEach(x=>{x.b=J;__PROPS.push(x)});let pt=r[J].build(J!=="plug");'),
    ('for(let J of l.values()){let pt=J.b.build(!1);',
     'for(let J of l.values()){window.__PROPS&&J.b.__rec&&J.b.__rec.forEach(x=>{x.b="inner";__PROPS.push(x)});let pt=J.b.build(!1);'),
    # water planes (rivers, ponds): rect x0,z0 → x1,z1 at height y, colour
    ('function ze(H,F,U,V,nt,it="#3f6470"){',
     'function ze(H,F,U,V,nt,it="#3f6470"){window.__PROPS&&__PROPS.push({b:"water",x:H,z:F,x1:U,z1:V,y:nt,c:it,o:{},st:new Error().stack});'),
    # __props: the small embedded models (barrels, jerry cans, crates, tyres, barriers) placed as instanced meshes
    ('for(let key in L){let M=__mdl(key),A=L[key],',
     'for(let key in L){window.__PROPS&&L[key].forEach(([dx,dz,dy,ry,sc])=>__PROPS.push({b:"mdl",m:key,x:cx+dx,y:Z(cx+dx,cz+dz)+dy-.02,'
     'z:cz+dz,c:"",o:{rx:0,ry:ry,rz:0,sx:sc||1,sy:sc||1,sz:sc||1,grad:0},st:new Error().stack}));let M=__mdl(key),A=L[key],'),
    # trees as the old renderer decided them (m_): broadleaf / conifer (coniferP, seeded) / burnt, with the drawn size,
    # yaw, tilt and colour — world.json only has the planted list [x, z, scale, colour, keep]
    ('{let T=1e9,A=1e9,z=-1e9,E=-1e9;for(let M of[l,c])',
     'window.__TREEREC&&(window.__TREES=(()=>{const q=a=>a.map(o=>[o.x,o.y,o.z,o.sx,o.sy,o.ry,o.rx,o.rz,o.c.getHexString()]);'
     'return{dec:q(l),con:q(c),brn:q(h)}})());{let T=1e9,A=1e9,z=-1e9,E=-1e9;for(let M of[l,c])'),
]


def module_vars(s):
    a = set(re.findall(r'(?:var|let|const)\s+(__[A-Za-z0-9_]+)\s*=', s))
    b = set(re.findall(r'[;\s,{(](__[A-Z][A-Z0-9_]*)\s*=(?!=)', s))
    return sorted(a | b)


def build(lang, rel=False):
    src = os.path.join(SRC, f'game213{lang}.html' if rel else f'game213test{lang}.html')
    s = open(src, encoding='utf-8').read()
    assert s.count(ANCHOR) == 1, 'anchor not unique'
    names = list(MINI) + [n for n in module_vars(s) if n not in MINI]
    body = ''.join(f'g("{n}",()=>{n});' for n in names)
    hook = ('window.__EXP=()=>{const o={},g=(k,f)=>{try{o[k]=f()}catch(e){}};' + body + 'return o};'
            'window.__EXPEVAL=function(c){return eval(c)};window.__EXPF={sqF:()=>__sqF(),Ss:()=>Ss(),Ss0:()=>__Ss0(),walk:(a,b)=>$i(a,b),water:(a,b)=>Ta(a,b)};')
    s = s.replace(ANCHOR, ANCHOR + hook)
    # T3.5 prop export (props.js): inert recorders, active only while window.__PROPS / window.__KSTM exist.
    #   collision box -> creation stack (the builder function that made it = its kind)
    #   batch add     -> geometry type/params/bbox, position, colour, rotation/scale opts, creation stack
    #   batch build   -> records tagged with the batch key (plain/stone/bag/...; house interiors = "inner")
    for a, b in PROP_HOOKS:
        assert s.count(a) == 1, 'prop hook anchor not unique: ' + a
        s = s.replace(a, b)
    os.makedirs(OUT, exist_ok=True)
    dst = os.path.join(OUT, f'game213{"rel" if rel else "exp"}{lang}.html')
    open(dst, 'w', encoding='utf-8').write(s)
    print(dst, len(names), 'names')


if __name__ == '__main__':
    for lang in ('az', 'en'):
        build(lang)          # tester page: everything unlocked (maps, missions)
        build(lang, True)    # release page: the real rules (formulas, unlock logic, coins)
