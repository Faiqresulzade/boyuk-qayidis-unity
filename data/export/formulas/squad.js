// squad: source of the old game's functions (2.9.16), read from the running page. Reference for the C# port.

// ---- __sqArm
function __sqArm(b,role){const G=__sqGun(role);if(!G||b.gunRole===G)return;b.gunRole=G;
 if(!b.gun){const hold=new Yi.Group,m=new Yi.Mesh(G.geo,G.mat);m.castShadow=!0;m.frustumCulled=!1;hold.add(m);b.gun=hold;b.gunG=m;b.mag=null;b.magC=null;
  b.fore=new Yi.Vector3(0,-.045,-.27);b.B.RightHand.add(hold);hold.position.copy(b.grip.p);hold.quaternion.copy(b.grip.q);hold.scale.copy(b.grip.s);b.gunAt="hand"}
 else b.gunG.geometry=G.geo;b.muzzleZ=G.mz;
 // 2.9.5: shouldered while aiming, like the player (mtpa.js "rshoulder")
 G.geo.boundingBox||G.geo.computeBoundingBox();const bz=G.geo.boundingBox.max.z-.03;b.rifleSh=bz>.15?{c:new Yi.Vector3(0,-.035,bz),rh:new Yi.Vector3(0,-.1,Math.max(.06,bz-.3)),lh:b.fore.clone()}:null}

// ---- __sqGun
function __sqGun(role){const k=role==="mg"?"pkm":role==="sniper"?"svd":"ak",G=__SQ.guns||(__SQ.guns={});if(G[k])return G[k];
 const P=x.player,v=P&&P.vmu,M=v&&v.M;if(!M)return null;let src;try{src=k==="pkm"?__mkPKM(M):k==="svd"?__mkSVD(M):sH(M)}catch(e){src=null}
 if(!src||!src.group){if(k!=="ak")return G[k]=__sqGun("rifle");src=v.rifle;if(!src)return null}
 const g=src.group;g.updateMatrixWorld(!0);const inv=g.matrixWorld.clone().invert(),pos=[],nrm=[],col=[],bad=new Set([M.glove,M.glove2,M.sleeve].filter(Boolean));
 const m4=new Yi.Matrix4,n3=new Yi.Matrix3,vv=new Yi.Vector3,c=new Yi.Color,shown=o=>{for(let q=o;q&&q!==g;q=q.parent)if(!q.visible)return!1;return!0};
 g.traverse(o=>{if(!o.isMesh||!o.geometry||!shown(o))return;const m=o.material;if(!m||Array.isArray(m)||bad.has(m)||/glove|sleeve/.test(m.name||"")||m.isMeshBasicMaterial||o.name==="laser-beam")return;
  m4.multiplyMatrices(inv,o.matrixWorld);n3.getNormalMatrix(m4);const Gm=o.geometry.index?o.geometry.toNonIndexed():o.geometry,P2=Gm.attributes.position,N2=Gm.attributes.normal;if(!P2)return;
  c.copy(m.color||new Yi.Color(1,1,1));
  for(let i=0;i<P2.count;i++){vv.fromBufferAttribute(P2,i).applyMatrix4(m4);pos.push(vv.x,vv.y,vv.z);if(N2){vv.fromBufferAttribute(N2,i).applyMatrix3(n3).normalize();nrm.push(vv.x,vv.y,vv.z)}else nrm.push(0,1,0);col.push(c.r,c.g,c.b)}});
 if(!pos.length)return null;
 const geo=new Yi.BufferGeometry;geo.setAttribute("position",new Yi.Float32BufferAttribute(pos,3));geo.setAttribute("normal",new Yi.Float32BufferAttribute(nrm,3));geo.setAttribute("color",new Yi.Float32BufferAttribute(col,3));
 return G[k]={geo,mat:__SQ.gmat||(__SQ.gmat=new Yi.MeshLambertMaterial({vertexColors:!0})),mz:src.mz||(src.muzzle?src.muzzle.position.z:-.5)}}

// ---- __sqGet
function __sqGet(side){const k=side==="enemy"?"enemy":"friend",pool=__SQ.pool[k];let b=pool.pop();if(b)return b;
 b=__tpBuild(k);if(!b)return null;b.npc=!0;b.gunKey="npc";b.fl.visible=!1;
 b.P={pos:new Yi.Vector3,vel:new Yi.Vector3,weapon:{id:"rifle"},onGround:!0,holstered:!1,knifeT:0,grenReady:null,shotN:0,pitch:0,leanT:0,crouchT:0,proneT:0,reloadT:0,reloadDur:1,throwT:0,yaw:0};
 b.R.name="sq-body";x.scene.add(b.R);return b}

// ---- __sqOK
function __sqOK(){return!!(__SQ.on&&!x.weak&&window.__TPA&&window.__TPD&&window.__TPE)}

// ---- __sqP
function __sqP(l,b){const s=l.st,P=b.P,sp=Math.hypot(s.vx||0,s.vz||0);P.pos.set(s.x,s.y,s.z);P.vel.set(s.vx||0,0,s.vz||0);P.yaw=s.yaw;P.pitch=s.mode==="aim"?s.aimPitch||0:0;P.__aim=s.mode==="aim";
 const lying=s.static==="lying";P.dead=!!s.dead||lying;P.__dtype=s.deathType;P.__dinst=lying;const dd=s.deathDir||0;P.__hf={x:s.x-Math.sin(dd)*5,z:s.z-Math.cos(dd)*5};
 P.proneT=s.crawl?1:0;P.crouchT=s.crouch||s.static==="sit"?1:0;
 if(s.reload>=0){P.reloadDur=2.6;P.reloadT=Math.max(.001,(1-s.reload)*2.6)}else P.reloadT=0;
 // enemy throw: 0..1 with the grenade leaving at .55; the engine's throw: 0.6 s with the release 0.3 s in
 if(s.throwP>=0&&s.throwP<1){const e=s.throwP<.55?s.throwP*.3/.55:.3+(s.throwP-.55)*.3/.45;P.throwT=Math.max(0,.6-e)}else P.throwT=0;
 P.leanT=s.lean||0;P.sprinting=sp>5.6;return P}

// ---- __sqPaidOk
function __sqPaidOk(){let p=x.__sqPaid;return!!p&&p.key===__sqKey()}

// ---- __sqUse
function __sqUse(l,d2,cam){if(!cam||!__sqOK()||l.side==="enemy")return!1;l.__sqf=__SQ.F+1;l.__sqd=d2;return!0}
