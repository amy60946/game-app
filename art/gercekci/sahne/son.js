// Son geçiş: film eğrisi, hafif keskinlik, kenar koyuluğu. Parlama (bloom) yok.
import * as T from 'three';
export function son(kop, su, isik) {
  const m = new T.ShaderMaterial({ depthTest: false, depthWrite: false, uniforms: { t: { value: null }, p: { value: new T.Vector2() }, poz: { value: 1.0 }, gec: { value: 0 }, zam: { value: 0 }, oran: { value: 1 }, tKop: kop, tS: su, tI: isik }, vertexShader: 'varying vec2 u;void main(){u=uv;gl_Position=vec4(position.xy,0.,1.);}',
    fragmentShader: `varying vec2 u;uniform sampler2D t,tKop,tS,tI;uniform vec2 p;uniform float poz,gec,zam,oran;
vec3 ton(vec3 c){c*=poz;const mat3 A=mat3(.59719,.07600,.02840,.35458,.90834,.13383,.04823,.01566,.83777),B=mat3(1.60475,-.10208,-.00327,-.53108,1.10813,-.07276,-.07367,-.00605,1.07602);c=A*c;c=(c*(c+.0245786)-.000090537)/(c*(.983729*c+.4329510)+.238081);return clamp(B*c,0.,1.);}
vec3 sg(vec3 c){return mix(c*12.92,1.055*pow(max(c,0.),vec3(1./2.4))-.055,step(.0031308,c));}
vec3 al(vec2 o){return min(texture2D(t,u+o*p).rgb,vec3(24.));}
// ekran geçişi: dalga camı aşağıdan yukarı kaplar (0–1), geri çekilir (1–2), camda süzülen ince su kalır (2–3)
vec3 dalga(){vec2 a=vec2(u.x*oran,u.y);float in_=step(gec,1.),f=gec<1.?gec*gec*(3.-2.*gec):1.-pow(clamp(gec-1.,0.,1.),1.5);float dn=(texture2D(tS,a*.55+vec2(.03,-.05)*zam).r-.5)*.16+(texture2D(tS,a*1.7+vec2(-.05,.02)*zam).g-.5)*.05;float s=mix(-.22,1.24,f)+dn+.05*sin(a.x*3.1+zam*1.6),d=s-u.y;
  vec2 n=(texture2D(tS,a*1.3+vec2(.02,.16)*zam).rg-.5)+(texture2D(tS,a*3.1-vec2(.05,.10)*zam).rg-.5)*.5;float su_=smoothstep(0.,.02,d);
  float film=(gec>1.?1.-smoothstep(1.2,2.7,gec):0.)*(1.-su_);vec2 fn=(texture2D(tS,vec2(a.x*1.5,a.y*.34+zam*.13)).rg-.5)*film*film*.022;
  vec2 k=n*su_*(.035+.05*smoothstep(0.,.5,d))+fn;vec3 c=ton(min(texture2D(t,1.-abs(1.-abs(u+k))).rgb,vec3(24.)));
  float der=su_*smoothstep(-.02,.52,d+.6*smoothstep(.55,.95,f));vec3 tq=mix(vec3(.055,.42,.47),vec3(.012,.17,.24),smoothstep(.1,1.,d));{vec2 q=vec2(a.x+(1.-u.y)*.22,a.y*.55);float h=texture2D(tI,q*1.15+vec2(.03,.05)*zam).r*texture2D(tI,q*1.6-vec2(.04,.02)*zam).r;float hz=texture2D(tS,vec2(q.x*1.1+zam*.015,.2)).r;tq*=.84+1.35*h*smoothstep(0.,.9,u.y+.25)+.75*smoothstep(.45,.75,hz)*u.y;tq+=vec3(.10,.26,.24)*exp(-d*7.);}c=mix(c,tq,der*.97);
  float kp=texture2D(tKop,a*vec2(2.1,1.5)+vec2(.01,-.10)*zam).r,kq=texture2D(tKop,a*vec2(4.6,3.4)+vec2(-.03,-.05)*zam).r;float b=smoothstep(.0,.012,d)*(1.-smoothstep(.03,.42,d)),kk=smoothstep(.56-.52*b,.88-.46*b,kp*.65+kq*.45)*b;float kiy=smoothstep(-.004,.006,d)*(1.-smoothstep(.006,.05,d));kk=max(kk,kiy*(.55+.6*kq));c=mix(c,vec3(.86,.92,.90)*(.80+.24*kq),clamp(kk,0.,.96));
  c*=1.-.32*(1.-smoothstep(0.,.05,-d))*(1.-step(0.,d));return c;}
void main(){vec3 c=ton(al(vec2(0)));if(gec>0.){c=dalga();}else{vec3 a=ton(al(vec2(1,0))),b=ton(al(vec2(-1,0))),e=ton(al(vec2(0,1))),f=ton(al(vec2(0,-1)));vec3 o=(a+b+e+f)*.25;c=max(c+(c-o)*.22,0.);}
  float l=dot(c,vec3(.2126,.7152,.0722));c=max(mix(vec3(l),c,1.22),0.);vec2 q=u-.5;c*=1.-dot(q,q)*.22;c=sg(c);c=mix(c,c*c*(3.-2.*c),.20);c+=(fract(sin(dot(gl_FragCoord.xy,vec2(12.9898,78.233)))*43758.5453)-.5)/255.;gl_FragColor=vec4(c,1.);}` });
  const s = new T.Scene(), k = new T.OrthographicCamera(-1, 1, 1, -1, 0, 1); s.add(new T.Mesh(new T.PlaneGeometry(2, 2), m)); return { m, ciz(r, tex, w, h) { m.uniforms.t.value = tex; m.uniforms.oran.value = w / h; m.uniforms.p.value.set(1 / w, 1 / h); r.render(s, k); } };
}
