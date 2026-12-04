// Runs the old game's endless-region name block (lines up to __iDistrict of the inf code, cut from the page by
// inf_data.py into /root/bq/inf/head.js) in node and writes its tables + derived lists to /root/bq/inf/data.json.
const fs=require('fs');global.__LANG='az';
eval(fs.readFileSync('/root/bq/inf/head.js','utf8')+';global.D={IDS:__IDS,IGF:__IGF,IPRE:__IPRE,INOUN:__INOUN,ILI:__ILI,IOPS:__IOPS,IVL:__IVL,IOPO:__IOPO,dist:Array.from({length:60},(_,i)=>__iDistrict(i+1).id)}');
fs.writeFileSync('/root/bq/inf/data.json',JSON.stringify(D));console.log(D.IVL.length,D.IOPO.length,D.dist.slice(0,12).join(','));
