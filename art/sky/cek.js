const pw=require(process.env.PW || 'playwright-core');const fs=require('fs');
(async()=>{const w=process.argv[2]||'1024',out=process.argv[3];
const b=await pw.chromium.launch({executablePath:'/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',args:['--use-angle=metal','--enable-gpu','--ignore-gpu-blocklist']});
const p=await b.newPage();p.on('console',m=>console.log('C',m.text().slice(0,400)));p.on('pageerror',e=>console.log('E',String(e).slice(0,400)));
await p.goto('file://'+__dirname+'/pano.html?w='+w);
const t=Date.now();while(!(await p.evaluate(()=>window.PANO_DONE===true))){await new Promise(r=>setTimeout(r,500));if(Date.now()-t>540000){console.log('sure');break}}
let d=await p.evaluate(()=>{const r=window.panoPNG();return r instanceof Promise?r:r});
fs.writeFileSync(out,Buffer.from(d.split(',')[1],'base64'));console.log('ok',(Date.now()-t)/1000);await b.close()})();
