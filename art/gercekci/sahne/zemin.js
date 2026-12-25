// Kum, ıslak kıyı, deniz dibi ve kumulun arkası: tek arazi ağı, yakında sık uzakta seyrek.
import * as T from 'three'; import { U, G_ORTAK, G_DALGA, yukseklik } from './ortak.js';
export function zemin(d) {
  const nx = 190, nz = 230, P = new Float32Array((nx + 1) * (nz + 1) * 3), I = []; const ex = u => Math.sign(u) * (Math.abs(u) * 22 + Math.pow(Math.abs(u), 4) * 105), ez = v => { const t = v * 2 - 1.15; return t < 0 ? -(-t * 22 + Math.pow(-t / 1.15, 4) * 160) : t * 24 + Math.pow(t / .85, 3) * 40; };
  for (let j = 0; j <= nz; j++) for (let i = 0; i <= nx; i++) { const x = ex(i / nx * 2 - 1), z = ez(j / nz), k = (j * (nx + 1) + i) * 3; P[k] = x; P[k + 1] = yukseklik(x, z); P[k + 2] = z; }
  for (let j = 0; j < nz; j++) for (let i = 0; i < nx; i++) { const a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1; I.push(a, c, b, b, c, c + 1); }
  const g = new T.BufferGeometry(); g.setAttribute('position', new T.BufferAttribute(P, 3)); g.setIndex(I); g.computeVertexNormals();
  const m = new T.MeshStandardMaterial({ color: 0xffffff, roughness: .9 }); m.onBeforeCompile = s => {
    Object.assign(s.uniforms, U, { kn: { value: d.kum_n }, kc: { value: d.kum_c } });
    s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 wP;').replace('#include <begin_vertex>', '#include <begin_vertex>\nwP=position;');
    s.fragmentShader = s.fragmentShader.replace('#include <common>', `#include <common>
varying vec3 wP; uniform sampler2D kn,kc,tIsik,tKopuk,tTemas,tUzakG;uniform vec4 temasK,uzakK,ayak,ates; ${G_ORTAK} ${G_DALGA}
float isl,altta,otl; vec3 kNor; float kPur;
vec2 don(vec2 p,float a){float c=cos(a),s=sin(a);return vec2(c*p.x-s*p.y,s*p.x+c*p.y);}`)
      .replace('#include <map_fragment>', `
  vec2 p=wP.xz;float uz=length(cameraPosition-wP);float le=gz(p*.31)*.6+gz(p*.97+3.)*.4;
  // iki ayrı açı ve boyda döşenir: tekrar görünmez
  vec2 u1=p/2.4,u2=don(p,1.07)/3.7+.37;float kr=smoothstep(.38,.62,gz(p*.55+11.));
  vec3 c=mix(texture2D(kc,u1).rgb,texture2D(kc,u2).rgb,kr);vec3 n1=texture2D(kn,u1).xyz,n2=texture2D(kn,u2).xyz;vec2 e1=n1.xy*2.-1.,e2=don(n2.xy*2.-1.,-1.07);vec2 eg=mix(e1,e2,kr);kPur=mix(n1.z,n2.z,kr);
  vec3 genis=texture2D(kc,don(p,.4)/17.).rgb;c*=mix(vec3(1.),genis/vec3(.45,.36,.25)*.82,.35);
  float kb=kabarY(p);isl=1.-smoothstep(.13,.36,wP.y+(le-.5)*.07);float cila=1.-smoothstep(kb+.0,kb+.13,wP.y);altta=1.-smoothstep(-.06,.03,wP.y-kb);
  c=mix(c,c*c*vec3(.92,.86,.80)*1.02,isl*.93);kPur=mix(kPur,mix(.52,.17,cila),isl);eg*=mix(1.,mix(.42,.10,cila),isl);
  // deniz dibi: beyaz kum, koyu çayır ve resif lekeleri, ışık ağı
  float dip=smoothstep(-.10,-.9,wP.y);float res=smoothstep(.50,.62,gz(p*.052+3.)*.62+gz(p*.17)*.28+gz(p*.7)*.10)*smoothstep(-.75,-1.7,wP.y);c=mix(c,vec3(.70,.64,.50)*(.85+.3*le),dip*.75);c=mix(c,vec3(.075,.085,.050)*(.5+1.1*gz(p*2.3)),res*.90);
  // kumulun arkası: toprak ve otun altı
  otl=smoothstep(1.35,2.0,wP.y+(le-.5)*1.1);c=mix(c,vec3(.115,.105,.055)*(.6+.9*le),otl*.88);
  // içeride alçak orman örtüsü: uçuştan bakınca çıplak toprak kalmaz
  {float k1=gz(p*.42),k2=gz(p*1.15+5.),k3=gz(p*3.1);float tac=k1*.45+k2*.35+k3*.20;vec3 ye=mix(vec3(.018,.040,.012),vec3(.125,.190,.045),smoothstep(.22,.78,tac));ye=mix(ye,vec3(.17,.17,.05),smoothstep(.62,.80,gz(p*.09+2.))*.5);float o2=smoothstep(1.55,2.1,wP.y+(tac-.5)*.9);c=mix(c,ye,o2*.96);kPur=mix(kPur,.9,o2);eg=mix(eg,vec2(dFdx(tac),dFdy(tac))*0.,o2);}
  float ince=1.-smoothstep(9.,30.,uz);kNor=normalize(vec3(-eg.x*ince*1.15,1.,-eg.y*ince*1.15));
  if(altta>.01){vec2 q=wP.xz+gun.xz/gun.y*wP.y;float a=texture2D(tIsik,q*.19+zaman*vec2(.021,.013)).r,b=texture2D(tIsik,q*.23-zaman*vec2(.017,.024)+.4).g;float ag=min(a,b)*2.6+a*b*1.2;c*=1.+altta*(ag*1.5-.32)*smoothstep(.0,-.22,wP.y-kb)*exp(wP.y*.22);}
  {vec2 tu=(p-temasK.xy)*temasK.z;tu.y=1.-tu.y;if(tu.x>0.&&tu.y>0.&&tu.x<1.&&tu.y<1.){float t1=textureLod(tTemas,tu,2.).r,t2=textureLod(tTemas,tu,4.2).r;c*=1.-.52*smoothstep(.05,.9,t1*.6+t2*.6);}}
  {vec2 f=p-ayak.xy;float ca=cos(ayak.z),sa=sin(ayak.z);f=vec2(ca*f.x-sa*f.y,sa*f.x+ca*f.y);vec2 g1=(f-vec2(.18,.07))/vec2(.105,.155),g2=(f-vec2(-.18,.07))/vec2(.105,.155);c*=1.-ayak.w*(.62*max(exp(-dot(g1,g1)),exp(-dot(g2,g2)))+.20*exp(-dot(f,f)*5.));}
  {vec2 f=p-ates.xy;float r=length(f)+(le-.5)*.22;c=mix(c,mix(vec3(.030,.027,.025),vec3(.17,.16,.15),gz(p*13.)*gz(p*31.+4.)*1.6),ates.w*(1.-smoothstep(.34,.72,r))*.94);c*=1.-ates.w*.35*(1.-smoothstep(.5,1.15,r));}
  {vec2 tu=(p-uzakK.xy)*uzakK.zw;tu.y=1.-tu.y;float g=texture2D(tUzakG,tu,1.2).r*.6+texture2D(tUzakG,tu,2.4).r*.4;c*=mix(vec3(1.),vec3(.31,.35,.42),min(g*1.15,1.)*step(0.,tu.x)*step(tu.x,1.)*step(0.,tu.y)*step(tu.y,1.));}
  diffuseColor.rgb=c*vec3(.91,.84,.74);`)
      // gölge/güneş farkı: kumda gölgenin parlaklığı güneşli yerin yarısı kadar (ölçü: olc.cjs)
      .replace('#include <aomap_fragment>', '#include <aomap_fragment>\nreflectedLight.indirectDiffuse*=mix(.66,1.,altta);reflectedLight.directDiffuse*=mix(1.12,1.,altta);')
      .replace('#include <roughnessmap_fragment>', 'float roughnessFactor=kPur;')
      .replace('#include <normal_fragment_maps>', `vec3 wn=normalize((vec4(normal,0.)*viewMatrix).xyz);wn=normalize(vec3(wn.x+kNor.x,wn.y*kNor.y,wn.z+kNor.z));normal=normalize((viewMatrix*vec4(wn,0.)).xyz);`)
      .replace('#include <fog_fragment>', 'gl_FragColor=vec4(pus(gl_FragColor.rgb,wP),vViewPosition.z);');
  };
  const o = new T.Mesh(g, m); o.receiveShadow = true; o.frustumCulled = false; return o;
}
