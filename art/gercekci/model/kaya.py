"""Kayalar: yontulmuş yüzlerle kesilen küre + katman, çatlak, aşınma, göz göz oyuk → 5 kaya, 3 ayrıntı düzeyi, ortak 2048 doku.
Dikey eksen z; su çizgisi z = 0 (altı yosunlu ve koyu)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from arac import *
C = ARG[0]; N = 1024
#        ad      en   boy  yükseklik   yüzey   tohum  gömme  katman eğimi
KAYA = [('k0', 1.55, 1.15, 1.25, 15, 3, .42, .22), ('k1', 1.10, 1.30, 1.75, 13, 11, .45, .30), ('k2', 1.9, 1.25, .78, 14, 23, .35, .10), ('k3', .8, .9, .62, 12, 31, .3, .2), ('k4', 1.25, 1.05, 2.35, 16, 47, .5, .16)]
def yap(ad, a, b, c, ny, s, gom, eg):
    o = kure(9); v = kose(o); v /= np.linalg.norm(v, axis=1)[:, None]; r = np.random.default_rng(s); d = np.ones(len(v))
    n = r.normal(size=(ny, 3)); n /= np.linalg.norm(n, axis=1)[:, None]; n[:, 2] *= .8                            # yontma yüzleri: yumuşak en küçük
    m = np.full(len(v), 9.); k = .03
    for q in n:
        q = q / np.linalg.norm(q); u = v @ q; u = np.where(u > .05, r.uniform(.52, .92) / np.maximum(u, .05), 9.); g = np.maximum(k - np.abs(m - u), 0) / k; m = np.minimum(m, u) - g * g * k * .25
    v = v * np.minimum(m, 1.12)[:, None] * [a, b, c]; p = v + s * 3.7
    v = v + v / np.linalg.norm(v, axis=1)[:, None] * (fbm(p * .75, 4, s) * .30)[:, None]; yaz_kose(o, v); nr = dik(o); p = v + s * 3.7
    kt = p @ np.array([eg, eg * .6, 1.]) + fbm(p * .8, 3, s + 5) * .16; kf = kt * 5.2; kk = np.floor(kf); kr = kf - kk; kat = h1(np.stack([kk, kk * 0, kk * 0], -1).astype(np.int32), s) - .5; ba = ss(.0, .16, kr) * (1 - ss(.86, 1., kr)); yan = 1 - ss(.55, .95, np.abs(nr[:, 2]))
    w = p + np.stack([fbm(p * 1.3, 4, s + 20 + i) for i in range(3)], -1) * .30
    f1, f2, id1 = voronoi(w * [.95, .95, .62], s); c1 = ss(0, .05, f2 - f1); g1, g2, id2 = voronoi(w * [3.4, 3.4, 2.6], s + 3); c2 = ss(0, .08, g2 - g1); e1, _, _ = voronoi(p * 17., s + 5); e2, _, _ = voronoi(p * 41., s + 6); buyuk = fbm(p * 1.3, 4, s + 40)
    cuk = (1 - ss(.10, .46, e1)) * ss(-.05, .35, fbm(p * 2.1, 3, s + 60)); inc = (1 - ss(.1, .5, e2)); orta = fbm(p * 4.5, 6, s + 70, .56); sr = sirt(p * 2.4, 5, s + 80)
    d = (id1 - .5) * .15 - (1 - c1) * .070 * ss(-.45, .1, buyuk) + (id2 - .5) * .034 * ss(-.2, .3, buyuk) - (1 - c2) * .020 * ss(.0, .45, buyuk) + yan * (kat * .075 - (1 - ba) * .030) + orta * .036 + sr * .018 - cuk * .020 - inc * .0045
    v = v + nr * d[:, None]; v[:, 2] += c * (1 - 2 * gom) ; yaz_kose(o, v); nr = dik(o); z = v[:, 2]
    # renk: açık gri–bej granit kireç, koyu çatlak, liken, su çizgisinde yosun ve ıslak bant
    t = np.clip(.5 + orta * .5 + kat * .55 * yan + (id1 - .5) * .35, 0, 1)[:, None]; col = mix(hx('6E675C'), hx('B3A894'), t); col = mix(col, hx('8C7355'), (ss(.05, .5, fbm(p * 1.9, 4, s + 90)) * .55)[:, None]); col = col * (.55 + .45 * np.minimum(c1, .35 + .65 * c2))[:, None] * (1 - .35 * cuk - .12 * inc)[:, None] * (1 + .16 * sr)[:, None]
    lk, _, lid = voronoi(p * 3.1, s + 7); lm = (1 - ss(.18, .34, lk + fbm(p * 14, 3, s) * .10)) * (lid > .62) * ss(.35, .9, z / c); col = mix(col, np.where((lid > .84)[:, None], hx('C9B25C'), hx('C4CBB9')), (lm * .62)[:, None])
    ys = 1 - ss(.10, .42, z + fbm(p * 2.6, 4, s + 95) * .22); col = mix(col, mix(hx('1E2417'), hx('3F4C22'), np.clip(.5 + fbm(p * 7, 3, s), 0, 1)[:, None]), (ys * .82)[:, None]); us = ss(.55, .95, nr[:, 2]) * ss(-.1, .25, fbm(p * 1.6, 4, s + 97)) * ss(.45, .8, z / c); col = mix(col, mix(hx('3C4A1E'), hx('6F7B33'), np.clip(.5 + fbm(p * 9, 3, s), 0, 1)[:, None]), (us * .70)[:, None])
    boya(o, np.clip(col, 0, 1)); o.name = ad + '_hi'; say(ad, 'yüksek', len(v)); return o
L = []
for K in KAYA:
    if len(ARG) > 1 and K[0] not in ARG[1:]: continue
    temiz(); hi = yap(*K); ad = K[0]; lo = sadelestir(hi, 5200, ad); uvac(lo); nm = pisir(hi, lo, N, 'NORMAL', 4); rk = pisir(hi, lo, N, 'renk', 4); ao = pisir(hi, lo, N, 'AO', 24)[..., :1]
    resim_yaz(srgb(np.clip(rk[..., :3] * (.30 + .70 * ao), 0, 1)), f'{C}/{ad}_c.webp', 88); resim_yaz(nm, f'{C}/{ad}_n.webp', 94); l1 = sadelestir(lo, 900, ad + '_1'); glb(f'{C}/{ad}.glb', lo, l1)
    if 1: lo.hide_render = l1.hide_render = True; m = _mal(hi, 'b') if 0 else hi.data.materials[0]; bpy.data.materials.remove(m); from arac import _mal; m = _mal(hi, 'b'); a = m.node_tree.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; b = m.node_tree.nodes['Principled BSDF']; m.node_tree.links.new(a.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .85; cek(f'{C}/{ad}_bak.png', 700, 560, (0, -6.2, 1.9), (0, 0, .85), 50, 32)
