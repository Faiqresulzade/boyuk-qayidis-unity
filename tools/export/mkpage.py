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
    os.makedirs(OUT, exist_ok=True)
    dst = os.path.join(OUT, f'game213{"rel" if rel else "exp"}{lang}.html')
    open(dst, 'w', encoding='utf-8').write(s)
    print(dst, len(names), 'names')


if __name__ == '__main__':
    for lang in ('az', 'en'):
        build(lang)          # tester page: everything unlocked (maps, missions)
        build(lang, True)    # release page: the real rules (formulas, unlock logic, coins)
