// Döşenen dokular (deniz dalgacığı, köpük, ışık oyunu, kum, kaya, kabuk): hepsi kodla, dikişsiz.  node dokular.mjs <çıktı> [ad…]
import { pisir, kapat } from './gl.mjs';
const O = process.argv[2], AD = process.argv.slice(3);
const L = `
const float PI=3.14159265;
float ss(float a,float b,float x){float t=clamp((x-a)/(b-a),0.,1.);return t*t*(3.-2.*t);}                 // ters kenarda da tanımlı
uint hu(uvec3 q){q=q*uvec3(1597334673U,3812015801U,2798796415U);uint n=q.x^q.y^q.z;n^=n>>16;n*=2654435769U;n^=n>>13;n*=1540483477U;n^=n>>15;return n;}
float h1(vec2 p,float s){return float(hu(uvec3(ivec3(vec3(p,s)))))/4294967295.;}
vec2 h2(vec2 p,float s){return vec2(h1(p,s),h1(p,s+57.));}
float pn(vec2 p,float P,float s){vec2 i=floor(p),f=fract(p),u=f*f*f*(f*(f*6.-15.)+10.);
  #define G2(o) dot(vec2(cos(6.2831853*h1(mod(i+o,P),s)),sin(6.2831853*h1(mod(i+o,P),s))),f-o)
  return 1.41*mix(mix(G2(vec2(0,0)),G2(vec2(1,0)),u.x),mix(G2(vec2(0,1)),G2(vec2(1,1)),u.x),u.y);}
float fbm(vec2 p,float P,float s,int n){float a=.5,r=0.;for(int i=0;i<n;i++){r+=a*pn(p,P,s+float(i)*13.);p*=2.;P*=2.;a*=.5;}return r;}
vec3 wor(vec2 p,float P,float s,float tit){vec2 i=floor(p),f=fract(p);float a=9.,b=9.,id=0.;for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){vec2 g=vec2(x,y);vec2 q=mod(i+g,P);vec2 r=g+.5+(h2(q,s)-.5)*tit-f;float d=length(r);if(d<a){b=a;a=d;id=h1(q,s+91.);}else if(d<b)b=d;}return vec3(a,b,id);}
vec3 nrm(float a,float b,float c,float k){return normalize(vec3((a-b)*k,(a-c)*k,1.));}
float sr(float c){return c<=.0031308?c*12.92:1.055*pow(c,1./2.4)-.055;}
vec3 sr(vec3 c){return vec3(sr(c.x),sr(c.y),sr(c.z));}`;
const son = (govde) => L + govde;
const T = {
  // xy eğim, z yükseklik: 90 dalga, tam sayılı dalga sayısı → dikişsiz
  su: { w: 512, h: 512, q: 1, fs: son(`void main(){vec2 u=gl_FragCoord.xy/R;vec2 e=vec2(0);float hh=0.;for(int i=0;i<110;i++){float f=float(i);float k=3.+pow(h1(vec2(f,1.),3.),1.7)*46.;float a=(h1(vec2(f,2.),5.)-.5)*PI*1.15+.5;vec2 K=round(vec2(cos(a),sin(a))*k);float kk=max(length(K),1.);float A=pow(kk,-1.45)*(.5+h1(vec2(f,4.),2.));float ph=dot(K,u)*6.2831853+h1(vec2(f,3.),9.)*6.2831853;hh+=A*sin(ph);e+=A*K*cos(ph);}
    o=vec4(clamp(e*.115+.5,0.,1.),clamp(hh*.5+.5,0.,1.),1.);}`) },
  // R: dantel köpük  G: ince kabarcık  B: yavaş leke
  kopuk: { w: 1024, h: 1024, q: .92, fs: son(`void main(){vec2 u=gl_FragCoord.xy/R;vec2 w=vec2(fbm(u*5.,5.,1.,4),fbm(u*5.,5.,31.,4))*.11;vec2 q=u+w;
    vec3 a=wor(q*7.,7.,3.,1.),b=wor(q*15.+.3,15.,5.,1.),c=wor(q*34.,34.,7.,1.),d=wor(u*92.,92.,9.,1.);
    float z=1.-smoothstep(.0,.20,a.y-a.x);float y=1.-smoothstep(.0,.24,b.y-b.x);float x=1.-smoothstep(.0,.34,c.y-c.x);float leke=fbm(u*4.,4.,71.,5)+.5;
    float r=max(z*.95,max(y*.75*smoothstep(.30,.62,leke),x*.55*smoothstep(.42,.75,leke)));r=max(r,smoothstep(.62,.90,leke)*(.55+.45*(1.-d.x)));
    float g=(1.-smoothstep(.12,.42,d.x))*.6+.4*(1.-smoothstep(.1,.5,c.x));o=vec4(r*(.72+.28*(1.-d.x)),g,clamp(leke,0.,1.),1.);}`) },
  // su altındaki ışık ağı
  isik: { w: 512, h: 512, q: .92, fs: son(`float ag(vec2 u,float s){vec2 w=vec2(fbm(u*4.,4.,s,3),fbm(u*4.,4.,s+20.,3))*.16;vec3 a=wor((u+w)*6.,6.,s,1.);vec3 b=wor((u+w.yx*.8)*11.,11.,s+4.,1.);return pow(1.-smoothstep(0.,.42,a.y-a.x),2.6)+.5*pow(1.-smoothstep(0.,.40,b.y-b.x),2.4);}
    void main(){vec2 u=gl_FragCoord.xy/R;o=vec4(ag(u,3.),ag(u,43.),0.,1.);o.rgb=clamp(o.rgb,0.,1.);}`) },
  // 2,4 m'lik kum: rüzgâr dalgası, ayak çukurcuğu, tane, kabuk kırığı. rg eğim, b pürüz
  kum_n: { w: 1024, h: 1024, q: .93, fs: son(`KUM
    void main(){vec2 u=gl_FragCoord.xy/R;float e=1./R.x;float a=kum(u),b=kum(u+vec2(e,0)),c=kum(u+vec2(0,e));vec3 n=nrm(a,b,c,R.x/2.4);vec3 kb=kabuk(u);o=vec4(n.xy*.5+.5,clamp(.90-kb.x*.35,0.,1.),1.);}`) },
  kum_c: { w: 1024, h: 1024, q: .9, fs: son(`KUM
    void main(){vec2 u=gl_FragCoord.xy/R;float t=h1(floor(u*R),3.),t2=wor(u*300.,300.,5.,1.).z;float le=fbm(u*3.,3.,61.,6);float hh=kum(u);vec3 c=mix(vec3(.63,.515,.365),vec3(.76,.655,.495),clamp(.5+le*.8+hh*22.,0.,1.));
      c*=.90+.20*t;c=mix(c,vec3(.30,.215,.14),.50*step(.972,t2));c=mix(c,vec3(.90,.86,.79),.60*step(t2,.055));c=mix(c,vec3(.55,.33,.20),.35*step(.5,t2)*step(t2,.53));vec3 kb=kabuk(u);vec3 kr=mix(vec3(.88,.83,.76),mix(vec3(.80,.56,.43),vec3(.42,.36,.33),step(.72,kb.z)),step(.45,kb.z));c=mix(c,kr*(.8+.35*kb.y),kb.x);o=vec4(sr(c),1.);}`) },
  // palmiye gövdesi: yatay halka izleri, dikey çatlak, liken. u çevre (1 tur), v 1,2 m
  kabuk_n: { w: 512, h: 1024, q: .92, fs: son(`KABUK
    void main(){vec2 u=gl_FragCoord.xy/R;vec3 n=normalize(vec3((kab(u)-kab(u+vec2(1./512.,0)))*512./1.0,(kab(u)-kab(u+vec2(0,1./1024.)))*1024./1.2,1.));o=vec4(n.xy*.5+.5,clamp(kab(u)*20.+.5,0.,1.),1.);}`) },
  kabuk_c: { w: 512, h: 1024, q: .88, fs: son(`KABUK
    void main(){vec2 u=gl_FragCoord.xy/R;float k=kab(u);float t=clamp(.5+k*26.,0.,1.);vec3 c=mix(vec3(.105,.078,.055),vec3(.40,.345,.275),t);float l=fbm(u*vec2(4.,4.),4.,81.,6);c=mix(c,vec3(.50,.47,.40),ss(.05,.45,l)*.55);c=mix(c,vec3(.23,.25,.14),ss(.10,.5,fbm(u*4.,4.,91.,5))*.35);c*=.82+.36*h1(floor(u*R),4.);o=vec4(sr(c),1.);}`) },
  // yaprak: u boyunca damar, v uca doğru; g geçirgenlik
  yaprak: { w: 256, h: 256, q: .9, fs: son(`void main(){vec2 u=gl_FragCoord.xy/R;float d=pn(vec2(u.x*24.,u.y*1.),24.,3.)*.5+pn(vec2(u.x*64.,u.y*2.),64.,5.)*.35;float l=fbm(u*4.,4.,9.,5);o=vec4(clamp(.5+d*.42+l*.30,0.,1.),clamp(.5+l*.8,0.,1.),clamp(.5+fbm(u*9.,9.,19.,4)*.9,0.,1.),1.);}`) },
  // sepet örgüsü: alt–üst geçen yassı çubuklar
  hasir: { w: 512, h: 512, q: .94, fs: son(`float ha(vec2 u){vec2 k=u*vec2(12.,16.);float s=mod(floor(k.y),2.);float a=k.x*3.14159+s*3.14159;float yv=fract(k.y)-.5;float tel=sqrt(max(0.,1.-yv*yv*4.4));float dal=sin(a)*.5+.5;float dik=exp(-pow((fract(k.x+.5)-.5)/.17,2.));return max(tel*(.35+.65*dal),dik*.62*(1.-dal*.4))+.06*pn(vec2(u.x*20.,u.y*160.),20.,4.);}
    void main(){vec2 u=gl_FragCoord.xy/R;float e=1./512.;float c=ha(u);o=vec4(clamp((c-ha(fract(u+vec2(e,0))))*1.6+.5,0.,1.),clamp((c-ha(fract(u+vec2(0,e))))*1.6+.5,0.,1.),clamp(c,0.,1.),1.);}`) },
  // odun kabuğu: derin dikey yarıklar
  odun: { w: 512, h: 512, q: .94, fs: son(`float od(vec2 u){float w=fbm(u*vec2(4.,2.),4.,6.,4)*.10;vec3 k=wor(vec2((u.x+w)*9.,u.y*3.),9.,3.,.9).xyy;float y=ss(.0,.34,k.y-k.x);return y*.75+fbm(u*vec2(18.,6.),18.,8.,5)*.35+.12*pn(vec2(u.x*70.,u.y*8.),70.,2.);}
    void main(){vec2 u=gl_FragCoord.xy/R;float e=1./512.;float c=od(u);o=vec4(clamp((c-od(fract(u+vec2(e,0))))*1.5+.5,0.,1.),clamp((c-od(fract(u+vec2(0,e))))*1.5+.5,0.,1.),clamp(c,0.,1.),1.);}`) },
  // kaya yakın ayrıntısı (1,6 m)
  // yar ve iri kaya (25 Aralık 2026): eğik tortul tabakalar, düşey çatlaklar, kırık yüzler. _c renk, _n xy eğim + z oyukluk. Bir karo ~5 m
  tas_c: { w: 1024, h: 1024, q: .92, fs: son(`TAS
    void main(){vec2 u=gl_FragCoord.xy/R;vec4 t=tas(u);float g=h1(floor(u*1024.),3.),f1=fbm(u*3.,3.,61.,6),f2=fbm(u*7.,7.,67.,6);float or=0.,o2=0.;for(int i=0;i<8;i++){float k=float(i)*.7854;vec2 d=vec2(cos(k),sin(k));or+=tas(u+d*.008).x;o2+=tas(u+d*.030).x;}float ucu=t.x-or/8.,cuk=t.x-o2/8.;
      vec3 c=mix(vec3(.225,.205,.180),vec3(.400,.365,.310),ss(-.40,.45,f1+t.y*.28+t.w*.4));c=mix(c,vec3(.375,.275,.180),ss(.05,.50,f2)*.42);c=mix(c,vec3(.150,.140,.128),ss(.10,.55,-f1*.6+f2*.4)*.45);
      c*=1.+clamp(ucu*16.,-.45,.42)+clamp(cuk*5.,-.35,.22);c*=mix(.40,1.,t.z);c*=.88+.24*g;
      vec3 l=wor(u*19.+vec2(pn(u*60.,60.,8.),pn(u*60.,60.,9.))*.35,19.,81.,1.);float lk=(1.-ss(.10,.36,l.x+pn(u*120.,120.,7.)*.14))*step(.72,l.z)*ss(-.05,.30,f1);c=mix(c,mix(vec3(.46,.45,.37),vec3(.42,.36,.16),step(.93,l.z)),lk*.45);
      o=vec4(sr(clamp(c,0.,1.)),1.);}`) },
  tas_n: { w: 1024, h: 1024, q: .92, fs: son(`TAS
    void main(){vec2 u=gl_FragCoord.xy/R;float e=1./R.x;float a=tas(u).x;vec3 n=nrm(a,tas(u+vec2(e,0)).x,tas(u+vec2(0,e)).x,R.x/4.2);float o1=0.;for(int i=0;i<12;i++){float g=float(i)*.5236;vec2 d=vec2(cos(g),sin(g));o1+=max(tas(u+d*.010).x-a,0.)+max(tas(u+d*.028).x-a,0.)*.6;}
      o=vec4(n.xy*.5+.5,clamp(1.06-o1*1.5,0.,1.)*mix(.55,1.,tas(u).z),1.);}`) },
  kaya_n: { w: 1024, h: 1024, q: .92, fs: son(`KAYA
    void main(){vec2 u=gl_FragCoord.xy/R;float e=1./R.x;vec3 n=nrm(kaya(u),kaya(u+vec2(e,0)),kaya(u+vec2(0,e)),R.x/1.6);float k=kaya(u);o=vec4(n.xy*.5+.5,clamp(k*14.+.5,0.,1.),1.);}`) },
};
// kırık kaya yüzü: her hücrede rastgele eğik düzlem, en öndeki kazanır → çizgisiz, keskin kırıklar. Üç boy + tortul basamak + aşınma + seyrek çatlak
// x yükseklik (m), y tabakanın tonu, z çatlak dışı (1) / içi (0), w ıslak/kir akıntısı
const TAS = `
float duz(vec2 p,float P,float s,float eg){vec2 i=floor(p),f=fract(p);float m=-9.;for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){vec2 g=vec2(x,y),q=mod(i+g,P);vec2 r=f-(g+.5+(h2(q,s)-.5)*.9);vec2 e=(h2(q,s+7.)-.5)*2.;float v=h1(q,s+3.)*.45+dot(e,r)*eg-dot(r,r)*.62;m=max(m,v);}return m;}
vec4 tas(vec2 u){vec2 w=vec2(fbm(u*4.,4.,5.,5),fbm(u*4.,4.,11.,5));float ey=u.y*7.+w.x*1.7+sin(u.x*6.2831853+1.)*.45;float b=floor(ey),f=ey-b,r1=h1(vec2(mod(b,7.),0.),3.),r2=h1(vec2(mod(b+1.,7.),0.),3.);
  float gv=.35+.65*ss(-.25,.30,pn(u*3.,3.,77.));float ken=ss(.70,.99,f+w.y*.35);float h=mix(r1,r2,ken)*.16*gv;
  vec2 q=u+w*.045;float a1=duz(q*vec2(5.,5.),5.,19.,.80),a2=duz(q*13.+3.,13.,29.,.85),a3=duz((u+w*.02)*31.,31.,37.,.9);h+=a1*.30+a2*.105*(.5+gv)+a3*.036;
  float er=fbm(u*8.,8.,33.,8);h+=er*.085-pow(1.-abs(pn(u*11.+w*1.6,11.,41.)),9.)*.040*ss(-.05,.3,pn(u*4.,4.,43.));
  vec3 v=wor(u*4.+w*.9,4.,19.,1.);float cm=ss(.02,.35,pn(u*5.,5.,47.));float cat=1.-(1.-ss(.0,.030,v.y-v.x))*cm;h-=(1.-cat)*.05;
  h+=(wor(u*140.,140.,55.,1.).x-.45)*-.0050+(h1(floor(u*1024.),1.)-.5)*.0012;return vec4(h,(r1-.5)*2.,cat,er);}`;
const KUM = `
vec3 kabuk(vec2 u){vec3 r=vec3(0);for(int i=0;i<2;i++){float s=i==0?13.:29.;vec3 w=wor(u*s,s,17.+float(i),.7);if(w.z>(i==0?.955:.86)){float ra=(i==0?.15:.10)*(.45+.9*fract(w.z*37.));float an=fract(w.z*91.);float d=w.x*(1.+.35*pn(u*s*5.,s*5.,3.));float m=1.-smoothstep(ra*.82,ra,d);if(m>r.x)r=vec3(m,1.-d/ra,an);}}return r;}
float kum(vec2 u){float w=fbm(u*4.,4.,5.,3);float y=u.y*17.+w*2.1+pn(u*2.,2.,9.)*1.2;float g=fract(y);float dal=g<.68?smoothstep(0.,.68,g):1.-smoothstep(.68,1.,g);float gu=smoothstep(-.15,.35,fbm(u*3.,3.,21.,3));
  float cu=0.;for(int i=0;i<2;i++){float s=i==0?6.:13.;vec3 q=wor(u*s,s,41.+float(i),1.);cu-=smoothstep(.34,.05,q.x)*(i==0?.0050:.0030)*step(.35,q.z);cu+=(smoothstep(.46,.34,q.x)-smoothstep(.34,.24,q.x))*(i==0?.0016:.001)*step(.35,q.z);}
  float ta=(h1(floor(u*1024.),1.)-.5)*.00075+(wor(u*300.,300.,5.,1.).x-.5)*-.0011;vec3 kb=kabuk(u);return dal*.0052*gu+fbm(u*8.,8.,33.,5)*.010+cu+ta+kb.x*(.0016+.0022*sqrt(max(kb.y,0.)));}`;
const KABUK = `
float kab(vec2 u){float w=fbm(u*vec2(4.,4.),4.,1.,4)*.05+sin(u.x*6.2831853)*.012;float y=(u.y+w*.45)*14.;float f=fract(y);float hal=ss(0.,.10,f)*(1.-ss(.55,1.,f)*.55);float ip=pn(vec2(u.x*46.,u.y*9.),0.+46.,7.);float ca=wor(vec2(u.x*16.,u.y*16.)+vec2(0,w*6.),16.,11.,1.).y-wor(vec2(u.x*16.,u.y*16.)+vec2(0,w*6.),16.,11.,1.).x;
  return hal*.014+ip*.0030-(1.-ss(0.,.10,ca))*.0060+fbm(u*vec2(12.,12.),12.,21.,5)*.009;}`;
const KAYA = `
float kaya(vec2 u){vec2 w=vec2(fbm(u*4.,4.,1.,5),fbm(u*4.,4.,11.,5));vec3 a=wor((u+w*.16)*5.,5.,3.,1.),b=wor((u+w*.12)*13.,13.,7.,1.);float c1=smoothstep(.0,.07,a.y-a.x),c2=smoothstep(0.,.09,b.y-b.x);float t=fbm(u*9.,9.,21.,6);float cuk=wor(u*48.,48.,31.,1.).x,c3=wor(u*120.,120.,33.,1.).x;
  return -(1.-c1)*.0060*smoothstep(-.1,.3,fbm(u*3.,3.,51.,3))-(1.-c2)*.0024*smoothstep(-.05,.3,fbm(u*5.,5.,61.,3))+(a.z-.5)*.007+t*.016-(1.-smoothstep(.0,.36,cuk))*.0024*smoothstep(-.1,.2,fbm(u*6.,6.,71.,3))+(c3-.4)*.0012;}`;
for (const [k, v] of Object.entries(T)) { if (AD.length && !AD.includes(k)) continue; await pisir({ ...v, fs: v.fs.replace('TAS\n', TAS + '\n').replace('KUM\n', KUM + '\n').replace('KAYA\n', KAYA + '\n').replace('KABUK\n', KABUK + '\n').replaceAll('smoothstep(', 'ss('), cikti: `${O}/${k}.${process.env.UZ || 'webp'}`, karo: 256 }); }
await kapat();
