// Gökyüzü: tek saçılmalı hava + hacimli kümülüs bulutları. Çıktı üst yarı küre (yatay 360°, dikey 0–90°), değer = ışıma/2, sRGB.
// node gok.mjs <çıktı klasörü> [en]
import { pisir, kapat } from './gl.mjs';
const O = process.argv[2], EN = +(process.argv[3] || 6144);
const fs = `
uniform vec3 G; const float PI=3.14159265;
vec3 h3(vec3 p){uvec3 q=uvec3(ivec3(p))*uvec3(1597334673U,3812015801U,2798796415U);uint n=(q.x^q.y^q.z);uvec3 r=n*uvec3(1597334673U,3812015801U,2798796415U);r^=r>>16;r*=2654435769U;r^=r>>13;return vec3(r)/4294967295.;}
float gr(vec3 i,vec3 f){vec3 g=h3(i)*2.-1.;return dot(g,f);}
float pn(vec3 p){vec3 i=floor(p),f=fract(p),u=f*f*f*(f*(f*6.-15.)+10.);return mix(mix(mix(gr(i,f),gr(i+vec3(1,0,0),f-vec3(1,0,0)),u.x),mix(gr(i+vec3(0,1,0),f-vec3(0,1,0)),gr(i+vec3(1,1,0),f-vec3(1,1,0)),u.x),u.y),mix(mix(gr(i+vec3(0,0,1),f-vec3(0,0,1)),gr(i+vec3(1,0,1),f-vec3(1,0,1)),u.x),mix(gr(i+vec3(0,1,1),f-vec3(0,1,1)),gr(i+vec3(1,1,1),f-vec3(1,1,1)),u.x),u.y),u.z);}
float wo(vec3 p){vec3 i=floor(p),f=fract(p);float d=1.;for(int z=-1;z<=1;z++)for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){vec3 g=vec3(x,y,z),r=g+h3(i+g)-f;d=min(d,dot(r,r));}return 1.-sqrt(d);}
float rm(float v,float a,float b,float c,float d){return c+(clamp(v,min(a,b),max(a,b))-a)/(b-a)*(d-c);}
const float B0=900.,B1=2500.,YR=6371000.;
float yuk(vec3 p){return length(p+vec3(0,YR,0))-YR;}
float yog(vec3 p,bool ince){
  float h=(yuk(p)-B0)/(B1-B0);if(h<0.||h>1.)return 0.;
  vec3 q=p*vec3(1,1,1)/1000.;q.xz+=vec2(7.3,2.1);
  float ort=pn(vec3(q.xz*.16,3.7))*.9+pn(vec3(q.xz*.41,9.2))*.55;            // hangi bölgede bulut var
  float ku=smoothstep(-.13,.34,ort);if(ku<=0.)return 0.;
  float tep=mix(.25,1.,ku);float hg=smoothstep(0.,.07,h)*(1.-smoothstep(tep*.55,tep,h));
  float a=pn(q*1.35)*.5+pn(q*2.9)*.27+pn(q*6.1)*.13;float w=wo(q*1.9)*.6+wo(q*4.1)*.28+wo(q*8.7)*.12;
  float d=rm(a*.5+.5+w*.38-.30,1.-ku*.86,1.,0.,1.)*hg;if(d<=0.)return 0.;
  if(ince){float e=wo(q*13.+a)*.62+wo(q*27.)*.28+wo(q*55.)*.10;d=rm(d,mix(e,1.-e,clamp(h*3.,0.,1.))*.27,1.,0.,1.);d*=smoothstep(0.,.075,d);}
  return max(d,0.)*mix(.55,1.35,h);}
float hg(float c,float g){return (1.-g*g)/(4.*PI*pow(1.+g*g-2.*g*c,1.5));}
const vec3 bR=vec3(5.8e-6,13.0e-6,31.5e-6),bO=vec3(.65e-6,1.88e-6,.085e-6);const float bM=4.2e-6;
vec2 kure(vec3 o,vec3 d,float r){float b=dot(o,d),c=dot(o,o)-r*r,h=b*b-c;if(h<0.)return vec2(1e9,-1e9);h=sqrt(h);return vec2(-b-h,-b+h);}
void hava(vec3 d,float uz,out vec3 I,out vec3 T){
  vec3 o=vec3(0,YR+30.,0);float t1=min(kure(o,d,YR+80000.).y,uz);const int N=28;float dt=t1/float(N);vec3 od=vec3(0);vec3 sR=vec3(0),sM=vec3(0);float c=dot(d,G);float pR=3./(16.*PI)*(1.+c*c),pM=hg(c,.76);
  for(int i=0;i<N;i++){vec3 p=o+d*(float(i)+.5)*dt;float h=length(p)-YR;vec3 r=vec3(exp(-h/8000.),exp(-h/1300.),max(0.,1.-abs(h-25000.)/15000.))*dt;od+=r;float t2=kure(p,G,YR+80000.).y,d2=t2/8.;vec3 o2=vec3(0);for(int j=0;j<8;j++){float hh=length(p+G*(float(j)+.5)*d2)-YR;o2+=vec3(exp(-hh/8000.),exp(-hh/1300.),max(0.,1.-abs(hh-25000.)/15000.))*d2;}
    vec3 t=exp(-(bR*(od.x+o2.x)+bM*1.1*(od.y+o2.y)+bO*(od.z+o2.z)));sR+=t*r.x;sM+=t*r.y;}
  T=exp(-(bR*od.x+bM*1.1*od.y+bO*od.z));vec3 cok=vec3(.030,.052,.088)*(1.-T);                      // çoklu saçılma payı
  I=22.*(sR*bR*pR+sM*bM*pM)+cok*1.9;float yk=1.-T.b;float l=dot(I,vec3(.25,.6,.15));I=mix(I,l*vec3(.90,1.0,1.10)*1.06,.86*yk*yk);}   // ufukta çoklu saçılma rengi beyazlatır
float hs(vec2 p){return fract(sin(dot(p,vec2(12.9898,78.233)))*43758.5453);}
void main(){
  vec2 u=gl_FragCoord.xy/R;float az=(u.x-.5)*2.*PI,el=u.y*u.y*.5*PI*.55+u.y*.5*PI*.45;               // ufka yakın satırlar daha sık
  vec3 d=vec3(sin(az)*cos(el),sin(el),-cos(az)*cos(el));vec3 I,T;hava(d,1e9,I,T);
  vec3 col=I;vec3 gun=22.*vec3(1.,.95,.87)*.29;                                                      // bulutlara düşen güneş
  float yy=max(d.y,.004);vec2 a=kure(vec3(0,YR,0),d,YR+B0),b=kure(vec3(0,YR,0),d,YR+B1);float t0=a.y,t1=min(b.y,t0+9000.);
  if(t0<75000.){
    const int N=150;float dt=(t1-t0)/float(N);float t=t0+dt*hs(gl_FragCoord.xy);float Tr=1.;vec3 L=vec3(0);float c=dot(d,G);float faz=mix(hg(c,.62),hg(c,-.18),.42)+.02;float uzak=0.,ag=0.;
    vec3 ust=vec3(.36,.52,.80)*1.05,alt=vec3(.40,.47,.50)*.62;
    for(int i=0;i<N;i++){if(Tr<.012)break;vec3 p=d*t;float s=yog(p,true);
      if(s>0.){float od=0.,ds=26.;vec3 q=p;for(int j=0;j<7;j++){q+=G*ds;od+=yog(q,j<3)*ds;ds*=1.62;}
        float k=.030;float be=exp(-od*k)+.42*exp(-od*k*.26)+.14*exp(-od*k*.07);float toz=1.-.62*exp(-s*26.);float h=(yuk(p)-B0)/(B1-B0);
        vec3 sc=gun*be*faz*4.6*toz+mix(alt,ust,smoothstep(0.,.75,h))*(.45+.55*h);float ex=exp(-s*k*dt);L+=Tr*(1.-ex)*sc;uzak+=t*Tr*(1.-ex);ag+=Tr*(1.-ex);Tr*=ex;}
      t+=dt;}
    if(ag>.001){uzak/=ag;vec3 I2,T2;hava(d,uzak,I2,T2);float pus=1.-exp(-uzak/26000.);vec3 bl=mix(L/ag*T2+I2*.55,I,pus);col=mix(col,bl,ag);}
  }
  float mu=dot(d,G);col+=vec3(1.,.86,.66)*(pow(max(mu,0.),900.)*.8+pow(max(mu,0.),60.)*.10);
  col*=1.02;vec3 e=clamp(col*.5,0.,1.);e=mix(e*12.92,1.055*pow(e,vec3(1./2.4))-.055,step(.0031308,e));
  o=vec4(e+(hs(gl_FragCoord.xy+3.1)+hs(gl_FragCoord.xy+7.7)-1.)/255.,1);}`;
const g = [-.68,.60,.16], l = Math.hypot(...g);
await pisir({ fs, w: EN, h: EN / 4, uni: { G: g.map(v => v / l) }, q: .86, cikti: `${O}/gok.${process.env.UZ || 'webp'}`, karo: 192 });
await kapat();
