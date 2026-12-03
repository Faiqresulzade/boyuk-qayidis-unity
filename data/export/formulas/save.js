// save: source of the old game's functions (2.9.16), read from the running page. Reference for the C# port.

// ---- S0
function S0(){let n=rw();return Object.fromEntries(ts.map((t,e)=>[t.id,n[t.id]?"done":__blk(e,n)?"locked":"open"]))}

// ---- Px
function Px(n,t){let e=n.special?rw()[n.id]?"done":"open":S0()[n.id];return!t||t==="main"?e:t==="endless"?e==="done"?"open":"locked":rw()[Ex(n,t)]?"done":e==="done"||n.xt||n.zr||n.jet||n.br?"open":"locked"}

// ---- rw
function rw(){let n=Oo.get("done",null)||{};return Oo.get("shusha",!1)&&(n.shusha=!0),n}

// ---- aw
function aw(){let n=S0(),t=ts.find(e=>n[e.id]==="open");return t?t.id:null}

// ---- V6
function V6(n){if(S0()[n.id]!=="done")return"main";let t=Q3(n).find(e=>!e.main&&!e.endless&&Px(n,e.id)==="open");return t?t.id:"main"}

// ---- Q3
n=>[{id:"main",title:n.opTitle||"Azadl\u0131q \u0259m\u0259liyyat\u0131",main:!0},...n.missions||[],...n.heli||n.tank||n.uav||n.xt||n.id==="br"?[]:[B6]]
