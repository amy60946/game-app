"""Ay koşusunun takımı (26 Aralık 2026) → Resources/Env/rs_*: ay kayası, kristal öbeği, toplanan kristal, taş kümesi, kuyruklu yıldızın çekirdeği, uzak dağlar.
bl.sh ay.py <çıktı> gor|oyun [ad…]. Ölçü ve yön eski dosyalarla aynı. rs_block, rs_crystal, rs_crystals, rs_comet: Pofi/Crystal (uv2 = tür, metal); rs_rocks ve rs_ridge: Pofi/Moon (yalnız doku ve kabartma)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import magara; from magara import *
from builtins import round
G_ = np.random.default_rng(41); magara.R = np.random.default_rng(41)
A0, A1, A2 = '3f3d3a', '7d7a74', 'b9b5ac'      # Ay taşı: koyu bazalt, orta, açık anortozit
def aytasi(r, toh, yer=(0, 0, 0), alt=-.12, vur=1., alt_n=7):
    """çarpmayla kırılmış kaya: düz kırık yüzler, küçük vuruk çukurları, üstünde toz"""
    G = np.random.default_rng(2000 + toh); o = kure(alt_n); v = kose(o); d = v / nz(v, axis=1, keepdims=True); N = G.normal(size=(20, 3)); N /= nz(N, axis=1, keepdims=True); h = G.uniform(.70, 1.02, 20); k = d @ N.T; q = np.where(k > .05, h[None] / np.maximum(k, 1e-3), 9.); m = np.minimum(q.min(1), 1.10); ik = np.minimum(np.partition(q, 1, axis=1)[:, 1], 1.10); ken = ss(.09, 0., ik - m); m = m * (1 - .030 * ken); v = d * m[:, None] * np.asarray(r)
    yaz_kose(o, v); n = dik(o); olc = float(np.mean(r)); q = v / olc; s1 = sirt(q * 2.0 + toh, 5, toh); ince = fbm(q * 10 + toh, 5, toh + 3); cuk = np.zeros(len(v))
    for _ in range(int(26 * vur)): c = d[G.integers(len(d))]; a = G.uniform(.05, .20) * (1 - .4 * G.random()); t = nz(d - c, axis=1) / a; cuk += np.where(t < 1, -(1 - t ** 2) * a * .42, 0) + .10 * a * np.exp(-((t - 1.05) / .16) ** 2)
    v = v + n * (olc * (.045 * (s1 - .6) + .014 * ince + cuk))[:, None] + np.asarray(yer, float); v[:, 2] = np.maximum(v[:, 2], alt); yaz_kose(o, v); n = dik(o); ge = fbm(v * 1.9 / olc + toh, 5, toh + 7)
    c = mix(hx(A0), hx(A1), ss(-.5, .4, ge + .5 * ince)[:, None]); c = mix(c, hx(A2), (.55 * ken + .30 * ss(.2, .5, fbm(v * 6 / olc, 4, toh + 9)) + .5 * np.clip(-cuk * 6, 0, 1)).clip(0, .8)[:, None]); toz = ss(.35, .85, n[:, 2]) * ss(-.3, .3, fbm(v * 3 / olc, 4, toh + 11)); c = mix(c, hx('8f8b84'), (toz * .75)[:, None]); boya(o, (c * (1 + .12 * ince)[:, None]).clip(0, 1)); o['metal'] = 0.; return o
BUZ = [('123a78', '9fdcff'), ('0f5a78', 'a5f5ff'), ('43267c', 'd3b4ff')]
def kr(kok, yon, boy, r, t=0, **k): c0, c1 = BUZ[t]; return kristal(np.asarray(kok, float), yon, boy, r, hx(c0), hx(c1), **k)
def rs_block():
    L = [aytasi((.96, .68, .80), 3, (0, -.05, .62), 0.), aytasi((.26, .22, .17), 7, (.66, -.50, .10), 0.), aytasi((.20, .19, .14), 9, (-.72, -.46, .09), 0.)]
    K = [kr((.30, .02, 1.16), (.25, -.05, 1), .50, .115, 0), kr((.46, .06, 1.14), (.55, .1, 1), .38, .085, 1), kr((.18, -.06, 1.20), (-.10, -.25, 1), .32, .075, 1), kr((-.42, -.05, 1.10), (-.35, -.1, 1), .40, .085, 2), kr((-.32, .03, 1.16), (.10, .2, 1), .27, .06, 2), kr((.80, -.22, .66), (1, -.5, .45), .30, .07, 0), kr((.74, -.30, .56), (1, -.9, .1), .22, .05, 1), kr((-.60, -.52, .42), (-.4, -1, .5), .24, .055, 2)]
    return L, [560, 110, 90], K
def rs_crystals():
    L = [aytasi((.84, .80, .26), 13, (0, 0, .10), -.03)]; K = [kr((.02, .02, .20), (.03, -.02, 1), 1.12, .20, 1)]; r = np.random.default_rng(6)
    for i in range(13): a = i * 2.39996 + .4; q = .20 + .46 * (i / 12) ** .7; b = (.85 - .55 * q / .66) * r.uniform(.75, 1.15); K.append(kr((math.cos(a) * q, math.sin(a) * q, .16 - .12 * q), (math.cos(a) * (.25 + q), math.sin(a) * (.25 + q), 1.05), b, .055 + .085 * b * r.uniform(.7, 1.1), [1, 0, 1, 2][i % 4]))
    return L, [420], K
def rs_crystal():
    """iki ucu sivri tek kristal: oyunda döner, uzaktan da parlar"""
    G = np.random.default_rng(5); n = 6; th = np.arange(n) / n * 2 * np.pi + G.uniform(-.10, .10, n); rr = .145 * G.uniform(.90, 1.04, n); h = lambda z, k, e: np.stack([np.cos(th) * rr * k, np.sin(th) * rr * k, z + G.uniform(-e, e, n)], 1)
    V = np.vstack([h(.175, 1., .012), h(.330, .90, .016), [[.008, -.006, .503]], [[-.004, .006, .010]]]); F = [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)] + [(n + i, n + (i + 1) % n, 12) for i in range(n)] + [((i + 1) % n, i, 13) for i in range(n)]
    m = bpy.data.meshes.new('k'); m.from_pydata(V.tolist(), [], F); m.update(); o = bpy.data.objects.new('k', m); bpy.context.scene.collection.objects.link(o); duzenle(o, 'BEVEL', width=.008, segments=1, limit_method='ANGLE', angle_limit=.3); o.data.shade_flat(); v = kose(o); k = np.clip(v[:, 2] / .5, 0, 1); bos_uv(o); return [], [], [ek_koy(o, 1, k, mix(hx('1b4fa8'), hx('b4f4ff'), k[:, None]))]
def rs_rocks():
    r = np.random.default_rng(9); L = [aytasi((.82, .66, .56), 21, (0, 0, .26)), aytasi((.50, .44, .36), 23, (1.15, .25, .16)), aytasi((.42, .46, .30), 27, (-1.10, .10, .13)), aytasi((.26, .22, .18), 29, (.62, -.92, .06)), aytasi((.17, .19, .12), 31, (-.52, -.96, .04))]
    L += [aytasi((q, q * .9, q * .7), 40 + i, (x, y, .02), alt_n=5) for i, (x, y, q) in enumerate([(-1.70, -.55, .09), (1.60, -.60, .11), (.10, 1.12, .12), (-.90, 1.02, .08), (1.05, -1.38, .08), (-1.20, -1.20, .07)])]; return L, [420, 200, 160, 90, 70] + [28] * 6, []
def rs_comet():
    # çekirdek: iki loplu, isli koyu buz; yarıklarında parlak buz (kuyruk ve ışıltı oyunda)
    o = kure(7); v = kose(o); d = v / nz(v, axis=1, keepdims=True); a, b = np.array([0, .06, .13]), np.array([.05, -.30, .02]); f = lambda p: np.minimum(nz((p - a) / [.40, .36, .36], axis=1) - 1, nz((p - b) / [.31, .30, .28], axis=1) - 1); lo_, hi_ = np.zeros(len(v)), np.full(len(v), 1.2); m0 = np.array([.02, -.10, .08])
    for _ in range(26): t = (lo_ + hi_) / 2; ic = f(m0 + d * t[:, None]) < 0; lo_ = np.where(ic, t, lo_); hi_ = np.where(ic, hi_, t)
    v = m0 + d * lo_[:, None]; yaz_kose(o, v); duzenle(o, 'SMOOTH', factor=.5, iterations=24); v = kose(o); n = dik(o); s1 = sirt(v * 5 + 3, 5, 5); g = fbm(v * 3.2, 5, 9); i2 = fbm(v * 24, 4, 11); rk = sirt(v * 3.1 + 7, 4, 21); c1 = ss(np.quantile(rk, .90), np.quantile(rk, .985), rk); G = np.random.default_rng(3); cuk = np.zeros(len(v))
    for _ in range(18): c = v[G.integers(len(v))]; a_ = G.uniform(.04, .12); t = nz(v - c, axis=1) / a_; cuk += np.where(t < 1, -(1 - t ** 2) * a_ * .35, 0)
    yaz_kose(o, v + n * (.030 * (s1 - .6) + .008 * i2 - .030 * c1 + cuk)[:, None]); c = mix(hx('1d1b1b'), hx('57504a'), ss(-.4, .5, g + .5 * i2)[:, None]); buz = np.maximum(c1 * .95, ss(.34, .60, g) * .45 + np.clip(-cuk * 9, 0, .45)).clip(0, 1); c = mix(c, hx('cfeeff'), buz[:, None]); boya(o, c.clip(0, 1)); o['metal'] = 0.
    K = [kr((.16, .24, .36), (.4, .5, 1), .22, .055, 1), kr((-.22, .16, .34), (-.6, .3, 1), .20, .05, 0), kr((.30, -.16, .10), (1, -.3, .3), .17, .045, 1), kr((-.26, -.34, .12), (-1, -.5, .5), .17, .042, 0)]; return [o], [620], K
def rs_ridge():
    """uzak dağ sırası: çarpmayla yükselmiş, yumuşamış yamaçlar; dorukları güneşte ağarmış"""
    nx, ny = 900, 170; x = np.linspace(-112, 112, nx); y = np.linspace(-21, 15, ny); X, Y = np.meshgrid(x, y, indexing='ij'); p = np.stack([X / 30, Y / 30, X * 0], -1).reshape(-1, 3); z = np.zeros(X.size); r = np.random.default_rng(17); xx, yy = X.ravel(), Y.ravel()
    for cx, cy, h, w in [(-78, 2, 13, 30), (-50, 0, 21, 27), (-20, 3, 17, 26), (8, 0, 34, 33), (36, 2, 22, 28), (64, 1, 16, 27), (90, 3, 9, 22), (-96, 4, 7, 20), (22, -7, 15, 18), (-36, -8, 11, 17), (52, -8, 9, 16)]: q = np.hypot((xx - cx) / w, (yy - cy) / (w * .52)); z = np.logaddexp(z * .8, h * np.exp(-(q ** 1.7) * 2.1) * .8) / .8
    z -= z.min(); z = z * (1 + .20 * fbm(p * 1.3, 5, 3)) + 2.4 * (sirt(p * 1.5 + 2, 5, 7) - .5) * ss(2, 12, z) + .8 * fbm(p * 6, 5, 11) * ss(1, 6, z)
    for _ in range(70): cx, cy, a = r.uniform(-105, 105), r.uniform(-19, 8), .8 * (1 - r.random()) ** (-1 / 1.6); a = min(a, 6.5); t = np.hypot(xx - cx, (yy - cy)) / a; z += np.where(t < 1, -(1 - t ** 2) * a * .20, 0) + a * .06 * np.exp(-((t - 1.05) / .18) ** 2)
    ken = ss(-21, -13, yy) * ss(112, 92, np.abs(xx)); z = np.maximum(z * ken, 0) - .3 * (1 - ken); z = z * (34.9 / z.max()); i = np.arange(nx * ny).reshape(nx, ny); F = np.stack([i[:-1, :-1], i[1:, :-1], i[1:, 1:], i[:-1, 1:]], -1).reshape(-1, 4); o = nesne('sirt', np.stack([xx, yy, z], 1), F); v = kose(o); n = dik(o); g = fbm(p * 2.2, 5, 21); c = mix(hx('5f5c57'), hx('a29e96'), ss(-.5, .5, g + .6 * (.75 - n[:, 2]) + .4 * fbm(p * 9, 4, 23))[:, None]); boya(o, c); o['metal'] = 0.; return [o], [2600], []
OLC = {'rs_block': (1024, .05), 'rs_crystals': (512, .05), 'rs_crystal': (64, .02), 'rs_rocks': (512, .05), 'rs_comet': (512, .04), 'rs_ridge': (1024, 2.)}
if __name__ == '__main__': magara.calis(ISTE or OLC, OLC, globals())
