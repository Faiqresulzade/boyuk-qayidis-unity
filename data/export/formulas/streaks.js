// streaks: source of the old game's functions (2.9.16), read from the running page. Reference for the C# port.

// ---- __ksKill
function __ksKill(e,t){try{const s=x.stats;if(!s)return;t&&t.head&&__skHead();
 if((s.deaths|0)!==__KS.d){__KS.n=0;__KS.d=s.deaths|0}
 if(!__ksOff()){__KS.n++;__KS.best=Math.max(__KS.best,__KS.n);const n=__KS.n,P=x.player;
  if(n===5){__KS.uav=20;Ws("drone");x.hud.toast(__ksL("PUA kəşfiyyatı","Drone recon"),__ksL("5 seriya · düşmənlər işarələndi","5 streak · enemies marked"));x.hud.radio(__ksL("Qərargah: PUA havadadır, düşmənləri işarələyirik.","HQ: drone is up, marking hostiles."));__ev("bq_streak_rw",{k:"uav",map:x.map.id})}
  if(n===10){P.air=(P.air|0)+1;oe("stage");x.hud.toast(__ksL("Hava zərbəsi hazırdır","Air strike ready"),__ksL("10 seriya · HAVA düyməsi","10 streak · AIR button"));x.hud.radio(__ksL("Qərargah: Su-25 yoldadır. Hədəfi göstər.","HQ: Su-25 inbound. Mark the target."));__ev("bq_streak_rw",{k:"air",map:x.map.id})}
  if(n===15){P.arty=(P.arty|0)+1;oe("stage");x.hud.toast(__ksL("Artilleriya dəstəyi","Artillery support"),__ksL("15 seriya · +1 ART","15 streak · +1 ART"));const S=__skS();S.ks15||(S.ks15=1,__skSave(),__skCheck());__ev("bq_streak_rw",{k:"arty",map:x.map.id})}
  __ksBar()}
 __kcMaybe(e)}catch(er){console.warn("ks",er)}}

// ---- __ksReset
function __ksReset(){__KS.n=0;__KS.d=x.stats?x.stats.deaths|0:0;__KS.uav=0;__KS.best=0;__KC.shot=null;__KC.on=0;__KC.pv=0;const P=x.player;P&&(P.air=0);__ksBar()}

// ---- __ksTick
function __ksTick(dt){try{__ksUav(dt);__ksAirTick(dt);__skTick(dt);if(__KS.el&&!__KS.el.hidden){__KS.showT=(__KS.showT||0)-dt;const rv=document.getElementById("bqx-rev");(__KS.showT<=0||rv&&!rv.hidden)&&(__KS.el.hidden=!0)}if((__KS.bt=(__KS.bt||0)-dt)<=0){__KS.bt=.25;__ksBtn();__ksDroneAd()}}catch(e){console.warn("ksT",e)}}

// ---- __ksAir
function __ksAir(){const P=x.player;if(!P||P.dead||x.mode!=="playing")return;if(x.__air){x.hud.hint(__ksL("Hava zərbəsi artıq yoldadır","Air strike already inbound"),2);return}if(!(P.air>0))return;
 const m=x.camera.matrixWorld.elements,c=x.camera.position,dx=-m[8],dy=-m[9],dz=-m[10];let hit=null;for(let d=4;d<300;d+=2){const px=c.x+dx*d,py=c.y+dy*d,pz=c.z+dz*d;if(Z(px,pz)>=py){hit=[px,pz,d];break}}
 if(!hit){x.hud.hint(__ksL("Hədəf tapılmadı — nişanı yerə tut","No target — aim at the ground"),2.5);return}if(hit[2]<25){x.hud.hint(__ksL("Çox yaxındır — ən azı 25 m uzağa nişan al","Too close — aim at least 25 m away"),2.5);return}
 const L=Math.hypot(dx,dz)||1;P.air--;x.__air={x:hit[0],z:hit[1],ux:dx/L,uz:dz/L,t:3,n:5,next:0,w:0};oe("ui");Ws("radio");
 x.hud.radio(__ksL(`Su-25: hədəf qəbul edildi, ${Math.round(hit[2])} m. Üç saniyə!`,`Su-25: target locked, ${Math.round(hit[2])} m. Three seconds!`));__ev("bq_use",{what:"airstrike",map:x.map.id})}

// ---- __ksUav
function __ksUav(dt){const c0=__KS.cv;if(!(__KS.uav>0)||x.mode!=="playing"||__ksOff()){c0&&(c0.hidden=!0);__KS.uav=x.mode==="playing"?Math.max(0,__KS.uav-dt):__KS.uav;return}
 __KS.uav-=dt;let cv=c0;if(!cv){const h=document.getElementById("hud");if(!h)return;cv=__KS.cv=document.createElement("canvas");cv.id="ks-uav";h.appendChild(cv)}cv.hidden=!1;
 const W=innerWidth,H=innerHeight,dp=Math.min(2,devicePixelRatio||1);cv.width!==Math.round(W*dp)&&(cv.width=Math.round(W*dp),cv.height=Math.round(H*dp));
 const g=cv.getContext("2d");g.setTransform(dp,0,0,dp,0,0);g.clearRect(0,0,W,H);const cam=x.camera,P=x.player,v=__KS.v||(__KS.v=new Yi.Vector3);if(!cam||!P)return;
 const a=Math.min(1,__KS.uav/2)*(.75+.25*Math.sin(performance.now()/180));g.lineWidth=2;
 for(const e of x.enemies){if(e.dead||e.gone)continue;const d=Math.hypot(e.pos.x-P.pos.x,e.pos.z-P.pos.z);if(d>250)continue;
  v.set(e.pos.x,e.pos.y+2.15,e.pos.z).project(cam);if(v.z>1||v.x<-1.1||v.x>1.1||v.y<-1.1||v.y>1.1)continue;
  const sx=(v.x+1)/2*W,sy=(1-v.y)/2*H,r=d<60?9:d<130?7:5;
  g.globalAlpha=a;g.fillStyle="rgba(255,60,48,.35)";g.strokeStyle="#ff4a3d";g.beginPath();g.moveTo(sx,sy-r);g.lineTo(sx+r,sy);g.lineTo(sx,sy+r);g.lineTo(sx-r,sy);g.closePath();g.fill();g.stroke()}
 g.globalAlpha=1;g.font="700 13px monospace";g.fillStyle="#ff8a7a";g.textAlign="center";g.fillText(`PUA ${Math.ceil(__KS.uav)} s`,W/2,52)}
