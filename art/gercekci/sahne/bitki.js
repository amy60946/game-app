// Palmiye, kumul otu, geniş yapraklı çalı: yaprakların hepsi gerçek ağ (saydam resim yok), kenarları bu yüzden keskin.
import * as T from 'three'; import { U, G_ORTAK, rast, kar, ss, fbm, yukseklik, kiyi } from './ortak.js';
const V3 = T.Vector3;
class Ag { constructor() { this.p = []; this.n = []; this.u = []; this.c = []; this.s = []; this.i = []; }
  k(p, n, u, v, c, s) { this.p.push(p.x, p.y, p.z); this.n.push(n.x, n.y, n.z); this.u.push(u, v); this.c.push(c[0], c[1], c[2]); this.s.push(s); return this.p.length / 3 - 1; }
  geo() { const g = new T.BufferGeometry(), a = (k, d, n) => g.setAttribute(k, new T.Float32BufferAttribute(d, n)); a('position', this.p, 3); a('normal', this.n, 3); a('uv', this.u, 2); a('color', this.c, 3); a('sal', this.s, 1); g.setIndex(this.i); return g; } }
// yaprak malzemesi: arkadan gelen güneş yaprağın içinden süzülür, rüzgârda sallanır
export function yaprakMal(d, { gecir = .9, puruz = .42, ruzgar = 1, cift = true } = {}) {
  const m = new T.MeshStandardMaterial({ vertexColors: true, roughness: puruz, side: cift ? T.DoubleSide : T.FrontSide });
  m.onBeforeCompile = s => { Object.assign(s.uniforms, U, { yt: { value: d.yaprak } });
    s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nattribute float sal;varying vec3 wP;varying vec2 yU;uniform float zaman;').replace('#include <begin_vertex>', `#include <begin_vertex>
  yU=uv;{vec4 w0=vec4(position,1.);
  #ifdef USE_INSTANCING
  w0=instanceMatrix*w0;
  #endif
  w0=modelMatrix*w0;float a=sal*${ruzgar.toFixed(2)};float g=.6+.4*sin(zaman*.37+w0.x*.05);vec3 k=vec3(sin(zaman*1.15+w0.x*.22+w0.z*.17)*.6+sin(zaman*2.9+w0.x*.9+w0.y*.7)*.18,sin(zaman*1.7+w0.z*.33+w0.x*.21)*.32+sin(zaman*4.3+w0.x*1.7+w0.z*1.3)*.07,cos(zaman*1.05+w0.x*.13+w0.z*.27)*.42)*a*g;
  transformed+=k;}`).replace('#include <project_vertex>', `#include <project_vertex>
  {vec4 w=vec4(transformed,1.);
  #ifdef USE_INSTANCING
  w=instanceMatrix*w;
  #endif
  wP=(modelMatrix*w).xyz;}`);
    s.fragmentShader = s.fragmentShader.replace('#include <common>', `#include <common>\nvarying vec3 wP;varying vec2 yU;uniform sampler2D yt;${G_ORTAK}`).replace('#include <color_fragment>', `#include <color_fragment>
  vec3 yy=texture2D(yt,yU*vec2(1.,2.3)).rgb;diffuseColor.rgb*=(.72+.56*yy.r)*mix(vec3(1.06,.97,.80),vec3(.93,1.03,1.05),yy.g);float gc=.75+.5*yy.b;`)
      .replace('#include <opaque_fragment>', `
  {vec3 L=normalize((viewMatrix*vec4(gun,0.)).xyz);vec3 nn=normalize(vNormal);float arka=max(-dot(nn,L)*(gl_FrontFacing?1.:-1.),0.);float bak=pow(max(dot(normalize(vViewPosition),-L),0.),3.);
  float gl=1.;
  #if defined(USE_SHADOWMAP) && NUM_DIR_LIGHT_SHADOWS>0
  gl=getShadow(directionalShadowMap[0],directionalLightShadows[0].shadowMapSize,directionalLightShadows[0].shadowIntensity,directionalLightShadows[0].shadowBias,directionalLightShadows[0].shadowRadius,vDirectionalShadowCoord[0]);
  #endif
  vec3 ge=diffuseColor.rgb*vec3(1.25,1.35,.45);outgoingLight+=ge*gunRenk*(arka*.42+bak*.30)*gc*${gecir.toFixed(2)}*mix(.22,1.,gl)*.55;}
#include <opaque_fragment>`).replace('#include <fog_fragment>', 'gl_FragColor=vec4(pus(gl_FragColor.rgb,wP),vViewPosition.z);'); };
  return m;
}
// ince uzun yaprakçık: katlı (V) şerit
function serit(a, o, yon, asagi, boy, en, seg, c, c2, sal0, sal1, kivir = .35) {
  const t = yon.clone().normalize(), yan = new V3().crossVectors(t, asagi).normalize(), n = new V3().crossVectors(yan, t).normalize(); let on = null, p = o.clone(), y = t.clone();
  for (let i = 0; i <= seg; i++) { const f = i / seg, w = en * (i === seg ? .06 : Math.sin(Math.min(1, f * 2.4 + .28) * 1.5708) * (1 - Math.pow(f, 2.6))); const cc = [kar(c[0], c2[0], f * f), kar(c[1], c2[1], f * f), kar(c[2], c2[2], f * f)], s = kar(sal0, sal1, f);
    const nn = new V3().crossVectors(yan, y).normalize(); const L = a.k(p.clone().addScaledVector(yan, -w), nn.clone().addScaledVector(yan, -.45).normalize(), 0, f, cc, s), R = a.k(p.clone().addScaledVector(yan, w), nn.clone().addScaledVector(yan, .45).normalize(), 1, f, cc, s);
    if (on) a.i.push(on[0], on[1], L, L, on[1], R); on = [L, R]; p = p.clone().addScaledVector(y, boy / seg); y.addScaledVector(asagi, kivir / seg).normalize(); }
}
function dal(a, r, taban, yon, boy, kuru, ayr, kaba) {                 // palmiye dalı: kavisli sap + iki yanda yaprakçık
  const y = yon.clone().normalize(), as = new V3(0, -1, 0), n = 20; const P = [taban.clone()], D = [y.clone()]; const eg = (kuru ? 2.6 : 1.55) * kar(.85, 1.2, r()); for (let i = 0; i < n; i++) { const f = i / n; y.addScaledVector(as, eg / n * (.35 + 1.4 * f)).normalize(); P.push(P[i].clone().addScaledVector(y, boy / n)); D.push(y.clone()); }
  const k0 = kuru ? [.21, .12, .055] : [.26, .30, .085]; let on = null;                              // sap
  for (let i = 0; i <= n; i += 2) { const w = .038 * (1 - i / n * .86) * (i === 0 ? 1.7 : 1), yan = new V3().crossVectors(D[i], new V3(0, 1, 0)).normalize(), u = new V3().crossVectors(yan, D[i]), s = Math.pow(i / n, 1.6) * .35, h = [0, 1, 2].map(j => { const q = j * 2.094 + .5, v = yan.clone().multiplyScalar(Math.cos(q)).addScaledVector(u, Math.sin(q)); return a.k(P[i].clone().addScaledVector(v, w), v, j / 3, i / n, k0, s); }); if (on) for (let j = 0; j < 3; j++) { const b = (j + 1) % 3; a.i.push(on[j], h[j], on[b], on[b], h[j], h[b]); } on = h; }
  const m = ayr; for (let i = 0; i < m; i++) { const f = .13 + .87 * (i + .5) / m, q = f * n, j = Math.min(n - 1, Math.floor(q)), o = P[j].clone().lerp(P[j + 1], q - j), dy = D[j]; const yan = new V3().crossVectors(dy, new V3(0, 1, 0)).normalize(), ust = new V3().crossVectors(yan, dy).normalize(); const L = boy * .27 * Math.pow(Math.sin(Math.min(1, f * 1.15 + .13) * 2.55), .7) * kar(.88, 1.1, r()) + .05;
    for (const s of [-1, 1]) { if (r() < (kuru ? .22 : .035)) continue; const b = yan.clone().multiplyScalar(s).addScaledVector(dy, kar(.45, 1.5, f)).addScaledVector(ust, kar(.38, .10, f) * (kuru ? -1 : 1) + (r() - .5) * .22); const t = r(); const c = kuru ? [kar(.24, .36, t), kar(.14, .21, t), kar(.06, .09, t)] : [kar(.070, .155, t), kar(.150, .235, t), kar(.022, .040, t)], c2 = kuru ? c : t > .82 ? [.42, .33, .10] : [c[0] * 1.5, c[1] * 1.22, c[2]]; const s0 = Math.pow(f, 1.6) * .35; serit(a, o, b, as, L, (kaba ? .085 : .021) * kar(.85, 1.15, r()), kaba ? 1 : 3, c, c2, s0, s0 + .10, kuru ? 1.5 : .62 + r() * .4); } }
}
export function palmiye(tohum, { boy = 7.5, egik = 2.4, yonA = 0, dal: nd = 22, ayr = 46, kuru = 4, kaba = false } = {}) {
  const r = rast(tohum), g = new Ag(), y = new Ag(), N = kaba ? 12 : 34, M = kaba ? 6 : 14; let on = null; const tepe = new V3(); let ty = new V3(0, 1, 0), onc = null;
  for (let i = 0; i <= N; i++) { const f = i / N, e = egik * (1 - Math.pow(1 - f, 1.7)) * .9 + Math.sin(f * 3.1) * .22, p = new V3(Math.cos(yonA) * e, f * boy - .35, Math.sin(yonA) * e); if (onc) ty = p.clone().sub(onc).normalize(); onc = p.clone(); const R = kar(.155, .098, Math.pow(f, .7)) + .16 * Math.exp(-f * 15) + (f > .955 ? .035 : 0), h = [];
    const yx = new V3(1, 0, 0).addScaledVector(ty, -ty.x).normalize(), yz = new V3().crossVectors(yx, ty); for (let j = 0; j <= M; j++) { const q = j / M * 6.28318, v = yx.clone().multiplyScalar(Math.cos(q)).addScaledVector(yz, Math.sin(q)), k = R * (1 + .05 * Math.sin(q * 3 + f * 9)); h.push(g.k(p.clone().addScaledVector(v, k), v, j / M, f * boy / 1.2, [1, 1, 1], 0)); } if (on) for (let j = 0; j < M; j++) g.i.push(on[j], h[j], on[j + 1], on[j + 1], h[j], h[j + 1]); on = h; if (i === N) tepe.copy(p); }
  for (let i = 0; i < nd; i++) { const f = i / nd, q = i * 2.39996 + r() * .3, yk = kar(1.45, -.12, Math.pow(f, .85)); dal(y, r, tepe.clone().add(new V3(Math.cos(q) * .07, .02 + (1 - f) * .12, Math.sin(q) * .07)), new V3(Math.cos(q), yk, Math.sin(q)), boy * .42 * kar(.82, 1.08, r()) * kar(.8, 1, Math.min(1, f * 2.5)) + .6, false, ayr, kaba); }
  for (let i = 0; i < kuru; i++) { const q = r() * 6.283; dal(y, r, tepe.clone().add(new V3(Math.cos(q) * .10, -.10, Math.sin(q) * .10)), new V3(Math.cos(q), -.35, Math.sin(q)), boy * .30, true, Math.round(ayr * .6), kaba); }
  const c = []; for (let i = 0; i < 7; i++) { const q = i * .95 + r() * .4; c.push(tepe.clone().add(new V3(Math.cos(q) * .20, -.17 - r() * .16, Math.sin(q) * .20))); }
  return { govde: g.geo(), yaprak: y.geo(), ceviz: c, tepe };
}
export function otObegi(tohum, n = 16, boy = .55) { const r = rast(tohum), a = new Ag(); for (let i = 0; i < n; i++) { const q = r() * 6.283, d = r() * .10, e = .18 + r() * .75, t = r(), c = [kar(.13, .28, t), kar(.17, .27, t), kar(.045, .085, t)]; serit(a, new V3(Math.cos(q) * d, -.03, Math.sin(q) * d), new V3(Math.cos(q + r() - .5) * e, 1, Math.sin(q + r() - .5) * e), new V3(0, -1, 0), boy * kar(.55, 1.15, r()), .0062, 4, c, [c[0] * 1.7, c[1] * 1.35, c[2] * 1.4], 0, .11, .95); } return a.geo(); }
export function cali(tohum, n = 210, R = 1) {                    // geniş yuvarlak yapraklı kıyı çalısı
  const r = rast(tohum), a = new Ag(); for (let i = 0; i < n; i++) { const q = r() * 6.283, f = Math.acos(1 - r() * .98), k = R * kar(.62, 1.02, Math.sqrt(r())) * (1 + .22 * Math.sin(q * 3 + tohum)), n0 = new V3(Math.sin(f) * Math.cos(q), Math.cos(f) * .82, Math.sin(f) * Math.sin(q)), o = n0.clone().multiplyScalar(k); const yon = n0.clone().add(new V3(r() - .5, r() * .5 - .1, r() - .5).multiplyScalar(1.5)).normalize(), nr = n0.clone().add(new V3(0, .8, 0)).add(new V3(r() - .5, 0, r() - .5)).normalize(), yan = new V3().crossVectors(yon, nr).normalize(), b = R * kar(.19, .34, r()), t = r(), ic = ss(.55, 1., k / R), c = [kar(.045, .125, t) * kar(.55, 1, ic), kar(.105, .205, t) * kar(.55, 1, ic), kar(.022, .038, t)], c2 = t > .93 ? [.36, .16, .05] : c; const p = [[0, 0], [.42, .28], [.50, .62], [.26, .93], [0, 1.02]]; const id = [];
    for (const [w, l] of p) { const m = o.clone().addScaledVector(yon, l * b).addScaledVector(nr, -l * l * b * .18); if (w === 0) id.push([a.k(m, nr, .5, l, c2, .05)]); else id.push([a.k(m.clone().addScaledVector(yan, -w * b).addScaledVector(nr, w * b * .22), nr.clone().addScaledVector(yan, .35).normalize(), 0, l, c, .05), a.k(m.clone().addScaledVector(yan, w * b).addScaledVector(nr, w * b * .22), nr.clone().addScaledVector(yan, -.35).normalize(), 1, l, c, .05)]); }
    a.i.push(id[0][0], id[1][0], id[1][1]); for (let j = 1; j < 3; j++) a.i.push(id[j][0], id[j + 1][0], id[j][1], id[j][1], id[j + 1][0], id[j + 1][1]); a.i.push(id[3][0], id[4][0], id[3][1]); }
  return a.geo();
}
export function govdeMal(d) { const m = new T.MeshStandardMaterial({ map: d.kabuk_c, normalMap: d.kabuk_n, roughness: .92 }); m.normalScale.set(1.1, 1.1); return pusla(m); }
// hazır malzemeye uzak hava ve derinlik yazımı ekler
export function pusla(m, on) { const e = m.onBeforeCompile; m.onBeforeCompile = (s, r) => { e?.call(m, s, r); Object.assign(s.uniforms, U); s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 wP;').replace('#include <project_vertex>', `#include <project_vertex>
  {vec4 w=vec4(transformed,1.);
  #ifdef USE_INSTANCING
  w=instanceMatrix*w;
  #endif
  wP=(modelMatrix*w).xyz;}`); s.fragmentShader = s.fragmentShader.replace('#include <common>', `#include <common>\nvarying vec3 wP;${G_ORTAK}`).replace('#include <fog_fragment>', 'gl_FragColor=vec4(pus(gl_FragColor.rgb,wP),vViewPosition.z);'); on?.(s); }; const an = (e?.toString() ?? '') + (on?.toString() ?? '') + (m.userData.anahtar ?? ''); m.customProgramCacheKey = () => an; return m; }
export function bitkiler(d) {
  const G = new T.Group(), ym = yaprakMal(d), gm = govdeMal(d), cm = pusla(new T.MeshStandardMaterial({ color: 0x5d4a22, roughness: .55 })), cg = new T.SphereGeometry(.105, 14, 10); cg.scale(1, 1.18, 1);
  const golge = (o, a = true) => { o.castShadow = a; o.receiveShadow = true; G.add(o); return o; };
  const P = [palmiye(3, { boy: 7.2, egik: 3.4, yonA: 0 }), palmiye(9, { boy: 8.6, egik: 1.7, yonA: 0 }), palmiye(21, { boy: 6.0, egik: 2.6, yonA: 0, nd: 18 })];
  const uz = [palmiye(5, { boy: 8, egik: 2.2, dal: 19, ayr: 16, kuru: 2, kaba: true }), palmiye(14, { boy: 6.8, egik: 1.2, dal: 18, ayr: 16, kuru: 2, kaba: true })];
  const koy = (p, x, z, a, s = 1) => { const y = yukseklik(x, z), o = new T.Group(); o.position.set(x, y, z); o.rotation.y = a; o.scale.setScalar(s); const g = new T.Mesh(p.govde, gm), l = new T.Mesh(p.yaprak, ym); for (const q of [g, l]) { q.castShadow = q.receiveShadow = true; o.add(q); } for (const c of p.ceviz) { const q = new T.Mesh(cg, cm); q.position.copy(c); q.rotation.set(c.x * 9, c.z * 7, 1); q.castShadow = true; o.add(q); } G.add(o); };
  koy(P[0], -6.6, 9.6, .55); koy(P[1], -9.4, 11.6, 1.3); koy(P[2], 8.6, 5.2, 2.75, 1.05); koy(P[1], 11.5, 9.5, 2.2, .9);
  const r = rast(77), dd = [], mt = new T.Matrix4(), qt = new T.Quaternion(), e = new T.Euler();
  const cok = (geo, mal, L, golgeli) => { const o = new T.InstancedMesh(geo, mal, L.length); L.forEach(([x, y, z, a, s, sy], i) => { e.set(0, a, 0); mt.compose(new V3(x, y, z), qt.setFromEuler(e), new V3(s, sy ?? s, s)); o.setMatrixAt(i, mt); }); o.computeBoundingSphere(); return golge(o, golgeli); };
  const uP = [[], []]; for (let i = 0; i < 74; i++) { const x = (r() < .62 ? -1 : 1) * kar(17, 95, Math.pow(r(), .8)), z = kiyi(x) + kar(11, i < 34 ? 30 : 52, r()); uP[i % 2].push([x, yukseklik(x, z), z, r() * 6.283, kar(.8, 1.25, r())]); }
  G.userData.uzak = uz.flatMap((p, i) => [cok(p.govde, gm, uP[i], false), cok(p.yaprak, ym, uP[i], false)]);
  const O = [[], []]; for (let i = 0; i < 5200 && O[0].length + O[1].length < 900; i++) { const x = kar(-34, 30, r()), z = kiyi(x) + kar(7.5, 24, r()), k = fbm(x * .16 + 3, z * .16, 3) + ss(9, 17, z - kiyi(x)) * .55; if (k < .22 + r() * .25) continue; O[i % 2].push([x, yukseklik(x, z), z, r() * 6.283, kar(.7, 1.5, r())]); }
  cok(otObegi(1), ym, O[0], false); cok(otObegi(2, 13, .7), ym, O[1], false);
  const C = [[], []]; for (let i = 0; i < 120; i++) { const x = kar(-70, 60, r()), z = kiyi(x) + kar(15, 30, r()), s = kar(.7, 1.9, r()); C[i % 2].push([x, yukseklik(x, z) + s * .12, z, r() * 6.283, s]); } for (const [x, z, s] of [[-10.5, 9.6, 1.1], [-12.4, 8.2, .8], [10.4, 7.4, .9], [13, 8.4, 1.3], [-7.6, 10.4, .7]]) C[0].push([x, yukseklik(x, z) + s * .1, z, x, s]);
  cok(cali(1, 130), ym, C[0], true); cok(cali(2, 110), ym, C[1], true); return G;
}
