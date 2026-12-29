// Ekran kartında doku pişirme: gölgelendirici → görüntü. Chrome'u başsız açar, sonucu dosyaya yazar.
// import { pisir, kapat } from './gl.mjs'; await pisir({ fs, w, h, cikti, q, uni, tekrar })
import { createRequire } from 'module'; import fs from 'fs';
const PW = process.env.PW || '/Users/op/.npm/_npx/9833c18b2d85bc59/node_modules/playwright-core';
const { chromium } = createRequire(import.meta.url)(PW);
let b, p;
export async function ac() {
  if (p) return p;
  b = await chromium.launch({ executablePath: '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome', args: ['--use-angle=metal', '--enable-gpu', '--ignore-gpu-blocklist'] });
  p = await b.newPage(); p.on('console', m => console.log('sayfa:', m.text())); await p.goto('about:blank');
  await p.evaluate(() => {
    window.pisir = async ({ fs, w, h, q, uni = {}, dokular = {}, karo = 256, tip = 'image/webp', ham }) => {
      const c = new OffscreenCanvas(w, h), g = c.getContext('webgl2', { preserveDrawingBuffer: true, antialias: false, premultipliedAlpha: false }); if (!g) throw 'webgl2 yok'; g.getExtension('EXT_color_buffer_float'); g.getExtension('OES_texture_float_linear');
      const S = (t, s) => { const x = g.createShader(t); g.shaderSource(x, s); g.compileShader(x); if (!g.getShaderParameter(x, g.COMPILE_STATUS)) throw g.getShaderInfoLog(x) + '\n'; return x; };
      const P = g.createProgram(); g.attachShader(P, S(g.VERTEX_SHADER, '#version 300 es\nin vec2 a;void main(){gl_Position=vec4(a,0,1);}'));
      g.attachShader(P, S(g.FRAGMENT_SHADER, '#version 300 es\nprecision highp float;precision highp int;uniform vec2 R;out vec4 o;\n' + fs)); g.linkProgram(P); if (!g.getProgramParameter(P, g.LINK_STATUS)) throw g.getProgramInfoLog(P); g.useProgram(P);
      g.bindBuffer(g.ARRAY_BUFFER, g.createBuffer()); g.bufferData(g.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), g.STATIC_DRAW); g.enableVertexAttribArray(0); g.bindAttribLocation(P, 0, 'a'); g.vertexAttribPointer(0, 2, g.FLOAT, false, 0, 0);
      g.uniform2f(g.getUniformLocation(P, 'R'), w, h);
      for (const [k, v] of Object.entries(uni)) { const l = g.getUniformLocation(P, k); Array.isArray(v) ? g['uniform' + v.length + 'fv'](l, v) : g.uniform1f(l, v); }
      let n = 0; for (const [k, d] of Object.entries(dokular)) { const t = g.createTexture(); g.activeTexture(g.TEXTURE0 + n); g.bindTexture(g.TEXTURE_2D, t); const im = await createImageBitmap(await (await fetch(d)).blob(), { colorSpaceConversion: 'none', premultiplyAlpha: 'none' }); g.texImage2D(g.TEXTURE_2D, 0, g.RGBA, g.RGBA, g.UNSIGNED_BYTE, im); g.generateMipmap(g.TEXTURE_2D); g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MIN_FILTER, g.LINEAR_MIPMAP_LINEAR); g.uniform1i(g.getUniformLocation(P, k), n++); }
      g.viewport(0, 0, w, h); g.enable(g.SCISSOR_TEST); const tek = new Uint8Array(4);
      for (let y = 0; y < h; y += karo) for (let x = 0; x < w; x += karo) { g.scissor(x, y, karo, karo); g.drawArrays(g.TRIANGLES, 0, 3); g.readPixels(x, y, 1, 1, g.RGBA, g.UNSIGNED_BYTE, tek); }
      const bl = await c.convertToBlob({ type: tip, quality: q ?? .9 }); const a = new Uint8Array(await bl.arrayBuffer()); let s = ''; for (let i = 0; i < a.length; i += 32768) s += String.fromCharCode(...a.subarray(i, i + 32768)); return btoa(s);
    };
  });
  return p;
}
export async function pisir({ cikti, ...a }) { if (cikti.endsWith('.png')) a.tip = 'image/png'; const pg = await ac(); const t = Date.now(); const s = await pg.evaluate(x => window.pisir(x), a); fs.writeFileSync(cikti, Buffer.from(s, 'base64')); console.log(cikti.split('/').pop(), a.w + 'x' + a.h, Math.round(fs.statSync(cikti).size / 1024) + ' KB', Date.now() - t + ' ms'); }
export async function kapat() { await b?.close(); }
