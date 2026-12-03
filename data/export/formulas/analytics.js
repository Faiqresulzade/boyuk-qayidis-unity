// analytics: source of the old game's functions (2.9.16), read from the running page. Reference for the C# port.

// ---- __ev
function __ev(name,o){try{let m=name;for(let k in o||{}){let v=o[k];v!=null&&(m+="|"+k+"="+String(v).replace(/[|=]/g,"").slice(0,60))}window.__EVLOG&&window.__EVLOG.push(m);window.ReactNativeWebView&&window.ReactNativeWebView.postMessage("ev:"+m)}catch{}}

// ---- __evBase
function __evBase(){let m=x.map||{},F=x.__fps||{n:0,ms:0,min:999,sc:1};return{fps_min:F.min<999?Math.round(F.min):0,scale:Math.round((F.sc||1)*100),map:m.id||"",mid:m.mid||"main",variant:m.variant||"std",diff:x.diffKey||"",q:x.settings&&x.settings.quality||"",weak:x.weak?1:0,rank:__rkLvl(),secs:Math.round(F.ms/1e3),fps:F.ms>3e3?Math.round(F.n/(F.ms/1e3)):0}}

// ---- __evOnce
function __evOnce(k){try{let o=Oo.get("ev1",{});if(o[k])return;o[k]=1,Oo.set("ev1",o),__ev("bq_first",{step:k})}catch{}}

// ---- __evEnd
function __evEnd(res){if(x.__noEnd)return;__lbFlush();try{let st=x.stats||{},P=x.player,o=__evBase();o.result=res,o.score=Math.round(st.score||0),o.kills=st.kills|0,o.stage=x.mission&&typeof x.mission.stageIdx=="number"?x.mission.stageIdx:-1,0;o.stage<0&&x.__fps&&(o.stage=x.__fps.stage);if(P&&res!=="win"){o.px=Math.round(P.pos.x/10)*10,o.pz=Math.round(P.pos.z/10)*10;let h=x.__hit;res==="death"&&h&&(o.cause=h.k,o.cause_d=h.d,o.part=h.part);let A=P.wi===0?P.prim&&P.prim[P.pw]:P.ammo&&P.ammo[P.wi];o.wpn=__evWpn(P),o.ammo=A?(A.mag|0)+(A.reserve|0):0,o.medkits=P.medkits|0,o.squad=x.psq?x.psq.m.filter(a=>!a.dead).length:0}
__ev("bq_mission_end",o);__axMission(res);let F=x.__fps;if(F&&!F.sent){F.sent=1;let wo={map:o.map,diff:o.diff,result:res,shots:st.shots|0,hits:st.hits|0,heads:st.heads|0};for(let k in F.w)wo["s_"+k]=F.w[k].s,wo["k_"+k]=F.w[k].k;__ev("bq_weapons",wo)}
x.__prev={res,diff:o.diff,map:o.map},x.__live=!1,res==="win"&&__evOnce("win"),x.__sess&&x.__sess.m++}catch{}}

// ---- __evWpn
function __evWpn(P){return P.wi===0?P.pw||"rifle":Hr[P.wi]&&Hr[P.wi].id||"other"}

// ---- __evFps
function __evFps(){let F=x.__fps;if(!F)return;let n=performance.now(),d=n-F.last;F.last=n;if(d>0&&d<500){F.ms+=d,F.n++,F.wm+=d,F.wn++;if(F.wm>=2e3){let f=F.wn/(F.wm/1e3);F.min=Math.min(F.min,f),F.wm=0,F.wn=0}}}

// ---- __axDay
function __axDay(t) { let d = new Date(t || Date.now()); return d.getFullYear() * 1e4 + (d.getMonth() + 1) * 100 + d.getDate(); }

// ---- __axDays
function __axDays() { return Math.max(0, Math.floor((Date.now() - __axS().i) / 864e5)); }

// ---- __axMission
function __axMission(res) {
  try {
    let A = __axS(); A.m++;
    res === "win" ? A.w++ : res === "quit" ? (A.q++, __evOnce("quit")) : A.l++;
    __axSave();
    if (A.m === 3) __evOnce("m3"); if (A.m === 10) __evOnce("m10");
  } catch (e) {}
}

// ---- __axEnd
function __axEnd() {
  let A = __axS();
  return { scr: __axScr.n.replace("s-", ""), days: __axDays(), sess: A.s, map: x.map && x.map.id || "" };
}

// ---- __axS
function __axS() {
  if (__AX) return __AX;
  try { __AX = JSON.parse(localStorage.getItem("bq_ax") || "null"); } catch (e) { __AX = null; }
  if (!__AX || !__AX.v) {
    let i = 0;
    try { i = (__shS() || {}).init || 0; } catch (e) {}
    __AX = { v: 1, i: i || Date.now(), s: 0, ad: {}, ld: "", m: 0, w: 0, l: 0, q: 0, ads: 0, dth: 0 };
  }
  return __AX;
}
