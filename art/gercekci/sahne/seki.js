// Seki: pişmiş pullu deri, içi derinlikli göz (kornea kırılması, yarık bebek, kapak), kodla nefes, bakış, kuyruk ve el sallama.
import * as T from 'three'; import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js'; import { U, G_ORTAK, doku, yukseklik } from './ortak.js'; import { pusla } from './bitki.js';
const V = T.Vector3, Q = T.Quaternion; const ss = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
export const G_GOLGE = `float gl=1.;
  #if defined(USE_SHADOWMAP) && NUM_DIR_LIGHT_SHADOWS>0
  gl=getShadow(directionalShadowMap[0],directionalLightShadows[0].shadowMapSize,directionalLightShadows[0].shadowIntensity,directionalLightShadows[0].shadowBias,directionalLightShadows[0].shadowRadius,vDirectionalShadowCoord[0]);
  #endif
`;
// deri altı ışık: gölge sınırında kızıl geçiş, ince yerde süzülen ışık
export function deri(m, guc = 1) { return pusla(m, s => { s.fragmentShader = s.fragmentShader.replace('#include <opaque_fragment>', `{${G_GOLGE}
  vec3 L=normalize((viewMatrix*vec4(gun,0.)).xyz);float nl=dot(normal,L),w=.42;float k=max((nl+w)/(1.+w),0.)-max(nl,0.);outgoingLight+=diffuseColor.rgb*gunRenk*k*vec3(.34,.105,.045)*${guc.toFixed(2)}*mix(.35,1.,gl);
  float ke=pow(1.-max(dot(normal,normalize(vViewPosition)),0.),3.);outgoingLight+=diffuseColor.rgb*gokRenk(vec3(0,1,0),6.)*ke*.35;}
#include <opaque_fragment>`); }); }
function gozMal(kap, bak) {
  const m = new T.MeshStandardMaterial({ roughness: .045, color: 0xffffff }); return pusla(m, s => { Object.assign(s.uniforms, { kap, bak });
    s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 yP;varying vec3 yV;').replace('#include <begin_vertex>', '#include <begin_vertex>\nyP=normalize(position);yV=(inverse(modelMatrix)*vec4(cameraPosition,1.)).xyz-position;');
    s.fragmentShader = s.fragmentShader.replace('void main() {', `varying vec3 yP;varying vec3 yV;uniform float kap;uniform vec2 bak;
float gz3(vec2 p){return gz(p)*.6+gz(p*2.3+5.)*.4;}
void main() {`).replace('#include <map_fragment>', `
  vec3 p=normalize(yP),v=normalize(yV);vec3 r=refract(-v,p,.75);float zi=.70;vec2 q=(p+r*((zi-p.z)/min(r.z,-.05))).xy-bak*.22;float R=length(q),an=atan(q.y,q.x);
  float lif=gz3(vec2(an*17.,R*5.))*.55+gz3(vec2(an*46.,R*9.+3.))*.45;float mer=gz3(q*9.+vec2(lif*.8))*.6+gz3(q*23.)*.4;
  vec3 ic=mix(vec3(.16,.66,.70),vec3(.030,.20,.52),smoothstep(.20,.66,R+(lif-.5)*.16));ic=mix(ic,vec3(.62,.72,.50),(1.-smoothstep(.0,.17,R-.26+(lif-.5)*.16))*.55);ic*=.42+1.05*lif*mix(.7,1.25,mer);ic=mix(ic,vec3(.010,.022,.075),smoothstep(.58,.80,R));
  float ki=.012*(gz(vec2(q.y*22.,2.))-.5);float bb=length(q/vec2(.335+ki,.53));float be=1.-smoothstep(.94,1.05,bb);ic=mix(ic*(1.-.55*(1.-smoothstep(1.,1.22,bb))),vec3(.0025,.003,.006),be);
  float az=p.y/max(p.z,.25);ic*=mix(1.,.30,smoothstep(.12,.62,az+.10*p.x*p.x))*mix(1.,.62,smoothstep(.55,.95,length(p.xy)));ic*=1.+.55*max(-dot(normalize(q+1e-4),vec2(-.6,.8)),0.)*(1.-be);      // ışığın karşı yanı içten aydınlanır
  float ust=mix(1.25,-.52,kap)-.16*p.x*p.x,alt=mix(-1.4,-.56,kap)+.14*p.x*p.x;float kp=max(smoothstep(ust-.02,ust+.012,p.y),smoothstep(alt+.02,alt-.012,p.y));vec3 kd=mix(vec3(.80,.47,.15),vec3(.90,.70,.42),gz3(p.xy*26.))*(.78+.3*gz(p.xy*74.));kd*=.55+.45*smoothstep(.0,.05,abs(p.y-ust));
  diffuseColor.rgb=mix(ic*1.35,kd,kp);`).replace('#include <roughnessmap_fragment>', 'float roughnessFactor=mix(roughness,.55,kp);')
      .replace('#include <opaque_fragment>', `outgoingLight*=mix(1.,.55,(1.-kp)*smoothstep(.30,.66,az));\n#include <opaque_fragment>`); });
}
let ortakDoku; export async function seki(yol) {
  ortakDoku ??= [doku(yol + 'seki_c.webp', 1, false, 8), doku(yol + 'seki_n.webp', 0, false, 8)];
  const [g, c, n, j] = await Promise.all([new GLTFLoader().loadAsync(yol + 'seki.glb'), ...ortakDoku, fetch(yol + 'seki_goz.json').then(r => r.json())]); c.flipY = n.flipY = false; c.needsUpdate = n.needsUpdate = true;
  const kok = g.scene, B = {}, R0 = {}; let ag; const mal = deri(new T.MeshStandardMaterial({ map: c, normalMap: n, roughness: .50 })); mal.normalScale.set(1, 1);
  { const e = mal.onBeforeCompile; mal.customProgramCacheKey = () => 'sekideri'; mal.onBeforeCompile = (s, r) => { e(s, r); s.fragmentShader = s.fragmentShader.replace('#include <roughnessmap_fragment>', 'float mav=smoothstep(.02,.12,diffuseColor.b-diffuseColor.r);float roughnessFactor=mix(mix(.42,.62,smoothstep(.1,.7,diffuseColor.g)),.16,mav);'); }; }
  kok.updateMatrixWorld(true); kok.traverse(o => { if (o.isBone) { B[o.name] = o; R0[o.name] = { q: o.quaternion.clone(), w: o.getWorldQuaternion(new Q()), p: o.position.clone() }; } if (o.isSkinnedMesh) { ag = o; o.material = mal; o.castShadow = o.receiveShadow = true; o.frustumCulled = false; } });
  const cev = a => new V(a[0], a[2], -a[1]), kap = [{ value: 0 }, { value: 0 }], bak = { value: new T.Vector2() }, gg = new T.SphereGeometry(j.r * .992, 56, 40), goz = [];
  for (const s of [1, -1]) { const e = cev([j.goz[0] * s, j.goz[1], j.goz[2]]), d = cev([j.d[0] * s, j.d[1], j.d[2]]).normalize(), u = new V(0, 1, 0), x = new V().crossVectors(u, d).normalize(); u.crossVectors(d, x); const o = new T.Mesh(gg, gozMal(kap[s > 0 ? 0 : 1], bak)); o.receiveShadow = true; o.quaternion.setFromRotationMatrix(new T.Matrix4().makeBasis(x, u, d)); o.position.copy(e); kok.add(o); o.updateMatrixWorld(true); B.kafa.attach(o); goz.push(o); }
  const q1 = new Q(), q2 = new Q(), e1 = new T.Euler(); const don = (k, x, y, z) => { const r = R0[k]; q1.setFromEuler(e1.set(x, y, z)); q2.copy(r.w).invert().multiply(q1).multiply(r.w); B[k].quaternion.copy(r.q).multiply(q2); };
  // el sallama: üst kol yana ve yukarı, ön kol dik; boştaki duruşla yumuşakça karışır
  const kd = k => new V(0, 1, 0).applyQuaternion(R0[k].w).normalize(), dKol = kd('kolR'), dOn = kd('onR'), qA = new Q(), qB = new Q(), qC = new Q(), qI = new Q(), hd = new V(); const kar_ = (k, x, y, z, q) => { const r = R0[k]; q1.setFromEuler(e1.set(x, y, z)).slerp(q, el * el * (3 - 2 * el)); q2.copy(r.w).invert().multiply(q1).multiply(r.w); B[k].quaternion.copy(r.q).multiply(q2); };
  const sal = (sa, nf, t) => { qA.setFromUnitVectors(dKol, hd.set(-.86, .30, .42).normalize()); qI.copy(qA).invert(); qB.setFromUnitVectors(dOn, hd.set(-.30 - sa * .38, .92, .30).normalize().applyQuaternion(qI)); kar_('kolR', -.10 + nf * .015, .10, .42 - nf * .02, qA); kar_('onR', -.26, -.05, -.06, qB); don('elR', 0, 0, -.10 * (1 - el) + .05 * Math.sin(t * .8 + 1.) * (1 - el) + sa * .25); };
  const G = new T.Group(); G.add(kok); let el = 0, elH = 0, son = 0, kirp = 2.4, by = 0, bx = 0, hopT = -9;
  // sepette: oturur, iki eliyle ipleri tutar, başı uçuş yönünde gezinir
  const otur = (t, yat) => { const a = Math.sin(t * .5), nf = Math.sin(t * 1.9); don('govde', .06 + nf * .012, 0, -yat * .35); don('boyun', 0, a * .12, 0); don('kafa', -.06 + nf * .02, a * .30, yat * .3); don('kolL', -.35, 0, 1.52); don('onL', -.55, .1, .40); don('elL', 0, 0, .1); don('kolR', -.35, 0, -1.52); don('onR', -.55, -.1, -.40); don('elR', 0, 0, -.1); for (const [k, s] of [['L', 1], ['R', -1]]) { don('uyluk' + k, -1.35, 0, .12 * s); don('bacak' + k, 1.15, 0, 0); } for (let i = 0; i < 6; i++) don('kuyruk' + i, .12, Math.sin(t * 1.4 - i * .6) * .12, 0); const f = t % 4.1; kap[0].value = kap[1].value = f < .2 ? Math.sin(f / .2 * Math.PI) : 0; };
  let faz = 0, yu = 0, zipT = -9; const HAVA = .60;
  return { G, ag, otur, salla() { elH = 1; hopT = son; }, zipla() { if (son - zipT > .95) { zipT = son; return true; } return false; }, get faz() { return faz; }, get yu() { return yu; }, get hava() { const u = (son - zipT - .13) / HAVA; return u > 0 && u < 1 ? 4 * u * (1 - u) : 0; }, kap, B,
    kare(t, bakis, hiz = 0) {                                     // hiz: m/sn; adımın hızı yere uyar, ayak kaymaz                                              // bakis: kameranın yönü (Seki'ye göre), −1…1
      const dt = Math.min(.05, Math.max(0, t - son)); son = t; el += (elH - el) * Math.min(1, dt * 5); if (elH && t - hopT > 2.6) elH = 0;
      const nf = Math.sin(t * 1.75), a = Math.sin(t * .46), b = Math.sin(t * .31 + 1.3); by += (bakis.x * .55 + a * .10 - by) * Math.min(1, dt * 3); bx += (bakis.y * .4 + b * .04 - bx) * Math.min(1, dt * 3);
      const ho = t - hopT, hz = ho > 0 && ho < .62 ? Math.sin(ho / .62 * Math.PI) : 0, bas = ho > .62 && ho < .9 ? Math.sin((ho - .62) / .28 * Math.PI) : 0; const zt = t - zipT, cok = zt > 0 && zt < .13 ? Math.sin(zt / .13 * Math.PI * .5) : zt > .13 + HAVA && zt < .36 + HAVA ? Math.sin((zt - .13 - HAVA) / .23 * Math.PI) : 0, zu = (zt - .13) / HAVA, hv = zu > 0 && zu < 1 ? 4 * zu * (1 - zu) : 0; yu += (Math.min(1, hiz / 1.5) - yu) * Math.min(1, dt * 9); if (hiz > .02 && !hv) faz += dt * hiz * Math.PI / .46; const Y = yu * (1 - Math.min(1, hv * 3)), sF = Math.sin(faz), cF = Math.cos(faz);
      B.kok.position.copy(R0.kok.p); G.children[0].position.y = hz * .20 - (bas + cok) * .015 + hv * .62 + Y * (Math.abs(cF) * .045 - .02); const s1 = 1 + nf * .010; B.govde.scale.set(s1, 1 - nf * .002, s1 + nf * .006);
      don('kok', 0, a * .035 * (1 - Y) + sF * .10 * Y, b * .018 * (1 - Y) + cF * .035 * Y); don('govde', -.03 + nf * .012 + (bas + cok) * .10 + Y * .11 - hv * .06, by * .22 - sF * .20 * Y, -b * .022 - cF * .045 * Y); don('boyun', .02 - nf * .008, by * .22, 0); don('kafa', bx - .02 - nf * .010 - Y * .07 + Math.abs(sF) * .025 * Y - hv * .10, by * .45 + sF * .08 * Y, Math.sin(t * .38 + .5) * .055 - el * .10);
      const sa = Math.sin(t * 9.5) * el; don('kolL', -.10 + nf * .015 + sF * .55 * Y - hv * .5, -.10, -.42 + nf * .02 - hz * .1 + hv * .95 + cok * .2); don('onL', -.26 - Y * (.28 - sF * .18), .05, .06); don('elL', 0, 0, .10 + .05 * Math.sin(t * .9)); sal(sa, nf, t);
      const bk = bas + cok, uL = -hz * .5 - bk * .22 - hv * .75 - sF * .62 * Y, uR = -hz * .35 - bk * .22 - hv * .45 + sF * .62 * Y, bL = hz * .8 + bk * .42 + hv * 1.05 + Y * (.12 + .95 * Math.max(0, cF)), bR = hz * .6 + bk * .42 + hv * .8 + Y * (.12 + .95 * Math.max(0, -cF)); don('uylukL', uL, 0, .02); don('uylukR', uR, 0, -.02); don('bacakL', bL, 0, 0); don('bacakR', bR, 0, 0);
      don('ayakL', hz * .3 - bk * .2 + hv * .3 - Y * (uL + bL) * .55, 0, 0); don('ayakR', hz * .3 - bk * .2 + hv * .3 - Y * (uR + bR) * .55, 0, 0);
      for (let i = 0; i < 6; i++) don('kuyruk' + i, Math.sin(t * .9 - i * .5) * .03 - (hz + hv) * .10, Math.sin(t * 1.15 - i * .62) * (.05 + i * .035) + el * Math.sin(t * 6 - i * .8) * .06 + Y * Math.sin(faz - i * .55) * (.05 + i * .03), 0);
      if (t > kirp + .24) kirp = t + 1.8 + 3.4 * Math.abs(Math.sin(t * 12.9898) * 43758.5453 % 1); const f = t - kirp, kv = f > 0 && f < .22 ? Math.sin(f / .22 * Math.PI) : 0; kap[0].value = kap[1].value = Math.max(kv, el * .10); bak.value.set(Math.max(-.6, Math.min(.6, bakis.x * .35 + a * .10)), Math.max(-.5, Math.min(.5, -bakis.y * .3)));
    } };
}
