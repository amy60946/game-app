// Son geçiş: film eğrisi, hafif keskinlik, kenar koyuluğu. Parlama (bloom) yok.
import * as T from 'three';
export function son() {
  const m = new T.ShaderMaterial({ depthTest: false, depthWrite: false, uniforms: { t: { value: null }, p: { value: new T.Vector2() }, poz: { value: 1.0 } }, vertexShader: 'varying vec2 u;void main(){u=uv;gl_Position=vec4(position.xy,0.,1.);}',
    fragmentShader: `varying vec2 u;uniform sampler2D t;uniform vec2 p;uniform float poz;
vec3 ton(vec3 c){c*=poz;const mat3 A=mat3(.59719,.07600,.02840,.35458,.90834,.13383,.04823,.01566,.83777),B=mat3(1.60475,-.10208,-.00327,-.53108,1.10813,-.07276,-.07367,-.00605,1.07602);c=A*c;c=(c*(c+.0245786)-.000090537)/(c*(.983729*c+.4329510)+.238081);return clamp(B*c,0.,1.);}
vec3 sg(vec3 c){return mix(c*12.92,1.055*pow(max(c,0.),vec3(1./2.4))-.055,step(.0031308,c));}
vec3 al(vec2 o){return min(texture2D(t,u+o*p).rgb,vec3(24.));}
void main(){vec3 c=ton(al(vec2(0)));vec3 a=ton(al(vec2(1,0))),b=ton(al(vec2(-1,0))),e=ton(al(vec2(0,1))),f=ton(al(vec2(0,-1)));vec3 o=(a+b+e+f)*.25;c=max(c+(c-o)*.22,0.);
  float l=dot(c,vec3(.2126,.7152,.0722));c=max(mix(vec3(l),c,1.22),0.);vec2 q=u-.5;c*=1.-dot(q,q)*.22;c=sg(c);c=mix(c,c*c*(3.-2.*c),.20);c+=(fract(sin(dot(gl_FragCoord.xy,vec2(12.9898,78.233)))*43758.5453)-.5)/255.;gl_FragColor=vec4(c,1.);}` });
  const s = new T.Scene(), k = new T.OrthographicCamera(-1, 1, 1, -1, 0, 1); s.add(new T.Mesh(new T.PlaneGeometry(2, 2), m)); return { m, ciz(r, tex, w, h) { m.uniforms.t.value = tex; m.uniforms.p.value.set(1 / w, 1 / h); r.render(s, k); } };
}
