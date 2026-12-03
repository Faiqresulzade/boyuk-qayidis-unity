// referral: source of the old game's functions (2.9.16), read from the running page. Reference for the C# port.

// ---- __refCheck
async function __refCheck(force){const s=__refS();if(!force&&(!s.shared||Date.now()-(s.chk||0)<__REF.EVERY))return 0;if(__REF.busy)return 0;__REF.busy=1;let paid=0;
 try{await __refOnline(async N=>{s.chk=Date.now();const v=await N.B.get("refs/"+N.uid).catch(()=>null)||{};
  let done=Object.values(v).filter(o=>o&&o.c).length;s.n=Math.max(s.n|0,done);
  for(const fr in v){const o=v[fr];if(!o||o.c||(s.got||{})[fr])continue;if(s.n>=__REF.MAX)break;
   try{await N.B.set("refs/"+N.uid+"/"+fr+"/c",1)}catch(e){continue}s.got=s.got||{};s.got[fr]=1;s.n++;paid++;__coin(__REF.K,"ref")}});}
 finally{__refSave(s);__REF.busy=0}
 if(paid)__refToast(__refL(`Dostun qoşuldu! +${paid*__REF.K} coin`,`Your friend joined! +${paid*__REF.K} coins`));__refRender();return paid}

// ---- __refInit
function __refInit(){const L=__refL;
 const box=document.createElement("div");box.id="ref-box";box.hidden=!0;
 box.innerHTML=`<div class="rf-card"><span class="eyebrow">${L("Pulsuz coin","Free coins")}</span><h2>${L("Dostunu çağır","Invite a friend")}</h2>
  <div class="rf-big"><i class="cn"></i><b>+${__REF.K}</b><small>${L("hər dost üçün","per friend")}</small></div>
  <ol><li>${L("Linki dostuna göndər","Send the link to your friend")}</li><li>${L("Dostun oyunu <b>bu linklə</b> yükləsin","Your friend installs the game <b>with this link</b>")}</li><li>${L("Dostun 1 missiya qazananda sənə <b>1500 coin</b> gəlir","When your friend wins a mission you get <b>1500 coins</b>")}</li></ol>
  <div class="rf-row"><span>${L("Dəvət olunan dostlar","Friends joined")}</span><b class="rf-n">0 / ${__REF.MAX}</b></div><div class="rf-bar"><i></i></div>
  <p class="rf-msg"></p><div class="rf-btns"><button class="gbtn rf-x">${L("Bağla","Close")}</button><button class="mbtn rf-share">${L("Linki paylaş","Share the link")}</button></div></div>`;
 document.body.appendChild(box);__REF.box=box;
 box.addEventListener("click",e=>{if(e.target===box||e.target.closest(".rf-x"))__refClose();else if(e.target.closest(".rf-share"))__refShare()});
 // main menu (Oyna tab) and the shop
 const mk=(id,cls,html)=>{const b=document.createElement("button");b.id=id;b.className=cls;b.innerHTML=html;b.addEventListener("click",()=>__refOpen());return b};
 const pane=document.querySelector('#s-menu .mpane[data-pane="play"]')||document.querySelector("#s-menu nav.menu");
 pane&&pane.appendChild(mk("b-ref","mbtn",`${L("Dostunu çağır","Invite a friend")}<small>${L("+1500 coin hər dost üçün","+1500 coins per friend")}</small>`));
 const cb=document.querySelector("#s-shop .coinbar");cb&&cb.appendChild(mk("shop-ref","gbtn",`<i class="cn"></i>+1500 · ${L("Dostunu çağır","Invite a friend")}`));
 // the phone's back button closes the window first
 setTimeout(()=>{const ob=window.__bqBack;window.__bqBack=(...a)=>{if(__REF.box&&!__REF.box.hidden){__refClose();return}return ob&&ob(...a)}},0);
 try{const R=window.ReactNativeWebView;R&&R.postMessage("ref:get")}catch{}
 setTimeout(()=>__refCheck(!1),8000);
 window.__REFX={open:__refOpen,close:__refClose,share:__refShare,check:__refCheck,win:__refWin,S:__refS,save:__refSave,st:__REF}}

// ---- __refLink
function __refLink(uid){return"https://play.google.com/store/apps/details?id=com.faig.boyukqayidis&referrer=bq_"+uid}

// ---- __refOnline
async function __refOnline(f){const N=__NET;__REF.users=(__REF.users|0)+1;try{if(!N.on){if(!(await __netConnect()))return null;__REF.mine=1}return await f(N)}catch(e){console.warn("ref",e);return null}
 finally{__REF.users--;try{const scr=document.getElementById("s-online");if(scr&&!scr.hidden)__REF.mine=0;if(!__REF.users&&__REF.mine&&N.on&&!N.room){__REF.mine=0;__netDisconnect()}}catch{}}}

// ---- __refS
function __refS(){let s=null;try{s=JSON.parse(localStorage.getItem("bq_ref")||"null")}catch{}return s&&typeof s==="object"?s:{from:null,sent:0,shared:0,n:0,chk:0,got:{}}}

// ---- __refSave
function __refSave(s){try{localStorage.setItem("bq_ref",JSON.stringify(s))}catch{}}

// ---- __refWin
function __refWin(){const s=__refS();if(!s.from||s.sent||__REF.busy)return;__REF.busy=1;
 __refOnline(async N=>{if(N.uid===s.from){s.sent=1;return}await N.B.set("refs/"+s.from+"/"+N.uid,{t:N.B.now()});s.sent=1;try{__ev("bq_ref_sent",{})}catch{}})
 .finally(()=>{__refSave(s);__REF.busy=0})}

// ---- __gcRedeem
async function __gcRedeem(raw){const L=__wlL,code=String(raw||"").toUpperCase().replace(/[^A-Z0-9]/g,"").slice(0,16);if(code.length<3)return{err:L("Kodu düz yaz","Type the code correctly")};
 const s=__wlS();if(s.used&&s.used[code])return{err:L("Bu kodu artıq istifadə etmisən","You've already used this code")};
 const r=await __refOnline(async N=>{const g=await N.B.get("gifts/"+code).catch(()=>null);if(!g||!(g.c>0))return{err:L("Belə kod yoxdur","No such code")};
  if(g.until&&Date.now()>g.until)return{err:L("Kodun vaxtı bitib","This code has expired")};
  const u=await N.B.get("gifts_used/"+code).catch(()=>null)||{};if(u[N.uid])return{err:L("Bu kodu artıq istifadə etmisən","You've already used this code")};
  if(g.max&&Object.keys(u).length>=g.max)return{err:L("Kodun limiti dolub","This code has run out")};
  try{await N.B.set("gifts_used/"+code+"/"+N.uid,N.B.now())}catch(e){return{err:L("Kod qəbul olunmadı","The code wasn't accepted")}}return{c:Math.min(5000,Math.round(g.c))}}).catch(()=>null);
 if(!r)return{err:L("İnternet bağlantısı yoxdur","No internet connection")};if(r.err)return r;
 s.used=s.used||{};s.used[code]=1;__wlSave(s);__coin(r.c,"gift");__ev("bq_gift",{code,c:r.c});return r}
