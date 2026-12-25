// Kayalık: pişmiş beş kaya, yakında tam ağ, uzakta sade ağ. Burun solda denize uzanır, sağ uzakta ormanlı yamaç.
import * as T from 'three'; import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js'; import { U, rast, kar, yukseklik, kiyi, doku } from './ortak.js'; import { pusla } from './bitki.js';
const AD = ['k0', 'k1', 'k2', 'k3', 'k4'];
export async function kayalar(V, d) {
  const G = new T.Group(), L = new GLTFLoader(); const K = await Promise.all(AD.map(async a => { const [g, c, n] = await Promise.all([L.loadAsync(V + a + '.glb'), doku(V + a + '_c.webp', 1, false), doku(V + a + '_n.webp', 0, false)]); c.flipY = n.flipY = true; const ag = []; g.scene.updateMatrixWorld(true); g.scene.traverse(o => { if (o.isMesh) { const q = o.geometry.clone(); q.applyMatrix4(o.matrixWorld); const u = q.attributes.uv; for (let i = 0; i < u.count; i++) u.setY(i, 1 - u.getY(i)); ag.push(q); } }); ag.sort((x, y) => y.index.count - x.index.count);
    const m = pusla(new T.MeshStandardMaterial({ map: c, normalMap: n, roughness: .88 }), s => { s.uniforms.kn2 = { value: d.kaya_n }; s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nuniform sampler2D kn2;uniform sampler2D tIsik;')
      // yakında iki ek ayrıntı ölçeği; su çizgisinde ıslaklık; su altında ışık ağı
      .replace('#include <normal_fragment_maps>', `#include <normal_fragment_maps>
  {vec3 wn=normalize((vec4(normal,0.)*viewMatrix).xyz);vec3 a=pow(abs(wn),vec3(4.));a/=a.x+a.y+a.z;vec3 q=wP*1.15;vec2 nx=texture2D(kn2,q.zy).xy*2.-1.,ny=texture2D(kn2,q.xz).xy*2.-1.,nz=texture2D(kn2,q.xy).xy*2.-1.;float yk=1.-smoothstep(5.,22.,length(cameraPosition-wP));wn=normalize(wn+(vec3(0.,nx.y,nx.x)*a.x+vec3(ny.x,0.,ny.y)*a.y+vec3(nz.xy,0.)*a.z)*.62*yk);normal=normalize((viewMatrix*vec4(wn,0.)).xyz);
   float isl=1.-smoothstep(.06,.50,wP.y+smoothstep(2.,3.,wP.z)*.6+(gz(wP.xz*2.3)-.5)*.30);roughnessFactor=mix(roughnessFactor,.24,isl);diffuseColor.rgb*=mix(1.,.50,isl);
   if(wP.y<.05){vec2 q2=wP.xz+gun.xz/gun.y*wP.y;float i1=texture2D(tIsik,q2*.19+zaman*vec2(.021,.013)).r,i2=texture2D(tIsik,q2*.23-zaman*vec2(.017,.024)+.4).g;diffuseColor.rgb*=1.+(min(i1,i2)*3.4-.2)*smoothstep(.05,-.2,wP.y)*max(wn.y,0.);}}`); });
    return { ag, m }; }));
  const cok = (k, i, L, golge) => { const o = new T.InstancedMesh(K[k].ag[Math.min(i, K[k].ag.length - 1)], K[k].m, L.length), mt = new T.Matrix4(), q = new T.Quaternion(), e = new T.Euler(); L.forEach(([x, y, z, a, s, ex = 0, ez = 0], j) => { mt.compose(new T.Vector3(x, y, z), q.setFromEuler(e.set(ex, a, ez)), new T.Vector3(s, s, s)); o.setMatrixAt(j, mt); }); o.computeBoundingSphere(); o.castShadow = golge; o.receiveShadow = true; G.add(o); };
  const Y = AD.map(() => [[], []]), koy = (k, x, z, a, s, dy = 0, uz = 0, ex = 0, ez = 0) => Y[k][uz].push([x, Math.max(yukseklik(x, z), -1.4) + (dy - [.34, .30, .34, .30, .30][k]) * s, z, a, s, ex, ez]);
  // yakın kayalık (solda, kıyıdan suya)
  koy(4, -13.2, -1.6, .4, 1.55, .35); koy(0, -10.9, -2.6, 2.1, 1.25, .30); koy(1, -15.6, .8, 1.2, 1.7, .25); koy(2, -9.4, -.4, .5, .85, .20); koy(0, -14.8, -5.2, 4.1, 1.7, .55); koy(3, -8.0, -2.9, 1.1, .75, .30); koy(2, -12.0, 2.9, 2.7, 1.15, .12); koy(4, -17.6, -5.8, 2.2, 2.1, .45); koy(3, -7.1, -.9, 3.3, .42, .22); koy(3, -10.0, 1.7, 5.1, .55, .15); koy(1, -18.6, -1.4, 3.6, 2.0, .3);
  koy(3, 6.6, -.7, .8, .55, .12); koy(2, 7.9, -1.8, 2.0, .62, .25); koy(3, 5.7, .5, 2.6, .26, .10); koy(0, 9.6, -3.2, 1.0, .80, .45);
  const r = rast(5); for (let i = 0; i < 46; i++) { const x = kar(-13, 9, r()), z = kiyi(x) + kar(-5.5, 1.4, Math.pow(r(), .7)); koy(3, x, z, r() * 6.283, kar(.05, .17, r() * r()), .22, 1); }
  for (let i = 0; i < 22; i++) { const x = kar(-34, -17, r()), z = kiyi(x) + kar(-9, 3, r()); koy([0, 1, 2, 4][i % 4], x, z, r() * 6.283, kar(1.1, 2.6, r()), .2, 1); }
  for (let i = 0; i < 20; i++) { const x = kar(24, 52, r()), z = kiyi(x) + kar(-6, 2, r()); koy([0, 2, 4, 1][i % 4], x, z, r() * 6.283, kar(.9, 2.2, r()), .2, 1); }
  Y.forEach((y, k) => y.forEach((l, i) => l.length && cok(k, i, l, i === 0)));
  // ateşin çevresine taş dizisi
  G.halka = (hedef, x, z, R, n) => { const o = new T.InstancedMesh(K[3].ag[1] ?? K[3].ag[0], K[3].m, n), mt = new T.Matrix4(), q = new T.Quaternion(), e = new T.Euler(); for (let i = 0; i < n; i++) { const a = i / n * 6.283 + r() * .12, s = kar(.10, .155, r()); mt.compose(new T.Vector3(Math.cos(a) * R, yukseklik(x + Math.cos(a) * R, z + Math.sin(a) * R) - yukseklik(x, z) - .02, Math.sin(a) * R), q.setFromEuler(e.set((r() - .5) * .5, r() * 6.283, (r() - .5) * .5)), new T.Vector3(s, s * kar(.9, 1.25, r()), s)); o.setMatrixAt(i, mt); } o.castShadow = o.receiveShadow = true; o.computeBoundingSphere(); hedef.add(o); }; return G;
}
