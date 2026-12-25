import * as T from 'three';
import { U, GUN, doku, yukResmi, yukseklik } from './ortak.js'; import { zemin } from './zemin.js'; import { deniz } from './deniz.js'; import { gok, ortam } from './gok.js'; import { son } from './son.js'; import { bitkiler } from './bitki.js'; import { kayalar } from './kayalar.js';
const q = new URLSearchParams(location.search), tuval = document.getElementById('c');
const r = new T.WebGLRenderer({ canvas: tuval, antialias: false, powerPreference: 'high-performance', stencil: false, depth: false }); r.shadowMap.enabled = true; r.shadowMap.type = T.PCFShadowMap; r.toneMapping = T.NoToneMapping; r.info.autoReset = false;
const sahne = new T.Scene(), kam = new T.PerspectiveCamera(40, 1, .08, 6000);
const alt = new T.WebGLRenderTarget(4, 4, { type: T.HalfFloatType, samples: 0 }), ust = new T.WebGLRenderTarget(4, 4, { type: T.HalfFloatType, samples: 4 }), bitis = son();
let W = 0, H = 0, olcek = +(q.get('olcek') || 0);
function boy() { const w = innerWidth, h = innerHeight, d = olcek || Math.min(devicePixelRatio, 2.25); r.setPixelRatio(1); W = Math.round(w * d); H = Math.round(h * d); r.setSize(W, H, false); ust.setSize(W, H); alt.setSize(Math.round(W * .6), Math.round(H * .6)); kam.aspect = w / h; }
export const DURAK = { kumsal: { p: [3.4, 1.15, 7.2], h: [-1.2, .95, -4], f: 38 }, kiyi: { p: [-2.5, .8, 3.2], h: [-9, -.1, -4.5], f: 42 }, ucus: { p: [18, 21, 22], h: [-6, 0, -26], f: 46 }, kaya: { p: [-6.2, 1.35, 3.6], h: [-13, .9, -3], f: 42 }, palmiye: { p: [1.5, 1.7, -1.5], h: [-6.5, 3.4, 8], f: 50 }, genel: { p: [7, 3.2, 13], h: [-4, 1.2, -4], f: 48 }, ufuk: { p: [0, 2.2, 6], h: [4, 3.2, -30], f: 46 } };
let durak = q.get('durak') || 'kumsal';
function kamera() { const d = DURAK[durak], dik = Math.max(1, 1.35 / kam.aspect); kam.fov = Math.min(74, 2 * Math.atan(Math.tan(d.f * Math.PI / 360) * Math.min(dik, 1.6)) * 180 / Math.PI); kam.position.fromArray(d.p); kam.lookAt(...d.h); kam.updateProjectionMatrix(); }
const V = 'v/';
(async () => {
  const d = {}; await Promise.all(Object.entries({ kum_n: 0, kum_c: 1, su: 0, kopuk: 0, isik: 0, gok: 1, kaya_n: 0, kabuk_n: 0, kabuk_c: 1, yaprak: 0 }).map(async ([k, s]) => { d[k] = await doku(V + k + '.webp', s, true); }));
  d.gok.wrapT = T.ClampToEdgeWrapping; U.tSu.value = d.su; U.tKopuk.value = d.kopuk; U.tIsik.value = d.isik; U.tGok.value = d.gok; U.yuk.value = yukResmi(1024);
  const g = new T.DirectionalLight(0xffffff, 1); g.color.copy(U.gunRenk.value); g.position.copy(GUN).multiplyScalar(60); g.castShadow = true; g.shadow.mapSize.set(2048, 2048); Object.assign(g.shadow.camera, { left: -22, right: 22, top: 22, bottom: -22, near: 1, far: 140 }); g.shadow.bias = -.0004; g.shadow.normalBias = .03; sahne.add(g, g.target);
  sahne.environment = ortam(r); sahne.environmentIntensity = 1;
  const D = {}; sahne.add(gok()); sahne.add(D.zemin = zemin(d)); const su = deniz(d, alt); sahne.add(su); D.su = su;
  sahne.add(D.bitki = bitkiler(d)); sahne.add(D.kaya = await kayalar(V, d));
  // yukarıdan bakış: taş ve gövdelerin kuma değdiği yer yumuşakça koyulaşır
  { const k = U.temasK.value, b = 1 / k.z, oc = new T.OrthographicCamera(-b / 2, b / 2, b / 2, -b / 2, .1, 60); oc.position.set(k.x + b / 2, 30, k.y + b / 2); oc.up.set(0, 0, -1); oc.lookAt(k.x + b / 2, 0, k.y + b / 2); oc.updateMatrixWorld(); const rt = new T.WebGLRenderTarget(512, 512, { generateMipmaps: true, minFilter: T.LinearMipmapLinearFilter }); const ts = new T.Scene(); ts.overrideMaterial = new T.MeshBasicMaterial({ color: 0xffffff }); const eb = D.kaya.parent; ts.add(D.kaya); r.setRenderTarget(rt); r.setClearColor(0, 1); r.clear(); r.render(ts, oc); r.setRenderTarget(null); eb.add(D.kaya); U.tTemas.value = rt.texture; }
  const top = new T.Mesh(new T.SphereGeometry(.45, 48, 32), new T.MeshStandardMaterial({ color: 0xd8d8d8, roughness: .35 })); top.position.set(-1.2, .55 + yukseklik(-1.2, .6), .6); top.castShadow = top.receiveShadow = true; if (q.get('top')) sahne.add(top);
  const t0 = performance.now(); let sabit = q.get('t'); boy(); addEventListener('resize', boy);
  function kare() {
    U.zaman.value = sabit !== null ? +sabit : (performance.now() - t0) / 1000 + 20; kamera(); su.material.uniforms.orta.value.set(Math.round(kam.position.x), Math.round(Math.min(kam.position.z, 6))); r.info.reset();
    su.visible = false; D.bitki.visible = false; r.shadowMap.autoUpdate = false; r.setRenderTarget(alt); r.clear(); r.render(sahne, kam); r.shadowMap.autoUpdate = true; D.bitki.visible = su.visible = true; su.material.uniforms.ekran.value.set(W, H); r.setRenderTarget(ust); r.clear(); r.render(sahne, kam); r.setRenderTarget(null); bitis.ciz(r, ust.texture, W, H);
  }
  window.__g = { r, sahne, kam, U, DURAK, D, git: k => { durak = k; }, zaman: t => { sabit = t; }, kare, bilgi: () => ({ ucgen: r.info.render.triangles, cagri: r.info.render.calls, doku: r.info.memory.textures }) };
  kare(); document.body.classList.add('hazir'); r.setAnimationLoop(kare);
})().catch(e => { console.error(e); document.body.dataset.hata = e.message; });
