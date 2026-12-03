// ads: source of the old game's functions (2.9.16), read from the running page. Reference for the C# port.

// ---- M3
function M3(n){return!tx()||sS(n)<=0?Promise.resolve(!1):new Promise(t=>{let e=setTimeout(()=>{Ba.pending&&Ba.pending.kind===n&&(Ba.pending=null,t(!1))},12e4);Ba.pending={kind:n,resolve:t,timer:e};try{__ev("bq_ad_press",{kind:n,ready:Ba.ready?1:0}),window.ReactNativeWebView.postMessage("ad:"+n)}catch{clearTimeout(e),Ba.pending=null,t(!1);return}Ba.shown++}).then(t=>(t&&(x.adUses=x.adUses||{},x.adUses[n]=(x.adUses[n]||0)+1),t))}

// ---- __adShow
function __adShow(id,k){let b=mt(id);if(!b)return;delete b.dataset.done,b.hidden=!J2(k),b.hidden||(__adBtn(id),__ev("bq_ad_offer",{kind:k,map:x.map&&x.map.id,ready:Ba.ready?1:0}))}

// ---- __adBtn
function __adBtn(id){let b=mt(id);if(!b||b.hidden||b.dataset.done)return;let r=tx();b.disabled=!r,b.textContent=r?__AD_LBL[id]:(window.__bqAdErr?"Reklam yüklənir"+" ("+window.__bqAdErr+")":"Reklam yüklənir…")}

// ---- __adTexts
function __adTexts(k){let a=__AD_TX[k];if(!a)return;mt("ad-eb").textContent=a[0],mt("ad-h").textContent=a[1],mt("ad-p").innerHTML=a[2]}
