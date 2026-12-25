// Gölgelendiriciyi derlemeden dene (25 Aralık 2026): paketlenmiş son önizleme yerelde açılır, seçilen .shader dosyaları çalışma klasöründeki
// hâliyle GLSL'e çevrilip çalışan oyunun içine takılır. Unity derlemesi (~40 dk) beklemeden aynı adada, aynı kamerayla görülür.
// Kullanım: PAKET=<pack.sh çıktısı> PW=… CHROME=… node tools/preview/canli.cjs "Ground=_RippleStrength,Water=_SpecStrength" "dbg tp -84 -14 215;wait 2000;shot kum"
//   Ad=_Ozellik  : Pofi<Ad>.shader, derlenmiş GLSL içinde yalnız onda geçen özellikle tanınır ("-" = yama yok).
//   Komutlar     : dbg <PofiDebug> · wait ms · dokun x y · bas x y x2 y2 (kolu tut) · birak · shot ad · fps · js <ifade>.  Ortam: W H DPR, CIK (çıktı klasörü), DOKU="_Ad=dosya.png:srgb,…" (yalnız bir gölgelendiriciye: "Leaf_BaseMap=…"), DEGER="_Ad=1 2 3 4;…", BAS (giriş komutları).
// Çeviri sınırı: kodda tamsayı/ondalık ve boyut uyumu GLSL kadar sıkı yazılır (float3 x = 0 yerine float3(0,0,0); pow(v, float3(…))).
const http = require('http'), fs = require('fs'), path = require('path'); const K = path.resolve(process.env.PAKET), SH = path.resolve(__dirname, '../../Assets/_Pofi/Resources/Shaders');
const oku = f => fs.readFileSync(path.join(SH, f), 'utf8');
function ac(s, g = new Set()) { return s.replace(/^[ \t]*#include\s+"([^"]+)".*$/gm, (_, f) => { if (f.startsWith('Packages/')) return ''; if (g.has(f)) return ''; g.add(f); return ac(oku(f), g); }); }
const sayi = s => s.split('\n').map(l => /^\s*#/.test(l) ? l : l.replace(/for\s*\([^)]*\)|\bint\d?\b[^;]*;|\[[^\]]*\]|(?<![\w.])(\d+)(?![\w.])/g, (m, d, i) => d === undefined ? m : /[eE][-+]$/.test(l.slice(0, i)) && /\d/.test(l[i - 3] || '') ? m : d + '.0')).join('\n');
function cevir(ad) {
  let t = oku('Pofi' + ad + '.shader'); if ((process.env.EKAG || '').startsWith(ad + ':')) t = t.replace(/TransformObjectToWorld\((v\.positionOS\.xyz)\)/, '$1').replace(/TransformObjectToWorldNormal\((v\.normalOS)\)/, '$1'); const oz = {}; for (const m of t.slice(0, t.indexOf('SubShader')).matchAll(/^\s*(?:\[[^\]]*\]\s*)*(_\w+)\s*\("[^"]*",\s*([^)]*(?:\([^)]*\))?)\)\s*=\s*(\([^)]*\)|[-\d.]+|"[^"]*")/gm)) oz[m[1]] = { tur: m[2], v: m[3].startsWith('"') ? m[3] : m[3].replace(/[()]/g, '').split(',').map(Number) };
  const hi = t.indexOf('HLSLINCLUDE'), hp = t.indexOf('HLSLPROGRAM'); let h = (hi >= 0 ? t.slice(hi + 11, t.indexOf('ENDHLSL', hi)) : '') + '\n' + t.slice(hp + 11, t.indexOf('ENDHLSL', hp)); h = ac(h).replace(/UNITY_VERTEX_INPUT_INSTANCE_ID|UNITY_SETUP_INSTANCE_ID\([^)]*\);?|UNITY_TRANSFER_INSTANCE_ID\([^)]*\);?/g, '').replace(/UNITY_MATRIX_M\._m(\d)(\d)/g, '_O2W[$2][$1]').replace(/TRANSFORM_TEX\(([^,]+),\s*(\w+)\)/g, '(($1)*$2_ST.xy+$2_ST.zw)').replace(/,\s*half face\s*:\s*VFACE/, '').replace(/\bface\b/g, '(gl_FrontFacing?1.0:-1.0)').replace(/^\s*#pragma.*$/gm, ''); const U = [], D = [];
  const al = (blok) => { for (const m of blok.replace(/\/\/.*$/gm, '').matchAll(/\b(float|half)([234]?)\s+(_[\w\s,\[\]]+);/g)) for (const n of m[3].split(',')) U.push([n.trim(), m[2] ? 'vec' + m[2] : 'float']); };
  h = h.replace(/CBUFFER_START\(\w+\)([\s\S]*?)CBUFFER_END/g, (_, b) => { al(b); return ''; });
  h = h.replace(/TEXTURE(2D|CUBE)\((\w+)\);\s*(?:SAMPLER\(\w+\);)?/g, (_, c, n) => { D.push([n, c === '2D' ? 'sampler2D' : 'samplerCube']); return ''; }).replace(/SAMPLER\(\w+\);/g, '');
  const yapi = {}; h = h.replace(/struct (Attributes|Varyings)\s*\{([\s\S]*?)\};/g, (_, n, b) => { const L = [...b.replace(/\/\/.*$/gm, '').matchAll(/(?:nointerpolation\s+|centroid\s+)?(\w+)\s+(\w+)\s*:\s*(\w+)\s*;/g)].map(m => [m[1], m[2], m[3]]); yapi[n] = L; return `struct ${n} { ${L.map(l => `${l[0]} ${l[1]};`).join(' ')} };`; });
  let der = 0; h = h.split('\n').map(l => { if (der === 0) { const z = l.match(/^\s*(float|half)([234]?)\s+(_\w+)(\[\d+\])\s*;/); if (z) { U.push([z[3], z[2] ? 'vec' + z[2] : 'float', z[4]]); return ''; } const m = l.match(/^\s*(?:uniform\s+)?(float|half)([234]?)\s+(_\w+(?:\s*,\s*_\w+)*)\s*;/); if (m) { for (const n of m[3].split(',')) U.push([n.trim(), m[2] ? 'vec' + m[2] : 'float']); return ''; } } der += (l.match(/\{/g) || []).length - (l.match(/\}/g) || []).length; return l; }).join('\n');
  h = h.replace(/\[(unroll|branch|loop|flatten)(\([^)]*\))?\]/g, '').replace(/static const/g, 'const').replace(/\)\s*:\s*SV_Target\w*/g, ')').replace(/\b(\d+\.?\d*)[fh]\b/g, '$1'); h = sayi(h).replace(/\b(float|half)([234])\s+(\w+)\s*=\s*([\d.]+)\s*([;,])/g, '$1$2 $3 = $1$2($4)$5');
  return { ad, oz, U, D, yapi, govde: h };
}
const TUR = { float: 'float', half: 'float', float2: 'vec2', half2: 'vec2', float3: 'vec3', half3: 'vec3', float4: 'vec4', half4: 'vec4' };
const SIM = `
#define float2 vec2
#define float3 vec3
#define float4 vec4
#define half2 vec2
#define half3 vec3
#define half4 vec4
#define half float
#define float2x2 mat2
#define float3x3 mat3
#define lerp mix
#define frac fract
#define saturate(x) clamp((x),0.0,1.0)
#define atan2(a,b) atan((a),(b))
#define ddx dFdx
#define ddy dFdy
#define fmod(a,b) ((a)-(b)*trunc((a)/(b)))
#define rsqrt inversesqrt
#define clip(x) {if((x)<0.0)discard;}
#define SAMPLE_TEXTURE2D(t,s,u) texture(t,u)
#define SAMPLE_TEXTURE2D_LOD(t,s,u,l) textureLod(t,u,l)
#define SAMPLE_TEXTURE2D_BIAS(t,s,u,b) texture(t,u,b)
#define SAMPLE_TEXTURE2D_GRAD(t,s,u,a,b) textureGrad(t,u,a,b)
#define SAMPLE_TEXTURECUBE(t,s,u) texture(t,u)
#define SAMPLE_TEXTURECUBE_LOD(t,s,u,l) textureLod(t,u,l)
#define UNITY_BRANCH
#define MixFog(c,f) (c)
#define ComputeFogFactor(z) 0.0
#define GetWorldSpaceViewDir(w) (_WorldSpaceCameraPos-(w))
#define GetOddNegativeScale() 1.0
`;
// tarayıcıda çalışan yama
function takac(Y, doku, deger, SIM, TUR) {
  const P = WebGL2RenderingContext.prototype, o = {}; for (const n of ['shaderSource', 'linkProgram', 'useProgram', 'attachShader']) o[n] = P[n]; const kay = new WeakMap(), prog = new Map(), resim = {}; window.__yama = [];
  for (const [n, d] of Object.entries(doku)) { if (d.ham) { const b = atob(d.ham), u = new Uint8Array(b.length); for (let i = 0; i < u.length; i++) u[i] = b.charCodeAt(i); resim[n] = { i: { complete: true }, ...d, f: new Float32Array(u.buffer) }; continue; } const i = new Image(); i.src = d.veri; resim[n] = { i, ...d }; }
  P.shaderSource = function (s, t) { kay.set(s, t); return o.shaderSource.call(this, s, t); }; P.attachShader = function (p, s) { (p.__s ||= []).push(s); return o.attachShader.call(this, p, s); };
  const bas = t => { let ic = 0; return t.slice(0, t.indexOf('void main()')).split('\n').filter(l => { const k = l.trim(); if (/^#if|^#el|^#end|^#def|^#undef/.test(k)) return true; if (ic) { if (k.startsWith('}')) ic = 0; return true; } if (/\{\s*$/.test(k) && !/=/.test(k)) { ic = 1; return true; } return !/^(in|out|centroid|flat|layout)\b|^\w+ u_xlat|^(mediump |highp |lowp )?(vec|ivec|bvec|uvec|float|int|uint|bool)\w*\s+\w+(\[\d+\])?;|^#version|^(const )?\w+ (ImmCB|TempArray)/.test(k); }).join('\n'); };
  function kur(gl, y, vs, fs) {
    const blok = t => { const L = {}; for (const m of t.matchAll(/^.*uniform\s+(\w+)\s*\{[\s\S]*?^\s*\};?.*$/gm)) L[m[1]] = m[0]; return L; };
    const yeni = (t, frag) => {
      let b = bas(t); { const o1 = blok(b), o2 = blok(bas(kay.get(frag ? vs : fs))); for (const n in o2) if (!o1[n]) b += '\n' + o2[n] + '\n'; } const var_ = new Set([...b.matchAll(/^\s*(?:uniform\s+)?(?:mediump |lowp |highp )?\w+\s+(\w+)(?:\[\d+\])?;/gm)].map(m => m[1])); let ek = '', don = '';
      const ist = (n, tur, dizi) => { if (var_.has(n)) return; if (var_.has('Xhlslcc_UnusedX' + n)) { don += `#define ${n} Xhlslcc_UnusedX${n}\n`; return; } ek += `uniform highp ${tur} ${n}${dizi || ''};\n`; var_.add(n); };
      y.U.forEach(([n, k, z]) => ist(n, k, z)); y.D.forEach(([n, k]) => ist(n, k)); ist('_Time', 'vec4'); ist('_WorldSpaceCameraPos', 'vec3'); ist('_MainLightPosition', 'vec4'); ist('_MainLightColor', 'vec4');
      const m4 = n => { if (var_.has('hlslcc_mtx4x4' + n)) return; if (var_.has('Xhlslcc_UnusedXhlslcc_mtx4x4' + n)) don += `#define hlslcc_mtx4x4${n} Xhlslcc_UnusedXhlslcc_mtx4x4${n}\n`; else ek += `uniform highp vec4 hlslcc_mtx4x4${n}[4];\n`; }; m4('unity_MatrixVP'); m4('unity_ObjectToWorld'); m4('unity_WorldToObject');
      const sh = ['unity_SHAr', 'unity_SHAg', 'unity_SHAb', 'unity_SHBr', 'unity_SHBg', 'unity_SHBb', 'unity_SHC']; if (frag) for (const n of sh) if (var_.has('Xhlslcc_UnusedX' + n)) don += `#define ${n} Xhlslcc_UnusedX${n}\n`;
      const golge = frag && var_.has('hlslcc_zcmp_MainLightShadowmapTexture');
      const isik = `
mat4 _m4(vec4 a,vec4 b,vec4 c,vec4 d){return mat4(a,b,c,d);}
vec4 mul(mat4 m,vec4 v){return m*v;} vec3 mul(mat3 m,vec3 v){return m*v;} vec3 mul(vec3 v,mat3 m){return v*m;} vec2 mul(mat2 m,vec2 v){return v*m;}
#define _VP _m4(hlslcc_mtx4x4unity_MatrixVP[0],hlslcc_mtx4x4unity_MatrixVP[1],hlslcc_mtx4x4unity_MatrixVP[2],hlslcc_mtx4x4unity_MatrixVP[3])
#define _O2W _m4(hlslcc_mtx4x4unity_ObjectToWorld[0],hlslcc_mtx4x4unity_ObjectToWorld[1],hlslcc_mtx4x4unity_ObjectToWorld[2],hlslcc_mtx4x4unity_ObjectToWorld[3])
#define _W2O _m4(hlslcc_mtx4x4unity_WorldToObject[0],hlslcc_mtx4x4unity_WorldToObject[1],hlslcc_mtx4x4unity_WorldToObject[2],hlslcc_mtx4x4unity_WorldToObject[3])
vec3 TransformObjectToWorld(vec3 p){return (_O2W*vec4(p,1.0)).xyz;} vec3 TransformObjectToWorldNormal(vec3 n){return normalize(n*mat3(_W2O));} vec3 TransformObjectToWorldDir(vec3 n){return normalize(mat3(_O2W)*n);} vec4 TransformWorldToHClip(vec3 w){return _VP*vec4(w,1.0);} vec4 TransformObjectToHClip(vec3 p){return _VP*vec4(TransformObjectToWorld(p),1.0);}
struct VertexNormalInputs{vec3 tangentWS;vec3 bitangentWS;vec3 normalWS;};VertexNormalInputs GetVertexNormalInputs(vec3 n,vec4 t){VertexNormalInputs r;r.normalWS=TransformObjectToWorldNormal(n);r.tangentWS=TransformObjectToWorldDir(t.xyz);r.bitangentWS=cross(r.normalWS,r.tangentWS)*t.w;return r;}
vec3 UnpackNormalScale(vec4 p,float s){p.a*=p.r;vec2 n=(NORMAL_AG)*2.0-1.0;float z=sqrt(max(0.0,1.0-dot(n,n)));return vec3(n*s,z);}
vec3 GetCameraPositionWS(){return _WorldSpaceCameraPos;}
struct Light{vec3 direction;vec3 color;float distanceAttenuation;float shadowAttenuation;};
Light GetMainLight(){Light l;l.direction=_MainLightPosition.xyz;l.color=_MainLightColor.rgb;l.distanceAttenuation=1.0;l.shadowAttenuation=1.0;return l;}
` + (frag ? (golge ? `
vec4 TransformWorldToShadowCoord(vec3 w){vec3 a=w-_CascadeShadowSplitSpheres0.xyz,b=w-_CascadeShadowSplitSpheres1.xyz;vec4 d=vec4(dot(a,a),dot(b,b),1e9,1e9);int i=d.x<_CascadeShadowSplitSphereRadii.x?0:(d.y<_CascadeShadowSplitSphereRadii.y?1:4);vec4 r=hlslcc_mtx4x4_MainLightWorldToShadow[i*4]*w.x+hlslcc_mtx4x4_MainLightWorldToShadow[i*4+1]*w.y+hlslcc_mtx4x4_MainLightWorldToShadow[i*4+2]*w.z+hlslcc_mtx4x4_MainLightWorldToShadow[i*4+3];return vec4(r.xyz,0.0);}
float MainLightRealtimeShadow(vec4 s){if(s.z<=0.0||s.z>=1.0)return 1.0;float t=0.0;vec2 e=${var_.has('_MainLightShadowmapSize') ? '_MainLightShadowmapSize.xy' : 'vec2(1.0/2048.0)'};for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)t+=textureLod(hlslcc_zcmp_MainLightShadowmapTexture,vec3(s.xy+vec2(float(x),float(y))*e,s.z),0.0)*(2.0-abs(float(x)))*(2.0-abs(float(y)))/16.0;return mix(1.0,t,_MainLightShadowParams.x);}
` : `vec4 TransformWorldToShadowCoord(vec3 w){return vec4(w,0.0);} float MainLightRealtimeShadow(vec4 s){return 1.0;}
`) + `Light GetMainLight(vec4 s){Light l=GetMainLight();l.shadowAttenuation=MainLightRealtimeShadow(s);return l;}
float GetMainLightShadowFade(vec3 w){vec3 d=w-_WorldSpaceCameraPos;return 0.0;}
` + (var_.has('unity_SHAr') || var_.has('Xhlslcc_UnusedXunity_SHAr') ? `vec3 SampleSH(vec3 n){vec4 a=vec4(n,1.0),b=n.xyzz*n.yzzx;return max(vec3(0.0),vec3(dot(unity_SHAr,a),dot(unity_SHAg,a),dot(unity_SHAb,a))+vec3(dot(unity_SHBr,b),dot(unity_SHBg,b),dot(unity_SHBb,b))+unity_SHC.rgb*(n.x*n.x-n.y*n.y));}
` : `vec3 SampleSH(vec3 n){return mix(vec3(.30,.28,.24),vec3(.42,.52,.66),n.y*.5+.5);}
`) : `vec4 TransformWorldToShadowCoord(vec3 w){return vec4(w,0.0);} Light GetMainLight(vec4 s){return GetMainLight();} vec3 SampleSH(vec3 n){return vec3(0.3);}
`);
      const V = y.yapi.Varyings.filter(l => l[2] !== 'SV_POSITION'), nm = l => 'yv_' + l[1], q = l => `${/^(int|uint)/.test(l[0]) ? 'flat ' : ''}`; let gir = '', cik = '';
      if (frag) { gir = V.map(l => `${q(l)}in highp ${TUR[l[0]]} ${nm(l)};`).join('\n') + '\nlayout(location = 0) out highp vec4 SV_Target0;\n'; const pos = y.yapi.Varyings.find(l => l[2] === 'SV_POSITION'); cik = `void main(){Varyings i;i.${pos[1]}=gl_FragCoord;${V.map(l => `i.${l[1]}=${nm(l)};`).join('')}SV_Target0=vec4(frag(i));}`; }
      else { const A = y.yapi.Attributes, an = l => 'in_' + l[2] + (/\d$/.test(l[2]) ? '' : '0'); gir = A.map(l => `in highp ${TUR[l[0]]} ${an(l)};`).join('\n') + '\n' + V.map(l => `${q(l)}out highp ${TUR[l[0]]} ${nm(l)};`).join('\n') + '\n'; const pos = y.yapi.Varyings.find(l => l[2] === 'SV_POSITION'); cik = `void main(){Attributes a;${A.map(l => `a.${l[1]}=${an(l)};`).join('')}Varyings o=vert(a);${V.map(l => `${nm(l)}=o.${l[1]};`).join('')}gl_Position=o.${pos[1]};}`; }
      // hangi işlev hangi aşamada: vert kısmında türev/discard kullanılmaz
      let g = y.govde; const kes = (ad) => { const i = g.search(new RegExp('\\b(half4|float4|Varyings)\\s+' + ad + '\\s*\\(')); let k = g.indexOf('{', i), n = 1, j = k + 1; while (n > 0) { if (g[j] === '{') n++; if (g[j] === '}') n--; j++; } g = g.slice(0, i) + g.slice(j); }; kes(frag ? 'vert' : 'frag'); 
      return '#version 300 es\nprecision highp float;precision highp int;precision highp sampler2D;precision highp sampler2DShadow;precision highp samplerCube;\n' + b.replace(/^#extension.*$/gm, '').replace(/^precision.*$/gm, '') + '\n' + (/\b_BumpMap\b/.test(kay.get(fs)) ? '#define _NORMALMAP 1\n' : '') + '#define NORMAL_AG ' + (/_BumpMap[\s\S]{0,60}\.(ag|wy|xyw)/.test(kay.get(fs)) ? 'p.ag' : 'p.ag') + '\n' + don + ek + gir + (frag ? SIM : SIM.replace(/#define ddx.*/, '#define ddx(x) ((x)*0.0)').replace(/#define ddy.*/, '#define ddy(x) ((x)*0.0)').replace(/#define SAMPLE_TEXTURE2D\(.*/, '#define SAMPLE_TEXTURE2D(t,s,u) textureLod(t,u,0.0)').replace(/#define clip.*/, '#define clip(x)\n#define discard')) + isik + g + '\n' + cik;
    };
    const mk = (tip, t) => { const s = gl.createShader(tip); o.shaderSource.call(gl, s, t); gl.compileShader(s); if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) { const e = gl.getShaderInfoLog(s), L = t.split('\n'); console.log('YAMA HATA ' + y.ad + (tip === gl.VERTEX_SHADER ? ' vert' : ' frag') + '\n' + e.split('\n').slice(0, 9).map(x => { const n = +(x.match(/0:(\d+)/) || [])[1]; return x + (n ? '   >>> ' + (L[n - 1] || '').trim().slice(0, 170) : ''); }).join('\n')); return null; } return s; };
    const v = mk(gl.VERTEX_SHADER, yeni(kay.get(vs), false)), f = mk(gl.FRAGMENT_SHADER, yeni(kay.get(fs), true)); return v && f ? [v, f] : null;
  }
  P.linkProgram = function (p) {
    const s = p.__s || [], vs = s.find(x => /gl_Position/.test(kay.get(x) || '')), fs = s.find(x => x !== vs); let y = null;
    if (vs && fs) { const a = kay.get(vs) + kay.get(fs), f = kay.get(fs); y = Y.find(y => y.im.split('&').every(q => new RegExp('\\b(Xhlslcc_UnusedX)?' + q + '\\b').test(a)) && /SV_Target0/.test(f) && /_MainLight(Position|Color)/.test(f)); if (y) { const n = kur(this, y, vs, fs); if (n) { this.detachShader(p, vs); this.detachShader(p, fs); o.attachShader.call(this, p, n[0]); o.attachShader.call(this, p, n[1]); } else y = null; } }
    const r = o.linkProgram.call(this, p); if (y) { if (!this.getProgramParameter(p, this.LINK_STATUS)) console.log('YAMA BAĞ HATASI ' + y.ad + ' ' + this.getProgramInfoLog(p)); else { prog.set(p, { y, ilk: true, vs, fs }); window.__yama.push(y.ad); } } return r;
  };
  const tex = {}; let suan = null;
  // EKAG=<Ad>:<dosya.ekag>: o gölgelendiricinin çizdiği ağların yerine, dünya konumundaki tek ağ çizilir (derlemesiz biçim denemesi)
  let ekag = window.__ekag || null, ekKare = -1, ekVao = new WeakMap(), ekBuf = null;
  function ekCiz(gl, p, k) {
    if (window.__ekKare === ekKare) return; ekKare = window.__ekKare;      // karede bir kez
    const vao0 = gl.getParameter(gl.VERTEX_ARRAY_BINDING), ab0 = gl.getParameter(gl.ARRAY_BUFFER_BINDING);
    if (!ekBuf) { const b = atob(ekag.veri), u = new Uint8Array(b.length); for (let i = 0; i < u.length; i++) u[i] = b.charCodeAt(i); const [nv, ni] = new Int32Array(u.buffer, 0, 2); ekBuf = { nv, ni, v: gl.createBuffer(), i: gl.createBuffer() }; gl.bindVertexArray(null); gl.bindBuffer(gl.ARRAY_BUFFER, ekBuf.v); gl.bufferData(gl.ARRAY_BUFFER, new Uint8Array(u.buffer, 8, nv * 56), gl.STATIC_DRAW); ekBuf.ix = new Uint8Array(u.buffer.slice(8 + nv * 56)); }
    let va = ekVao.get(p); if (!va) { va = gl.createVertexArray(); ekVao.set(p, va); gl.bindVertexArray(va); gl.bindBuffer(gl.ARRAY_BUFFER, ekBuf.v); gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, ekBuf.i); if (ekBuf.ix) { gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, ekBuf.ix, gl.STATIC_DRAW); ekBuf.ix = null; } for (const [n, b, y] of [['in_POSITION0', 3, 0], ['in_NORMAL0', 3, 12], ['in_TEXCOORD0', 4, 24], ['in_COLOR0', 4, 40]]) { const l = gl.getAttribLocation(p, n); if (l >= 0) { gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l, b, gl.FLOAT, false, 56, y); } } }
    gl.bindVertexArray(va); hamCiz.call(gl, gl.TRIANGLES, ekBuf.ni, gl.UNSIGNED_INT, 0);
    gl.bindVertexArray(vao0); gl.bindBuffer(gl.ARRAY_BUFFER, ab0);
  }
  const hamCiz = P.drawElements; (function say() { window.__ekKare = (window.__ekKare || 0) + 1; requestAnimationFrame(say); })();
  // NESNE=<üçgen sayısı>:<dosya.nesne>:<renk.png>:<normal.png>;…  Toon'un o üçgen sayılı çizimi yeni modelle değişir (konumu, malzemesi aynı; _Yapi = 1)
  const nesne = window.__nesne || [], nesVao = new WeakMap(), gorulen = window.__gorulen = {};
  function nesCiz(gl, p, z) {
    const vao0 = gl.getParameter(gl.VERTEX_ARRAY_BINDING), ab0 = gl.getParameter(gl.ARRAY_BUFFER_BINDING), un0 = gl.getParameter(gl.ACTIVE_TEXTURE);
    if (!z.b) { const q = atob(z.veri), u = new Uint8Array(q.length); for (let i = 0; i < u.length; i++) u[i] = q.charCodeAt(i); const [nv, ni] = new Int32Array(u.buffer, 0, 2); z.b = { ni, v: gl.createBuffer(), i: gl.createBuffer(), ix: new Uint8Array(u.buffer.slice(8 + nv * 56)) }; gl.bindVertexArray(null); gl.bindBuffer(gl.ARRAY_BUFFER, z.b.v); gl.bufferData(gl.ARRAY_BUFFER, new Uint8Array(u.buffer, 8, nv * 56), gl.STATIC_DRAW); z.v = new Map(); }
    let va = z.v.get(p); if (!va) { va = gl.createVertexArray(); z.v.set(p, va); gl.bindVertexArray(va); gl.bindBuffer(gl.ARRAY_BUFFER, z.b.v); gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, z.b.i); if (z.b.ix) { gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, z.b.ix, gl.STATIC_DRAW); z.b.ix = null; } for (const [n, b, y] of [['in_POSITION0', 3, 0], ['in_NORMAL0', 3, 12], ['in_TANGENT0', 4, 24], ['in_TEXCOORD0', 2, 40], ['in_TEXCOORD1', 2, 48]]) { const l = gl.getAttribLocation(p, n); if (l >= 0) { gl.enableVertexAttribArray(l); gl.vertexAttribPointer(l, b, gl.FLOAT, false, 56, y); } } }
    gl.bindVertexArray(va); const eski = [];
    [['_BaseMap', 0], ['_BumpMap', 1]].forEach(([n, i]) => { const l = gl.getUniformLocation(p, n), im = z.im[i]; if (!l || !im.complete) return; const b = gl.getUniform(p, l); gl.activeTexture(gl.TEXTURE0 + b); eski.push([b, gl.getParameter(gl.TEXTURE_BINDING_2D)]); if (!im.tex) { im.tex = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, im.tex); const f = gl.getParameter(gl.UNPACK_FLIP_Y_WEBGL); gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, true); gl.texImage2D(gl.TEXTURE_2D, 0, i ? gl.RGBA8 : gl.SRGB8_ALPHA8, gl.RGBA, gl.UNSIGNED_BYTE, im); gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, f); gl.generateMipmap(gl.TEXTURE_2D); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR); } gl.bindTexture(gl.TEXTURE_2D, im.tex); });
    const ly = gl.getUniformLocation(p, '_Yapi'); if (ly) gl.uniform1f(ly, 1); hamCiz.call(gl, gl.TRIANGLES, z.b.ni, gl.UNSIGNED_INT, 0); if (ly) gl.uniform1f(ly, 0);
    for (const [b, t] of eski) { gl.activeTexture(gl.TEXTURE0 + b); gl.bindTexture(gl.TEXTURE_2D, t); } gl.activeTexture(un0); gl.bindVertexArray(vao0); gl.bindBuffer(gl.ARRAY_BUFFER, ab0);
  }
  for (const z of nesne) z.im = z.im.map(v => { const i = new Image(); i.src = v; return i; });
  for (const n of ['drawElements', 'drawArrays', 'drawElementsInstanced']) { const e = P[n]; P[n] = function (...a) { const k = suan && prog.get(suan); if (!k) return e.apply(this, a); kurY(this, suan, k); if ((nesne.length || kurk) && k.y.ad === 'Toon' && n !== 'drawArrays') { const c = a[1] / 3; const zk = kurk && kurk.l.find(z => z.uc === c); if (zk) { kurkCiz(this, suan, k, zk, a); return; } gorulen[c] = (gorulen[c] || 0) + 1; const z = nesne.find(z => Math.abs(z.uc - c) <= z.uc * 0.002); if (z) { nesCiz(this, suan, z); return; } } if (ekag && ekag.ad === k.y.ad && this.getParameter(this.FRAMEBUFFER_BINDING) !== undefined) { ekCiz(this, suan, k); return; } if (!k.y.karisim) return e.apply(this, a); const g = this, s = [g.BLEND_SRC_RGB, g.BLEND_DST_RGB, g.BLEND_SRC_ALPHA, g.BLEND_DST_ALPHA].map(x => g.getParameter(x)); g.blendFunc(g.ONE, g.ONE_MINUS_SRC_ALPHA); e.apply(g, a); g.blendFuncSeparate(...s); }; }
  // KURK=<üçgen sayısı>:<pet dokuları klasörü/ad>:<kat>:<boy m>:<tel.png>;…  canlı (iskeletli, oynayan) arkadaşın üstüne Pofi/Fur katmanları; renk dokusu da yenilenir
  const kurk = window.__kurk;
  function kurkCiz(gl, p, k, z, a) {
    const un0 = gl.getParameter(gl.ACTIVE_TEXTURE), im = (n, srgb) => { const q = z.im[n]; if (!q) return null; if (!q.i) { q.i = new Image(); q.i.src = q.v; } if (!q.i.complete) return null; if (!q.t) { q.t = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, q.t); const f = gl.getParameter(gl.UNPACK_FLIP_Y_WEBGL), pr = gl.getParameter(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL); gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, true); gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false); gl.texImage2D(gl.TEXTURE_2D, 0, srgb ? gl.SRGB8_ALPHA8 : gl.RGBA8, gl.RGBA, gl.UNSIGNED_BYTE, q.i); gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, f); gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, pr); gl.generateMipmap(gl.TEXTURE_2D); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR); const an = gl.getExtension('EXT_texture_filter_anisotropic'); if (an) gl.texParameterf(gl.TEXTURE_2D, an.TEXTURE_MAX_ANISOTROPY_EXT, 8); } return q.t; };
    gl.activeTexture(gl.TEXTURE0 + 29); const tr = im('renk', true), tk = im('kurk', false), tt = im('tel', false); const lb = gl.getUniformLocation(p, '_BaseMap'), ub = lb ? gl.getUniform(p, lb) : -1; let e0 = null;
    if (tr && ub >= 0) { gl.activeTexture(gl.TEXTURE0 + ub); e0 = gl.getParameter(gl.TEXTURE_BINDING_2D); gl.bindTexture(gl.TEXTURE_2D, tr); } const tn = z.im.nor ? im('nor', false) : null, lbn = tn ? gl.getUniformLocation(p, '_BumpMap') : null, ubn = lbn ? gl.getUniform(p, lbn) : -1; let e1 = null; if (ubn >= 0) { gl.activeTexture(gl.TEXTURE0 + ubn); e1 = gl.getParameter(gl.TEXTURE_BINDING_2D); gl.bindTexture(gl.TEXTURE_2D, tn); const lbs = gl.getUniformLocation(p, '_BumpScale'); if (lbs) gl.uniform1f(lbs, 1); }
    const lt = gl.getUniformLocation(p, '_Tuy'); if (lt) gl.uniform1f(lt, 1); hamCiz.apply(gl, a); if (lt) gl.uniform1f(lt, 0); if (e1 !== null) { gl.activeTexture(gl.TEXTURE0 + ubn); gl.bindTexture(gl.TEXTURE_2D, e1); } if (!z.kat) { if (e0 !== null) { gl.activeTexture(gl.TEXTURE0 + ub); gl.bindTexture(gl.TEXTURE_2D, e0); } gl.activeTexture(un0); return; }
    if (!k.kp && k.kp !== null) { const n = kur(gl, kurk.y, k.vs, k.fs); k.kp = null; if (n) { const q = gl.createProgram(); o.attachShader.call(gl, q, n[0]); o.attachShader.call(gl, q, n[1]); for (let i = 0, m = gl.getProgramParameter(p, gl.ACTIVE_ATTRIBUTES); i < m; i++) { const x = gl.getActiveAttrib(p, i).name; gl.bindAttribLocation(q, gl.getAttribLocation(p, x), x); } o.linkProgram.call(gl, q); if (!gl.getProgramParameter(q, gl.LINK_STATUS)) console.log('YAMA BAĞ HATASI Fur ' + gl.getProgramInfoLog(q)); else { k.kp = q; k.ku = []; for (let i = 0, m = gl.getProgramParameter(q, gl.ACTIVE_UNIFORMS); i < m; i++) { const x = gl.getActiveUniform(q, i), ad = x.name.replace('[0]', ''); for (let j = 0; j < x.size; j++) { const y = x.size > 1 || x.name.endsWith('[0]') ? ad + '[' + j + ']' : ad, lq = gl.getUniformLocation(q, y), lp = gl.getUniformLocation(p, y); if (lq) k.ku.push([y, x.type, lq, lp]); } } for (let i = 0, m = gl.getProgramParameter(q, gl.ACTIVE_UNIFORM_BLOCKS); i < m; i++) { const x = gl.getActiveUniformBlockName(q, i), j = gl.getUniformBlockIndex(p, x); if (j < 4e9) gl.uniformBlockBinding(q, i, gl.getActiveUniformBlockParameter(p, j, gl.UNIFORM_BLOCK_BINDING)); } window.__yama.push('Fur ' + k.ku.filter(u => !u[3]).map(u => u[0]).join(' ')); } } }
    if (k.kp && tk && tt && tr) {
      const V = k.ku.map(u => u[3] ? gl.getUniform(p, u[3]) : null), oz = Object.fromEntries(Object.entries(kurk.y.oz).map(([n, v]) => [n, v.v])); o.useProgram.call(gl, k.kp); const birim = { _KurkMap: [30, tk], _PofiTel: [31, tt] }; let kat = null;
      k.ku.forEach(([n, t, l], i) => { if (birim[n]) { gl.uniform1i(l, birim[n][0]); gl.activeTexture(gl.TEXTURE0 + birim[n][0]); gl.bindTexture(gl.TEXTURE_2D, birim[n][1]); return; } if (n === '_Kat') { kat = l; return; } let v = window.__deger['Fur' + n] ?? (n === '_Boy' ? [z.boy] : V[i] ?? oz[n]); if (v === null || v === undefined) return; if (t === gl.FLOAT) gl.uniform1f(l, v.length ? v[0] : v); else if (t === gl.FLOAT_VEC2) gl.uniform2fv(l, v); else if (t === gl.FLOAT_VEC3) gl.uniform3fv(l, v.slice(0, 3)); else if (t === gl.FLOAT_VEC4) gl.uniform4fv(l, v); else if (t === gl.FLOAT_MAT4) gl.uniformMatrix4fv(l, false, v); else gl.uniform1i(l, v); });
      const bl = gl.isEnabled(gl.BLEND), s = [gl.BLEND_SRC_RGB, gl.BLEND_DST_RGB, gl.BLEND_SRC_ALPHA, gl.BLEND_DST_ALPHA].map(x => gl.getParameter(x)); gl.enable(gl.BLEND); gl.blendFunc(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA);
      for (let i = 1; i <= z.kat; i++) { if (kat) gl.uniform1f(kat, i / z.kat); hamCiz.apply(gl, a); } gl.blendFuncSeparate(...s); if (!bl) gl.disable(gl.BLEND); o.useProgram.call(gl, p);
    }
    if (e0 !== null) { gl.activeTexture(gl.TEXTURE0 + ub); gl.bindTexture(gl.TEXTURE_2D, e0); } gl.activeTexture(un0);
  }
  P.useProgram = function (p) {
    suan = p; return o.useProgram.call(this, p);
  };
  function kurY(gl, p, k) {
    if (k.ilk) { k.ilk = false; k.b = []; for (const [n, tur] of k.y.U) { const v = window.__deger[n] || deger[n] || (k.y.oz[n] && Array.isArray(k.y.oz[n].v) ? k.y.oz[n].v : null), l = gl.getUniformLocation(p, n); if (l && v && !k.y.asil.includes(n)) { k.b.push([n, l, tur]); } } k.t = []; for (const [n] of k.y.D) { const g = resim[k.y.ad + n] ? k.y.ad + n : n; if (!resim[g]) continue; const l = gl.getUniformLocation(p, n); if (l) k.t.push([g, 0, l]); } k.t.forEach((t, i) => t[1] = 32 - k.t.length + i); { let c = 0; const N = gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS); for (let i = 0; i < N; i++) { const t = gl.getActiveUniform(p, i).type; if (t === 0x8B5E || t === 0x8B62 || t === 0x8B60 || t === 0x8DC1) c++; } (window.__ornek = window.__ornek || {})[k.y.ad] = Math.max(c, window.__ornek[k.y.ad] || 0); } }
    for (const [n, l, tur] of k.b) { const v = window.__deger[n] || deger[n] || k.y.oz[n].v; if (tur === 'float') gl.uniform1f(l, v[0]); else if (tur === 'vec2') gl.uniform2f(l, v[0], v[1]); else if (tur === 'vec3') gl.uniform3f(l, v[0], v[1], v[2]); else gl.uniform4f(l, v[0], v[1], v[2], v[3] ?? 1); }
    if (k.t.length) { const a = gl.getParameter(gl.ACTIVE_TEXTURE); for (const [n, u, l] of k.t) { gl.uniform1i(l, u); gl.activeTexture(gl.TEXTURE0 + u); if (!tex[n]) { const q = resim[n]; if (!q.i.complete) continue; tex[n] = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, tex[n]); const f = gl.getParameter(gl.UNPACK_FLIP_Y_WEBGL), pr = gl.getParameter(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL), pb = gl.getParameter(gl.PIXEL_UNPACK_BUFFER_BINDING); if (pb) gl.bindBuffer(gl.PIXEL_UNPACK_BUFFER, null); gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, true); gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false); for (const n of ['ROW_LENGTH', 'SKIP_ROWS', 'SKIP_PIXELS', 'IMAGE_HEIGHT', 'SKIP_IMAGES']) gl.pixelStorei(gl['UNPACK_' + n], 0); gl.getError(); if (q.f) { gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, false); gl.pixelStorei(gl.UNPACK_ALIGNMENT, 4); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RG16F, q.w, q.h, 0, gl.RG, gl.FLOAT, q.f); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE); } else gl.texImage2D(gl.TEXTURE_2D, 0, q.srgb ? gl.SRGB8_ALPHA8 : gl.RGBA8, gl.RGBA, gl.UNSIGNED_BYTE, q.i); if (!q.f) { gl.generateMipmap(gl.TEXTURE_2D); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR); } const an = gl.getExtension('EXT_texture_filter_anisotropic'); if (an) gl.texParameterf(gl.TEXTURE_2D, an.TEXTURE_MAX_ANISOTROPY_EXT, 6); if (q.kis) { gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE); } { const e = gl.getError(); if (e) console.log('YAMA DOKU HATASI ' + n + ' ' + e); } gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, f); gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, pr); if (pb) gl.bindBuffer(gl.PIXEL_UNPACK_BUFFER, pb); } gl.bindTexture(gl.TEXTURE_2D, tex[n]); } gl.activeTexture(a); }
  }
}
const tip = { '.html': 'text/html', '.js': 'text/javascript', '.wasm': 'application/wasm', '.json': 'application/json', '.jpg': 'image/jpeg', '.png': 'image/png' };
const sv = http.createServer((q, r) => { const f = path.join(K, decodeURIComponent(q.url.split('?')[0])); if (!f.startsWith(K) || !fs.existsSync(f) || fs.statSync(f).isDirectory()) { r.writeHead(404); return r.end(); } r.writeHead(200, { 'content-type': tip[path.extname(f)] || 'application/octet-stream', 'content-length': fs.statSync(f).size }); fs.createReadStream(f).pipe(r); }).listen(0, '127.0.0.1', async () => {
  const CIK = process.env.CIK || '.'; fs.mkdirSync(CIK, { recursive: true }); const Y = (process.argv[2] || '-') === '-' ? [] : process.argv[2].split(',').map(x => { const [a, im] = x.split('='), y = cevir(a); return { ...y, im, asil: [], karisim: /Blend One OneMinusSrcAlpha/.test(oku('Pofi' + a + '.shader')) ? 1 : 0 }; });
  const doku = {}; for (const x of (process.env.DOKU || '').split(',').filter(Boolean)) { const [n, r] = x.split('='), [f, ...b] = r.split(':'); if (f.endsWith('.rg32f')) { const [w, h] = b[0].split('x').map(Number); doku[n] = { w, h, ham: fs.readFileSync(f).toString('base64') }; continue; } doku[n] = { srgb: b.includes('srgb'), kis: b.includes('kis'), veri: `data:image/${path.extname(f).slice(1)};base64,` + fs.readFileSync(f).toString('base64') }; }
  const deger = {}; for (const x of (process.env.DEGER || '').split(';').filter(Boolean)) { const [n, v] = x.split('='); deger[n.trim()] = v.trim().split(/\s+/).map(Number); }
  const { chromium } = require(process.env.PW || 'playwright'); const b = await chromium.launch({ executablePath: process.env.CHROME || undefined, args: ['--use-angle=metal', '--enable-gpu', '--ignore-gpu-blocklist', '--mute-audio'] }); const p = await b.newPage({ viewport: { width: +(process.env.W || 844), height: +(process.env.H || 390) }, deviceScaleFactor: +(process.env.DPR || 2) });
  p.on('console', m => { const t = m.text(); if (t.startsWith('YAMA') || (process.env.LOG && t.includes('PofiDebug'))) console.log(t.slice(0, 1800)); }); p.on('pageerror', e => console.log('HATA', String(e).slice(0, 300)));
  if (process.env.NESNE) { const b = f => fs.readFileSync(f).toString('base64'); await p.addInitScript(`window.__nesne=${JSON.stringify(process.env.NESNE.split(';').filter(Boolean).map(x => { const [uc, d, ...r] = x.split(':'); return { uc: +uc, veri: b(d), im: r.map(q => 'data:image/png;base64,' + b(q)) }; }))}`); }
  if (process.env.KURK) { const b = f => 'data:image/png;base64,' + fs.readFileSync(f).toString('base64'), y = cevir('Fur'); await p.addInitScript(`window.__kurk=${JSON.stringify({ y: { ...y, asil: [] }, l: process.env.KURK.split(';').filter(Boolean).map(x => { const [uc, d, kat, boy, tel] = x.split(':'); return { uc: +uc, kat: +kat, boy: +boy, im: { renk: { v: b(d + '_basecolor.png') }, ...(+kat ? { kurk: { v: b(d + '_kurk.png') }, tel: { v: b(tel) } } : {}), ...(fs.existsSync(d + '_normal.png') ? { nor: { v: b(d + '_normal.png') } } : {}) } }; }) })}`); }
  if (process.env.EKAG) { const [ad, ...r] = process.env.EKAG.split(':'); await p.addInitScript(`window.__ekag=${JSON.stringify({ ad, veri: fs.readFileSync(r.join(':')).toString('base64') })}`); }
  await p.addInitScript(`window.__deger={};(${takac.toString()})(${JSON.stringify(Y)},${JSON.stringify(doku)},${JSON.stringify(deger)},${JSON.stringify(SIM)},${JSON.stringify(TUR)})`);
  await p.goto('http://127.0.0.1:' + sv.address().port + '/index.html'); await p.waitForFunction(() => window.unityInstance, null, { timeout: 60000 }); await p.waitForTimeout(1200);
  const bas = process.env.BAS ?? 'dbg showall 1;dbg season summer;dbg login B2B2B2;wait 2500;dbg pick pet_15;wait 4500;dbg story;wait 500;dbg hud 0';
  for (const raw of (bas + ';' + (process.argv[3] || '')).split(';')) { const s = raw.trim(); if (!s) continue; const [c, ...a] = s.split(/\s+/);
    if (c === 'dbg') await p.evaluate(x => window.unityInstance.SendMessage('Bootstrap', 'PofiDebug', x), a.join(' ')); else if (c === 'wait') await p.waitForTimeout(+a[0]); else if (c === 'dokun') await p.mouse.click(+a[0], +a[1]); else if (c === 'bas') { await p.mouse.move(+a[0], +a[1]); await p.mouse.down(); await p.mouse.move(+a[2], +a[3], { steps: 8 }); } else if (c === 'birak') await p.mouse.up(); else if (c === 'shot') await p.screenshot({ path: path.join(CIK, a[0] + '.png') });
    else if (c === 'js') console.log(JSON.stringify(await p.evaluate(a.join(' ')))); else if (c === 'fps') console.log('fps', await p.evaluate(() => new Promise(r => { let n = 0; const t = performance.now(); const f = () => { n++; performance.now() - t < 1500 ? requestAnimationFrame(f) : r(Math.round(n / (performance.now() - t) * 1000)); }; f(); }))); }
  console.log('takılan', JSON.stringify(await p.evaluate(() => [...new Set(window.__yama)]))); await b.close(); sv.close();
});
