import * as T from 'three'; import { U, G_ORTAK } from './ortak.js';
export function gok() {
  const m = new T.ShaderMaterial({ side: T.BackSide, depthWrite: false, uniforms: { ...U }, vertexShader: 'varying vec3 d;void main(){d=position;vec4 p=projectionMatrix*mat4(mat3(viewMatrix))*vec4(position,1.);gl_Position=p.xyww;}',
    fragmentShader: `varying vec3 d;${G_ORTAK} void main(){vec3 e=normalize(d);float al=smoothstep(0.,-.02,e.y);vec3 c=gokRenk(vec3(e.x,max(e.y,.0),e.z),0.)*gokG;float mu=max(dot(e,gun),0.);c+=gunRenk*(smoothstep(.99985,.99993,mu)*14.+pow(mu,2200.)*.55);gl_FragColor=vec4(c,4000.);}` });
  const o = new T.Mesh(new T.SphereGeometry(10, 48, 32), m); o.frustumCulled = false; o.renderOrder = -10; return o;
}
// nesnelere düşen gök ışığı ve yansıma: üstte gök resmi, altta kum ile denizden seken ışık
export function ortam(r) {
  const s = new T.Scene(), m = new T.ShaderMaterial({ side: T.BackSide, uniforms: { ...U }, vertexShader: 'varying vec3 d;void main(){d=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}',
    fragmentShader: `varying vec3 d;${G_ORTAK} void main(){vec3 e=normalize(d);vec3 g=gokRenk(vec3(e.x,max(e.y,0.),e.z),2.)*gokG;vec3 kum=vec3(.50,.40,.28)*1.05,su=vec3(.05,.24,.27)*1.1;vec3 y=mix(su,kum,smoothstep(-.25,.25,e.z));float k=smoothstep(.02,-.10,e.y);gl_FragColor=vec4(mix(g,y,k),1.);}` });
  s.add(new T.Mesh(new T.SphereGeometry(50, 48, 32), m)); const p = new T.PMREMGenerator(r), t = p.fromScene(s, 0, .1, 100).texture; p.dispose(); return t;
}
