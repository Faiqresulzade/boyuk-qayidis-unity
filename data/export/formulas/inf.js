// inf: source of the old game's functions (2.9.16), read from the running page. Reference for the C# port.

// ---- __iRng
function __iRng(seed){let a=(seed>>>0)||1;return()=>{a=a+0x6D2B79F5|0;let t=Math.imul(a^a>>>15,1|a);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296}}

// ---- __iPick
function __iPick(R,a){return a[Math.floor(R()*a.length)%a.length]}

// ---- __iDistrict
function __iDistrict(n){const C=__IDS.length,cyc=Math.floor((n-1)/C),R=__iRng(5113+cyc*977),a=__IDS.map((_,i)=>i);for(let i=a.length-1;i>0;i--){const j=Math.floor(R()*(i+1));[a[i],a[j]]=[a[j],a[i]]}
 if(cyc>0){const p=__iDistrict(cyc*C);if(__IDS[a[0]]===p){[a[0],a[1]]=[a[1],a[0]]}}return __IDS[a[(n-1)%C]]}

// ---- __iVillageK
function __iVillageK(k,i,R){let[az,en]=__IVL[((k-1)*3+i)%__IVL.length];
 if(R()<.2){const w=__iPick(R,[["Yuxarı","Upper"],["Aşağı","Lower"],["Böyük","Big"],["Kiçik","Little"]]);az=w[0]+" "+az;en=w[1]+" "+en}return[az,en]}

// ---- __infRegion
function __infRegion(k){
 if(__INF.cache[k])return __INF.cache[k];
 const T=__iT,R=__iRng(9001+k*7919),RB=__iRng(4242+k*104729);   // R: layout + texts, RB: build details (map.seed)
 const D=__iDistrict(k),biome=__iPick(R,D.b),num=__IBASE+k,heavy=k%5===0,lv=Math.min(1,(k-1)/40);
 const dn=T(D.n[0],D.n[1]);
 // ---------- names ----------
 const vN=__iVillageK(k,0,R),hN=__iVillageK(k,1,R),fN=__iVillageK(k,2,R),htN=__iHeight(R,biome),opsN=__IOPS[__IOPO[(k-1)%__IOPO.length]];
 const opR=__iPick(R,[["Gözətçi","Lookout"],["Qartal","Eagle"],["Daşlı","Stony"],["Ardıclı","Juniper"],["Sıldırım","Sheer"],["Qızıl","Red"],["Dumanlı","Misty"]]);
 const V1n=T(vN[0],vN[1]),H2n=T(hN[0],hN[1]),HTn=T(htN[0],htN[1]),FMn=T(fN[0]+" ferması",fN[1]+" farm"),OPx=T(opR[0]+" qayası",opR[1]+" Rock"),
  RVn=D.riv.length?T(...__iPick(R,D.riv)):null;
 const opT=T(`Əməliyyat «${opsN[0]}»`,`Operation "${opsN[1]}"`);
 // ---------- canonical layout (u forward, v sideways); s = which side the lookout rock is on ----------
 const s=R()<.5?1:-1,J=(a,b)=>a+(b-a)*R();
 const C={
  B:{u:-215,v:s*J(70,100)},V1:{u:J(-62,-38),v:-s*J(5,30)},H2:{u:J(125,145),v:s*J(10,45)},HT:{u:J(176,198),v:s*J(45,75)},
  DP:{u:J(-5,20),v:-s*J(128,148)},AR:{u:J(140,160),v:-s*J(160,178)},OP:{u:J(-82,-64),v:s*J(158,172)},
  FM:{u:J(-132,-112),v:-s*J(140,160)},LZ:{u:-196,v:-s*J(40,70)}};
 C.A1={u:-150,v:C.B.v};C.A2={u:-150,v:C.V1.v};C.A3={u:C.V1.u-48,v:C.V1.v};
 C.RU=58;C.ruA=J(14,22);C.ruB=J(4,8);C.ruP=J(0,6.28);
 const ru=v=>C.RU+C.ruA*Math.sin(v*.012+C.ruP)+C.ruB*Math.sin(v*.031+1.3);
 C.BRv=(C.V1.v+C.H2.v)/2;C.BR={u:ru(C.BRv),v:C.BRv};
 // world transform (8 symmetries)
 const sw=R()<.5,su=R()<.5?1:-1,sv=R()<.5?1:-1;
 const W=(u,v)=>sw?{x:sv*v,z:su*u}:{x:su*u,z:sv*v},Cc=(x,z)=>sw?{u:z*su,v:x*sv}:{u:x*su,v:z*sv};
 const P={};for(const q in C)typeof C[q]==="object"&&(P[q]=W(C[q].u,C[q].v));
 const wp=(u,v)=>{const p=W(u,v);return[p.x,p.z]};
 // roads (canonical polylines → world)
 const rdC=[
  [[C.B.u,C.B.v],[C.A1.u,C.A1.v],[C.A2.u,C.A2.v],[C.A3.u,C.A3.v],[C.V1.u,C.V1.v],[C.BR.u-16,C.BRv],[C.BR.u+16,C.BRv],[C.H2.u,C.H2.v],[C.HT.u-24,C.HT.v*.7]],
  [[C.V1.u,C.V1.v],[(C.V1.u+C.DP.u)/2+8,(C.V1.v+C.DP.v)/2],[C.DP.u,C.DP.v]],
  [[C.H2.u,C.H2.v],[(C.H2.u+C.AR.u)/2,(C.H2.v+C.AR.v)/2-s*10],[C.AR.u-10,C.AR.v+s*8]],
  [[255,-s*150],[200,-s*120],[150,-s*110],[110,-s*80],[C.H2.u-6,C.H2.v-s*20]],                       // the enemy's road in from the east edge
  [[C.FM.u,C.FM.v],[(C.FM.u+C.LZ.u)/2,(C.FM.v+C.LZ.v)/2+s*8],[C.LZ.u,C.LZ.v]]];
 const RD=rdC.map(L=>L.map(([u,v])=>wp(u,v)));
 const rdD=(x,z)=>{let d=1e9;for(const L of RD)d=Math.min(d,__iSeg(x,z,L));return d},road=(x,z)=>rdD(x,z)<3.4;
 // sight lines that must stay clear: sniper nest → square, spotter hill → battery
 const HV=[0,1,2].map(i=>{const a=i*2.1+R(),r=4+R()*4;return{x:P.V1.x+Math.cos(a)*r,z:P.V1.z+Math.sin(a)*r}});
 const NEST=W(C.OP.u+4*Math.sign(C.V1.u-C.OP.u),C.OP.v-s*4);
 const G1=W(C.AR.u-7,C.AR.v+s*3),G2=W(C.AR.u+8,C.AR.v-s*4),GR=W(C.AR.u+2,C.AR.v-s*16);
 const SL=[...HV.map(h=>[[NEST.x,NEST.z],[h.x,h.z]]),...[G1,G2,GR].map(g=>[[P.HT.x,P.HT.z],[g.x,g.z]]),
  ...[[200,-s*120],[160,-s*112],[125,-s*90]].map(([u,v])=>{const q=W(u,v);return[[P.HT.x,P.HT.z],[q.x,q.z]]})];
 const sight=(x,z,w=8)=>SL.some(q=>__iSeg(x,z,q)<w);
 // ---------- terrain ----------
 const o1=R()*50,o2=R()*50,o3=R()*50,o4=R()*50,bH=biome==="mtn"?40:biome==="riv"?18:12,WL=bH+0.2;
 const hills=[[C.HT,biome==="mtn"?22:biome==="riv"?16:10,48],[C.OP,biome==="mtn"?16:12,38],[C.AR,biome==="pln"?5:9,40]];   // wide hills (narrow ones looked like domes)
 for(let i=0;i<5;i++)hills.push([{u:J(-240,240),v:J(-240,240)},biome==="mtn"?J(10,26):biome==="riv"?J(6,14):J(3,8),J(50,110)]);
 function base(u,v){
  let h=bH+(biome==="mtn"?14:biome==="riv"?8:6)*(ki(u*.006+o1,v*.006+o2,4)-.5)+(biome==="pln"?2:3)*(ki(u*.02+o3,v*.02+o4,3)-.5)+1.1*(zn(u*.02+3,v*.02)-.5);
  for(const[c,a,r]of hills)h+=fi(u,v,c.u,c.v,r,a);
  if(biome==="mtn"){const vc=40*Math.sin(u*.008+o1),d=Math.abs(v-vc);h+=60*Yt((d-120)/170)+8*Yt((d-40)/90)*(ki(u*.01,v*.01+o2,3)-.3)}
  if(biome==="riv"){const d=Math.abs(u-ru(v));h=WL+2.6+.16*Math.max(0,d-12)+(h-bH)*Math.min(1,d/50)}
  const e=Math.max(Math.abs(u),Math.abs(v))-292;if(e>0)h+=e*(biome==="mtn"?.1:.06)+(ki(u*.006,v*.006,3)-.42)*e*.14;   // gentle rise past the edge (steep rises read as a wall in the fog)
  return h}
 const FL=[[C.B,40,1],[C.V1,62,.9],[C.H2,40,.9],[C.DP,20,.85],[C.AR,26,.8],[C.FM,28,.85],[C.LZ,20,1],[C.A1,12,.7],[C.A2,12,.7]].map(([c,r,k])=>[c,r,k,base(c.u,c.v)]);
 const FLt=[[C.HT,13,.85,base(C.HT.u,C.HT.v)],[C.OP,9,.9,base(C.OP.u,C.OP.v)]];
 const nestC=Cc(NEST.x,NEST.z),nestH=base(nestC.u,nestC.v);
 function hC(u,v){let h=base(u,v);
  for(const[c,r,k,t]of FL)h=Nn(h,u,v,c.u,c.v,r,t,k);
  for(const[c,r,k,t]of FLt)h=Nn(h,u,v,c.u,c.v,r,t,k);
  h=Nn(h,u,v,nestC.u,nestC.v,6,nestH,.9);
  if(biome==="riv"){const d=Math.abs(u-ru(v));d<10&&(h=Math.min(h,WL-1.1+Math.max(0,d-4.5)*.62))}
  return h}
 const height=(x,z)=>{const c=Cc(x,z);let h=hC(c.u,c.v);const rd=rdD(x,z);rd<7&&(h-=1.1*(zn(x*.02+7,z*.02)-.5)*(1-__iSm(rd/7)));return h};
 const isWater=biome==="riv"?(x,z)=>{const c=Cc(x,z);return Math.abs(c.u-ru(c.v))<6}:null;
 const PAL={mtn:{grassA:"#55683a",grassB:"#617040",grassC:"#4a5e34",rockSlope:.62,rockA:"#8a857c",rockB:"#66625b"},
  pln:{grassA:"#7b7c45",grassB:"#8a8550",grassC:"#6c7040",rockSlope:.8,rockA:"#8f877a",rockB:"#6d665c"},
  riv:{grassA:"#5d7038",grassB:"#6a783f",grassC:"#526433",rockSlope:.72,rockA:"#8a837a",rockB:"#69635c"}}[biome];
 const tc=new xt(),FC={mtn:["#5a6b3a","#63703f","#4f6236","#6d7444","#566a3a"],pln:["#82804a","#8f8752","#77783f","#9a8f58","#7f7a45","#868045"],riv:["#647540","#6f7a44","#5a6c3a","#74783f","#61713c"]}[biome];
 const terrain={
  bounds:{x0:-600,x1:600,z0:-600,z1:600},hbounds:{x0:-310,x1:310,z0:-310,z1:310},
  meshAxes(t){const a=[],st=t?4:2.8;for(let v=-600;v<-320;v+=24)a.push(v);for(let v=-320;v<=320;v+=st)a.push(v);for(let v=344;v<=600;v+=24)a.push(v);return[a,a.slice()]},
  height,isWater,palette:PAL,
  paint(x,z,h,sl,n,c){
   if(Math.max(Math.abs(x),Math.abs(z))<300){const px=Math.floor((x+400)/46),pz=Math.floor((z+400)/36),q=((px*73856093^pz*19349663^k*83492791)>>>0)%FC.length;c.lerp(tc.set(FC[q]),biome==="pln"?.45:.3)}
   isWater&&isWater(x,z)?c.set("#6f6a58").multiplyScalar(.9+n*.15):road(x,z)&&c.set(biome==="pln"?"#94846a":"#857862").multiplyScalar(.9+n*.18);
   for(const q of[P.V1,P.H2]){const d=G(x-q.x,z-q.z);d<56&&c.lerp(tc.set("#80765a"),.3*(1-__iSm((d-30)/26)))}
   G(x-P.B.x,z-P.B.z)<46&&c.lerp(tc.set("#857a5a"),.42)},
  noRock:(x,z)=>road(x,z)||G(x-P.B.x,z-P.B.z)<50||G(x-P.V1.x,z-P.V1.z)<60||G(x-P.H2.x,z-P.H2.z)<40||G(x-P.LZ.x,z-P.LZ.z)<22||G(x-P.FM.x,z-P.FM.z)<28||G(x-P.DP.x,z-P.DP.z)<20,
  noGrass:(x,z)=>road(x,z)||G(x-P.LZ.x,z-P.LZ.z)<9||G(x-NEST.x,z-NEST.z)<8};
 // ---------- spots (enemy positions with sandbags/trenches), shared by the three missions ----------
 const SPOTS={};const spot=(key,p,face,c,w,o)=>{SPOTS[key]||(SPOTS[key]={p,face,c,w,o:o||{}});return key};
 const toward=(a,b,d)=>{const L=G(b.x-a.x,b.z-a.z)||1;return{x:a.x+(b.x-a.x)/L*d,z:a.z+(b.z-a.z)/L*d}};
 const side=(a,b,d)=>{const L=G(b.x-a.x,b.z-a.z)||1;return{x:a.x-(b.z-a.z)/L*d,z:a.z+(b.x-a.x)/L*d}};
 const EB=W(255,-s*150);   // where the enemy comes from (east edge)
 // ---------- landmarks ----------
 const LMT={
  v1:[`${V1n}`,T(`${dn} rayonunda kənd. Evlərin çoxu uçulub, küçələrdə köhnə maşınlar qalıb.`,`A village in ${dn} district. Most houses are in ruins; old cars are left in the streets.`)],
  h2:[`${H2n}`,T(`Yolun üstündə kiçik kənd.`,`A small village on the road.`)],
  ht:[`${HTn}`,T(`Ətrafa baxan yüksəklik: buradan yol və hər iki kənd görünür.`,`A height overlooking the area: the road and both villages can be seen from here.`)],
  op:[`${OPx}`,T(`Kəndə baxan sıldırım qaya.`,`A steep rock overlooking the village.`)],
  dp:[T("Köhnə anbar","Old depot"),T(`Tərk edilmiş anbar binaları.`,`Abandoned depot buildings.`)],
  fm:[FMn,T(`Uçulmuş ferma və bağ.`,`A ruined farm and orchard.`)],
  ar:[T("Yayla","The plateau"),T(`Şərqdəki yayla. Toplar üçün əlverişli mövqedir.`,`The plateau in the east. A good position for guns.`)]};
 const LM=[
  {id:"v1",name:LMT.v1[0],x:P.V1.x,z:P.V1.z,r:50,h:12,text:LMT.v1[1]},{id:"h2",name:LMT.h2[0],x:P.H2.x,z:P.H2.z,r:32,h:10,text:LMT.h2[1]},
  {id:"ht",name:LMT.ht[0],x:P.HT.x,z:P.HT.z,r:24,h:12,text:LMT.ht[1]},{id:"op",name:LMT.op[0],x:P.OP.x,z:P.OP.z,r:20,h:12,text:LMT.op[1]},
  {id:"dp",name:LMT.dp[0],x:P.DP.x,z:P.DP.z,r:16,h:9,text:LMT.dp[1]},{id:"fm",name:LMT.fm[0],x:P.FM.x,z:P.FM.z,r:22,h:9,text:LMT.fm[1]}];
 RVn&&biome==="riv"&&LM.push({id:"cay",name:RVn+T(" çayı"," river"),x:P.BR.x,z:P.BR.z,r:18,h:8,text:T(`${RVn} çayı. Keçid yalnız körpüdəndir.`,`The ${RVn} river. The only crossing is the bridge.`)});
 // ---------- build ----------
 const roofs=biome==="pln"?["#8a4b36","#7c7a76","#94523a","#6f6b66"]:["#7d4a36","#8c5a3e","#6b6e6a","#5f625e"];
 const treeCols={mtn:["#2f4a2a","#36502c","#3e5a30","#4a6234","#2b4426","#556a38"],pln:["#6b6a2f","#7a6f30","#5d6a2e","#8a7a34","#4d5f2e"],riv:["#3c5a2a","#466330","#52702f","#5a6a2c","#35502a"]}[biome];
 function village(n,c,rings,dens,ruinP,exclR){const{rr,R:Rr,house,ruin,lowWall,addTree,treeOK,car}=n;const out=[];
  for(let gz=-rings;gz<=rings;gz++)for(let gx=-rings;gx<=rings;gx++){
   if(Math.abs(gx)+Math.abs(gz)>rings+1||Rr()>dens||Math.abs(gx)<=0&&Math.abs(gz)<=0)continue;
   const px=c.x+gx*15.5+rr(-2.5,2.5),pz=c.z+gz*15+rr(-2.5,2.5);
   if(rdD(px,pz)<9.5||sight(px,pz,9)||G(px-c.x,pz-c.z)<(exclR||12))continue;
   Rr()<ruinP?ruin(px,pz,rr(6,8.5),rr(6,8)):house(px,pz,rr(6.5,9),rr(6,8),Rr()<.25?2:1,{roof:roofs[Math.floor(Rr()*roofs.length)]});out.push({x:px,z:pz});
   if(Rr()<.45){const q=Rr()<.5?-1:1;lowWall(px-6,pz+q*6.5,px+6,pz+q*6.5,1.1)}
   for(let i=0;i<2;i++){const tx=px+rr(-9,9),tz=pz+rr(-8,8);G(tx-c.x,tz-c.z)>14&&rdD(tx,tz)>6&&!sight(tx,tz,5)&&treeOK(tx,tz,1.4)&&addTree(tx,tz,rr(.8,1.2),void 0,!0)}}
  for(let i=0;i<3;i++){const cx=c.x+rr(-30,30),cz=c.z+rr(-30,30);rdD(cx,cz)>4&&rdD(cx,cz)<9&&car(cx,cz,Rr()<.6,"#3b3a36")}
  return out}
 function build(n){
  n.coniferP=biome==="mtn"?.55:biome==="riv"?.18:.06;n.houseStyle="mix";n.damageP=biome==="pln"?.6:.42;
  const{THREE:T3,B:Bt_,rr,R:Rr,addTree,addRock,treeOK,ruin,house,out,bagWall,sandbags,addBoxC,mm,label,lowWall,crate,car}=n;
  n.setTreeColors(treeCols);
  const tent=(x,z,ry,w,d,c)=>{const y=Z(x,z);Bt_.plain.add(new T3.BoxGeometry(w,1.6,d),x,y+.8,z,c,{ry});
   Bt_.plain.add(new T3.CylinderGeometry(w*.52,w*.52,d,4,1,!1,Math.PI/4),x,y+1.6,z,c,{ry,rx:Math.PI/2,sy:.55});addBoxC(x,z,Math.max(w,d),Math.max(w,d),y,2.4,{cover:"tall"});mm(x,z,w,d,"house")};
  // our assembly area
  const b=P.B;tent(b.x-14,b.z+8,0,7,11,"#5b6040");tent(b.x+12,b.z+14,1.57,6,9,"#596042");n.truck(b.x+16,b.z-10);n.truck(b.x+21,b.z-10);
  for(let i=0;i<5;i++)crate(b.x-6+i*1.6,b.z-16,1.1);n.flagpole(b.x-2,b.z+20);sandbags(b.x-26,b.z-24,b.x-10,b.z-24);
  // river + bridge
  if(biome==="riv"){Fa(n,sw?(x=>su*ru(x*sv)):(z=>su*ru(z*sv)),-600,600,12,WL,"#4f7478",!sw);
   n.bridge(P.BR.x,P.BR.z,26,6,WL+3.1,3,!sw,{tint:"#b0a48c"})}
  // villages
  village(n,P.V1,3,.9,biome==="pln"?.4:.28,13);village(n,P.H2,2,.85,.3,10);
  // the farm
  ruin(P.FM.x-8,P.FM.z-4,9,7);house(P.FM.x+10,P.FM.z-8,8,7,1,{roof:"#8a4b36"});lowWall(P.FM.x-16,P.FM.z+12,P.FM.x+16,P.FM.z+12,1.2);car(P.FM.x+4,P.FM.z+18,!0,"#3b3a36");
  // the old depot
  house(P.DP.x-8,P.DP.z+6,10,7,1,{roof:"#6f7a78"});ruin(P.DP.x+10,P.DP.z-8,8,6);for(let i=0;i<6;i++)crate(P.DP.x-4+i*1.5,P.DP.z-4,1);n.truck(P.DP.x+12,P.DP.z+8);
  // the height: bunker, tower, flag, a rock block for a marksman
  n.bunker(P.HT.x+7,P.HT.z+6,N(P.HT.x,P.HT.z,P.H2.x,P.H2.z));n.watchtower(P.HT.x-9,P.HT.z-6,0);out.spots.htFlag=n.flagpole(P.HT.x,P.HT.z);
  {const q=W(C.HT.u-6,C.HT.v+s*9),y=n.block(q.x,q.z,3,3,3.4,"#8d857a");out.spots.htTop={x:q.x,y,z:q.z}}
  // the lookout rock (sniper nest): rocks around the shelf
  {const yaw=N(NEST.x,NEST.z,P.V1.x,P.V1.z);bagWall(NEST.x-Math.sin(yaw)*1.8,NEST.z-Math.cos(yaw)*1.8,yaw+Math.PI/2,3.6,.7);
   for(let i=0;i<3;i++){const a=yaw+Math.PI/2+(i-1)*1.1,sz=rr(1.2,1.8);addRock(NEST.x+Math.sin(a)*3.4,Z(NEST.x,NEST.z)-.4,NEST.z+Math.cos(a)*3.4,sz,sz*.8,sz,!1)}
   for(let i=0;i<30;i++){const a=Rr()*6.283,r=rr(8,34),tx=P.OP.x+Math.cos(a)*r,tz=P.OP.z+Math.sin(a)*r;if(sight(tx,tz,5))continue;Rr()<.5?addRock(tx,Z(tx,tz)-.5,tz,rr(.8,2.2),rr(.6,1.5),rr(.8,2.2),!1):treeOK(tx,tz,1.3)&&addTree(tx,tz,rr(.8,1.2))}}
  // battery plateau: gun pits
  for(const g of[G1,G2])for(let a=0;a<5;a++){const r=a/5*Math.PI*2+.6;a!==2&&bagWall(g.x+Math.cos(r)*5,g.z+Math.sin(r)*5,r+Math.PI/2,4.2,1)}
  n.truck(GR.x+10,GR.z+6);
  // LZ: a marked landing pad
  {const y=Z(P.LZ.x,P.LZ.z);Bt_.plain.add(new T3.BoxGeometry(12,.12,12),P.LZ.x,y+.06,P.LZ.z,"#9a988f");Bt_.plain.add(new T3.BoxGeometry(.9,.14,6),P.LZ.x-2,y+.08,P.LZ.z,"#e8e6de");Bt_.plain.add(new T3.BoxGeometry(.9,.14,6),P.LZ.x+2,y+.08,P.LZ.z,"#e8e6de");Bt_.plain.add(new T3.BoxGeometry(4,.14,.9),P.LZ.x,y+.08,P.LZ.z,"#e8e6de")}
  // enemy positions
  for(const key in SPOTS){const q=SPOTS[key];out.spots[key]=Ce(n,q.p.x,q.p.z,q.face,q.c,q.w,q.o)}
  // forests, road-side trees, rocks, wrecks
  const busy=(x,z,pad)=>road(x,z)||sight(x,z,5)||G(x-P.B.x,z-P.B.z)<50+pad||G(x-P.V1.x,z-P.V1.z)<58+pad||G(x-P.H2.x,z-P.H2.z)<38+pad||G(x-P.HT.x,z-P.HT.z)<20+pad||G(x-P.DP.x,z-P.DP.z)<22+pad||G(x-P.FM.x,z-P.FM.z)<28+pad||G(x-P.LZ.x,z-P.LZ.z)<24+pad||G(x-NEST.x,z-NEST.z)<10||G(x-G1.x,z-G1.z)<22||G(x-G2.x,z-G2.z)<22||G(x-GR.x,z-GR.z)<18||(isWater&&isWater(x,z));
  const forests=biome==="mtn"?20:biome==="riv"?14:6,dense=biome==="mtn"?.8:biome==="riv"?.6:.4;
  for(let f=0;f<forests;f++){const cx=rr(-280,280),cz=rr(-280,280),R0=rr(25,60),q=Math.round(R0*dense);
   for(let i=0;i<q;i++){const a=Rr()*6.283,r=Math.sqrt(Rr())*R0,tx=cx+Math.cos(a)*r,tz=cz+Math.sin(a)*r;!busy(tx,tz,4)&&treeOK(tx,tz,1.5)&&addTree(tx,tz,rr(.9,1.5))}}
  for(const L of RD)for(let i=0;i+1<L.length;i++){const[a,c2]=L[i],[cx,cz]=L[i+1],Lg=G(cx-a,cz-c2)||1,q=Math.max(1,Math.round(Lg/11));
   for(let j=0;j<=q;j++){if(Rr()<.45)continue;const t=j/q,sd=Rr()<.5?-1:1,tx=a+(cx-a)*t-(cz-c2)/Lg*7*sd,tz=c2+(cz-c2)*t+(cx-a)/Lg*7*sd;!busy(tx,tz,2)&&treeOK(tx,tz,1.2)&&addTree(tx,tz,rr(1,1.4),void 0,!0)}}
  const loose=biome==="mtn"?300:biome==="riv"?240:130;
  for(let i=0;i<loose;i++){const tx=rr(-290,290),tz=rr(-290,290);if(busy(tx,tz,6)||Rr()<.35)continue;treeOK(tx,tz,1.5)&&addTree(tx,tz,rr(.9,1.5))}
  if(biome==="riv")for(let i=0;i<120;i++){const v=rr(-290,290),u=ru(v)+(Rr()<.5?-1:1)*rr(8,22),p=W(u,v);busy(p.x,p.z,2)||treeOK(p.x,p.z,1.3)&&addTree(p.x,p.z,rr(1,1.6))}
  for(let i=0;i<(biome==="mtn"?140:70);i++){const tx=rr(-290,290),tz=rr(-290,290);if(busy(tx,tz,4))continue;const q=rr(.8,biome==="mtn"?2.6:1.8);addRock(tx,Z(tx,tz)-.4,tz,q,q*.65,q,!1)}
  for(let i=0;i<4;i++){const c=__iPick(Rr,RD),j=Math.floor(Rr()*(c.length-1)),[ax,az]=c[j],[bx,bz]=c[j+1],t=Rr(),q=side({x:ax+(bx-ax)*t,z:az+(bz-az)*t},{x:bx,z:bz},6);busy(q.x,q.z,-30)||car(q.x,q.z,Rr()<.6,"#3b3a36")}
  for(const l of LM)label(l.name,l.x,Z(l.x,l.z)+(l.h||10),l.z)}
 // ---------- region object (the "city") ----------
 const reg={id:"r"+k,inf:!0,infK:k,infBiome:biome,infDistrict:D.id,heavy,
  name:V1n,opTitle:opT,order:1000+k,
  date:T(`${dn} rayonu`,`${dn} district`),day:0,
  coords:`${(D.lat+(R()-.5)*.08).toFixed(2)}\xB0N ${(D.lon+(R()-.5)*.08).toFixed(2)}\xB0E`,
  occupied:"—",liberated:T("ərazi təmizləndi","area cleared"),seed:3000+k*13,
  drones:1,rpg:3,war:{craters:biome==="pln"?60:40,wrecks:3,burning:.25,ruinFires:biome==="pln"?2:1,rubble:biome==="pln"?40:26,burnt:.1,intensity:.5},
  backdrop:biome==="mtn"?{y:30,k:1.5}:biome==="riv"?{y:16,k:1.1}:{y:-4,k:.6},
  world:{minX:-262,maxX:262,minZ:-262,maxZ:262},terrain,landmarks:LM,
  collect:{kind:"page",name:T("Qeyd","Note"),label:T("Qeyd","Note"),items:[]},
  build,P,C,W,HV,NEST,G1,G2,GR,RD,EB,names:{V1n,H2n,HTn,FMn,OPx,RVn,dn,opT,ops:opsN},T};
 reg.spSub=T(`MÜHARİBƏDƏN SONRA · ${dn.toLocaleUpperCase("az")} RAYONU`,`AFTER THE WAR · ${dn.toUpperCase()} DISTRICT`)+`<span class="wide-only"> \xB7 ${reg.coords}</span>`;
 reg.spOcc=T(`<div><small>Rayon</small>${dn}</div><div class="lib"><small>Əməliyyat</small>${opsN[0]}</div>`,`<div><small>District</small>${dn}</div><div class="lib"><small>Operation</small>${opsN[1]}</div>`);
 __infMissions(reg,R,{spot,toward,side,sight,ru,biome,lv,heavy,k,s,sw,su,sv,rdC,J,EB});
 reg.facts=__infFacts(D,R,reg);
 return __INF.cache[k]=reg}

// ---- __infAdd
function __infAdd(n){const o=__INF.dl;if(o["r"+n])return o["r"+n];const r=__infRegion(n);o[r.id]=r;
 D3[r.id]={lon:+r.coords.split("\xB0E")[0].split(" ")[1]||46.7,lat:parseFloat(r.coords)||39.7};
 try{__MTN_SNOW[r.id]=r.infBiome==="mtn"?.8:r.infBiome==="riv"?.35:.12;__MTN_DRY[r.id]=r.infBiome==="pln"?.8:r.infBiome==="riv"?.35:.15}catch(e){}
 return r}

// ---- __infMissions
function __infMissions(reg,R,X){
 const T=__iT,P=reg.P,C=reg.C,W=reg.W,nm=reg.names,{spot,toward,side,biome,lv,heavy,k,s}=X;
 const at=(g,p,o={})=>({group:g,x:p.x,z:p.z,yaw:p.yaw??0,...o}),face=(p,t)=>({...p,yaw:N(p.x,p.z,t.x,t.z)}),cpt=(p,t)=>[p.x,p.z,N(p.x,p.z,t.x,t.z)];
 const cnt=Math.min(5,3+(lv>.3?1:0)+(heavy?1:0)),cnt2=Math.max(2,cnt-1),dn=nm.dn;
 const V1=P.V1,H2=P.H2,HT=P.HT,DP=P.DP,FM=P.FM,LZ=P.LZ,B=P.B,OP=P.OP,AR=P.AR,EB=X.EB;
 const wp=(u,v)=>W(u,v),road0=X.rdC[0].map(([u,v])=>{const q=W(u,v);return[q.x,q.z]});
 const cap=t=>t.charAt(0).toLocaleUpperCase("az")+t.slice(1);
 const join=ph=>__LANG==="en"?(ph.length===1?cap(ph[0]):cap(ph.slice(0,-1).join(", then "))+" and finally "+ph[ph.length-1])+".":(ph.length===1?cap(ph[0]):cap(ph[0])+(ph.length>2?", sonra "+ph.slice(1,-1).join(", "):"")+" və "+ph[ph.length-1])+".";
 // ---------- time of day / weather ----------
 const WX={clear:[[6,7,8,8,10],T("açıq hava","clear weather")],fog:[[13,13,9,9,9],T("duman","fog")],rain:[[11,11,11,13,13],T("yağış","rain")],dusk:[[10,10,12,12,15],T("axşamüstü","late afternoon")],dawn:[[3,4,5,6,6],T("dan yeri","daybreak")]};
 const todOf=(w,n)=>WX[w][0].slice(0,Math.max(1,n)).concat(Array(Math.max(0,n-5)).fill(WX[w][0][4]));
 // ---------- mission builder ----------
 const MB=()=>({st:[],sp:[],veh:[],g:0,ph:[],ng(){return++this.g}});
 const add=(m,st,ph)=>{m.st.push(st);ph&&m.ph.push(ph);return st};
 const S=(m,arr)=>m.sp.push(arr);
 // the enemy's group sizes grow with the region number; every 5th region has more and armour
 const pat=(g,c,r,n=2)=>{const o=[];for(let i=0;i<n;i++){const a=R()*6.283,q={x:c.x+Math.cos(a)*r,z:c.z+Math.sin(a)*r},w={x:c.x-Math.cos(a)*r*.8,z:c.z-Math.sin(a)*r*.8};o.push(at(g,q,{patrol:[[q.x,q.z],[w.x,w.z]]}))}return o};
 const vArt=(g,o={})=>[{key:"g1",type:"artillery",x:reg.G1.x,z:reg.G1.z,yaw:N(reg.G1.x,reg.G1.z,B.x,B.z),group:g,target:!0,...o},{key:"g2",type:"artillery",x:reg.G2.x,z:reg.G2.z,yaw:N(reg.G2.x,reg.G2.z,B.x,B.z),group:g,target:!0,...o},
  ...(lv>.25||heavy?[{key:"gr",type:"grad",x:reg.GR.x,z:reg.GR.z,yaw:N(reg.GR.x,reg.GR.z,B.x,B.z),group:g,target:!0,...o}]:[])];
 // ---------------- stage templates ----------------
 function tClear(m,o){const g=o.g||m.ng(),P0=o.P,F=o.from,k1=spot(o.key+"a",toward(P0,F,9),F,o.c||cnt,20),k2=spot(o.key+"b",side(P0,F,s*20),F,o.c2||cnt2,16,{props:!1});
  S(m,S_=>[...Bt(g,S_[k1],{mg:0}),...Bt(g,S_[k2],{mg:lv>.5?1:-1}),...pat(g,P0,16,o.pat??2)]);
  const st=add(m,{id:o.id,title:o.title,obj:o.obj,group:g,zone:[P0.x,P0.z],cp:cpt(toward(P0,F,40),P0),hint:o.hint,radio:o.radio,...(o.flag!==!1?{flagAt:[P0.x+6,P0.z+8]}:{}),...(o.targets?{targets:o.targets}:{})},o.ph);return g}
 function tRaise(m,o){const g=o.g||m.ng(),F=o.from,k1=spot("htA",toward(HT,F,12),F,cnt,18,{props:!1});
  S(m,S_=>[...Bt(g,S_[k1],{mg:1}),at(g,{x:S_.htTop.x,z:S_.htTop.z,yaw:N(S_.htTop.x,S_.htTop.z,F.x,F.z)},{y:S_.htTop.y,role:"sniper"}),...pat(g,HT,14,1),at(g,face({x:HT.x+3,z:HT.z-3},F))]);
  add(m,{id:o.id||"yuksek",title:nm.HTn,obj:T("Yüksəkliyi təmizlə və bayraq sanc","Clear the height and raise the flag"),type:"raise",flag:{x:HT.x,z:HT.z},group:g,zone:[HT.x,HT.z],cp:cpt(toward(HT,F,30),HT),
   hint:T("Yüksəklikdə bunker və pulemyot var. Bunkerə qumbara at; daşın üstündəki atıcıya diqqət.","There's a bunker and a machine gun on the height. Throw a grenade into the bunker; watch for the marksman on the rock."),
   radio:o.radio||T(`${nm.HTn} bütün vadiyə nəzarət edir. Onu almadan yol açılmayacaq.`,`${nm.HTn} controls the whole valley. The road won't open until we take it.`),
   raisedBanner:[T("YÜKSƏKLİK BİZİMDİR","THE HEIGHT IS OURS"),`${dn} \xB7 ${nm.HTn}`]},T(`${nm.HTn}nə bayraq sanc`,`raise the flag on ${nm.HTn}`));return g}
 function tArt(m,o){const g=o.g||m.ng(),F=o.from,k1=spot("arA",toward(AR,F,14),F,cnt2,18,{wire:!1,props:!1});
  S(m,S_=>[...Bt(g,S_[k1],{mg:0}),at(g,face({x:reg.G1.x-5,z:reg.G1.z+5},F)),at(g,face({x:reg.G2.x+5,z:reg.G2.z-4},F))]);m.veh.push(...vArt(g));
  add(m,{id:o.id||"top",title:T("Top mövqeyi","Gun position"),obj:T("Yayladakı topları məhv et","Destroy the guns on the plateau"),type:"destroy",targets:["g1","g2",...(lv>.25||heavy?["gr"]:[])],timer:o.timer||260,drone:1,group:g,cp:cpt(toward(AR,F,60),AR),
   hint:T("[F] topun yanında — partlayıcı. PUA zərbəsi (B) və qumbaraatan da işləyir. Qırmızı dairə mərmilərin düşəcəyi yerdir!","[F] next to a gun — explosives. A UAV strike (B) or the grenade launcher work too. The red circle is where the shells will land!"),
   radio:T("Yayladakı toplar yolu atəşə tutur. Tez sustur!","The guns on the plateau are shelling the road. Silence them quickly!"),
   failText:T("Toplar susdurulmadı — bölmə ağır itki verdi. Yenidən cəhd et.","The guns weren't silenced — the unit took heavy losses. Try again.")},T("yayladakı topları sustur","silence the guns on the plateau"));return g}
 function tDefend(m,o){const g=m.ng(),P0=o.P,F=o.from,base=heavy?[4,5,5]:lv>.4?[4,4,5]:[3,4];
  add(m,{id:o.id||"eks",title:o.title||T("Əks-hücum","Counterattack"),obj:o.obj||T("Əks-hücumu dəf et — mövqeyi saxla","Repel the counterattack — hold the position"),type:"defend",group:g,zone:[P0.x,P0.z],target:{x:P0.x,z:P0.z},
   waves:o.waves||base,waveFrom:{x:F.x,z:F.z,spread:16,depth:8},cp:cpt(toward(P0,F,-6),F),
   hint:o.hint||T("Düşmən dalğalarla gəlir. Daşların və divarların arxasında qal.","The enemy comes in waves. Stay behind the rocks and walls."),radio:o.radio},o.ph||T("əks-hücumu dəf et","repel the counterattack"));return g}
 function tHold(m,o){const g=m.ng(),P0=o.P,F=o.from,k1=spot(o.key,toward(P0,F,8),F,cnt2,18,{props:!1});
  S(m,S_=>[...Bt(g,S_[k1],{mg:0}),...pat(g,P0,12,1)]);
  const from=[0,1,2].map(i=>{const q=side(toward(P0,F,95),F,(i-1)*45);return{x:q.x,z:q.z,spread:8}});
  add(m,{id:o.id,title:o.title,obj:o.obj,type:"hold",group:g,zone:[P0.x,P0.z],r:24,time:heavy?120:100,cp:cpt(toward(P0,F,-8),F),
   waves:{from,n:heavy?[4,4,5,5]:[3,4,4,5],every:22,mg:!0},holdObj:o.holdObj,holdBanner:o.holdBanner,heldBanner:T("ƏKS-HÜCUM DƏF EDİLDİ","COUNTERATTACK REPELLED"),
   holdHint:T("Düşmən mövqeni geri almağa çalışacaq — bir neçə tərəfdən. Sığınacaqda qal.","The enemy will try to retake the position — from several sides. Stay in cover."),hint:o.hint,radio:o.radio},o.ph);return g}
 // --------------------------------------------------------------- MAIN MISSION ---------------------------------------------------------------
 function mainMission(){const m=MB(),pv=R(),ph=[];
  const A3=wp(C.A3.u,C.A3.v),BRp=P.BR;
  const btrIn=lv>.2||heavy;btrIn&&m.veh.push({key:"btr1",type:"btr",x:V1.x+8,z:V1.z-6,yaw:N(V1.x,V1.z,A3.x,A3.z),group:1,target:!0});
  if(pv<.34){
   tClear(m,{id:"giris",key:"a3",P:A3,from:B,title:T("Kəndin girişi","Village entrance"),obj:T("Kəndin girişindəki postu təmizlə","Clear the post at the village entrance"),
    hint:T("Postda pulemyot var. Yolun kənarındakı kolların arxası ilə yaxınlaş.","There's a machine gun at the post. Approach behind the bushes along the road."),
    radio:T(`Yol ${nm.V1n} kəndindən keçir. Əvvəlcə girişdəki postu götür.`,`The road runs through ${nm.V1n}. Take the post at the entrance first.`),ph:T("kəndin girişindəki postu təmizlə","clear the post at the village entrance")});
   tClear(m,{id:"kend",key:"v1",P:V1,from:A3,title:nm.V1n,obj:T(`${nm.V1n} kəndini təmizlə`,`Clear ${nm.V1n}`),targets:btrIn?["btr1"]:void 0,
    hint:btrIn?T("Kənddə düşmən BTR-i var — qumbaraatanla vur və ya PUA zərbəsi çağır (B).","There's an enemy BTR in the village — hit it with the grenade launcher or call a UAV strike (B)."):T("Evlərin pəncərələrinə diqqət — atıcılar içəridədir.","Watch the windows — there are shooters inside."),
    radio:T("Kəndin xarabalıqlarında düşmən möhkəmlənib. Ev-ev təmizlə.","The enemy has dug into the ruins. Clear it house by house."),ph:T(`${nm.V1n} kəndini təmizlə`,`clear ${nm.V1n}`)});
   tArt(m,{from:H2});tRaise(m,{from:H2})}
  else if(pv<.67){
   const gV=m.ng(),gH=m.ng(),gT=m.ng();
   add(m,{id:"kesfiyyat",title:T("Qayadan kəşfiyyat","Recon from the rock"),obj:T(`${nm.OPx}nda [F] basıb saxla — düşmən mövqelərini durbinlə aşkar et`,`Hold [F] on ${nm.OPx} — spot the enemy positions through binoculars`),type:"recon",at:{x:reg.NEST.x,z:reg.NEST.z},reveal:[gV,gH,gT],revealFor:150,cp:cpt(toward(reg.NEST,B,10),V1),
    hint:T("Qayadan kənd, yol və yüksəklik görünür.","From the rock you can see the village, the road and the height."),radio:T("Hücumdan əvvəl mövqeləri aşkar et — qayaya qalx.","Spot their positions before the attack — climb the rock.")},T(`${nm.OPx}ndan düşmən mövqelərini aşkar et`,`spot the enemy positions from ${nm.OPx}`));
   tClear(m,{g:gV,id:"kend",key:"v1",P:V1,from:OP,title:nm.V1n,obj:T(`${nm.V1n} kəndini təmizlə`,`Clear ${nm.V1n}`),targets:btrIn?["btr1"]:void 0,
    hint:T("Kəndə qayanın tərəfindən gir — bu tərəf zəif qorunur.","Enter the village from the rock's side — it's lightly guarded."),radio:T("Mövqelər aşkarlandı. Kəndə hücum!","Positions spotted. Attack the village!"),ph:T(`${nm.V1n} kəndini təmizlə`,`clear ${nm.V1n}`)});
   tClear(m,{g:gH,id:"kend2",key:"h2",P:H2,from:V1,title:nm.H2n,obj:T(`${nm.H2n} kəndini təmizlə`,`Clear ${nm.H2n}`),
    hint:biome==="riv"?T("Körpüdən keçəndə açıq yerdəsən — tüstü qumbarasından istifadə et.","On the bridge you're in the open — use a smoke grenade."):T("Yolun hər iki tərəfində atəş nöqtələri var.","There are firing points on both sides of the road."),
    radio:T(`Növbəti hədəf ${nm.H2n} kəndidir.`,`Next target: ${nm.H2n}.`),ph:T(`${nm.H2n} kəndini al`,`take ${nm.H2n}`)});
   tRaise(m,{g:gT,from:H2})}
  else{
   tClear(m,{id:"kend",key:"v1",P:V1,from:A3,title:nm.V1n,obj:T(`${nm.V1n} kəndini təmizlə`,`Clear ${nm.V1n}`),targets:btrIn?["btr1"]:void 0,
    hint:T("Kənddə küçələr dardır — künclərdən ehtiyatla çıx.","The village streets are narrow — step out of corners carefully."),radio:T(`${nm.V1n} kəndində düşmən var. Kəndi təmizlə.`,`The enemy is in ${nm.V1n}. Clear the village.`),ph:T(`${nm.V1n} kəndini təmizlə`,`clear ${nm.V1n}`)});
   const HP=biome==="riv"?toward(BRp,H2,14):toward(H2,V1,18);
   tHold(m,{id:"saxla",key:"hp",P:HP,from:H2,title:biome==="riv"?T("Körpü","The bridge"):T("Yol ayrıcı","The crossroads"),obj:biome==="riv"?T("Körpünün şərq başını al və saxla","Take and hold the east end of the bridge"):T("Yol ayrıcını al və saxla","Take and hold the crossroads"),
    holdObj:biome==="riv"?T("Körpünü saxla","Hold the bridge"):T("Yol ayrıcını saxla","Hold the crossroads"),holdBanner:biome==="riv"?T("KÖRPÜNÜ SAXLA","HOLD THE BRIDGE"):T("YOL AYRICINI SAXLA","HOLD THE CROSSROADS"),
    radio:biome==="riv"?T(`${nm.RVn||""} çayının üstündəki körpü yolun açarıdır. Onu saxla!`,`The bridge over the ${nm.RVn||""} is the key to the road. Hold it!`):T("Yol ayrıcı düşmənin əlindədir — onu al və saxla.","The crossroads is in enemy hands — take it and hold it."),
    ph:biome==="riv"?T("körpünü al və saxla","take and hold the bridge"):T("yol ayrıcını al və saxla","take and hold the crossroads")});
   tArt(m,{from:H2});tRaise(m,{from:H2})}
  if(heavy){m.veh.push({key:"tk1",type:"tank",x:H2.x+10,z:H2.z+6,yaw:N(H2.x,H2.z,V1.x,V1.z),group:m.g,target:!0});
   const st=m.st[m.st.length-1];st.targets=["tk1"];
   tDefend(m,{P:HT,from:EB,title:T("Böyük əks-hücum","Major counterattack"),obj:T("Şərqdən gələn böyük əks-hücumu dəf et","Repel the major counterattack from the east"),radio:T("Diqqət! Düşmənin əsas qüvvələri şərqdən gəlir!","Watch out! The enemy's main force is coming from the east!")})}
  const sit=__iPick(R,[
   [T(`${dn} rayonu, ${nm.V1n} kəndi. Kəşfiyyatın məlumatına görə, düşmənin diversiya-kəşfiyyat qrupu kəndin xarabalıqlarında və ${nm.HTn}ndə mövqe qurub.`,`${dn} district, the village of ${nm.V1n}. According to intelligence, an enemy sabotage and recon group has set up positions in the village ruins and on ${nm.HTn}.`)],
   [T(`${dn} rayonu. Düşmən dəstəsi tərk edilmiş mövqeləri yenidən tutub və ${nm.V1n} kəndindən keçən yolu bağlayıb.`,`${dn} district. An enemy group has re-taken abandoned positions and closed the road through ${nm.V1n}.`)],
   [T(`${dn} rayonu, ${nm.HTn}. Düşmən yüksəklikdən yolu atəşə tutur — mühəndis bölmələri irəliləyə bilmir.`,`${dn} district, ${nm.HTn}. The enemy is firing on the road from the height — the engineer units can't move forward.`)]])[0];
  const wx=__iPick(R,["clear","clear","clear","fog","rain","dusk","dawn"]);
  return{st:m.st,sp:m.sp,veh:m.veh,brief:T("Ssenari. ","Scenario. ")+sit+" "+join(m.ph)+(heavy?T(" Bu ağır əməliyyatdır: düşmən zirehli texnika ilə gəlir."," This is a heavy operation: the enemy has armour."):""),
   tod:todOf(wx,m.st.length),wx}}
 // --------------------------------------------------------------- SIDE MISSIONS ---------------------------------------------------------------
 const SIDE={
  // sniper: SVD, three marked targets on the square, detection → mortar, cover the squad, withdraw (xt_map.js "Qartal yuvası")
  snayper(){const N_=reg.NEST,EX=toward(N_,V1,-40),alt=side(N_,V1,s*10),gH=5;const m=MB();
   const pk=[toward(N_,EX,-14),side(N_,EX,12),side(N_,EX,-12)];
   S(m,[at(1,face(pk[0],EX)),at(1,pk[1],{patrol:[[pk[1].x,pk[1].z],[pk[2].x,pk[2].z]]}),at(1,face(pk[2],EX))]);
   S(m,[at(3,face(reg.HV[0],V1)),at(3,face(reg.HV[1],V1)),at(3,face(reg.HV[2],B),{role:"mg"})]);
   const k1=spot("v1",toward(V1,wp(C.A3.u,C.A3.v),9),wp(C.A3.u,C.A3.v),cnt,20);S(m,S_=>[...Bt(4,S_[k1],{mg:1}),...pat(4,V1,22,2)]);
   S(m,[at(gH,face(toward(H2,V1,10),V1)),at(gH,face(side(toward(H2,V1,12),V1,6),V1),{at:1}),at(gH,face(side(toward(H2,V1,12),V1,-6),V1))]);
   const SQP=__iPath([...road0.slice(2,5)],12);
   const names=[T("Komandir","Commander"),T("Rabitəçi","Radio operator"),T("Pulemyotçu","Machine gunner")];
   const st=[
    {id:"kesik",title:T("Qayadakı keşikçilər","Pickets on the rock"),obj:T(`${nm.OPx}ndakı keşikçiləri zərərsizləşdir`,`Take out the pickets on ${nm.OPx}`),group:1,zone:[pk[0].x,pk[0].z],cp:cpt(EX,N_),
     hint:T("Səsboğuculu tapança (2) səs salmır. Çömbəl və yaxından vur.","The suppressed pistol (2) makes no noise. Crouch and shoot up close."),radio:T("Qayada düşmən keşikçiləri var. Səs salma — kənd səni eşitməməlidir.","There are enemy pickets on the rock. Make no noise — the village must not hear you.")},
    {id:"yuva",title:T("Snayper yuvası","Sniper nest"),obj:T("Kəndə baxan yuvaya çat","Reach the nest overlooking the village"),type:"reach",at:{x:N_.x,z:N_.z},r:4,cp:cpt(pk[0],N_),radio:T("Yuva qayanın kəndə baxan tərəfindədir. Yerə yat və SVD-ni hazırla.","The nest is on the side of the rock facing the village. Lie down and get the SVD ready.")},
    {id:"hedef",xt:"snipe",spawn:[3,4],title:T("Üç hədəf","Three targets"),obj:T("İşarələnmiş hədəfləri vur","Hit the marked targets"),at:{x:N_.x,z:N_.z},hvt:3,hvp:reg.HV,alt:{x:alt.x,z:alt.z},perShot:.3,cp:cpt(N_,V1),names,
     hint:T(`Hədəflər ${nm.V1n} kəndinin meydanındadır və qırmızı işarə ilə göstərilir. Nişan al, bir az yuxarı tut. Aşkarlanma şkalasına bax!`,`The targets are on the square of ${nm.V1n}, shown with red markers. Aim a little high. Watch the detection bar!`),
     radio:T("Meydanda üç hədəf: komandir, rabitəçi və pulemyotçu. Hamısını vur.","Three targets on the square: the commander, the radio operator and the machine gunner. Hit them all.")},
    {id:"deste",xt:"cover",type:"overwatch",title:T("Dəstəni qoru","Cover the squad"),obj:T("Kəndə girən dəstəmizi yuxarıdan qoru","Cover our squad entering the village from above"),groups:[4,gH],stopR:75,squad:{path:SQP,n:4,speed:2.4,hp:100},cp:cpt(N_,V1),
     hint:T("Dəstə atəş altında yerə yatır — onu atəşə tutanları vur.","The squad drops when it comes under fire — shoot whoever is firing at it."),radio:T("Dəstə yola çıxdı. Kəndin girişini və damları izlə!","The squad is moving. Watch the village entrance and the rooftops!")},
    {id:"cekil",title:T("Geri çəkil","Withdraw"),obj:T("Qayanın arxasına çəkil","Withdraw behind the rock"),type:"reach",at:{x:EX.x,z:EX.z},r:10,cp:cpt(N_,EX),radio:T("Kənd bizimdir. Yaxşı iş idi — çəkilmə nöqtəsinə gəl.","The village is ours. Good work — come to the pickup point.")}];
   return{st,sp:m.sp,veh:[],xt:!0,xtW:"svd",xtSq:1,card:[T("Snayper","Sniper"),"scope"],start:{x:EX.x,z:EX.z,yaw:N(EX.x,EX.z,N_.x,N_.z)},wx:"clear",tod:[7,7,7,8,8],
    title:__iPick(R,[T("Qartal gözü","Eagle eye"),T("Uzaq atəş","Long shot"),T("Snayper cütü","Sniper pair"),T("Qayadakı yuva","The nest on the rock")]),
    brief:T(`Ssenari. Snayper tapşırığı. ${nm.OPx}ndakı keşikçiləri səssiz zərərsizləşdir, ${nm.V1n} kəndinə baxan yuvaya çat və SVD ilə işarələnmiş üç hədəfi vur. Hər atəş mövqeyini üzə çıxarır: aşkarlanma şkalası dolanda yuvanı minaatan atəşi ilə vururlar — ehtiyat yuvaya keç. Sonra kəndə girən dəstəmizi yuxarıdan qoru və geri çəkil.`,
     `Scenario. Sniper task. Silently take out the pickets on ${nm.OPx}, reach the nest overlooking ${nm.V1n} and hit the three marked targets with the SVD. Every shot gives your position away: when the detection bar fills up, mortars hit the nest — move to the spare nest. Then cover our squad entering the village from above and withdraw.`),
    victory:[T("XÜSUSİ TAPŞIRIQ · SNAYPER","SPECIAL TASK · SNIPER"),T("Hədəflər vuruldu!","Targets hit!"),T(`Komandir, rabitəçi və pulemyotçu vuruldu, dəstə ${nm.V1n} kəndinə itkisiz girdi.`,`The commander, the radio operator and the machine gunner were hit, and the squad entered ${nm.V1n} without losses.`)]}},
  // deminer: two lanes of the road with the detector, a trench ambush, then the engineer convoy (xt "mina")
  mina(){const m=MB(),r0=road0;const lane=(a,b,pad)=>{const[ax,az]=a,[bx,bz]=b,L=G(bx-ax,bz-az),ux=(bx-ax)/L,uz=(bz-az)/L,p={x:ax+ux*pad,z:az+uz*pad},q={x:bx-ux*pad,z:bz-uz*pad},lx=Math.abs(ux)>Math.abs(uz);
     return{zone:lx?{x0:Math.min(p.x,q.x),x1:Math.max(p.x,q.x),z0:p.z-4,z1:p.z+4}:{x0:p.x-4,x1:p.x+4,z0:Math.min(p.z,q.z),z1:Math.max(p.z,q.z)},axis:lx?void 0:"x",exit:{x:q.x+ux*5,z:q.z+uz*5,r:4},p,q}};
   const L1=lane(r0[0],r0[1],8),L2=lane(r0[1],r0[2],6),A2=wp(C.A2.u,C.A2.v),amb=side(toward(A2,{x:r0[3][0],z:r0[3][1]},20),{x:r0[3][0],z:r0[3][1]},s*22);
   S(m,[at(2,face(amb,A2)),at(2,face(side(amb,A2,6),A2),{role:"mg"}),at(2,face(side(amb,A2,-6),A2)),at(2,face(toward(amb,A2,-8),A2))]);
   const kE=spot("v1",toward(V1,wp(C.A3.u,C.A3.v),9),wp(C.A3.u,C.A3.v),cnt2,20);S(m,S_=>[...Bt(6,S_[kE],{mg:0}),...pat(6,V1,20,1)]);
   const st=[
    {id:"zolaq1",xt:"demine",type:"minefield",title:T("Zolaq 1","Lane 1"),obj:T("Yoldakı minaları detektorla tap və zərərsizləşdir","Find and defuse the mines on the road with the detector"),zone:L1.zone,axis:L1.axis,exit:L1.exit,mines:20,n:8,cp:cpt({x:r0[0][0],z:r0[0][1]},L1.p),
     hint:T("Detektor səsi tezləşirsə — mina yaxındadır. Yavaş yeri, mina görünəndə yanında [F] saxla.","If the detector beeps faster, a mine is close. Walk slowly; when a mine shows up, hold [F] next to it."),
     radio:T("Yol minalanıb. Zolağı təmizlə, mühəndis kolonu gözləyir.","The road is mined. Clear the lane, the engineer convoy is waiting."),
     done:T("İşğaldan azad edilən ərazilər minalarla ağır çirklənib; minatəmizləməni ANAMA aparır.","The territories freed from occupation are heavily contaminated with mines; demining is carried out by ANAMA.")},
    {id:"zolaq2",xt:"demine",type:"minefield",title:T("Zolaq 2","Lane 2"),obj:T("Yolun növbəti hissəsini minalardan təmizlə","Clear the next part of the road of mines"),zone:L2.zone,axis:L2.axis,exit:L2.exit,mines:20,n:9,cp:cpt(L1.q,L2.p),
     radio:T("Döngədən sonra da minalar var. Diqqətli ol — tələ minaları ola bilər.","There are mines after the bend too. Careful — there may be booby traps.")},
    {id:"pusqu",title:T("Pusqu","Ambush"),obj:T("Yol kənarından atəş açanları zərərsizləşdir","Take out the shooters by the road"),group:2,zone:[amb.x,amb.z],cp:cpt(L2.q,amb),
     radio:T("Yolun kənarından atəş açırlar! Onları sustur.","They're firing from beside the road! Silence them.")},
    {id:"kolon",type:"escort",title:T("Mühəndis kolonu","Engineer convoy"),obj:T(`Kolonu ${nm.V1n} kəndinə qədər müşayiət et`,`Escort the convoy to ${nm.V1n}`),groups:[6],
     convoy:{types:["btr","truck","truck"],path:__iPath(r0.slice(0,5),14),speed:4.2,gap:13,hp:100},cp:cpt(A2,V1),
     hint:T("Kolon pusqu yaxınlığında dayanır — atıcıları zərərsizləşdir.","The convoy stops near an ambush — take out the shooters."),radio:T("Yol təmizdir! Kolon yola çıxır.","The road is clear! The convoy is moving.")}];
   return{st,sp:m.sp,veh:[],xt:!0,xtSq:0,card:[T("Minatəmizləmə","Demining"),"mine"],start:{x:r0[0][0]-0,z:r0[0][1],yaw:N(r0[0][0],r0[0][1],r0[1][0],r0[1][1])},wx:"clear",tod:[6,6,7,7],
    title:__iPick(R,[T("Təhlükəsiz keçid","Safe passage"),T("Minalı yol","The mined road"),T("Sapyorlar","Sappers")]),
    brief:T(`Ssenari. İstehkamçı tapşırığı. Mühəndis kolonu ${nm.V1n} kəndinə getməlidir, amma yol minalanıb. Metal detektorla iki zolağı təmizlə: detektor minaya yaxınlaşdıqca tez-tez səs verir, mina 1,5 metrdən görünür — yanında [F] saxla. Yavaş hərəkət et. Sonra yol kənarındakı pusqunu təmizlə və kolonu kəndə qədər müşayiət et.`,
     `Scenario. Deminer task. An engineer convoy must reach ${nm.V1n}, but the road is mined. Clear two lanes with the metal detector: it beeps faster as you get closer to a mine, and a mine becomes visible from 1.5 metres — hold [F] next to it. Move slowly. Then clear the ambush by the road and escort the convoy to the village.`),
    victory:[T("XÜSUSİ TAPŞIRIQ · İSTEHKAMÇI","SPECIAL TASK · DEMINER"),T("Keçid təhlükəsizdir!","The passage is safe!"),T(`Yol minalardan təmizləndi, mühəndis kolonu ${nm.V1n} kəndinə itkisiz çatdı.`,`The road was cleared of mines and the engineer convoy reached ${nm.V1n} without losses.`)]}},
  // artillery spotter from the height: battery, recon group, moving column (xt "gozcu")
  gozcu(){const m=MB(),st0=toward(HT,P.H2,-70);
   S(m,[at(1,{x:HT.x-10,z:HT.z+12},{patrol:[[HT.x-10,HT.z+12],[HT.x+14,HT.z+6]]}),at(1,face({x:HT.x+8,z:HT.z-10},st0))]);
   const k1=spot("arA",toward(AR,HT,14),HT,cnt2,18,{wire:!1,props:!1});S(m,S_=>[...Bt(2,S_[k1],{mg:1})]);
   const rd3=X.rdC[3].map(([u,v])=>{const q=W(u,v);return[q.x,q.z]});
   const col=(key,type,i)=>({key,type,x:rd3[0][0],z:rd3[0][1],yaw:N(rd3[0][0],rd3[0][1],rd3[1][0],rd3[1][1]),group:7,target:!0,stage:3,once:1,speed:3,path:__iPath(rd3,12).map((q,j,a)=>j===0?[q[0]-(a[1][0]-q[0])*i*1.3,q[1]-(a[1][1]-q[1])*i*1.3]:q)});
   const veh=[...vArt(2),col("c1","tank",0),col("c2","btr",1),col("c3","btr",2)];
   const SN={g1:T("Top 1","Gun 1"),g2:T("Top 2","Gun 2"),gr:T("«Qrad»","Grad"),c1:T("Tank","Tank"),c2:T("BTR 1","APC 1"),c3:T("BTR 2","APC 2")};
   const st=[
    {id:"tepe",spawn:[1],title:nm.HTn,obj:T("Yüksəklikdəki müşahidə postuna çat","Reach the observation post on the height"),type:"reach",at:{x:HT.x,z:HT.z},r:5,cp:cpt(st0,HT),
     hint:T("Yamacda düşmən patrulu var. Çömbələrək daşların arxası ilə qalx.","There's an enemy patrol on the slope. Climb up crouched, behind the rocks."),radio:T("Yüksəkliyə çat. Oradan bütün yayla görünür.","Get to the height. You can see the whole plateau from there.")},
    {id:"batareya",xt:"spot",spawn:[2],title:T("Düşmən batareyası","Enemy battery"),obj:T("Durbinlə topları tap, koordinatları göndər","Find the guns through binoculars, send the coordinates"),at:{x:HT.x,z:HT.z},targets:["g1","g2",...(lv>.25||heavy?["gr"]:[])],delay:7,cp:cpt(HT,AR),names:SN,
     hint:T("Nişan al (sağ düymə) — durbin. Hədəfi 2 saniyə mərkəzdə saxla.","Aim (right button) — binoculars. Keep the target in the centre for 2 seconds."),radio:T("Artilleriya hazırdır. Koordinatları gözləyirik!","The artillery is ready. Waiting for coordinates!")},
    {id:"eks",type:"defend",title:T("Kəşfiyyat qrupu","Recon group"),obj:T("Yüksəkliyi saxla — düşmən kəşfiyyatı gəlir","Hold the height — the enemy recon group is coming"),target:{x:HT.x,z:HT.z},group:3,waves:heavy?[4,4,5]:[3,4,4],waveFrom:{x:toward(HT,EB,120).x,z:toward(HT,EB,120).z,spread:24,depth:10},cp:cpt(HT,EB),
     hint:T("Düşmən səni pelenqlədi. Daşlardan istifadə et.","The enemy has located you. Use the rocks."),radio:T("Diqqət! Düşmən kəşfiyyat qrupu yüksəkliyə doğru gəlir!","Watch out! An enemy recon group is heading for the height!")},
    {id:"kolon",xt:"spot",title:T("Zirehli kolon","Armoured column"),obj:T("Şərq yolu ilə gələn kolonu tap və vur","Find and hit the column on the east road"),at:{x:HT.x,z:HT.z},targets:["c1","c2","c3"],names:SN,delay:6,timer:130,cp:cpt(HT,{x:rd3[1][0],z:rd3[1][1]}),
     failText:T("Kolon kəndə çatdı — tapşırıq uğursuz oldu.","The column reached the village — the task failed."),radio:T("Şərqdən zirehli kolon gəlir! Onları kəndə buraxma.","An armoured column is coming from the east! Don't let them reach the village.")},
    {id:"cekil",title:T("Geri çəkil","Withdraw"),obj:T("Yüksəklikdən geri çəkil","Withdraw from the height"),type:"reach",at:{x:st0.x,z:st0.z},r:10,cp:cpt(HT,st0),radio:T("Əla iş! Batareya və kolon məhv edildi. Geri çəkil.","Great work! The battery and the column are destroyed. Withdraw.")}];
   return{st,sp:m.sp,veh,xt:!0,xtSq:0,card:[T("Artilleriya kəşfiyyatı","Artillery spotting"),"eye"],start:{x:st0.x,z:st0.z,yaw:N(st0.x,st0.z,HT.x,HT.z)},wx:"clear",tod:[7,7,7,7,8],
    title:__iPick(R,[T("Gözcü","Spotter"),T("Koordinatlar","Coordinates"),T("Atəş düzəlişi","Fire correction")]),
    brief:T(`Ssenari. Artilleriya kəşfiyyatçısı. ${nm.HTn}nə çat və durbinlə yayladakı batareyanı tap: nişan al, hədəfi mərkəzdə saxla — koordinatlar göndəriləcək və artilleriyamız zərbə endirəcək. Düşmənin kəşfiyyat qrupu səni axtaracaq — yüksəkliyi saxla. Sonra şərq yolu ilə gələn zirehli kolonu kəndə çatmamış məhv etdir.`,
     `Scenario. Artillery spotter. Reach ${nm.HTn} and find the battery on the plateau through binoculars: aim and keep the target in the centre — the coordinates will be sent and our artillery will strike. The enemy's recon group will come looking for you — hold the height. Then destroy the armoured column on the east road before it reaches the village.`),
    victory:[T("XÜSUSİ TAPŞIRIQ · GÖZCÜ","SPECIAL TASK · SPOTTER"),T("Hədəflər məhv edildi!","Targets destroyed!"),T("Gözcünün koordinatları ilə artilleriya düşmən batareyasını və zirehli kolonu məhv etdi.","Guided by the spotter's coordinates, the artillery destroyed the enemy battery and the armoured column.")]}},
  // rescue: farm → first aid → walk the wounded to the LZ → hold the LZ (xt "xilas")
  xilas(){const m=MB(),r4=X.rdC[4].map(([u,v])=>{const q=W(u,v);return[q.x,q.z]}),Wd=toward(FM,P.DP,12);
   const FR=[[Wd.x,Wd.z],...__iPath(r4,10)];
   const k1=spot("fm",toward(FM,LZ,6),LZ,cnt2,18,{props:!1,wire:!1});S(m,S_=>[...Bt(1,S_[k1],{mg:1}),at(1,face(side(FM,LZ,10),LZ)),...pat(1,FM,14,1)]);
   const mid=FR[Math.floor(FR.length*.45)],mid2=FR[Math.floor(FR.length*.8)],off=(q,d)=>side({x:q[0],z:q[1]},LZ,d);
   S(m,[at(3,face(off(mid,14),{x:mid[0],z:mid[1]})),at(3,face(off(mid,18),{x:mid[0],z:mid[1]}),{role:"mg"}),at(3,face(off(mid,-14),{x:mid[0],z:mid[1]}))]);
   S(m,[at(4,face(off(mid2,-14),{x:mid2[0],z:mid2[1]})),at(4,face(off(mid2,-18),{x:mid2[0],z:mid2[1]}),{at:1}),at(4,face(off(mid2,14),{x:mid2[0],z:mid2[1]}))]);
   const LZs=toward(LZ,FM,-10),wf=toward(LZ,FM,115);
   const st=[
    {id:"ferma",title:nm.FMn,obj:T("Fermanı düşməndən təmizlə","Clear the farm"),group:1,zone:[FM.x,FM.z],cp:cpt(toward(FM,LZ,50),FM),
     hint:T("Ferma divarlarla əhatələnib — maşının arxası ilə yaxınlaş.","The farm is walled in — approach behind the car."),radio:T("Kəşfiyyatçımız fermanın yanında yaralanıb. Əvvəlcə fermanı təmizlə — yaralını vurmasınlar!","Our scout was wounded by the farm. Clear the farm first — don't let them hit him!")},
    {id:"yarali",type:"rescue",title:T("Yaralı kəşfiyyatçı","Wounded scout"),obj:T("Yaralıya çat və ilk yardım göstər","Reach the wounded man and give first aid"),at:{x:Wd.x,z:Wd.z,yaw:.6},group:2,waves:[3,3],waveFrom:{x:toward(FM,P.DP,90).x,z:toward(FM,P.DP,90).z,spread:16,depth:8},cp:cpt(toward(FM,LZ,10),Wd),
     waveHint:T("Düşmən yaralını aparmağa imkan vermir — əks-hücum! Mövqe tut.","The enemy won't let you take the wounded man — counter-attack! Hold your position."),radio:T("Yaralının yanında [F] saxla — qanaxmanı dayandır.","Hold [F] next to the wounded man — stop the bleeding.")},
    {id:"evak",xt:"evac",type:"overwatch",title:T("Meydançaya apar","To the landing zone"),obj:T("Yaralını vertolyot meydançasına apar","Take the wounded man to the landing zone"),groups:[3,4],stopR:60,squad:{path:FR,n:1,speed:1.7,hp:100,limp:1},cp:cpt(Wd,LZ),
     failText:T("Yaralı həlak oldu — tapşırıq uğursuz oldu.","The wounded man was killed — the task failed."),hint:T("Yaralı atəş altında yerə yatır. Pusquları ondan əvvəl təmizlə.","The wounded man drops under fire. Clear the ambushes before he gets there."),radio:T("Yaralı ayağa qalxdı, amma yavaş gedir. Ondan uzaqlaşma!","He's on his feet, but slow. Stay close to him!")},
    {id:"lz",type:"defend",title:T("Vertolyot meydançası","Landing zone"),obj:T("Vertolyot gələnə qədər meydançanı saxla","Hold the landing zone until the helicopter arrives"),target:{x:LZ.x,z:LZ.z},group:5,waves:heavy?[4,4,5]:[3,4,4],waveFrom:{x:wf.x,z:wf.z,spread:22,depth:10},cp:cpt(LZs,FM),
     hint:T("Vertolyot yoldadır. Meydançanı saxla.","The helicopter is on its way. Hold the landing zone."),radio:T("Vertolyot 3 dəqiqəyə burada olacaq. Meydançanı saxla!","The helicopter will be here in 3 minutes. Hold the landing zone!")}];
   return{st,sp:m.sp,veh:[],xt:!0,xtSq:0,card:[T("Yaralının xilası","Rescue"),"cross"],start:{x:LZs.x,z:LZs.z,yaw:N(LZ.x,LZ.z,FM.x,FM.z)},wx:"clear",tod:[8,8,7,7],
    title:__iPick(R,[T("Heç kəs geridə qalmır","Nobody left behind"),T("Təxliyə","Evacuation"),T("Yaralı kəşfiyyatçı","The wounded scout")]),
    brief:T(`Ssenari. Xilasetmə. Kəşfiyyatçımız ${nm.FMn}nın yanında yaralanıb və kömək istəyir. Fermanı təmizlə, yaralıya çat və ilk yardım göstər ([F] saxla). Sonra onu pusqulardan qoruyaraq vertolyot meydançasına apar və vertolyot gələnə qədər meydançanı saxla.`,
     `Scenario. Rescue. Our scout was wounded by ${nm.FMn} and is calling for help. Clear the farm, reach the wounded man and give first aid (hold [F]). Then take him to the landing zone, protecting him from ambushes, and hold the landing zone until the helicopter arrives.`),
    victory:[T("XÜSUSİ TAPŞIRIQ · XİLAS","SPECIAL TASK · RESCUE"),T("Yaralı təxliyə edildi!","The wounded man is evacuated!"),T("Kəşfiyyatçı vertolyotla hospitala çatdırıldı. Heç kəs geridə qalmadı.","The scout was flown to the hospital by helicopter. Nobody was left behind.")]}},
  // night sabotage: silent post, explosives on the depot, withdraw
  basqin(){const m=MB(),V1D=X.rdC[1].map(([u,v])=>{const q=W(u,v);return[q.x,q.z]}),post={x:V1D[1][0],z:V1D[1][1]},ex=toward(DP,V1,-60),st0=side(toward(post,DP,-60),DP,s*30);
   const k1=spot("dpP",post,st0,cnt2,14,{wire:!1});S(m,S_=>[...Bt(1,S_[k1])]);
   S(m,[at(2,face({x:DP.x+6,z:DP.z+5},post)),at(2,face({x:DP.x-7,z:DP.z-4},ex)),at(2,{x:DP.x+2,z:DP.z+12},{patrol:[[DP.x+2,DP.z+12],[DP.x+24,DP.z+2],[DP.x-20,DP.z+2]]})]);
   const al=toward(V1,DP,20);S(m,[at(3,face(al,DP)),at(3,face(side(al,DP,6),DP),{role:"mg"}),at(3,face(side(al,DP,-6),DP)),at(3,face(toward(al,DP,-6),DP))]);
   const night=R()<.5?[14,14,14]:[1,1,2];
   const st=[
    {id:"post",title:T("Yoldakı post","The road post"),obj:T("Postu səssiz ələ keçir","Silently take the post"),group:1,zone:[post.x,post.z],flagAt:[post.x+5,post.z+6],cp:cpt(st0,post),
     hint:T("Gecədir — düşmən səni gec görür. Çömbəl və səssiz hərəkət et.","It's night — the enemy is slow to spot you. Crouch and move quietly."),radio:T("Yolda post var. Anbara qədər görünməməlisən.","There's a post on the road. You must stay unseen until the depot.")},
    {id:"anbar",title:T("Anbar","The depot"),obj:T("Anbara partlayıcı qoy","Plant explosives at the depot"),type:"stealth",at:{x:DP.x,z:DP.z},atYaw:.3,group:2,
     alarm:{group:3,hint:T(`Həyəcan! ${nm.V1n} kəndindəki dəstə köməyə gəlir.`,`Alarm! The squad in ${nm.V1n} is coming to help.`)},fuse:8,exit:{x:ex.x,z:ex.z,r:9},exitObj:T("Meşəyə çəkil","Withdraw to the woods"),exitHint:T("Anbar partladı! Çəkil.","The depot blew up! Withdraw."),
     cp:cpt(post,DP),hint:T("Keşikçilərin patrul yolunu izlə.","Watch the guards' patrol route."),radio:T("Anbar yolun sonundadır. Görünmə.","The depot is at the end of the road. Don't get spotted.")}];
   return{st,sp:m.sp,veh:[],start:{x:st0.x,z:st0.z,yaw:N(st0.x,st0.z,post.x,post.z)},lend:{rifle:{muzzle:"supp"}},wx:"night",tod:night,
    title:__iPick(R,[T("Gecə: anbar","Night: the depot"),T("Gecə basqını","Night raid"),T("Səssiz addım","Silent step"),T("Qaranlıqda","In the dark")]),
    brief:T(`Ssenari. Gecə. Təxribat qrupu yoldakı postu səssiz ələ keçirməli, düşmənin köhnə anbardakı sursatına partlayıcı qoymalı və geri çəkilməlidir. Aşkarlansan, ${nm.V1n} kəndindəki dəstə köməyə gələcək. Bu missiyada avtomatında səsboğucu var.`,
     `Scenario. Night. A sabotage group must silently take the post on the road, plant explosives on the enemy's ammunition in the old depot and withdraw. If you're spotted, the squad in ${nm.V1n} will come to help. In this mission your rifle has a suppressor.`),
    victory:[T(`SSENARİ · ${dn.toLocaleUpperCase("az")}`,`SCENARIO · ${dn.toUpperCase()}`),T("Anbar məhv edildi!","Depot destroyed!"),T("Təxribat qrupu gecə düşmənin sursat anbarını məhv etdi.","The sabotage group destroyed the enemy's ammunition depot at night.")]}},
  // ambush a supply column on the east road
  pusqu(){const m=MB(),rd3=X.rdC[3].map(([u,v])=>{const q=W(u,v);return[q.x,q.z]}),mid={x:(rd3[1][0]+rd3[2][0])/2,z:(rd3[1][1]+rd3[2][1])/2},ap=side(mid,{x:rd3[2][0],z:rd3[2][1]},s*26),st0=toward(ap,H2,-70);
   const col=(key,type,i)=>({key,type,x:rd3[0][0],z:rd3[0][1],yaw:N(rd3[0][0],rd3[0][1],rd3[1][0],rd3[1][1]),group:3,target:!0,stage:1,once:1,speed:3.2,path:__iPath(rd3,12).map((q,j,a)=>j===0?[q[0]-(a[1][0]-q[0])*i*1.3,q[1]-(a[1][1]-q[1])*i*1.3]:q)});
   const k1=spot("h2",toward(H2,V1,9),V1,cnt2,18);S(m,S_=>[...Bt(4,S_[k1],{mg:0}),...pat(4,H2,16,1)]);
   const st=[
    {id:"mov",title:T("Pusqu mövqeyi","Ambush position"),obj:T("Yolun kənarındakı pusqu mövqeyinə çat","Reach the ambush position by the road"),type:"reach",at:{x:ap.x,z:ap.z},r:8,cp:cpt(st0,ap),
     radio:T("Düşmənin təchizat kolonu şərq yolu ilə gələcək. Mövqe tut.","The enemy's supply column will come down the east road. Take position.")},
    {id:"kolon",type:"destroy",title:T("Təchizat kolonu","Supply column"),obj:T("Kolonu kəndə çatmamış məhv et","Destroy the column before it reaches the village"),targets:["c1","c2","c3"],group:3,timer:100,drone:1,cp:cpt(ap,mid),
     hint:T("Əvvəlcə BTR-i vur — yük maşınları onsuz dayanır. Qumbaraatan (3) və PUA (B).","Hit the BTR first. The grenade launcher (3) and the UAV (B)."),
     radio:T("Kolon görünür! Atəş!","The column is in sight! Fire!"),failText:T("Kolon kəndə çatdı — tapşırıq uğursuz oldu.","The column reached the village — the task failed.")},
    {id:"kend2",title:nm.H2n,obj:T(`${nm.H2n} kəndindəki postu təmizlə`,`Clear the post in ${nm.H2n}`),group:4,zone:[H2.x,H2.z],flagAt:[H2.x+6,H2.z+8],cp:cpt(ap,H2),
     radio:T("Kolon məhv edildi. İndi kənddəki postu təmizlə.","The column is destroyed. Now clear the post in the village.")}];
   const veh=[col("c1","btr",0),col("c2","truck",1),col("c3","truck",2)];
   const wx=__iPick(R,["dawn","fog","clear"]);
   return{st,sp:m.sp,veh,start:{x:st0.x,z:st0.z,yaw:N(st0.x,st0.z,ap.x,ap.z)},wx,tod:todOf(wx,3),
    title:__iPick(R,[T("Pusqu","Ambush"),T("Dar keçid","The narrow pass"),T("Təchizat yolu","The supply road")]),
    brief:T(`Ssenari. Düşmənin təchizat kolonu şərq yolu ilə ${nm.H2n} kəndinə gəlir. Yolun kənarında pusqu qur, kolonu kəndə çatmamış məhv et, sonra kənddəki postu təmizlə.`,
     `Scenario. The enemy's supply column is coming down the east road to ${nm.H2n}. Set an ambush by the road, destroy the column before it reaches the village, then clear the post in the village.`),
    victory:[T(`SSENARİ · ${dn.toLocaleUpperCase("az")}`,`SCENARIO · ${dn.toUpperCase()}`),T("Kolon məhv edildi!","Column destroyed!"),T("Düşmənin təchizat kolonu yolda məhv edildi, post təmizləndi.","The enemy's supply column was destroyed on the road and the post was cleared.")]}},
  // night defence of the village until dawn
  mudafie(){const m=MB(),from=toward(V1,H2,130),pos=toward(V1,H2,10);
   add(m,{id:"mevqe",type:"reach",title:T("Mövqe","Position"),obj:T("Kəndin şərq kənarında mövqe tut","Take up position on the east edge of the village"),at:{x:pos.x,z:pos.z},r:8,cp:cpt(toward(V1,H2,-8),pos),
    radio:T("Kəşfiyyat düşmənin hücuma hazırlaşdığını bildirir. Şərq kənarında mövqe tut.","Recon reports the enemy is getting ready to attack. Take up position on the east edge.")});
   tDefend(m,{P:V1,from,title:T("Gecə hücumu","Night attack"),obj:T("Kəndə gecə hücumunu dəf et","Repel the night attack on the village"),waves:heavy?[4,5,5]:lv>.4?[4,4,5]:[3,4,4],radio:T("Düşmən gecə kəndi geri almağa çalışacaq. Mövqe tut!","The enemy will try to retake the village tonight. Hold your position!")});
   tClear(m,{id:"post",key:"h2",P:toward(H2,V1,6),from:V1,title:nm.H2n,obj:T("Hücumun gəldiyi postu təmizlə","Clear the post the attack came from"),flag:!0,radio:T("Hücum dəf edildi. İndi onların postunu götür.","The attack is repelled. Now take their post.")});
   const st0=toward(V1,H2,-8);
   return{st:m.st,sp:m.sp,veh:[],start:{x:st0.x,z:st0.z,yaw:N(st0.x,st0.z,H2.x,H2.z)},wx:"night",tod:[0,0,0,4],
    title:__iPick(R,[T("Sübhə qədər","Until dawn"),T("Gecə növbəsi","Night watch"),T("Kəndi saxla","Hold the village")]),
    brief:T(`Ssenari. Gecə. ${nm.V1n} kəndi bizimdir, amma kəşfiyyat düşmənin gecə hücuma hazırlaşdığını bildirir. Kəndi dalğa-dalğa gələn hücumdan qoru, səhərə yaxın isə hücumun gəldiyi postu təmizlə.`,
     `Scenario. Night. ${nm.V1n} is ours, but recon reports the enemy is preparing a night attack. Defend the village against the waves of attackers, and towards dawn clear the post the attack came from.`),
    victory:[T(`SSENARİ · ${dn.toLocaleUpperCase("az")}`,`SCENARIO · ${dn.toUpperCase()}`),T("Kənd saxlanıldı!","The village held!"),T("Gecə hücumu dəf edildi, düşmən postu səhərə yaxın təmizləndi.","The night attack was repelled and the enemy post was cleared at dawn.")]}},
  // marksman overwatch from the rock (PSO)
  ortuk(){const m=MB(),N_=reg.NEST,pk=toward(N_,B,-12),st0=toward(N_,B,60),A3=wp(C.A3.u,C.A3.v);
   S(m,[at(1,face(pk,st0)),at(1,face(side(pk,st0,8),st0)),at(1,face(side(pk,st0,-8),st0),{role:"mg"})]);
   const k1=spot("v1",toward(V1,A3,9),A3,cnt,20),k2=spot("v1b",side(V1,A3,-s*18),A3,cnt2,16,{props:!1});
   S(m,S_=>[...Bt(2,S_[k1],{mg:1}),...Bt(3,S_[k2]),...pat(3,V1,20,2)]);
   const SQP=__iPath(road0.slice(2,5),12);
   const st=[
    {id:"qaya",title:nm.OPx,obj:T("Qayadakı postu təmizlə","Clear the post on the rock"),group:1,zone:[pk.x,pk.z],cp:cpt(st0,N_),
     hint:T("Avtomatında PSO-1 nişangahı var — uzaqdan atəş aç.","Your rifle has a PSO-1 scope — shoot from a distance."),radio:T("Qrup yola çıxır. Qayanı tut — oradan kənd ovcunun içindədir.","The squad is heading out. Take the rock — from there the village is in the palm of your hand.")},
    {id:"kend",type:"overwatch",title:T("Kəndə doğru","Towards the village"),obj:T("Kəşfiyyat qrupunu kəndə çatana qədər qayadan örtük altında saxla","Cover the recon squad from the rock until it reaches the village"),groups:[2,3],squad:{n:4,path:SQP,speed:2.2,hp:100},cp:cpt(N_,V1),
     hint:T("Atəş altında qrup yerə yatır. Atıcıları nişangahla evlərdə tap.","Under fire, the squad goes prone. Find the shooters in the houses with the scope."),radio:T("Qrup hərəkətdədir. Damlara diqqət!","The squad is on the move. Watch the roofs!")},
    {id:"eks",type:"defend",title:T("Əks-hücum","Counterattack"),obj:T("Qayanı saxla — düşmən yamacdan gəlir","Hold the rock — the enemy is coming up the slope"),group:6,zone:[N_.x,N_.z],target:{x:N_.x,z:N_.z},waves:[3,4],waveFrom:{x:toward(N_,V1,100).x,z:toward(N_,V1,100).z,spread:16,depth:8},cp:cpt(N_,V1),
     radio:T("Qayanı aşkar etdilər — yamacdan qalxırlar!","They've found the rock — they're climbing the slope!")}];
   const wx=__iPick(R,["clear","dusk"]);
   return{st,sp:m.sp,veh:[],start:{x:st0.x,z:st0.z,yaw:N(st0.x,st0.z,N_.x,N_.z)},lend:{rifle:{optic:"pso"}},wx,tod:todOf(wx,3),
    title:__iPick(R,[T("Örtük","Overwatch"),T("Qayadan","From the rock"),T("Yuxarıdan göz","Eye above")]),
    brief:T(`Ssenari. Kəşfiyyat qrupu yol ilə ${nm.V1n} kəndinə gedir. Əvvəlcə ${nm.OPx}ndakı postu ələ keçir, sonra PSO-1 nişangahlı avtomatla qrupu oradan örtük altında saxla — evlərdə və yol kənarında atıcılar var. Qrup kəndə çatanda düşmən qayaya hücum edəcək — mövqeni saxla.`,
     `Scenario. A recon squad is going down the road to ${nm.V1n}. First take the post on ${nm.OPx}, then cover the squad from there with a rifle fitted with a PSO-1 scope — there are shooters in the houses and by the road. When the squad reaches the village the enemy will attack the rock — hold the position.`),
    victory:[T(`SSENARİ · ${dn.toLocaleUpperCase("az")}`,`SCENARIO · ${dn.toUpperCase()}`),T("Qrup kəndə çatdı!","The squad reached the village!"),T("Qayadan örtüklə kəşfiyyat qrupu kəndə itkisiz çatdı.","With cover from the rock, the recon squad reached the village without losses.")]}},
  // convoy escort and holding the village square
  kolon(){const m=MB(),r0=road0,A2=wp(C.A2.u,C.A2.v),a1=side(toward(A2,{x:r0[1][0],z:r0[1][1]},16),A2,s*22),a2=side(toward(V1,A2,40),A2,-s*24);
   S(m,[at(1,face(a1,A2)),at(1,face(side(a1,A2,6),A2),{role:"mg"}),at(1,face(side(a1,A2,-6),A2)),at(2,face(a2,A2)),at(2,face(side(a2,A2,6),A2),{at:1}),at(2,face(side(a2,A2,-6),A2))]);
   const m2=MB();m2.g=2;
   tHold(m2,{id:"meydan",key:"v1",P:V1,from:H2,title:T("Kənd meydanı","The village square"),obj:T("Meydanı təmizlə və saxla","Clear and hold the square"),holdObj:T("Meydanı saxla","Hold the square"),holdBanner:T("MEYDANI SAXLA","HOLD THE SQUARE"),radio:T("Kolon kənddədir. Meydanı saxla — yük boşaldılır.","The convoy is in the village. Hold the square — they're unloading.")});
   const st=[{id:"kolon",type:"escort",title:T("Təchizat kolonu","Supply convoy"),obj:T(`Kolonu ${nm.V1n} kəndinə qədər müşayiət et`,`Escort the convoy to ${nm.V1n}`),groups:[1,2],
     convoy:{types:["btr","truck","truck"],path:__iPath(r0.slice(0,5),14),speed:4.2,gap:13,hp:100},cp:cpt({x:r0[0][0],z:r0[0][1]},A2),
     hint:T("Kolondan 85 m-dən çox uzaqlaşma. Pusqu yolun döngəsindədir.","Don't get more than 85 m from the convoy. The ambush is at the bend of the road."),radio:T("Kolon yola çıxır. Yamaclara diqqət!","The convoy is moving out. Watch the slopes!")},...m2.st];
   const wx=__iPick(R,["clear","rain","fog"]);
   return{st,sp:[...m.sp,...m2.sp],veh:[],start:{x:r0[0][0],z:r0[0][1],yaw:N(r0[0][0],r0[0][1],r0[1][0],r0[1][1])},wx,tod:todOf(wx,2),
    title:__iPick(R,[T("Kolon","The convoy"),T("Yol açıqdır","The road is open"),T("Təchizat","Supplies")]),
    brief:T(`Ssenari. Təchizat kolonu ${nm.V1n} kəndinə gedir. Kolonu yol boyu pusqulardan qoru, kənddə meydanı təmizlə və yük boşaldılana qədər saxla.`,
     `Scenario. A supply convoy is heading for ${nm.V1n}. Protect it from ambushes along the road, clear the village square and hold it while the trucks are unloaded.`),
    victory:[T(`SSENARİ · ${dn.toLocaleUpperCase("az")}`,`SCENARIO · ${dn.toUpperCase()}`),T("Təchizat çatdırıldı!","Supplies delivered!"),T("Kolon kəndə itkisiz çatdı, meydan saxlanıldı.","The convoy reached the village without losses and the square was held.")]}},
  // armour: tank (owned) or the infantry version
  tank(){const inf=SIDE.__armInf("tank"),A2=wp(C.A2.u,C.A2.v),A3=wp(C.A3.u,C.A3.v),m=MB();
   const tv=(key,p,yaw,o={})=>({key,type:"tank",x:p.x,z:p.z,yaw,group:o.group??1,target:!0,...o}),bv=(key,p,yaw,o={})=>({key,type:"btr",x:p.x,z:p.z,yaw,group:o.group??1,target:!0,...o});
   const pth=(a,b)=>__iPath([[a.x,a.z],[(a.x+b.x)/2,(a.z+b.z)/2],[b.x,b.z]],12);
   const e1=side(H2,V1,20),e2=side(H2,V1,-20),t1=toward(V1,A3,-30);
   const veh=[tv("a1",e1,N(e1.x,e1.z,V1.x,V1.z),{stage:1,once:1,speed:3,path:pth(e1,side(V1,A3,16))}),tv("a2",e2,N(e2.x,e2.z,V1.x,V1.z),{stage:1,once:1,speed:3,path:pth(e2,side(V1,A3,-16))}),
    bv("b1",toward(H2,V1,10),N(H2.x,H2.z,V1.x,V1.z),{stage:1,once:1,speed:3.4,path:pth(toward(H2,V1,10),t1)}),bv("vb1",{x:V1.x+6,z:V1.z+4},N(V1.x,V1.z,A3.x,A3.z),{group:2}),...vArt(4)];
   const k1=spot("v1",toward(V1,A3,9),A3,cnt,20);S(m,S_=>[...Bt(2,S_[k1],{mg:1}),at(2,face(side(V1,A3,10),A3),{at:1}),at(2,face(side(V1,A3,-12),A3),{at:1})]);
   const k2=spot("arA",toward(AR,H2,14),H2,cnt2,18,{wire:!1,props:!1});S(m,S_=>[...Bt(4,S_[k2],{mg:0})]);
   const st=[
    {id:"xett",type:"reach",title:T("Atəş xətti","Firing line"),obj:T("Kəndin qarşısında mövqe tut","Take up position in front of the village"),at:{x:A2.x,z:A2.z},r:18,cp:cpt(B,A2),radio:T("Düşmən tankları kəndə doğru gəlir. Mövqe tut.","Enemy tanks are heading for the village. Take up position.")},
    {id:"hucum",type:"destroy",title:T("Zirehli hücum","Armoured attack"),obj:T("Hücum edən tankları və BTR-i məhv et","Destroy the attacking tanks and the BTR"),targets:["a1","a2","b1"],group:1,cp:cpt(A2,V1),radio:T("İki tank və BTR gəlir! Əvvəlcə tankları zirehdələn mərmi ilə vur.","Two tanks and a BTR coming! Hit the tanks first, with armour-piercing.")},
    {id:"kend",title:nm.V1n,obj:T("Kəndi təmizlə, raket qurğularını məhv et","Clear the village and the ATGM teams"),group:2,zone:[V1.x,V1.z],targets:["vb1"],cp:cpt(A3,V1),hint:T("Raket atanlara diqqət — tüstü (G) ilə özünü gizlət.","Watch out for the missile teams — hide in smoke (G).")},
    {id:"top",type:"destroy",title:T("Toplar","The guns"),obj:T("Yayladakı topları məhv et","Destroy the guns on the plateau"),targets:["g1","g2",...(lv>.25||heavy?["gr"]:[])],group:4,cp:cpt(V1,AR),radio:T("Yayladakı toplar kəndi atəşə tutur. Onları məhv et!","The guns on the plateau are shelling the village. Destroy them!")}];
   const SP={x:toward(B,A2,-12).x,z:toward(B,A2,-12).z,r:24};
   const veh_=(own)=>({st,sp:m.sp,veh,tank:!0,tk:{B:{x:B.x,z:B.z},SP,AT:[]},vk:own==="t90"?"t90":void 0,drones:0,rpg:0,start:{x:B.x,z:B.z,yaw:N(B.x,B.z,A2.x,A2.z)},wx:"clear",tod:[7,7,8,8],
    brief:T(`Ssenari. Tank bölüyü. Düşmən zirehli texnikası ${nm.V1n} kəndinə hücuma keçib. Kəndin qarşısında mövqe tut, hücum edən tankları məhv et, kəndi raket qurğularından təmizlə və yayladakı topları sustur.`,
     `Scenario. A tank platoon. Enemy armour is attacking ${nm.V1n}. Take up position in front of the village, destroy the attacking tanks, clear the village of missile teams and silence the guns on the plateau.`)});
   inf.vown=["t90","tank"];inf.vehV=veh_;inf.card=[T("Zirehli texnika","Armour"),"flag"];return inf},
  btr(){const inf=SIDE.__armInf("btr"),A2=wp(C.A2.u,C.A2.v),A3=wp(C.A3.u,C.A3.v),m=MB();
   const k1=spot("v1",toward(V1,A3,9),A3,cnt,20);S(m,S_=>[...Bt(1,S_[k1],{mg:1}),...pat(1,V1,18,2),at(1,face(side(V1,A3,10),A3),{at:1})]);
   const k2=spot("h2",toward(H2,V1,9),V1,cnt2,18);S(m,S_=>[...Bt(2,S_[k2],{mg:0}),at(2,face(side(H2,V1,10),V1),{at:1})]);
   const veh=[{key:"vb1",type:"btr",x:V1.x+8,z:V1.z-6,yaw:N(V1.x,V1.z,A3.x,A3.z),group:1,target:!0},{key:"hb1",type:"btr",x:H2.x+6,z:H2.z+4,yaw:N(H2.x,H2.z,V1.x,V1.z),group:2,target:!0}];
   const st=[
    {id:"yol",type:"reach",title:T("Yol","The road"),obj:T("Kəndin girişinə çat","Reach the village entrance"),at:{x:A3.x,z:A3.z},r:16,cp:cpt(B,A3),radio:T("«Şimşək», kəndə gir. Piyadaya 14,5 mm-lik pulemyotla atəş aç.","\"Lightning\", go into the village. Fire on the infantry with the 14.5 mm machine gun.")},
    {id:"kend",title:nm.V1n,obj:T("Kəndi və BTR-i təmizlə","Clear the village and the BTR"),group:1,zone:[V1.x,V1.z],targets:["vb1"],cp:cpt(A3,V1),hint:T("Raket atanlara diqqət — tüstü (G) ilə özünü gizlət.","Watch out for the missile teams — hide in smoke (G).")},
    {id:"kend2",title:nm.H2n,obj:T(`${nm.H2n} kəndini təmizlə`,`Clear ${nm.H2n}`),group:2,zone:[H2.x,H2.z],targets:["hb1"],cp:cpt(V1,H2),radio:T("Növbəti hədəf yolun sonundakı kənddir.","Next target: the village at the end of the road.")}];
   const veh_=(own)=>({st,sp:m.sp,veh,tank:!0,apc:!0,tk:{B:{x:B.x,z:B.z},SP:{x:toward(B,A2,-12).x,z:toward(B,A2,-12).z,r:24},AT:[]},vk:own==="bmp3"?"bmp3":void 0,drones:0,rpg:0,start:{x:B.x,z:B.z,yaw:N(B.x,B.z,A2.x,A2.z)},wx:"clear",tod:[7,7,8],
    brief:T(`Ssenari. Zirehli transportyor. ${nm.V1n} və ${nm.H2n} kəndlərindəki düşmən postlarını təmizlə. Zirehli texnikanı və raket qurğularını birinci məhv et.`,
     `Scenario. An armoured personnel carrier. Clear the enemy posts in ${nm.V1n} and ${nm.H2n}. Destroy the armour and the missile teams first.`)});
   inf.vown=["bmp3","btr"];inf.vehV=veh_;inf.card=[T("Zirehli texnika","Armour"),"flag"];return inf},
  // the infantry version of an armour mission (used when the player does not own the vehicle)
  __armInf(kind){const m=MB(),A3=wp(C.A3.u,C.A3.v);m.veh.push({key:"vb1",type:"btr",x:V1.x+8,z:V1.z-6,yaw:N(V1.x,V1.z,A3.x,A3.z),group:1,target:!0});
   tClear(m,{id:"kend",key:"v1",P:V1,from:A3,title:nm.V1n,obj:T("Kəndi və BTR-i təmizlə","Clear the village and the BTR"),targets:["vb1"],hint:T("BTR-i qumbaraatanla (3) və ya PUA zərbəsi (B) ilə vur.","Hit the BTR with the grenade launcher (3) or a UAV strike (B).")});
   const gt=m.ng(),e1=side(H2,V1,16);m.veh.push({key:"a1",type:kind==="tank"?"tank":"btr",x:e1.x,z:e1.z,yaw:N(e1.x,e1.z,V1.x,V1.z),group:gt,target:!0,stage:1,once:1,speed:2.6,path:__iPath([[e1.x,e1.z],[toward(V1,H2,40).x,toward(V1,H2,40).z]],12)});
   add(m,{id:"zireh",type:"destroy",title:T("Zirehli texnika","Armour"),obj:T("Kəndə gələn texnikanı məhv et","Destroy the armour coming at the village"),targets:["a1"],group:gt,timer:200,drone:1,cp:cpt(V1,H2),
    hint:T("Qumbaraatan (3) və PUA zərbəsi (B). Evlərin arxasından vur.","The grenade launcher (3) and a UAV strike (B). Shoot from behind the houses."),radio:T("Düşmən texnikası kəndə gəlir! Onu məhv et.","Enemy armour is coming at the village! Destroy it."),
    failText:T("Texnika kəndə girdi — bölmə geri çəkildi. Yenidən cəhd et.","The armour got into the village — the unit fell back. Try again.")});
   tArt(m,{from:H2});
   return{st:m.st,sp:m.sp,veh:m.veh,start:{x:B.x,z:B.z,yaw:N(B.x,B.z,A3.x,A3.z)},wx:"clear",tod:[7,8,8],rpg:4,
    title:kind==="tank"?__iPick(R,[T("Polad yumruq","Steel fist"),T("Zirehli zərbə","Armoured strike"),T("Tank yolu","Tank road")]):__iPick(R,[T("Zirehli kəşfiyyat","Armoured recon"),T("Sürətli zərbə","Fast strike")]),
    brief:T(`Ssenari. ${nm.V1n} kəndində düşmənin zirehli texnikası var. Kəndi təmizlə, kəndə gələn texnikanı qumbaraatan və PUA ilə məhv et, sonra yayladakı topları sustur.`,
     `Scenario. There is enemy armour in ${nm.V1n}. Clear the village, destroy the armour coming at it with the grenade launcher and the UAV, then silence the guns on the plateau.`),
    victory:[T(`SSENARİ · ${dn.toLocaleUpperCase("az")}`,`SCENARIO · ${dn.toUpperCase()}`),T("Zirehli texnika məhv edildi!","Armour destroyed!"),T("Kənd təmizləndi, düşmən texnikası və toplar məhv edildi.","The village was cleared and the enemy armour and guns were destroyed.")]}}};
 // ---------- pick the two side missions ----------
 const pool=["snayper","mina","gozcu","xilas","basqin","pusqu","mudafie","ortuk","kolon",...(biome!=="mtn"?["tank","btr"]:[])];
 const pick=__infPick(k,pool);
 // ---------- assemble ----------
 const mm=mainMission();
 const mk=(o,id)=>({id,title:o.title,scenario:!0,brief:o.brief,start:o.start,stages:o.st,spawns:(S_=>o.sp.flatMap(f=>typeof f==="function"?f(S_):f)),vehicles:o.veh||[],tod:o.tod,drones:o.drones??1,rpg:o.rpg??3,
  ...(o.xt?{xt:!0,xtW:o.xtW||null,xtSq:o.xtSq||0,air:{drone:!1,heli:!1}}:{}),...(o.lend?{lend:o.lend}:{}),...(o.card?{card:o.card}:{}),
  victory:{eyebrow:o.victory[0],title:o.victory[1],text:o.victory[2]},...(o.vown?{vown:o.vown,vehV:o.vehV}:{})});
 reg.missions=pick.map((c,i)=>mk(SIDE[c](),"s"+(i+1)+c));
 reg.infSides=pick;
 reg.start={x:B.x,z:B.z,yaw:N(B.x,B.z,V1.x,V1.z)};reg.stages=mm.st;reg.spawns=(S_=>mm.sp.flatMap(f=>typeof f==="function"?f(S_):f));reg.vehicles=mm.veh;reg.tod=mm.tod;reg.menuTod=mm.tod[0];
 reg.brief=mm.brief;
 reg.menuCam={x:(B.x+V1.x)/2,z:(B.z+V1.z)/2,r:170,h:biome==="mtn"?110:80,look:[V1.x,10,V1.z]};
 const lastSt=mm.st[mm.st.length-1];
 reg.victory={eyebrow:T(`MÜHARİBƏDƏN SONRA · ${dn.toLocaleUpperCase("az")}`,`AFTER THE WAR · ${dn.toUpperCase()}`),
  title:T(`${nm.HTn} bizimdir!`,`${nm.HTn} is ours!`),
  text:T(`${nm.V1n} kəndi təmizləndi, ${nm.HTn}nə bayraq sancıldı. ${nm.opT} başa çatdı. Bu missiya oyun ssenarisidir.`,`${nm.V1n} was cleared and the flag was raised on ${nm.HTn}. ${nm.opT} is complete. This mission is a game scenario.`)};
 reg.todRaise=void 0}

// ---- __infRaw
function __infRaw(k,pool){const pr=__iRng(777+k*31),o=[];for(let t=0;t<60&&o.length<2;t++){const c=__iPick(pr,pool);if(o.includes(c))continue;
 if(o.length&&["basqin","mudafie"].includes(c)&&["basqin","mudafie"].includes(o[0]))continue;if(o.length&&["tank","btr"].includes(c)&&["tank","btr"].includes(o[0]))continue;o.push(c)}return o}

// ---- __infRK
function __infRK(t){const m=t&&(t.base||t);if(!m||!m.inf)return 1;return Math.min(2.5,1+.03*(m.infK-1))*(m.heavy&&!t.mid?2:1)}

// ---- __infVic
function __infVic(t){try{const R0=window.ReactNativeWebView;R0&&R0.postMessage("notif:ask")}catch(e){}try{const T=__iT,u=x.unlocked,r=mt("v-unlock");if(!r)return;
 if(u&&u.inf&&u.infK===1){r.hidden=!1;r.textContent=T(`Kampaniya tamamlandı! Yeni fəsil açıldı: Müharibədən sonra — ${u.name}, ${u.date}`,`Campaign complete! New chapter: After the war — ${u.name}, ${u.date}`)}
 else if(u&&u.inf){r.hidden=!1;r.textContent=T(`Yeni əməliyyat açıldı: ${u.name} — ${u.date}`,`New operation unlocked: ${u.name} — ${u.date}`)}
 // Play Games "farthest operation" leaderboard
 t&&t.inf&&!t.mid&&__infLb(__IBASE+t.infK)}catch(e){}}

// ---- __infDone
function __infDone(d){d=d||rw();let k=0;for(;;k++){const id="r"+(k+1);if(!d[id])break;const r=__infAdd(k+1);if((r.missions||[]).some(m=>!d[id+":"+m.id]))break}return k}

// ---- __infProg
function __infProg(n){const T=__iT,C=__INF.camp,cd=ts.slice(0,C).filter(m=>n[m.id]==="done").length,k=__infDone();
 return T(`Azad edildi: <b>${cd} / ${C}</b>`,`Liberated: <b>${cd} / ${C}</b>`)+(k?T(` \xB7 müharibədən sonra: <b>${k}</b>`,` \xB7 after the war: <b>${k}</b>`):cd===C?T(" \xB7 kampaniya tamamlandı"," \xB7 campaign complete"):"")}

// ---- __infSync
function __infSync(){if(!__INF.dl)return;const want=__infDone()+8;let have=ts.length-__INF.camp;
 while(have<want){have++;ts.push(__infAdd(have))}__INF.seen=Math.max(__INF.seen,want)}

// ---- __infFacts
function __infFacts(D,R,reg){const f=D.f.map(q=>__iT(q[0],q[1])),g=__IGF.map(q=>__iT(q[0],q[1]));const o=[__iPick(R,f)];
 const a=g.slice();for(let i=0;i<2;i++){const j=Math.floor(R()*a.length);o.push(a.splice(j,1)[0])}
 f.length>1&&R()<.5&&(o[2]=f.find(q=>q!==o[0]));return o}

// ---- __iHeight
function __iHeight(R,biome){if(R()<.45){const m=biome==="mtn"?1500+Math.floor(R()*1300):biome==="riv"?620+Math.floor(R()*900):280+Math.floor(R()*420);return[m+" yüksəkliyi","Height "+m]}
 const p=__iPick(R,__IPRE.filter(q=>/^(Qara|Ağ|Göy|Sarı|Qızıl|Daş|Boz|Ala|Uzun|Soyuq|Yaşıl)$/.test(q[0]))),q=__iPick(R,[["qaya","gaya","rock"],["təpə","tepe","hill"],["yal","yal","ridge"],["dağ","dagh","mountain"]]);return[p[0]+q[0]+" yüksəkliyi",p[1]+q[1]+" height"]}

// ---- __iPath
function __iPath(P,step=10){const o=[];for(let i=0;i+1<P.length;i++){const[a,b]=P[i],[c,e]=P[i+1],L=Math.hypot(c-a,e-b),k=Math.max(1,Math.round(L/step));for(let j=0;j<k;j++)o.push([a+(c-a)*j/k,b+(e-b)*j/k])}o.push(P[P.length-1].slice());return o}

// ---- __iSeg
function __iSeg(x,z,P){let d=1e9;for(let i=0;i+1<P.length;i++){const[a,b]=P[i],[c,e]=P[i+1],dx=c-a,dz=e-b,L2=dx*dx+dz*dz||1;let t=((x-a)*dx+(z-b)*dz)/L2;t=t<0?0:t>1?1:t;const px=a+dx*t-x,pz=b+dz*t-z;d=Math.min(d,px*px+pz*pz)}return Math.sqrt(d)}

// ---- __iSm
function __iSm(t){return t<=0?0:t>=1?1:t*t*(3-2*t)}

// ---- __iLi
function __iLi(w){const v=[...w.toLowerCase()].reverse().find(c=>"aıoueəiöü".includes(c))||"a";return w+("aı".includes(v)?"lı":"eəi".includes(v)?"li":"ou".includes(v)?"lu":"lü")}

// ---- __iLiEn
function __iLiEn(w){return w+"li"}
