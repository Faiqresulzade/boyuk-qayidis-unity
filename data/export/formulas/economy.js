// economy: source of the old game's functions (2.9.16), read from the running page. Reference for the C# port.

// ---- __coin
function __coin(n,why){let s=__shS();s.c=Math.max(0,(s.c|0)+Math.round(n));x.stats&&(x.stats.coins=(x.stats.coins|0)+Math.max(0,Math.round(n)));__shSave();why&&why!=="kill"&&__ev("bq_coin",{n:Math.round(n),why,bal:s.c})}

// ---- __shopStats
function __shopStats(){try{if(!__shopStats.b)__shopStats.b={hr:Hr.map(o=>({...o})),pw:Object.fromEntries(Object.entries(PWS).map(([k,o])=>[k,{...o}]))};let B=__shopStats.b,S=__shS();
 Object.assign(Hr[0],B.hr[0]),Object.assign(Hr[1],B.hr[1]);for(let k of Object.keys(PWS))Object.assign(PWS[k],B.pw[k]);
 S.pi==="zafar"&&__own("zafar")&&Object.assign(Hr[1],__ZAF,{name:__SL.names.zafar});
 let ap=(o,u)=>{if(!o||!u)return;o.dmg*=1+.08*u[0],o.magSize>1?o.magSize=Math.round(o.magSize*(1+.1*u[1])):u[1]>=3&&(o.magSize=2);let a=1-.07*u[2];o.hip*=a,o.ads*=a,o.recoil*=a,o.reload*=1-.07*u[3]};
 ap(Hr[0],S.up.rifle),ap(Hr[1],S.up[S.pi==="zafar"&&__own("zafar")?"zafar":"pistol"]);for(let k of Object.keys(PWS))ap(PWS[k],S.up[k])}catch(e){console.warn("shopStats",e)}}

// ---- __shopGive
function __shopGive(i,give){try{let S=__shS();for(let k of S.eq)PWS[k]&&__own(k)&&give(k)}catch(e){console.warn("shopGive",e)}}

// ---- __own
function __own(k){let W=__SH.W[k];return!!W&&(W.base||!!__shS().own[k])}

// ---- __vOwn
function __vOwn(k){return!!(__shS().veh||{})[k]}

// ---- __rkLvl
function __rkLvl(xp){xp==null&&(xp=__rkXP());let l=0;for(let i=0;i<__RK.length;i++)xp>=__RK[i][1]&&(l=i);return l}

// ---- __rkXP
function __rkXP(){let o=Oo.get("rank",null);if(!o||typeof o.xp!="number"){let d=0;try{d=Object.keys(rw()).length}catch{}o={xp:d*600,v:2},Oo.set("rank",o)}o.v!==2&&(o=__rkMig(o),Oo.set("rank",o));return o.xp|0}

// ---- __rkAward
function __rkAward(rate,where){try{where==="v-xp"&&__lbWin(),__evEnd(where==="v-xp"?"win":"death");let st=x.stats,el=mt(where);if(!st)return;let d=st.score-(st.xpS||0),g=Math.round(d*rate*(x.map&&x.map.variant?1.5:1));if(g<=0){el&&(el.hidden=!0);return}st.xpS=st.score;let a=__rkXP(),l0=__rkLvl(a);Oo.set("rank",{xp:a+g,v:2});let l1=__rkLvl(a+g);l1>l0&&__ev("bq_rank_up",{rank:l1,xp:a+g});for(let q=l0+1;q<=l1;q++)__RKC[q]&&__coin(__RKC[q],"rank");el&&(el.hidden=!1,el.textContent=`+${g} XP`+(l1>l0?` · Yeni rütbə: ${__RK[l1][0]}! Açıldı: ${__RK.slice(l0+1,l1+1).map(r=>r[2]).join("; ")}`:` · ${__RK[l1][0]}`+(__RK[l1+1]?` — növbəti rütbəyə ${__RK[l1+1][1]-a-g} XP`:""))),__rkMenu()}catch(e){console.warn("rk",e)}}

// ---- __rkApply
function __rkApply(i){try{__shopStats(),__zafVM(i),i.refreshMods&&i.refreshMods(),i.ammo[0].mag=Hr[0].magSize,i.ammo[1].mag=Hr[1].magSize,i.ammo[1].reserve=Math.max(i.ammo[1].reserve,Hr[1].magSize*4);__unscope(i),i.medkits=3,i.arty=1,x.__arty=null;x.__fps={n:0,ms:0,last:performance.now(),wm:0,wn:0,min:999,sc:1,stage:-1,w:{},ls:0,lk:0},x.__hit=null,setTimeout(()=>{let o=__evBase(),p=x.__prev;o.load_s=x.__t0?Math.round((performance.now()-x.__t0)/100)/10:0,p&&(o.prev_res=p.res,o.prev_diff=p.diff,o.prev_same=p.map===o.map?1:0),__ev("bq_mission_start",o),__evOnce("mission")},0);let L=__rkLvl(),V=x.map&&x.map.variant,ch=!1;L>=2&&!ye.owned.x2&&(ye.owned.x2=!0,ch=!0),L>=6&&!ye.owned.x3&&(ye.owned.x3=!0,ch=!0),ch&&Il();L>=3&&(i.grenades=4,i.smokes=3);
let give=k=>{if(i.prim[k])return;let o={mag:PWS[k].magSize};PWS[k].pool==="762"?Object.defineProperty(o,"reserve",{get:()=>i.r762|0,set:v=>{i.r762=v},enumerable:!0}):(o.reserve=PWS[k].res0||60),i.prim[k]=o};__shopGive(i,give),(V==="sniper"||x.map.xtW==="svd")&&give("svd"),i.r762=Math.max(i.r762|0,i.prim.pkm||i.prim.up762?150:i.prim.svd?60:0);
L>=10&&(i.prim.rifle.reserve+=60,x.map.rpg&&(i.ammo[2].reserve+=1)),L>=12&&(i.drones+=1),L>=13&&(i.maxHealth=Math.round(i.maxHealth*(L>=14?1.25:1.15)));
V==="sniper"&&(i.prim.rifle.reserve=30,i.r762=Math.max(i.r762,80),i.setPrim("svd"));x.map.xtW==="svd"&&(i.r762=Math.max(i.r762|0,80),i.setPrim("svd"));__slot0(i);
V&&setTimeout(()=>{x.mode==="playing"&&x.hud&&x.hud.toast(V==="night"?"Gecə reydi":"Snayper tapşırığı",V==="night"?"Səsboğucu taxılıb · XP ×1,5":"SVD · tək yoldaş · XP ×1,5")},2500)}catch(e){console.warn("rkA",e)}}

// ---- __rkMig
function __rkMig(o){try{if(o.v===2)return o;const xp=o.xp|0;let l=0;for(let i=0;i<__RKO.length;i++)xp>=__RKO[i]&&(l=i);
 const a=__RKO[l],b=__RKO[l+1]||a+8000,f=Math.min(.999,Math.max(0,(xp-a)/(b-a))),n=__RKOM[l],A=__RK[n][1],B=__RK[n+1]?__RK[n+1][1]:A+50000;
 return{xp:Math.round(A+f*(B-A)),v:2,old:xp}}catch(e){return{xp:o.xp|0,v:2}}}
