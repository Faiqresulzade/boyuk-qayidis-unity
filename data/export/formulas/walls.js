// walls: source of the old game's functions (2.9.16), read from the running page. Reference for the C# port.

// ---- __wlWeek
function __wlWeek(t){const d=t?new Date(t):new Date(),u=new Date(Date.UTC(d.getFullYear(),d.getMonth(),d.getDate())),dn=(u.getUTCDay()+6)%7;u.setUTCDate(u.getUTCDate()-dn+3);
 const y=u.getUTCFullYear(),f=new Date(Date.UTC(y,0,4));return y+"-W"+String(1+Math.round(((u-f)/864e5-3+((f.getUTCDay()+6)%7))/7)).padStart(2,"0")}

// ---- __wlS
function __wlS(){let s=null;try{s=JSON.parse(localStorage.getItem("bq_wall")||"null")}catch(e){}return s&&typeof s==="object"?s:{wk:"",name:"",sent:0,lwk:"",list:[],lt:0,used:{}}}

// ---- __wlCan
function __wlCan(){const s=__wlS(),d=__dyS();return d.streak>=7&&d.got&&__wlWeek()===__wlWeek(new Date(d.got+"T12:00").getTime())&&s.wk!==__wlWeek()}

// ---- __wlClean
function __wlClean(s){s=String(s||"").replace(/[^A-Za-z0-9ƏəÖöÜüİıIiŞşÇçĞğ _.\-]/g,"").replace(/\s+/g," ").trim().slice(0,14);
 if(s.length<2)return{err:__wlL("Ad ən azı 2 hərf olmalıdır","The name needs at least 2 letters")};
 const flat=s.toLowerCase().replace(/[^a-zəöüışçğ0-9]/g,"").replace(/0/g,"o").replace(/1/g,"i").replace(/3/g,"e").replace(/4/g,"a").replace(/5/g,"s");
 if(__wlBad.test(flat)||__wlBad.test(s.toLowerCase()))return{err:__wlL("Bu ad uyğun deyil — başqa ad yaz","This name isn't allowed — try another")};return{ok:s}}

// ---- __wlSection
function __wlSection(){const L=__wlL,me=__wlMine(),can=__wlCan();let h="";
 if(can||me)h+=`<section><h3>${L("Adın divarda","Your name on the walls")} <small>${L("7 günlük seriyanın mükafatı","the 7-day streak reward")}</small></h3>`+
  (me?`<p class="dy-note">✓ ${L(`«${me}» bu həftə missiyalarda divarlara yazılır`,`"${me}" is sprayed on the walls in missions this week`)}</p>`
   :`<div class="dy-row"><input id="wl-in" maxlength="14" placeholder="${L("Adın","Your name")}" value="${(()=>{try{return(localStorage.getItem("bq_nick")||"").replace(/"/g,"")}catch(e){return""}})()}"><button class="pbtn" id="wl-ok">${L("Yaz","Spray it")}</button></div><p class="dy-err" id="wl-err"></p>`)+`</section>`;
 h+=`<section><h3>${L("Hədiyyə kodu","Gift code")} <small>${L("TikTok-da izlə — kodlar orada","follow on TikTok — codes are there")}</small></h3><div class="dy-row"><input id="gc-in" maxlength="16" placeholder="${L("KOD","CODE")}" autocapitalize="characters"><button class="pbtn" id="gc-ok">${L("Al","Redeem")}</button></div><p class="dy-err" id="gc-err"></p></section>`;
 return h}

// ---- __gfxPlace
function __gfxPlace(pts,max=6,mid){const NM=(window.__NAMES||__NAMES)[mid]||[];max=Math.max(max,NM.length+2);
 __gfxClear();if(!__gw.length||!x.scene)return 0;
 const C=[],LM=[...(x.map&&x.map.landmarks||[]),...(x.city&&x.city.labels||[]).map(l=>({x:l.x,z:l.z,r:10}))].filter(l=>l&&isFinite(l.x)&&isFinite(l.z));
 for(const f of __gw){
  const sp=__gfxSpan(f);if(!sp||sp[1]-sp[0]<1.9)continue;
  const um=(sp[0]+sp[1])/2,wx=f.cx+f.ux*(um-f.L/2),wz=f.cz+f.uz*(um-f.L/2);
  // seen from where the player is or goes: the start and every stage of the mission
  let score=1e9;
  for(const[px,pz]of pts){const dx=px-wx,dz=pz-wz,D=Math.hypot(dx,dz);if(D<8||D>110)continue;
   const face=(dx*f.nx+dz*f.nz)/D;if(face<.3)continue;score=Math.min(score,D*(1.6-face))}
  if(score>=1e9)continue;
  // never on or next to a landmark or a named building (museums, memorial houses, estates, schools …)
  if(LM.some(l=>Math.hypot(l.x-wx,l.z-wz)<(l.r||10)+14))continue;
  // open ground in front of the wall (not another house or a wall right against it)
  if(!$i(wx+f.nx*2.5,wz+f.nz*2.5)||!$i(wx+f.nx*5,wz+f.nz*5))continue;
  C.push({f,sp,um,wx,wz,score});
 }
 C.sort((a,b)=>a.score-b.score);
 const P=[];
 const fit=(c,W,D=22)=>!P.includes(c)&&c.sp[1]-c.sp[0]>=W&&!P.some(p=>Math.hypot(p.wx-c.wx,p.wz-c.wz)<D);for(const D of[22,13,8])for(const W of[3.4,2.6,0])for(const c of C){if(P.length>=NM.length)break;fit(c,W,D)&&P.push(c)}for(const c of C){if(P.length>=max)break;fit(c,0)&&P.push(c)}
 P.forEach((c,i)=>{const isN=i<NM.length,word=isN?NM[i]:__gfxWords[(i-NM.length)%__gfxWords.length],tex=isN?__gfxName(word,__gfxInk(c.f)):__gfxTexture(word);
  const f=c.f,w=Math.min(isN?Math.min(5.2,2*tex.userData.aspect):4.2,c.sp[1]-c.sp[0]-.2),h=w/tex.userData.aspect,y=f.Y+.95+h/2;
  const mat=new Yi.MeshLambertMaterial({map:tex,transparent:!0,depthWrite:!1,polygonOffset:!0,polygonOffsetFactor:-4,polygonOffsetUnits:-4});
  const m=new Yi.Mesh(new Yi.PlaneGeometry(w,h),mat);
  m.position.set(c.wx+f.nx*.03,y,c.wz+f.nz*.03);m.rotation.y=Math.atan2(f.nx,f.nz);
  m.name="gfx";m.renderOrder=2;m.matrixAutoUpdate=!1;m.updateMatrix();
  m.userData.word=word;x.scene.add(m);__gfxM.push(m);
 });
 return P.length;
}

// ---- __gfxName
function __gfxName(word,ink){
 ink=ink==="w"?"w":"k";const key="N:"+ink+":"+word;if(__gfxTex[key])return __gfxTex[key];
 let sd=[...word].reduce((a,c)=>(a*31+c.charCodeAt(0))%2147483647,131)||131;const R=()=>(sd=(sd*16807)%2147483647)/2147483647,G=()=>R()+R()+R()-1.5;
 const UP=s=>s.replace(/i/g,"İ").replace(/ı/g,"I").toUpperCase();
 // long tags in two lines (the name, then the number part) so the letters are bigger on a narrow wall
 const sp=word.length>6&&word.match(/^(.*?[^\s_.\-\d])([\s_.\-]*[o\d][\d]*)$/u),LN=(sp?[sp[1],sp[2].replace(/^\s+/,"")]:[word]).map(UP);
 const h0=170,r0=h0*.068,lean=.07+G()*.03,drift=(R()-.5)*.028;
 // 1 · layout: every letter a little different (size, tilt, baseline), the hand leaning right
 const ST=[];let base=h0;
 LN.forEach((ln,j)=>{const hl=h0*(j?.88:1);let xx=j?h0*(.32+R()*.12):0;if(j)base+=h0*.3+hl;
  for(const ch of ln){const gl=__GLY[ch]||__GLY[" "],s=hl*(.93+R()*.14),w=gl[0],rot=(R()-.5)*.08,ln2=lean+G()*.015,yo=(R()-.5)*.05*hl;
   const cx=w/2,co=Math.cos(rot),si=Math.sin(rot),X=xx,Yb=base+yo-(xx/h0)*drift*h0;
   for(const st of __glyStrokes(gl[1])){const q=st.map(([u,v])=>{u+=ln2*(1-v);const du=u-cx,dv=v-.5;return[X+(cx+du*co-dv*si)*s,Yb-s+(.5+du*si+dv*co)*s]});q.dot=st.dot;ST.push(q)}
   xx+=w*s+(ch===" "?0:hl*(.15+R()*.06))}});
 // 2 · unsteady hand: slow wobble along each stroke, overshoot past the ends
 for(const st of ST){if(st.dot)continue;const f1=.012+R()*.01,f2=.03+R()*.02,p1=R()*6.3,p2=R()*6.3,A=h0*.012;let arc=0;
  for(let i=0;i<st.length;i++){if(i)arc+=Math.hypot(st[i][0]-st[i-1][0],st[i][1]-st[i-1][1]);st[i]=[st[i][0]+A*Math.sin(arc*f1+p1)+.5*G(),st[i][1]+A*Math.cos(arc*f2+p2)+.5*G()]}
  const ex=(a,b,L)=>{const dx=a[0]-b[0],dy=a[1]-b[1],D=Math.hypot(dx,dy)||1;return[a[0]+dx/D*L,a[1]+dy/D*L]};
  if(st.length>4){const k=Math.min(3,st.length-1);st.unshift(ex(st[0],st[k],r0*(.2+R()*.5)));st.push(ex(st[st.length-1],st[st.length-1-k],r0*(.3+R()*.9)))}}
 // 3 · runs: where the can paused (stroke ends, the low point of a stroke), more often below
 const cand=[];for(const st of ST){const a=st[0],b=st[st.length-1];let lo=st[0];for(const p of st)p[1]>lo[1]&&(lo=p);
  cand.push([a,.6],[b,1],[lo,1.4])}
 const DR=[],nD=Math.max(2,Math.min(6,Math.round(word.length*.42)));
 for(let k=0;k<60&&DR.length<nD;k++){const c=cand[R()*cand.length|0];if(R()*1.4>c[1])continue;const p=c[0];if(DR.some(d=>Math.abs(d.x-p[0])<r0*3))continue;
  DR.push({x:p[0]+G()*r0*.3,y:p[1]+r0*.45,L:r0*(1.2+R()*R()*9),w:r0*(.36+R()*.16),ph:R()*6.3})}
 // 4 · canvas around everything
 let x0=1e9,y0=1e9,x1=-1e9,y1=-1e9;for(const st of ST)for(const p of st){x0=Math.min(x0,p[0]);y0=Math.min(y0,p[1]);x1=Math.max(x1,p[0]);y1=Math.max(y1,p[1])}
 for(const d of DR)y1=Math.max(y1,d.y+d.L+d.w);
 const M=r0*2.6,ox=M-x0,oy=M-y0,W=Math.ceil(x1-x0+2*M),H=Math.ceil(y1-y0+2*M);
 const col=ink==="w"?[236,234,226]:[22,22,22],rgba=a=>`rgba(${col[0]},${col[1]},${col[2]},${a})`;
 // soft round spray dot
 const sp1=document.createElement("canvas");sp1.width=sp1.height=64;{const g=sp1.getContext("2d"),gr=g.createRadialGradient(32,32,0,32,32,32);
  gr.addColorStop(0,rgba(1));gr.addColorStop(.38,rgba(.95));gr.addColorStop(.62,rgba(.42));gr.addColorStop(.82,rgba(.1));gr.addColorStop(1,rgba(0));g.fillStyle=gr;g.fillRect(0,0,64,64)}
 const pc=document.createElement("canvas");pc.width=W;pc.height=H;const p=pc.getContext("2d");p.fillStyle=rgba(1);
 // 5 · spray every stroke: dots along the path, denser and wider where the can is slow (the ends)
 for(const st of ST){
  if(st.dot){const[x,y]=st[0];for(let k=0;k<14;k++){const rr=r0*(.9+R()*.35),a=R()*6.3,d=R()*r0*.35;p.globalAlpha=.22;p.drawImage(sp1,x+ox+Math.cos(a)*d-rr*1.7,y+oy+Math.sin(a)*d-rr*1.7,rr*3.4,rr*3.4)}continue}
  const cum=[0];for(let i=1;i<st.length;i++)cum.push(cum[i-1]+Math.hypot(st[i][0]-st[i-1][0],st[i][1]-st[i-1][1]));
  const L=cum[cum.length-1],fq=.02+R()*.02,pp=R()*6.3,ds=r0*.17;let i=0;
  for(let d=0;d<=L;d+=ds){while(i<st.length-2&&cum[i+1]<d)i++;const t=(d-cum[i])/((cum[i+1]-cum[i])||1),x=st[i][0]+(st[i+1][0]-st[i][0])*t+ox,y=st[i][1]+(st[i+1][1]-st[i][1])*t+oy;
   const e=Math.min(d,L-d),slow=e<r0*1.4?1-e/(r0*1.4):0,rr=r0*(1+.1*Math.sin(d*fq+pp)+.04*G())*(1+.14*slow);
   p.globalAlpha=Math.min(1,(.2+R()*.06)*(1+.8*slow));p.drawImage(sp1,x-rr*1.7,y-rr*1.7,rr*3.4,rr*3.4);
   // speckles: paint droplets that land just outside the line
   for(let k=R()<.75?1+(R()<.45):0;k>0;k--){const a=R()*6.283,dd=rr*(1.25+Math.abs(G())*1.15),z=.6+R()*1.5;p.globalAlpha=.16+R()*.5;p.fillRect(x+Math.cos(a)*dd,y+Math.sin(a)*dd,z,z)}}}
 p.globalAlpha=1;
 const c=document.createElement("canvas");c.width=W;c.height=H;const g=c.getContext("2d");
 // faint wide mist, then the paint
 if("filter" in g){g.save();g.filter=`blur(${(r0*.9).toFixed(1)}px)`;g.globalAlpha=.16;g.drawImage(pc,0,0);g.restore()}
 g.drawImage(pc,0,0);
 // runs: a thin line of paint running down, a droplet at the end
 const dc=document.createElement("canvas");dc.width=W;dc.height=H;const q=dc.getContext("2d");q.fillStyle=rgba(.9);
 for(const d of DR){const x=d.x+ox,y=d.y+oy,n=Math.max(4,d.L/3|0),Lf=[],Rt=[];
  for(let k=0;k<=n;k++){const t=k/n,yy=y+d.L*t,xx=x+Math.sin(t*3+d.ph)*d.w*.25,ww=d.w*(1-.3*t)/2;Lf.push([xx-ww,yy]);Rt.push([xx+ww,yy])}
  q.beginPath();q.moveTo(x-d.w*.7,y-r0*.6);for(const pt of Lf)q.lineTo(pt[0],pt[1]);for(let k=Rt.length-1;k>=0;k--)q.lineTo(Rt[k][0],Rt[k][1]);q.lineTo(x+d.w*.7,y-r0*.6);q.closePath();q.fill();
  const e=Lf[Lf.length-1];q.beginPath();q.ellipse(e[0]+d.w*.35,e[1],d.w*.62,d.w*.78,0,0,6.283);q.fill()}
 if("filter" in g){g.save();g.filter="blur(.7px)";g.drawImage(dc,0,0);g.restore()}else g.drawImage(dc,0,0);
 // thin spots: the wall shows through a little
 g.globalCompositeOperation="destination-out";
 for(let k=W*H/2600|0;k>0;k--){g.fillStyle=`rgba(0,0,0,${.12+R()*.22})`;g.beginPath();g.arc(R()*W,R()*H,.6+R()*2,0,6.283);g.fill()}
 g.globalCompositeOperation="source-over";
 const tex=new Yi.CanvasTexture(c);tex.colorSpace=Yi.SRGBColorSpace;tex.anisotropy=4;tex.userData.aspect=W/H;tex.userData.name=1;tex.userData.ink=ink;
 return __gfxTex[key]=tex;
}

// ---- __dmgPlace
function __dmgPlace(seed){
 __dmgClear();if(!__gw.length||!x.scene)return 0;
 let sd=(Math.abs(seed|0)%2147483646)+1;const R=()=>(sd=(sd*16807)%2147483647)/2147483647;
 const LM=[...(x.map&&x.map.landmarks||[]),...(x.city&&x.city.labels||[]).map(l=>({x:l.x,z:l.z,r:10}))].filter(l=>l&&isFinite(l.x)&&isFinite(l.z));
 const GF=(typeof __gfxM!=="undefined"?__gfxM:[]).map(m=>m.position);
 const P=[],N=[],U=[];let n=0;
 // quad on face f: centre (u along the wall, y), size w×h, atlas cell (ci,cj), rotation in the wall plane, mirrored
 const quad=(f,u,y,w,h,ci,cj,rot,mir)=>{const bx=f.cx+f.ux*(u-f.L/2)+f.nx*.028,bz=f.cz+f.uz*(u-f.L/2)+f.nz*.028,co=Math.cos(rot),si=Math.sin(rot);
  const cs=[[-w/2,-h/2],[w/2,-h/2],[w/2,h/2],[-w/2,h/2]],uv=[[0,0],[1,0],[1,1],[0,1]];const V=[];
  for(let k=0;k<4;k++){const a=cs[k][0]*co-cs[k][1]*si,b=cs[k][0]*si+cs[k][1]*co;V.push([bx+f.ux*a,y+b,bz+f.uz*a])}
  for(const k of[0,1,2,0,2,3]){P.push(...V[k]);N.push(f.nx,0,f.nz);let uu=uv[k][0];mir&&(uu=1-uu);U.push((ci+.02+uu*.96)/4,(1-cj+.02+uv[k][1]*.96)/2)}n++};
 // free of openings (window/door holes with a margin), of the graffiti, inside the wall
 const free=(f,u,y,w,h)=>{if(u-w/2<.15||u+w/2>f.L-.15||y-h/2<f.Y+.15||y+h/2>f.top-.1)return!1;
  for(const H of f.ha||[])if(u+w/2>H[0]-.12&&u-w/2<H[1]+.12&&y+h/2>H[2]-.12&&y-h/2<H[3]+.12)return!1;
  const wx=f.cx+f.ux*(u-f.L/2),wz=f.cz+f.uz*(u-f.L/2);for(const q of GF)if(Math.abs(q.y-y)<2.6&&Math.hypot(q.x-wx,q.z-wz)<3.2)return!1;return!0};
 const tryPut=(f,w,h,ylo,yhi,fn)=>{for(let t=0;t<14;t++){const u=w/2+R()*(f.L-w),y=ylo+R()*(yhi-ylo);if(free(f,u,y,w,h)){fn(u,y);return!0}}return!1};
 for(const f of __gw){
  if(f.L<1.6||f.top-f.Y<1.6)continue;
  const mx=f.cx,mz=f.cz;if(LM.some(l=>Math.hypot(l.x-mx,l.z-mz)<(l.r||10)+12))continue;
  const r0=R();if(r0>.55)continue;                                  // ~45 % of walls stay clean
  const H0=f.top-f.Y,burnt=R()<.22;
  // bullet clusters (and now and then a machine-gun burst)
  const nb=1+Math.floor(R()*Math.min(4,f.L/2.5+1));
  for(let k=0;k<nb;k++){const s=.9+R()*.8,burst=R()<.22;tryPut(f,s,s,f.Y+.5,f.top-.4,(u,y)=>quad(f,u,y,s*(burst?1.4:1),s,burst?3:Math.floor(R()*3),0,(R()-.5)*(burst?.5:3.1),R()<.5))}
  // a shell crater on some walls, a breach on a few
  if(R()<.3){const s=1.5+R()*.9;tryPut(f,s,s,f.Y+.6,f.top-.6,(u,y)=>quad(f,u,y,s,s,Math.floor(R()*2),1,R()*6.28,R()<.5))}
  if(R()<.1&&H0>2.2){const s=1.3+R()*.7;tryPut(f,s,s*.95,f.Y+.7,Math.min(f.top-.6,f.Y+2.6),(u,y)=>quad(f,u,y,s,s*.95,3,1,(R()-.5)*.6,R()<.5))}
  // burnt house: soot climbing above the window openings
  if(burnt)for(const Hh of f.ha||[]){if(R()<.25)continue;const w=(Hh[1]-Hh[0])*(1.5+R()*.4),h=Math.min(2.1+R()*.6,f.top-Hh[3]-.05);if(h<.5)continue;
   const u=(Hh[0]+Hh[1])/2,y=Hh[3]+h/2+.02;if(u-w/2<.05||u+w/2>f.L-.05)continue;quad(f,u,y,w,h,2,1,0,R()<.5)}
 }
 if(!n)return 0;
 const G=new Yi.BufferGeometry;G.setAttribute("position",new Yi.Float32BufferAttribute(P,3));G.setAttribute("normal",new Yi.Float32BufferAttribute(N,3));G.setAttribute("uv",new Yi.Float32BufferAttribute(U,2));G.computeBoundingSphere();
 const M=new Yi.MeshLambertMaterial({map:__dmgAtlas(),transparent:!0,depthWrite:!1,polygonOffset:!0,polygonOffsetFactor:-3,polygonOffsetUnits:-3});
 const m=new Yi.Mesh(G,M);m.name="dmg";m.renderOrder=1;m.matrixAutoUpdate=!1;m.updateMatrix();x.scene.add(m);__dmgMesh=m;return n;
}
