// daily: source of the old game's functions (2.9.16), read from the running page. Reference for the C# port.

// ---- __dyDay
function __dyDay(t){const d=t?new Date(t):new Date();return d.getFullYear()+"-"+String(d.getMonth()+1).padStart(2,"0")+"-"+String(d.getDate()).padStart(2,"0")}

// ---- __dyHash
function __dyHash(s){let h=2166136261;for(let i=0;i<s.length;i++)h=Math.imul(h^s.charCodeAt(i),16777619);return h>>>0}

// ---- __dyPlan
function __dyPlan(){try{const R=window.ReactNativeWebView;if(!R||!R.postMessage)return;const s=__dyS(),L=__dyL,out=[],used=new Set;
 const add=(at,t,b)=>{const k=__dyDay(at);if(used.has(k)||at<Date.now()+6e4)return;used.add(k);out.push({at,t,b})};
 const cl=__dyCrateLeft();cl>0&&add(Date.now()+cl+6e4,L("📦 Sursat qutusu hazırdır","📦 Your ammo crate is ready"),L("Aç və coinləri götür — sonra yeni missiyaya!","Open it, take the coins — then on to a new mission!"));
 const nx=(s.streak%7)+1,c=__dyREW[nx-1];
 add(__dyAt(1,19,30),L(`🔥 Seriyan yanmasın — ${nx}-ci gün`,`🔥 Keep your streak — day ${nx}`),L(`Bu günün mükafatı: ${c} coin. Gir və götür!`,`Today's reward: ${c} coins. Come and take it!`));
 add(__dyAt(2,20,0),L("🎯 Günün missiyası gəldi","🎯 The mission of the day is here"),L("Bu gün ikiqat mükafat: +300 coin. Dəstə səni gözləyir.","Double reward today: +300 coins. Your squad is waiting."));
 add(__dyAt(4,19,0),L("Komandir, dəstə səni gözləyir","Commander, your squad is waiting"),L("Geri qayıt — 300 coin hədiyyə səni gözləyir.","Come back — a 300-coin gift is waiting for you."));
 R.postMessage("notif:plan|"+JSON.stringify(out))}catch(e){}}

// ---- __dyPool
function __dyPool(){const out=[];try{for(const m of ts){if(!m||m.inf&&!m.id)continue;for(const k of Q3(m)){if(k.id==="endless"||k.vown)continue;let st;try{st=Px(m,k.id)}catch(e){st="locked"}st!=="locked"&&out.push([m.id,k.id])}}}catch(e){}
 for(const id of["xt","at"]){const m=dl[id];if(m)for(const k of Q3(m))k.id!=="endless"&&out.push([m.id,k.id])}return out}

// ---- __dyMission
function __dyMission(){const s=__dyS(),today=__dyDay();if(s.dm&&s.dm.d===today&&s.dm.m)return s.dm;
 const P=__dyPool();if(!P.length)return null;let pick;
 if(__dyDone()<2){const D=rw()||{};pick=P.find(([m,k])=>!D[k==="main"?m:m+":"+k])||P[0]}else pick=P[__dyHash(today+"m")%P.length];
 s.dm={d:today,m:pick[0],k:pick[1],done:0};__dySave();return s.dm}

// ---- __dyTasks
function __dyTasks(){const s=__dyS(),today=__dyDay();if(s.tk&&s.tk.d===today)return s.tk;let ids;
 if(__dyDone()<3)ids=["win1","kill30","day1"];
 else{const h=__dyHash(today+"t"),A=["win1","kill30"],B=__dyT.slice(3).map(q=>q.id);ids=[A[h%2],"day1"];
  const r=B[(h>>>3)%B.length];ids.push(r);if(h%3===0)ids[1]=B[(h>>>7)%B.length]===r?B[((h>>>7)+1)%B.length]:B[(h>>>7)%B.length]}
 s.tk={d:today,ids,p:{},c:{}};__dySave();return s.tk}

// ---- __dyTask
function __dyTask(id){return __dyT.find(q=>q.id===id)}

// ---- __dyStreakState
function __dyStreakState(){const s=__dyS(),today=__dyDay(),n=__dyNum(today);
 if(s.got===today)return{can:!1,day:s.streak};
 const gap=s.got?n-__dyNum(s.got):99;return{can:!0,day:gap===1?s.streak%7+1:1,gap}}

// ---- __dyClaimStreak
function __dyClaimStreak(){const s=__dyS(),st=__dyStreakState();if(!st.can)return 0;const c=__dyREW[st.day-1];
 s.streak=st.day;s.got=__dyDay();__coin(c,"streak");st.gap>=3&&st.gap<99&&(__coin(300,"comeback"),__dyToast(__dyL("Xoş gəldin geri!","Welcome back!"),"+300"));
 __ev("bq_streak",{day:st.day,c});__dySave();__dyPlan();return c}

// ---- __dyClaimTask
function __dyClaimTask(id){const tk=__dyTasks(),q=__dyTask(id);if(!q||tk.c[id]||(tk.p[id]|0)<q.n)return 0;tk.c[id]=1;__coin(q.c,"task");__ev("bq_task",{id,c:q.c});__dySave();return q.c}

// ---- __dyCrateLeft
function __dyCrateLeft(){const c=__dyS().cr;return c?Math.max(0,c.at-Date.now()):-1}

// ---- __dyOpenCrate
function __dyOpenCrate(){const s=__dyS();if(!s.cr)return 0;const c=150+Math.floor(Math.random()*6)*50;s.cr=null;__coin(c,"crate");__ev("bq_crate",{c});__dySave();__dyPlan();return c}

// ---- __dyWin
function __dyWin(){try{const st=x.stats||{},m=x.map||{},s=__dyS(),dm=__dyMission(),mid=m.mid||"main";
 const isDaily=!!(dm&&!dm.done&&dm.m===(m.base||m).id&&dm.k===mid);
 const w={kills:st.kills|0,heads:st.heads|0,silent:st.silent|0,map:(m.base||m).id,diff:x.diffKey,coop:!!x.coop,daily:isDaily};
 if(isDaily){dm.done=1;__coin(300,"daily");__dyToast(__dyL("Günün missiyası qazanıldı!","Mission of the day won!"),"+300");__ev("bq_daily_win",{map:w.map,mid})}
 const tk=__dyTasks();let ready=0;for(const id of tk.ids){const q=__dyTask(id);if(!q||tk.c[id])continue;const was=tk.p[id]|0;tk.p[id]=Math.min(q.n,was+(q.f(w)|0));tk.p[id]>=q.n&&was<q.n&&ready++}
 ready&&setTimeout(()=>__dyToast(__dyL("Gündəlik tapşırıq tamamlandı","Daily task complete"),__dyL("menyuda al","claim in the menu")),isDaily?2600:300);
 if(!s.cr){s.cr={at:Date.now()+(s.seen?4:3)*36e5};s.seen=1}
 __dySave();__dyPlan()}catch(e){console.warn("daily",e)}}

// ---- __dyInit
function __dyInit(){try{IH.crate=1e9}catch(e){}
 const box=document.createElement("div");box.id="dy-box";box.hidden=!0;box.innerHTML='<div class="dy-card"></div>';document.body.appendChild(box);__DY.ui=box;
 box.addEventListener("click",async e=>{const t=e.target.closest("button");if(e.target===box)return __dyClose();if(!t)return;oe&&oe("ui");
  if(t.classList.contains("dy-x"))return __dyClose();
  if(await __wlClick(t))return;
  if(t.classList.contains("dy-claim")){const c=__dyClaimStreak();c&&__dyToast(__dyL("Seriya mükafatı","Streak reward"),"+"+c);__dyRender();__wlCan()&&setTimeout(()=>{const i=document.getElementById("wl-in");i&&i.scrollIntoView({block:"center"})},200);return}
  if(t.dataset.tk){const c=__dyClaimTask(t.dataset.tk);c&&__dyToast(__dyL("Tapşırıq mükafatı","Task reward"),"+"+c);__dyRender();return}
  if(t.classList.contains("dy-open")){const c=__dyOpenCrate();c&&__dyToast(__dyL("Sursat qutusu","Ammo crate"),"+"+c);__dyRender();return}
  if(t.classList.contains("dy-ad")){t.disabled=!0;const ok=await M3("crate");if(ok){const c=__dyOpenCrate();__dyToast(__dyL("Sursat qutusu","Ammo crate"),"+"+c)}__dyRender();return}
  if(t.classList.contains("dy-go")){const dm=__dyMission();__dyClose();dm&&(__ev("bq_daily_go",{map:dm.m,mid:dm.k}),Cp(dm.m,dm.k));return}});
 const pane=document.querySelector('#s-menu .mpane[data-pane="play"]')||document.querySelector("#s-menu nav.menu");
 if(pane){const b=document.createElement("button");b.className="mbtn";b.id="b-daily";b.addEventListener("click",()=>{Yg&&Yg(),__dyOpen()});
  const cmp=pane.querySelector("#b-campaign");cmp&&cmp.nextSibling?pane.insertBefore(b,cmp.nextSibling):pane.appendChild(b)}
 __dyTasks();__dyMission();__dyBadge();__dyPlan();__wlInit();
 setInterval(__dyBadge,6e4);window.__DYX={S:__dyS,win:__dyWin,open:__dyOpen,claim:__dyClaimStreak,task:__dyClaimTask,crate:__dyOpenCrate,plan:__dyPlan,mission:__dyMission,tasks:__dyTasks,day:__dyDay}}
