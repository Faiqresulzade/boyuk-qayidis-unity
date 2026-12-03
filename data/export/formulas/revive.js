// revive: source of the old game's functions (2.9.16), read from the running page. Reference for the C# port.

// ---- __frLeft
function __frLeft(){x.__frM!==x.mission&&(x.__frM=x.mission,x.__frUsed=0);return Math.max(0,3-(x.__frUsed|0))}

// ---- __frTry
function __frTry(){const b=mt("b-revive");if(!b||b.dataset.free!=="1"||x.mode!=="dead")return!1;x.__frUsed=(x.__frUsed|0)+1;
 __ev("bq_free_revive",{map:x.map&&x.map.id||"",n:x.__frUsed});delete b.dataset.free;oU();return!0}

// ---- __rvStart
function __rvStart(){const P=x.player;if(!P||P.dead||x.mode!=="playing")return;const a=__bqxDown();if(!a||!a.down)return;
 if(!(P.medkits>0)){x.hud.hint(__rvL("Tibbi çanta qalmayıb","No medkits left"),2);return}__RV.h={a,t:0,t0:performance.now()};oe("ui")}

// ---- __rvTick
function __rvTick(a,dt){const P=x.player,st=a.rig.st;
 if(a.deathT>__RVT){a.gone=!0;a.down=0;Object.assign(st,{dead:!0,deathT:0,crawl:!1,wounded:0,vx:0,vz:0,deathBack:1,deathSide:0});
  x.hud.radio(__rvL(`${a.name} şəhid oldu. Allah rəhmət eləsin.`,`${a.name} has fallen. Rest in peace.`));try{__ev("bq_sq_lost",{map:x.map.id})}catch(e){}return}
 let vx=0,vz=0;if(a.crawlT>0&&P){a.crawlT-=dt;const dx=P.pos.x-a.x,dz=P.pos.z-a.z,d=Math.hypot(dx,dz);if(d>3){const sp=.32;vx=dx/d*sp;vz=dz/d*sp;a.x+=vx*dt;a.z+=vz*dt;a.y=Z(a.x,a.z);st.yaw=Math.atan2(dx,dz)}}
 st.x=a.x;st.y=a.y;st.z=a.z;st.vx=vx;st.vz=vz;st.crawl=!0;st.dead=!1;
 if((a.callT-=dt)<=0){a.callT=12;P&&Math.hypot(P.pos.x-a.x,P.pos.z-a.z)>12&&x.hud.radio(__rvL(`${a.name}: Kömək! Qan itirirəm — ${Math.max(0,__RVT-a.deathT|0)} saniyə!`,`${a.name}: Help! I'm bleeding — ${Math.max(0,__RVT-a.deathT|0)} s!`))}}

// ---- __rvUp
function __rvUp(a){const P=x.player;P.medkits=Math.max(0,(P.medkits|0)-1);a.dead=!1;a.down=0;a.gone=!1;a.hp=50;a.wound=!0;a.deathT=0;a.hitT=x.time;a.tgt=null;
 Object.assign(a.rig.st,{dead:!1,deathT:0,crawl:!1,wounded:0,vx:0,vz:0});x.stats.score+=200;x.stats.revivesSq=(x.stats.revivesSq|0)+1;oe("pickup");
 x.hud.radio(__rvL(`${a.name}: Sağ ol, komandir! Sıradayam.`,`${a.name}: Thanks, sir! Back in line.`));x.hud.toast(__rvL("Yoldaş qaldırıldı","Squad mate revived"),"+200");try{__ev("bq_use",{what:"revive",map:x.map.id})}catch(e){}}

// ---- __rvDown
function __rvDown(a){a.dead=!0;a.down=1;a.hp=0;a.deathT=0;a.gone=!1;a.crawlT=5+Math.random()*3;a.callT=9;
 Object.assign(a.rig.st,{dead:!1,deathT:0,crawl:!0,wounded:1,mode:"relaxed",crouch:!1,kneel:!1,vx:0,vz:0,static:null});
 Ws("radio");x.hud.radio(__rvL(`${a.name}: Yaralandım! Kömək edin! (${__RVT} saniyə — yanına gəl, QALDIR düyməsini saxla)`,`${a.name}: I'm hit! Help! (${__RVT} s — get to him and hold REVIVE)`));
 try{__ev("bq_sq_down",{map:x.map.id})}catch(e){}}
