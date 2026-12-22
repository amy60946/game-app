// Çizim yükü ölçümü (22 Aralık 2026): paketlenmiş önizlemede kare başına çizim çağrısı, üçgen ve kare süresi. WebGL çağrıları sayılarak ölçülür.
// Kullanım: PW=… CHROME=… URL=… node tools/preview/perf.js "dbg login B2B2B2;wait 9000;measure ada;shot ada;dbg tp 0 -20 0;wait 2500;measure ev"
const { chromium } = require(process.env.PW || 'playwright');
(async () => {
  const b = await chromium.launch({ executablePath: process.env.CHROME || undefined, args: ['--use-angle=' + (process.env.ANGLE || 'metal'), '--enable-gpu', '--ignore-gpu-blocklist', '--mute-audio', '--autoplay-policy=no-user-gesture-required', '--disable-frame-rate-limit', '--disable-gpu-vsync'] });
  const p = await b.newPage({ viewport: { width: +(process.env.W || 1000), height: +(process.env.H || 462) }, deviceScaleFactor: +(process.env.DPR || 1) });
  await p.addInitScript(() => {
    const c = window.__c = { draws: 0, tris: 0, frames: 0, t: [] };
    const P = WebGL2RenderingContext.prototype;
    const n = (m, k) => (m === 4 ? k / 3 : m === 5 ? k - 2 : 0);
    const w = (name, f) => { const o = P[name]; P[name] = function (...a) { c.draws++; c.tris += f(a); return o.apply(this, a); }; };
    w('drawElements', a => n(a[0], a[1])); w('drawArrays', a => n(a[0], a[2])); w('drawRangeElements', a => n(a[0], a[3]));
    w('drawElementsInstanced', a => n(a[0], a[1]) * a[4]); w('drawArraysInstanced', a => n(a[0], a[2]) * a[3]);
    const raf = window.requestAnimationFrame.bind(window);
    window.requestAnimationFrame = cb => raf(ts => { const s = performance.now(); cb(ts); c.frames++; c.t.push(performance.now() - s); });
  });
  p.on('console', m => { const t = m.text(); if (t.includes('PofiDebug') || process.env.LOG) console.log('C:', t.slice(0, 300)); });
  p.on('pageerror', e => console.log('HATA:', String(e).slice(0, 400)));
  await p.goto(process.env.URL || 'http://localhost:8765/index.html');
  await p.waitForFunction(() => window.unityInstance, null, { timeout: 180000 });
  await p.waitForTimeout(2500);
  for (const raw of process.argv[2].split(';')) {
    const s = raw.trim(); if (!s) continue; const [cmd, ...a] = s.split(/\s+/);
    if (cmd === 'dbg') await p.evaluate(x => window.unityInstance.SendMessage('Bootstrap', 'PofiDebug', x), a.join(' '));
    else if (cmd === 'wait') await p.waitForTimeout(+a[0]);
    else if (cmd === 'click') { await p.mouse.click(+a[0], +a[1], { delay: 90 }); await p.waitForTimeout(350); }
    else if (cmd === 'down') { await p.mouse.move(+a[0], +a[1]); await p.mouse.down(); }
    else if (cmd === 'move') await p.mouse.move(+a[0], +a[1], { steps: 12 });
    else if (cmd === 'up') await p.mouse.up();
    else if (cmd === 'shot') await p.screenshot({ path: a[0] + '.png', timeout: 120000 });
    else if (cmd === 'measure') {
      const r = await p.evaluate(async () => { const c = window.__c; c.draws = c.tris = c.frames = 0; c.t = []; const s = performance.now(); await new Promise(r => setTimeout(r, 3000));
        const t = c.t.slice().sort((x, y) => x - y); return { cizim: Math.round(c.draws / c.frames), ucgenBin: Math.round(c.tris / c.frames / 1000), fps: Math.round(c.frames / (performance.now() - s) * 1000), cpuMs: +t[t.length >> 1].toFixed(1), p95: +t[Math.floor(t.length * 0.95)].toFixed(1), enUzun: +t[t.length - 1].toFixed(1), takilma: t.filter(v => v > 25).length, bellekMB: Math.round((performance.memory || {}).totalJSHeapSize / 1e6) }; });
      console.log('OLCUM', a[0], JSON.stringify(r));
    }
  }
  await b.close();
})();
