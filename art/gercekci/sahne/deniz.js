// Deniz: kıyıya yürüyüp kırılan dalgalar, gerçek derinliğe göre renk, dibin kırılmış görüntüsü, gök yansıması, güneş kırpıntısı, dantel köpük.
import * as T from 'three'; import { U, G_ORTAK, G_DALGA } from './ortak.js';
export function deniz(d, alt) {
  const n = 250, P = new Float32Array((n + 1) * (n + 1) * 3), I = []; const e = u => Math.sign(u) * (Math.abs(u) * 20 + Math.pow(Math.abs(u), 7) * 3800);
  for (let j = 0; j <= n; j++) for (let i = 0; i <= n; i++) { const k = (j * (n + 1) + i) * 3; P[k] = e(i / n * 2 - 1); P[k + 2] = e(j / n * 2 - 1); }
  for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) { const a = j * (n + 1) + i, b = a + 1, c = a + n + 1; I.push(a, c, b, b, c, c + 1); }
  const g = new T.BufferGeometry(); g.setAttribute('position', new T.BufferAttribute(P, 3)); g.setIndex(I);
  const m = new T.ShaderMaterial({ uniforms: { ...U, tAlt: { value: alt.texture }, ekran: { value: new T.Vector2() }, orta: { value: new T.Vector2() }, izS: { value: 1 } }, vertexShader: `uniform vec2 orta;centroid varying vec3 wP;centroid varying float vK;centroid varying float vD;${G_ORTAK}${G_DALGA}
void main(){vec3 q=position;q.xz+=orta;float k;vec3 w=dalga(q.xz,k);float uz=length(cameraPosition.xz-q.xz);q.y=w.x*(1.-smoothstep(120.,400.,uz));wP=q;vK=k;vec4 v=viewMatrix*vec4(q,1.);vD=-v.z;gl_Position=projectionMatrix*v;}`,
    fragmentShader: `uniform sampler2D tSu,tKopuk,tAlt;uniform vec2 ekran;centroid varying vec3 wP;centroid varying float vK;centroid varying float vD;${G_ORTAK}${G_DALGA}
vec2 don(vec2 p,float a){float c=cos(a),s=sin(a);return vec2(c*p.x-s*p.y,s*p.x+c*p.y);}
float ggx(float nh,float r){float a=r*r,a2=a*a,d=nh*nh*(a2-1.)+1.;return a2/(3.14159*d*d);}
void main(){
  vec2 p=wP.xz;vec3 V=normalize(cameraPosition-wP);float uz=length(cameraPosition-wP);
  float k0,k1,k2;vec3 w0=dalga(p,k0),w1=dalga(p+vec2(.06,0),k1),w2=dalga(p+vec2(0,.06),k2);float gen=1.-smoothstep(120.,400.,uz);vec2 eg=vec2(w1.x-w0.x,w2.x-w0.x)/.06*gen;
  float D=max(w0.x-w0.y,0.);                                                                       // anlık su kalınlığı
  // dalgacıklar: dört ölçek, dört yön; uzakta sönüp pürüze döner
  float z=zaman;vec2 r=(texture2D(tSu,p*.31+z*vec2(.030,.052)).xy-.5)*.9+(texture2D(tSu,don(p,2.1)*.113+z*vec2(-.018,.021)).yx-.5)*1.15+(texture2D(tSu,don(p,.7)*.83+z*vec2(.071,-.052)).xy-.5)*.55;
  vec2 r2=(texture2D(tSu,don(p,1.3)*.021+z*vec2(.006,.009)).xy-.5)*1.5+(texture2D(tSu,p*.0057+z*vec2(-.002,.003)).xy-.5)*1.3;
  float sak=mix(.20,1.,smoothstep(.05,1.6,D));float ya=1.-smoothstep(25.,170.,uz);eg+=(r*.52*mix(.18,1.,ya)+r2*.26)*sak;
  vec3 N=normalize(vec3(-eg.x,1.,-eg.y));float ndv=max(dot(N,V),0.);if(ndv<.02){N=normalize(N+V*(.02-ndv));ndv=.02;}
  // dip görüntüsü: dalgacığa göre kayar, önde duran nesneyi almaz
  vec2 su=gl_FragCoord.xy/ekran;float kal=texture2D(tAlt,su).a-vD;vec2 kay=(viewMatrix*vec4(N.x,0.,N.z,0.)).xy*vec2(ekran.y/ekran.x,1.)*clamp(kal,0.,2.2)*.42/max(vD*.32,1.);vec4 a=texture2D(tAlt,su+kay);if(a.a<vD+.01)a=texture2D(tAlt,su);
  float yol=max(a.a-vD,0.)*length(wP-cameraPosition)/vD;float dik=max(D,.0);yol=min(yol,60.);
  vec3 em=vec3(.40,.062,.040);vec3 gec=exp(-em*(yol+dik*.9));vec3 gokA=gokRenk(vec3(0,1,0),6.)*gokG;
  vec3 sac=vec3(.010,.205,.225)*(gunRenk*gun.y*.20+gokA*.75);sac=mix(sac*vec3(1.2,1.12,.95),vec3(.004,.080,.150)*(gunRenk*gun.y*.20+gokA*.75),smoothstep(2.,9.,D));
  float bul=1.-exp(-(yol*.17+dik*.10));vec3 ic=a.rgb*gec+sac*bul;
  // dalga tepesinden süzülen ışık
  float sss=pow(max(dot(V,-normalize(gun+N*.35)),0.),3.)*max(w0.x+.06,0.)*3.2;ic+=vec3(.03,.42,.36)*sss*gunRenk*.32;
  // yansıma
  vec3 Rr=reflect(-V,N);Rr.y=abs(Rr.y);float pr=mix(.035,.20,smoothstep(10.,400.,uz));Rr.y+=.02+.20*smoothstep(12.,140.,uz);vec3 gk=gokRenk(normalize(Rr),mix(1.,4.,smoothstep(20.,300.,uz)))*gokG;float F=.02+.98*pow(1.-ndv,5.);F*=mix(1.,.62,smoothstep(60.,900.,uz));
  vec3 H=normalize(V+gun);float nh=max(dot(N,H),0.),nl=max(dot(N,gun),0.),vh=max(dot(V,H),0.);float par=ggx(nh,max(pr,.055)*1.25+.02)*.25/max(ndv,.12)*(.02+.98*pow(1.-vh,5.));
  vec3 c=mix(ic,gk,F)+gunRenk*min(par,22.)*nl;
  // köpük: dantel doku eşikle açılır; kıyı çizgisinde ince kenar, kırılan tepede yoğun
  vec2 fu=p*.27+eg*.05;float ak=zaman*.05;vec3 f1=texture2D(tKopuk,fu+vec2(ak*.25,ak)).rgb,f2=texture2D(tKopuk,don(p,1.9)*.115+vec2(-ak*.2,ak*.35)).rgb,f3=texture2D(tKopuk,don(p,.8)*.93).rgb;
  float ka=k0;float kenar=(1.-smoothstep(.0,.05,D))*smoothstep(.0,.005,D)*1.05;float ince=(1.-smoothstep(.02,.40,D))*(.52+.30*gz(p*.8+zaman*.1))*w0.z;float cev=(1.-smoothstep(0.,.42,yol))*smoothstep(.10,.5,D)*.85;      // taş ve ayak çevresi
  {vec2 e1=p-bal1.xy,e2=p-bal2.xy;float b1=bal1.w*exp(-dot(e1,e1)/pow(1.6+bal1.z*1.3,2.))*exp(-bal1.z*.42)*min(bal1.z*4.,1.),b2=bal2.w*exp(-dot(e2*vec2(1.,.62),e2)/pow(3.2+bal2.z*1.7,2.))*exp(-bal2.z*.30)*min(bal2.z*4.,1.);ka=max(ka,max(b1,b2)*1.15);}
  ka=max(max(ka,kenar),max(ince,cev));float do_=clamp(max(f1.r,f2.r*.9)*.74+f1.g*.10+f3.r*.16+f3.g*.08,0.,1.);ka=clamp(ka,0.,1.);float ko=smoothstep(1.-ka,1.42-ka*.95,do_)*smoothstep(0.,.05,ka);
  vec3 kr=(gunRenk*(.30+.70*max(dot(normalize(N+vec3(eg.x,0,eg.y)*.6),gun),0.))*.27+gokA*.62)*vec3(.95,.97,.97)*(.66+.46*do_);c=mix(c,kr,ko*.93);
  float son=smoothstep(.0,.012,D);if(son<=.002)discard;c=mix(a.rgb,c,son);
  {vec3 hd=normalize(wP-cameraPosition);hd.y=.012;vec3 hu=pus(min(c,vec3(30.)),wP);gl_FragColor=vec4(mix(hu,gokRenk(normalize(hd),2.)*gokG,smoothstep(1800.,3300.,uz)),1.);}}` });
  const o = new T.Mesh(g, m); o.frustumCulled = false; o.renderOrder = 5; return o;
}
