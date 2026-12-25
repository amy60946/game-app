"""Tüylü arkadaşların yüzeyi (26 Aralık 2026): hazır oyun modelinin (ağ, iskelet, klip aynı kalır) dokuları gerçeğe çevrilir.
  python -B art/arkadas/kurk.py <cit|tini|komur> <Resources/Pets/pet_XX klasörü> <çıktı klasörü>
Yazılanlar: _basecolor.png (RGB renk, A = parlaklık: 1 göz, 0,6 ıslak ağız, 0,4 burun), _normal.png (burun, el, yaprak, pul ayrıntısı),
_kurk.png (RG = tüyün yatış yönü teğet düzlemde, B = tüy boyu / 0,05, A = öbek). Oyunda Pofi/Fur katmanları _kurk'ü okur."""
import sys, os, numpy as np, bpy
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../gercekci/model'))
kim, giris, cikis = sys.argv[1:4]; sys.argv = sys.argv[:1]
import karakterler as K; from model import smooth, mix, hexc; from scipy.spatial import cKDTree; from scipy.ndimage import distance_transform_edt, gaussian_filter; from PIL import Image
ad = os.path.basename(giris.rstrip('/')); os.makedirs(cikis, exist_ok=True); N = 2048


# ---- gürültü (3B, konumdan: dokunun ek yerinde kesilmez)
def _h(i, s): i = i.astype(np.int64); x = (i[..., 0] * 374761393 + i[..., 1] * 668265263 + i[..., 2] * 2147483647 + s * 1274126177) & 0xffffffff; x = ((x ^ (x >> 13)) * 1274126177) & 0xffffffff; return ((x ^ (x >> 16)) & 0xffffff) / 16777215.
def deger(p, s=0):
    i = np.floor(p); f = p - i; f = f * f * (3 - 2 * f); o = 0
    for a in range(8): d = np.array([a & 1, a >> 1 & 1, a >> 2 & 1]); o = o + _h(i + d, s) * np.prod(np.where(d == 1, f, 1 - f), -1)
    return o * 2 - 1
def fbm(p, n=4, s=0):
    q = np.asarray(p, float); o, g, t = 0, 1., 0
    for k in range(n): o = o + g * deger(q * 2.03 ** k + 17.3 * k, s + k); t += g; g *= .5
    return o / t
def voro(p, s=0):
    i = np.floor(p); f1 = np.full(len(p), 9.); f2 = f1.copy()
    for x in (-1, 0, 1):
        for y in (-1, 0, 1):
            for z in (-1, 0, 1):
                c = i + [x, y, z]; d = np.linalg.norm(c + np.stack([_h(c, s + k) for k in range(3)], -1) - p, axis=1); f2 = np.minimum(f2, np.maximum(d, f1)); f1 = np.minimum(f1, d)
    return f1, f2


# ---- oyun ağı: konum, normal, teğet doku noktası başına
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=f'{giris}/{ad}.fbx'); o = [x for x in bpy.context.selected_objects if x.type == 'MESH'][0]; me = o.data
v = np.zeros(len(me.vertices) * 3, np.float32); (me.shape_keys.key_blocks[0].data if me.shape_keys else me.vertices).foreach_get('co', v); M = np.array(o.matrix_world); v = v.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]
me.calc_loop_triangles(); f = np.zeros(len(me.polygons) * 3, np.int32); me.polygons.foreach_get('vertices', f); f = f.reshape(-1, 3); uv = np.zeros(len(f) * 6, np.float32); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 3, 2).astype(float)
g = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); n = np.zeros_like(v); [np.add.at(n, f[:, k], g) for k in range(3)]; n /= np.linalg.norm(n, axis=1)[:, None] + 1e-12
okti = kim.startswith('okti')                                      # Okti'nin tüyü yok: ıslak deri (OKTI_ONBELLEK = art/okti/yuksek.py çıktısı)
if okti:
    import okti3; m = okti3.okti(kim[5:]); m.tb = np.zeros(len(m.v)); m.goz = [m.yuz[0]]; kim = 'okti'
else: m = getattr(K, kim)()
z0 = m.v[:, 2].max(); print('boy', round(float(v[:, 2].max()), 3), 'yüksek ağ', len(m.v))
e1, e2 = v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]; d1, d2 = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]; det = d1[:, 0] * d2[:, 1] - d1[:, 1] * d2[:, 0]; det = np.where(np.abs(det) < 1e-12, 1e-12, det)
Tu = (e1 * d2[:, 1:2] - e2 * d1[:, 1:2]) / det[:, None]; Tv = (e2 * d1[:, 0:1] - e1 * d2[:, 0:1]) / det[:, None]
tid = np.full((N, N), -1, np.int32); by = np.zeros((N, N, 2), np.float32)
for i, q in enumerate(uv * N - .5):
    a, b = np.floor(q.min(0)).astype(int) - 1, np.ceil(q.max(0)).astype(int) + 2; a = np.clip(a, 0, N); b = np.clip(b, 0, N); X, Y = np.meshgrid(np.arange(a[0], b[0]), np.arange(a[1], b[1])); D = np.stack([X - q[0, 0], Y - q[0, 1]], -1); w = d1[i] * N, d2[i] * N; dt = det[i] * N * N
    s = (D[..., 0] * w[1][1] - D[..., 1] * w[1][0]) / dt; t = (D[..., 1] * w[0][0] - D[..., 0] * w[0][1]) / dt; ic = (s >= -.002) & (t >= -.002) & (s + t <= 1.002); S = np.s_[a[1]:b[1], a[0]:b[0]]; tid[S][ic] = i; by[S][ic] = np.stack([s, t], -1)[ic]
dolu = tid >= 0; T = tid[dolu]; B = by[dolu].astype(float); F = f[T]; w0 = 1 - B.sum(1); ara = lambda x: x[F[:, 0]] * w0[:, None] + x[F[:, 1]] * B[:, :1] + x[F[:, 2]] * B[:, 1:]
P, Nr = ara(v), ara(n); Nr /= np.linalg.norm(Nr, axis=1)[:, None]; tu = Tu[T]; olc = np.linalg.norm(tu, axis=1); tu = tu - Nr * (tu * Nr).sum(1)[:, None]; tu /= np.linalg.norm(tu, axis=1)[:, None] + 1e-9; tv = Tv[T]; tv = tv - Nr * (tv * Nr).sum(1)[:, None] - tu * (tv * tu).sum(1)[:, None]; tv /= np.linalg.norm(tv, axis=1)[:, None] + 1e-9
print('doku', round(dolu.mean() * 100, 1), '% dolu; bir doku eni', round(float(np.median(olc)), 3), 'birim')

# ---- parça: gövde mi, ek mi (göz, kapak, burun, dil, kozalak pulu …)
eski = np.array(Image.open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'kaynak', ad + '_basecolor.jpg')).convert('RGB').resize((N, N)))[::-1][dolu] / 255.; gc = np.array(m.goz[0]['c']); gr = m.goz[0]['r']
et = np.concatenate([np.zeros(len(m.v), int)] + [np.full(len(q[0]), i + 1) for i, q in enumerate(m.ek)]); kd = cKDTree(np.vstack([m.v] + [q[0] for q in m.ek])); vp = et[kd.query(v)[1]]
from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components                 # parça ağın kopuk öbeğinden bilinir: göz ile kapak birbirine değse de karışmaz
_, ob_ = connected_components(coo_matrix((np.ones(len(f) * 2), (np.r_[f[:, 0], f[:, 1]], np.r_[f[:, 1], f[:, 2]])), shape=(len(v),) * 2), directed=False); cog = np.array([np.bincount(vp[ob_ == k]).argmax() for k in range(ob_.max() + 1)]); par = cog[ob_[F[:, 0]]]; print('öbek', len(cog), np.bincount(ob_)[:9], cog[:9], 'yüz', y0_ if (y0_ := getattr(m, 'yuz0', 0)) else 0)
gd = np.linalg.norm(P * [1, 1, 1] - gc * np.stack([np.sign(P[:, 0]), 0 * P[:, 0] + 1, 0 * P[:, 0] + 1], -1), axis=1); y0 = getattr(m, 'yuz0', 0)
goz = np.isin(par, (y0 + 1, y0 + 4)); kapak = np.isin(par, (y0 + 2, y0 + 3, y0 + 5, y0 + 6)); govde = par == 0; jb = cKDTree(m.v).query(P, workers=-1)[1]; boy = np.where(govde, m.tb[jb], 0.); renk = m.c[jb].copy()
print('göz', int(goz.sum()), 'kapak', int(kapak.sum()), 'ek', int((~govde).sum()), 'tüy boyu', np.percentile(boy[govde], [5, 50, 95]).round(4))
kw = np.zeros(len(P))                                             # kapakta kenardan uzaklık: 0 = göz kenarı, 1 = gözün arkası
for e_ in (y0 + 1, y0 + 2, y0 + 4, y0 + 5): s_ = par == e_ + 1; kw[s_] = cKDTree(np.asarray(m.ek[e_][0])).query(P[s_])[1] // 64 / 25.
boy[kapak] = .0105 * smooth(.09, .20, kw[kapak])                    # göz kapağı da kısacık tüylü
agizr = np.linalg.norm(renk - hexc('6B1F35'), axis=1) < .22;
if okti: boy[:] = 0; agizr = np.linalg.norm(eski - hexc('4A1F3E'), axis=1) < .14
boy *= ~agizr; boy[govde & (boy > .0005) & (boy < .007)] = .007

# ---- renk
def r(s): return hexc(s)
x = eski.copy(); tuylu = (boy > .003) & govde; q1, q2, q3 = fbm(P * 4.5, 4, 1), fbm(P * 17, 3, 9), fbm(P * [60, 60, 16], 2, 21); arka = smooth(-.1, .8, Nr[:, 1] + .35 * Nr[:, 2])
c = renk.copy(); L = c.mean(1); doy = c.max(1) - c.min(1)
if kim == 'cit':
    kh = smooth(.62, .50, L)                                        # kahverengi sırt ↔ krem karın
    c = mix(c, mix(r('7E5236'), r('C08E5E'), np.clip(.5 + .8 * q1, 0, 1)), .88 * kh); c = mix(c, r('553A28'), kh * arka * (.45 + .25 * q2)); c = mix(c, r('EBDCC0'), (1 - kh) * .55); c = mix(c, r('CDB48E'), (1 - kh) * np.clip(q1 + .1, 0, 1) * .5)
elif kim == 'tini':
    c = mix(c, r('EDB3B2'), .30); c = mix(c, c * [.86, .78, .80], np.clip(.35 - q1, 0, 1) * .5); c = mix(c, r('F6D3CC'), np.clip(q1 * .8, 0, 1) * .35); c = mix(c, r('C27283'), arka * .22)
else:
    kh = smooth(.58, .46, L); c = mix(c, mix(r('4C4F68'), r('7D809E'), np.clip(.5 + .7 * q1, 0, 1)), .92 * kh); c = mix(c, r('3E4157'), kh * arka * .35); c = mix(c, r('A29FBE'), (1 - kh) * (L < .75) * .4)
c = np.clip(c * (1 + .10 * q2 + .10 * q3)[:, None], 0, 1); x[tuylu] = c[tuylu]
# ten: burun, el, ayak altı, kulak içi: benekli, damarlı
ten = govde & ~tuylu & ~agizr; x[ten] = np.clip(mix(x, x * [.93, .74, .70], np.clip(.35 + .9 * fbm(P * 26, 4, 5), 0, 1) * .55), 0, 1)[ten]
gol = np.zeros(len(P)); gol[agizr] = .62; gol[ten] = .16
# göz: gerçek iris (ışınsal lif, koyu dış halka), beyazı damarlı ve kapağa doğru gölgeli
g0 = m.goz[0]; ir, bb = [hexc(q) for q in g0['iris']]; A_IR = dict(cit=1.13, tini=1.08, komur=1.12, okti=1.10)[kim]; A_BB = dict(cit=.47, tini=.45, komur=.47, okti=.46)[kim]
for e_ in (y0, y0 + 3):
    s_ = par == e_ + 1; E = np.asarray(m.ek[e_][0], float); W_ = np.linalg.lstsq(np.c_[2 * E, np.ones(len(E))], (E ** 2).sum(1), rcond=None)[0]; mer = W_[:3]; eks = E.reshape(132, 176, 3)[0].mean(0) - mer; eks /= np.linalg.norm(eks); yn = np.cross([0, 0, 1.], eks); yn /= np.linalg.norm(yn); yk = np.cross(eks, yn)
    q = P[s_] - mer; q /= np.linalg.norm(q, axis=1)[:, None]; ro = np.arccos(np.clip(q @ eks, -1, 1)); th = np.arctan2(q @ yk, q @ yn); print('göz ekseni', eks.round(2), 'yarıçap', round(float(np.linalg.norm(E - mer, axis=1).mean()), 3))
    cem = np.stack([np.cos(th), np.sin(th), 0 * th], -1); lif = .5 + .5 * fbm(cem * 13 + np.stack([ro * 1.2] * 3, -1), 4, 31); lif2 = .5 + .5 * fbm(cem * 38 + np.stack([ro * 2.2] * 3, -1), 3, 41); t = np.clip((ro - A_BB) / (A_IR - A_BB), 0, 1); up = P[s_][:, 2] - gc[2]
    i_ = mix(bb, ir, smooth(.10, .95, t + .35 * (lif - .5))); i_ = i_ * (.50 + .95 * lif * (.45 + .55 * lif2))[:, None]; i_ = mix(i_, np.clip(bb * 1.12, 0, 1), np.exp(-((t - .16) / .10) ** 2) * .45 * lif2); i_ = i_ * mix(np.array([.62]), np.array([1.25]), smooth(.5, -.7, up / gr)); i_ = mix(i_, ir * .16, smooth(.80, 1.0, t))
    ak = mix(r('E9E2DA'), r('CFA39A'), smooth(A_IR + .05, 2.0, ro) * .8); dm = np.abs(fbm(cem * 7 + np.stack([ro * 3] * 3, -1), 4, 51)); ak = mix(ak, r('B4504A'), smooth(.035, .0, dm) * smooth(A_IR + .1, 1.9, ro) * .55)
    e = mix(i_, ak, smooth(A_IR - .015, A_IR + .030, ro)); e = mix(np.broadcast_to(r('07060A'), e.shape), e, smooth(A_BB - .02, A_BB + .035, ro + .03 * (lif - .5))); x[s_] = np.clip(e, 0, 1)
gol[goz] = 1.; kc = r({'cit': 'A87B55', 'tini': 'E0959E', 'komur': '6F7290', 'okti': '2F8FC0'}[kim])
x[kapak] = np.clip(mix(np.broadcast_to(kc, P.shape), r('241614'), smooth(.13, .07, kw)) * (1 + .20 * q2 + .10 * q3)[:, None], 0, 1)[kapak]; gol[kapak & (kw < .12)] = .26

gol = np.where((boy > .003) & (gol < .1), .015 + .055 * (1 - smooth(.006, .024, boy)), np.maximum(gol, .10))                           # tüysüz yer en az 0,1: oyunda 0 = tüyün dibi

# ---- kabartı: burun derisi, el kırışığı, yaprak damarı, pul lifi
hb = np.zeros(len(P)); f1, f2 = voro(P * 95, 3); taneli = smooth(.02, .30, f2 - f1); hb[ten] = (.0011 * taneli + .0016 * fbm(P * 30, 4, 71))[ten]
if kim == 'cit':
    bu = [i + 1 for i, q in enumerate(m.ek) if np.linalg.norm(q[2].reshape(-1, 3).mean(0) - hexc('3B2430')) < .06] if hasattr(m.ek[0][2], 'reshape') else []; b_ = np.isin(par, bu) & ~goz & ~kapak
    x[b_] = np.clip(r('2A1C1E') * (1 + .5 * taneli + .3 * q2)[:, None], 0, 1)[b_]; gol[b_] = .42; hb[b_] = (.0022 * taneli)[b_]
    ku = par > m.kuy0; lf = fbm(P * [70, 70, 14], 4, 81); x[ku] = np.clip(mix(x, x * [.74, .66, .60], np.clip(.5 + 1.1 * lf, 0, 1)), 0, 1)[ku]; hb[ku] = (.0030 * lf + .0015 * fbm(P * 60, 3, 83))[ku]
if kim == 'komur':
    bu = govde & (P[:, 1] < -.28) & (P[:, 2] > 1.1) & (renk[:, 0] > renk[:, 2] * 1.12); x[bu] = np.clip(mix(r('E9C3A4'), r('CF9A86'), np.clip(.35 + .7 * q2, 0, 1)) * (.86 + .16 * taneli)[:, None], 0, 1)[bu]; gol[bu] = .40; boy[bu] = 0; hb[bu] = (.0024 * taneli)[bu]
if okti:
    van = par == 1; ustu = smooth(1.0, 1.55, P[:, 2]); a1, a2 = voro(P * 44 + .6 * np.stack([q1, q2, q1], -1), 5); b1, b2 = voro(P * 17, 8); iri = fbm(P * 2.6, 4, 111)
    lil = smooth(.02, .12, eski[:, 0] - eski[:, 1]); mavi = 1 - lil                                                        # lil = kolların altı ve vantuzlar
    c = eski.copy(); L_ = c.mean(1, keepdims=True); c = mix(c, L_ + (c - L_) * .72, np.ones(len(P)))                      # oyuncak doygunluğu iner
    c = mix(c, c * [.52, .60, .74], mavi * np.clip(.15 + 1.3 * iri, 0, 1) * .75); c = mix(c, r('BFE6DE'), mavi * np.clip(-iri * 1.4 - .1, 0, 1) * .45)      # iri bulut desen
    nok = smooth(.30, .16, a1 + .10 * q2) * smooth(-.35, .25, q1 + .5 * iri + .2); hal = smooth(.44, .34, a1) * (1 - smooth(.30, .20, a1)) * smooth(-.2, .3, q1)
    c = mix(c, r('1F3F78'), mavi * nok * .62); c = mix(c, r('A9ECE6'), mavi * hal * .38); c = mix(c, r('2B4C8C'), mavi * smooth(.34, .10, b1 + .12 * q2) * smooth(.0, .5, iri + .2) * .55)      # renk hücreleri: küçük benek, açık halka, iri leke
    c = mix(c, mix(r('C9A6C4'), r('F0DCE4'), np.clip(.5 + .8 * q2, 0, 1)), lil * .55); c = mix(c, r('8D6A9A'), lil * nok * .28); de = govde | van; c = np.clip(c * (1 + .09 * q2 + .06 * q3)[:, None], 0, 1); de &= ~agizr; x[de] = c[de]
    kab = smooth(.50, .05, b1) * ustu * smooth(-.25, .35, iri + .3 * q1); kir = np.abs(fbm(P * [26, 26, 40], 4, 121)); hb[de] = (.0085 * kab + .0016 * smooth(.45, .10, a1) + .0022 * smooth(.0, .22, kir))[de]      # başta kabarcıklar, her yerde ince buruşuk
    gol[de] = np.clip(.56 + .30 * fbm(P * 9, 4, 131), .40, .74)[de]; gol[agizr] = .66; dl = ~govde & ~van & ~goz & ~kapak; gol[dl] = .62; x[kapak] = np.clip(mix(x, x * [.7, .75, .85], np.clip(q2 + .3, 0, 1) * .6), 0, 1)[kapak]; gol[kapak] = .55
yp = govde & ~okti & (renk[:, 1] > renk[:, 0] * 1.12) & (renk[:, 1] > renk[:, 2] * 1.2)        # yaprak kulak
if yp.any(): boy[yp] = 0; dmr = smooth(.30, .75, renk.mean(1)); x[yp] = np.clip(mix(renk * [.62, .70, .50], renk * [.98, .96, .82], np.clip(.5 + .8 * q2, 0, 1)), 0, 1)[yp]; gol[yp] = .20; hb[yp] = (.0035 * dmr + .0010 * q3)[yp]


# ---- yaz: kenar payı doldurulur, dört dosya
def res(a, k, pay=0.):
    I = np.full((N, N, k), pay, np.float32); I[dolu] = a.reshape(-1, k); _, ix = distance_transform_edt(~dolu, return_indices=True); return I[ix[0], ix[1]]
Hb = res(hb, 1)[..., 0]; Hb = gaussian_filter(Hb, .7); om = np.maximum(res(olc, 1)[..., 0], 1e-3) / N; gx, gy = np.gradient(Hb, axis=1) / om, np.gradient(Hb, axis=0) / om; ke = distance_transform_edt(dolu) > 1.5; gx, gy = np.clip(gx * ke, -1.6, 1.6), np.clip(gy * ke, -1.6, 1.6); 
if okti: en = np.array(Image.open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'kaynak', ad + '_normal.png')).convert('RGB').resize((N, N), Image.BICUBIC))[::-1] / 127.5 - 1; gx, gy = gx - en[..., 0] / np.maximum(en[..., 2], .3), gy - en[..., 1] / np.maximum(en[..., 2], .3)      # küçük vantuzlar eski normalde
nn = np.stack([-gx, -gy, np.ones_like(gx)], -1); nn /= np.linalg.norm(nn, axis=-1, keepdims=True)
yaz = lambda a, n, b=N: Image.fromarray((np.clip(a, 0, 1)[::-1] * 255 + .5).astype(np.uint8)).resize((b, b), Image.LANCZOS).save(f'{cikis}/{ad}_{n}.png', optimize=True)
yaz(np.dstack([res(x, 3), res(gol, 1)]), 'basecolor'); yaz(nn * .5 + .5, 'normal', 2048 if okti else 1024)
if okti: print('yazıldı', cikis); sys.exit()
ta = m.akis(P, Nr); ta = ta / (np.linalg.norm(ta, axis=1)[:, None] + 1e-9); ta = ta + .28 * np.stack([fbm(P * 7, 3, 90 + k) for k in range(3)], -1); ta = ta - Nr * (ta * Nr).sum(1)[:, None]; bu_ = np.minimum(1, np.linalg.norm(ta, axis=1)); cu, cv = (ta * tu).sum(1), (ta * tv).sum(1)
ob = .5 + .5 * fbm(P * 24, 2, 101); boy = boy * (.86 + .28 * ob); K4 = np.dstack([res(cu * .5 + .5, 1), res(cv * .5 + .5, 1), res(boy / .05, 1), res(ob, 1)]); K4[..., 2] = gaussian_filter(K4[..., 2], 2.0) * (K4[..., 2] > .02); yaz(K4, 'kurk', 1024); q_ = K4[..., 2].reshape(128, N // 128, 128, N // 128).max((1, 3)) > .05; open(f'{cikis}/{ad}_tuy.bytes', 'wb').write(q_.astype(np.uint8).tobytes()); print('yazıldı', cikis)
