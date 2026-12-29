// Uzaktaki palmiyelerin kuma düşen gölgesi: güneş yönünde yere serilip açılışta bir kez dokuya çizilir.
// Yakındaki gölge haritası 22 metreyi kapsar; bu doku olmayınca uzak ağaçlar kumun üstünde yüzer gibi duruyordu.
import * as T from 'three'; import { U, GUN } from './ortak.js';
export function uzakGolge(r, agaclar) {
  const k = U.uzakK.value, rt = new T.WebGLRenderTarget(2048, 1024, { generateMipmaps: true, minFilter: T.LinearMipmapLinearFilter, depthBuffer: false, samples: 4 }); rt.texture.anisotropy = 4;
  const m = new T.ShaderMaterial({ side: T.DoubleSide, depthTest: false, depthWrite: false, uniforms: { k: { value: k }, g: { value: GUN } },
    vertexShader: 'uniform vec4 k;uniform vec3 g;void main(){vec4 t=instanceMatrix*vec4(0.,0.,0.,1.),w=instanceMatrix*vec4(position,1.);vec2 p=w.xz-g.xz/g.y*max(w.y-t.y,0.);p=(p-k.xy)*k.zw;gl_Position=vec4(p.x*2.-1.,1.-p.y*2.,0.,1.);}',
    fragmentShader: 'void main(){gl_FragColor=vec4(1.);}' });
  const s = new T.Scene(), kam = new T.Camera(); for (const a of agaclar) { const o = new T.InstancedMesh(a.geometry, m, a.count); o.instanceMatrix = a.instanceMatrix; o.frustumCulled = false; s.add(o); }
  r.setRenderTarget(rt); r.setClearColor(0, 1); r.clear(); r.render(s, kam); r.setRenderTarget(null); U.tUzakG.value = rt.texture; m.dispose();
}
