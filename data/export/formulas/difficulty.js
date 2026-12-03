// difficulty: source of the old game's functions (2.9.16), read from the running page. Reference for the C# port.

// ---- Ss
()=>__lvE(__nbD(__Ss0()))

// ---- __Ss0
()=>{let d=yg[x.diffKey];if(x.map&&x.map.id==="mincivan"){let c=Ss.__mc||(Ss.__mc={});return c[x.diffKey]||(c[x.diffKey]={...d,acc:d.acc*.8,dmg:d.dmg*.85,detect:d.detect*1.1})}return d}

// ---- __nbD
function __nbD(d){const L=__NB.lv;if(!L||!d)return d;const k=x.diffKey+":"+L+":"+(d===yg[x.diffKey]?0:1),C=__NB.C;
 return C[k]||(C[k]=L===1?{...d,acc:d.acc*.6,dmg:d.dmg*.65,react:d.react*1.3,detect:d.detect*1.25,atk:Math.max(2,(d.atk||3)-1)}
  :{...d,acc:d.acc*.8,dmg:d.dmg*.82,react:d.react*1.12,detect:d.detect*1.1})}

// ---- __nbMore
function __nbMore(){return __NB.lv===1?.4:__NB.lv===2?.7:1}

// ---- __nbSet
function __nbSet(m){try{const D=rw()||{},n=Object.keys(D).filter(k=>D[k]).length;__NB.lv=x.coop?0:n<2?1:n<5?2:0}catch(e){__NB.lv=0}window.__NBX=__NB;return __NB.lv}

// ---- __lvE
function __lvE(d) {
  let f = __lvF(); if (!d || f === 1) return d;
  let c = __LVE.get(d); c || __LVE.set(d, c = {});
  return c[f] || (c[f] = { ...d, acc: d.acc * f, dmg: d.dmg * f, react: d.react * (2 - f), detect: d.detect * (2 - f) });
}

// ---- __lvF
function __lvF() { let o = x.map && x.map.order | 0; return x.coop || !o ? 1 : o <= 5 ? .9 : .85; }

// ---- __sqF
function __sqF(){let m=x.map;if(!m||m.heli||m.tank||m.uav||m.variant==="sniper")return 1;return(1+.3*(x.coop?4:__sqN()))/1.9}

// ---- __wv
function __wv(n){return Math.max(1,Math.round(n*__sqF()*1.15))}

// ---- __sqN
function __sqN(){if(__sqPaidOk()&&x.__sqPaid.n>4)return x.__sqPaid.n;let v=4;try{v=+localStorage.getItem("bq_squadn")||4}catch{}return v===2?2:4}

// ---- __more
function __more(U){try{let k=({easy:.4,normal:.65,hard:.9}[x.diffKey]??.65)*__nbMore(),F=__sqF();for(let u of U){if(!u.group||u.list.length<2)continue;let base=u.list.filter(o=>o.y==null&&!o.garrison&&!o.static&&o.role!=="mg"&&o.role!=="sniper"&&o.fixedY==null);if(!base.length)continue;let n=Math.max(0,Math.round(u.list.length*((1+k)*F-1)));for(let j=0;j<n;j++){let o=base[j%base.length],a=Math.random()*Math.PI*2,r=2.5+Math.random()*3,[px,pz]=bc(o.x+Math.cos(a)*r,o.z+Math.sin(a)*r);if(!$i(px,pz)||Ta(px,pz))continue;u.list.push({...o,x:px,z:pz,patrol:null,role:void 0})}u.total=u.list.length}}catch(q){console.warn("more",q)}}
