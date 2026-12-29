// Bütün parçaların paylaştığı ölçüler, ışık ve su matematiği. Aynı formül hem işlemcide (yükseklik) hem ekran kartında (GLSL) durur.
import * as T from 'three';
export const GUN = new T.Vector3(-.68,.60,.16).normalize();
export const ALAN = { x0: -130, z0: -190, w: 260 };          // yükseklik resminin kapladığı kare (m)
export const U = {                                            // ortak değişkenler
  zaman: { value: 0 }, gun: { value: GUN }, gunRenk: { value: new T.Color(1, .925, .80).multiplyScalar(4.6) }, yuk: { value: null }, alan: { value: new T.Vector4(ALAN.x0, ALAN.z0, 1 / ALAN.w, 0) },
  tSu: { value: null }, tKopuk: { value: null }, tIsik: { value: null }, tGok: { value: null }, pusK: { value: 1 / 5200 }, gokG: { value: 1.0 }, tTemas: { value: null }, tUzakG: { value: null }, uzakK: { value: new T.Vector4(-100, -45, 1 / 200, 1 / 110) }, ayak: { value: new T.Vector4(0, 0, 0, 0) }, ates: { value: new T.Vector4(2.45, 2.75, .62, 1) }, bal1: { value: new T.Vector4(0, 0, 99, 0) }, bal2: { value: new T.Vector4(0, 0, 99, 0) }, temasK: { value: new T.Vector4(-26, -14, 1 / 44, 0) },
};
// gürültü (işlemci)
const h2 = (x, y) => { let n = Math.imul(x, 1597334673) ^ Math.imul(y, 3812015801 | 0); n = Math.imul(n ^ (n >>> 15), 2654435769 | 0); n ^= n >>> 13; n = Math.imul(n, 1540483477); return ((n ^ (n >>> 15)) >>> 0) / 4294967295; };
export const gur = (x, y) => { const i = Math.floor(x), j = Math.floor(y), f = x - i, g = y - j, u = f * f * (3 - 2 * f), v = g * g * (3 - 2 * g); return (h2(i, j) * (1 - u) + h2(i + 1, j) * u) * (1 - v) + (h2(i, j + 1) * (1 - u) + h2(i + 1, j + 1) * u) * v; };
export const fbm = (x, y, n = 5) => { let a = .5, r = 0; for (let i = 0; i < n; i++) { r += a * (gur(x, y) * 2 - 1); x = x * 2.03 + 17.1; y = y * 2.03 + 9.7; a *= .5; } return r; };
export const ss = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
export const kar = (a, b, t) => a + (b - a) * t;
export const rast = s => () => { s |= 0; s = s + 0x6D2B79F5 | 0; let t = Math.imul(s ^ s >>> 15, 1 | s); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
// kıyı çizgisi: z = kiyi(x); denize doğru −z
export const kiyi = x => 1.6 * Math.sin(x * .055 + .6) + .9 * Math.sin(x * .15 + 2.) - Math.pow(Math.abs(x - 6) / 58, 2.3) * 15;
export function yukseklik(x, z) {
  const s = kiyi(x) - z; let h;                                // s > 0 deniz
  if (s < 0) { const k = -s; h = .078 * Math.min(k, 9) + .55 * ss(7, 20, k) + 1.7 * ss(16, 46, k) + fbm(x * .11, z * .11, 4) * .55 * ss(5, 16, k) + fbm(x * .5, z * .5, 3) * .05 * ss(2, 8, k); }
  else { h = -(.072 * Math.min(s, 9) + .55 * ss(7, 26, s) + 1.5 * ss(24, 60, s) + 3.8 * ss(55, 120, s) + 9 * ss(110, 180, s)); h += (.30 * Math.sin(s * .21 - 1.2 + fbm(x * .04, z * .04, 3) * 3) * ss(6, 16, s) * (1 - ss(40, 60, s))) + fbm(x * .07, z * .07, 4) * .9 * ss(10, 40, s); }
  return h;
}
export function yukResmi(N = 1024) {
  const a = new Float32Array(N * N); for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) a[j * N + i] = yukseklik(ALAN.x0 + (i + .5) / N * ALAN.w, ALAN.z0 + (j + .5) / N * ALAN.w);
  const b = new Uint16Array(N * N); for (let i = 0; i < a.length; i++) b[i] = T.DataUtils.toHalfFloat(a[i]); const t = new T.DataTexture(b, N, N, T.RedFormat, T.HalfFloatType); t.minFilter = t.magFilter = T.LinearFilter; t.needsUpdate = true; return t;
}
export const G_ORTAK = /* glsl */`
uniform float zaman; uniform vec3 gun; uniform vec3 gunRenk; uniform sampler2D yuk; uniform vec4 alan; uniform sampler2D tGok; uniform float pusK; uniform float gokG;
float zemin(vec2 p){vec2 u=(p-alan.xy)*alan.z;if(u.x<0.||u.y<0.||u.x>1.||u.y>1.)return -14.;return texture2D(yuk,u).r;}
float hsh(vec2 p){p=fract(p*vec2(123.34,456.21));p+=dot(p,p+45.32);return fract(p.x*p.y);}
float gz(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(hsh(i),hsh(i+vec2(1,0)),f.x),mix(hsh(i+vec2(0,1)),hsh(i+vec2(1,1)),f.x),f.y);}
// gökyüzü resmi: ufka yakın satırlar daha sık (gok.mjs ile aynı eğri)
vec3 gokRenk(vec3 d,float lod){float el=asin(clamp(d.y,0.,1.));float k=el/1.5707963;float v=(-.45+sqrt(.2025+2.2*k))/1.1;vec2 u=vec2(atan(d.x,-d.z)/6.2831853+.5,clamp(v,.010,.998));
  vec3 c=textureLod(tGok,u,lod).rgb*2.;float l=dot(c,vec3(.2126,.7152,.0722));return max(mix(vec3(l),c,1.22),0.);}
vec3 pus(vec3 c,vec3 wp){vec3 e=wp-cameraPosition;float m=length(e);float a=1.-exp(-m*pusK*(1.+m*pusK*.6));vec3 d=e/m;d.y=max(d.y,.012);d=normalize(d);vec3 g=gokRenk(d,5.)*gokG;return mix(c,g,clamp(a,0.,1.));}
`;
// kıyı dalgası: x = su yüzü yüksekliği, y = kıyı köpüğü (0–1), z = kabarma evresi. p dünya xz
export const G_DALGA = /* glsl */`
const float EGIM=.074,TT=7.4;uniform vec4 bal1,bal2;
float halka(vec2 p,vec4 b){float r=distance(p,b.xy);return b.w*exp(-b.z*.75)*exp(-pow((r-1.5-b.z*4.2)/1.7,2.))*.55*min(b.z*3.,1.);}
float kabar(vec2 p){float a=zaman/TT+gz(p.xx*.045)*.55+gz(p.xx*.13+7.)*.16;float f=fract(a),n=floor(a);float g=.62+.38*fract(sin(n*12.98)*43758.5);return g*(f<.30?sin(f/.30*1.5708):.5+.5*cos((f-.30)/.70*3.14159));}      // hızlı çıkış, yavaş dönüş
float kabarY(vec2 p){return -.035+.27*kabar(p);}
vec3 dalga(vec2 p,out float kop){
  float h=zemin(p),D=max(-h,0.);float acik=clamp(D/3.2,0.,1.);
  float y=0.;kop=0.;
  // açık deniz ölü dalgaları
  vec2 d1=normalize(vec2(.25,1.)),d2=normalize(vec2(-.35,1.)),d3=normalize(vec2(.8,.7)),d4=normalize(vec2(-.9,.5));
  float a1=dot(p,d1)*.42-zaman*1.35,a2=dot(p,d2)*.63-zaman*1.75,a3=dot(p,d3)*1.05-zaman*2.35,a4=dot(p,d4)*1.7-zaman*2.9;
  y+=acik*(.13*sin(a1)+.062*sin(a2+.6)+.026*sin(a3)+.010*sin(a4));
  // kıyıya yürüyen dalgalar
  float s=D/EGIM;float ev=2.*sqrt((s+.35)/(9.8*EGIM))/TT+zaman/TT+gz(p.xx*.045)*.55+gz(p.xx*.13+7.)*.16-.10;float f=fract(ev),n=floor(ev+.5);float g=.62+.38*fract(sin(n*12.98)*43758.5);
  float par=.55+.75*gz(vec2(p.x*.11+n*3.7,n*1.7));                                                   // tepe kıyı boyunca eşit değil
  float yak=(1.-smoothstep(1.1,2.6,D))*smoothstep(.0,.16,D);float kes=mix(5.,13.,1.-smoothstep(.3,1.1,D));
  float tepe=exp(-pow((f<.5?f:f-1.)*kes*(f<.5?.75:1.5),2.));y+=yak*tepe*.40*g*par*mix(.55,1.,smoothstep(.1,.55,D));
  float kir=(1.-smoothstep(.55,.95,D*(1.6-par*.6)));                                                  // kırıldığı yer
  kop+=kir*smoothstep(0.,.02,D)*(tepe*1.15*g*par+exp(-f*4.6)*.85*g*step(f,.96));
  float kb=kabarY(p);float kara=1.-smoothstep(.0,.30,D);y=mix(y,max(kb,y*.25),kara);
  y+=(halka(p,bal1)+halka(p,bal2))*(1.-kara);return vec3(y,h,kara);}
`;
export function doku(url, srgb, tekrar = true, an = 8) { return new Promise((ok, no) => new T.TextureLoader().load(url, t => { t.colorSpace = srgb ? T.SRGBColorSpace : T.NoColorSpace; if (tekrar) t.wrapS = t.wrapT = T.RepeatWrapping; t.anisotropy = an; ok(t); }, undefined, no)); }
