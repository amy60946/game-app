"""
Okti'nin aksesuarları, vücudun üstünde örülür (23 Aralık 2026, Oguz: "karakterin vücuduna/kafasına tam otursun, taşma olmasın"). Her evrede
başın ve gövdenin yüzeyine ışın atılır; bant, kayış, pelerin, bere o yüzeyi izler, yüzeyden ölçülü bir boşlukla geçer. Köşeler altlarındaki derinin
kemik ağırlığını alır: yürürken, dans ederken birlikte bükülür. Kesim ve dışa aktarma base_wear.py / okti_sets.py ile ortak.

  python3.11 -I art/code3d/okti_sets.py hat_flowers cape_leaf … [--preview klasör]
"""
import math, random
from PIL import Image, ImageChops, ImageDraw, ImageFilter

TILE, SS, N = 128, 4, 4      # 512'lik doku: 4 × 4 karo
TAU = math.tau


def rgb(c): c = c.lstrip("#"); return tuple(int(c[i:i + 2], 16) for i in (0, 2, 4))
def mix(a, b, t): return tuple(max(0, min(255, int(x + (y - x) * t))) for x, y in zip(rgb(a) if isinstance(a, str) else a, rgb(b) if isinstance(b, str) else b))
def sh(c, k): return tuple(max(0, min(255, int(v * k))) for v in (rgb(c) if isinstance(c, str) else c))


class Doku:
    """Karo atlası: her karo bir malzeme (renk + yükseklik). u yatay, v aşağıdan yukarı."""

    def __init__(s): S = TILE * SS; s.S = S; s.im = Image.new("RGB", (S * N, S * N), "#888"); s.hm = Image.new("L", (S * N, S * N), 128); s.ad = {}; s.r = random.Random(5)

    def karo(s, ad, fn):
        if ad in s.ad: return
        S = s.S; i = len(s.ad); assert i < N * N, "karo doldu"; im, hm = Image.new("RGB", (S, S)), Image.new("L", (S, S), 128); fn(ImageDraw.Draw(im), ImageDraw.Draw(hm), S, im); s.im.paste(im, ((i % N) * S, (i // N) * S)); s.hm.paste(hm, ((i % N) * S, (i // N) * S)); s.ad[ad] = i

    def uv(s, ad, u, v): i = s.ad[ad]; m = .035; u, v = m + (1 - 2 * m) * (u % 1.0001), m + (1 - 2 * m) * max(0, min(1, v)); return ((i % N + u) / N, 1 - (i // N + 1 - v) / N)

    def save(s, path):
        n = Image.effect_noise((N * 64, N * 64), 20).resize(s.im.size, Image.BICUBIC).convert("RGB"); im = ImageChops.multiply(s.im, n.point(lambda v: 238 + (v - 128) // 7)); occ = ImageChops.subtract(s.hm.filter(ImageFilter.GaussianBlur(9)), s.hm.filter(ImageFilter.GaussianBlur(2))).point(lambda v: 255 - min(110, v * 2)); im = ImageChops.multiply(im, Image.merge("RGB", (occ,) * 3))
        im.resize((TILE * N,) * 2, Image.LANCZOS).save(path)
        import numpy as np
        h = np.asarray(s.hm.filter(ImageFilter.GaussianBlur(3)).resize((TILE * N,) * 2, Image.LANCZOS), dtype=np.float32) / 255; gx, gy = np.gradient(h, axis=1) * 8, np.gradient(h, axis=0) * 8; nz = 1 / np.sqrt(gx * gx + gy * gy + 1); Image.fromarray(((np.stack([-gx * nz, gy * nz, nz], -1) * .5 + .5) * 255).astype("uint8")).save(path.replace("_basecolor", "_normal"))

    # ---- malzemeler
    def duz(s, ad, a, b=None):
        def f(d, e, S, im):
            for y in range(S): d.line((0, y, S, y), fill=mix(b or sh(a, 1.1), sh(a, .82), y / S))
        s.karo(ad, f)

    def petal(s, ad, dip, uc):
        def f(d, e, S, im):
            for y in range(S): t = 1 - y / S; d.line((0, y, S, y), fill=mix(dip, uc, min(1, t * 1.5) ** .8))
            for k in range(9): x = S * (k + .5) / 9; d.line((S / 2 + (x - S / 2) * .3, S, x, S * .12), fill=mix(dip, uc, .55), width=S // 90); e.line((S / 2 + (x - S / 2) * .3, S, x, S * .12), fill=96, width=S // 50)
        s.karo(ad, f)

    def yaprak(s, ad, c, damar=9):
        def f(d, e, S, im):
            for y in range(S): d.line((0, y, S, y), fill=mix(sh(c, .84), sh(c, 1.08), 1 - y / S))
            for k in range(-2, damar):
                y = S * (1 - (k + .4) / damar)
                for q in (-1, 1): p = (S / 2, y, S / 2 + q * S * .52, y - S * .24); d.line(p, fill=sh(c, 1.20), width=S // 60); e.line(p, fill=86, width=S // 34); d.line((p[0], p[1] + S * .035, p[2], p[3] + S * .035), fill=sh(c, .86), width=S // 46)
            d.line((S / 2, 0, S / 2, S), fill=sh(c, 1.34), width=S // 26); e.line((S / 2, 0, S / 2, S), fill=225, width=S // 20)
        s.karo(ad, f)

    def orgu(s, ad, renkler, n=8, fitil=False):
        """Örgü: v boyunca renk şeritleri, V ilmekler (fitil: dikey kaburga)."""
        def f(d, e, S, im):
            w = S / n
            for j in range(n):
                c = renkler[(n - 1 - j) * len(renkler) // n]; d.rectangle((0, j * w, S, (j + 1) * w), fill=sh(c, .74)); e.rectangle((0, j * w, S, (j + 1) * w), fill=80)
                for i in range(n):
                    x, y = i * w, j * w
                    if fitil: d.rounded_rectangle((x + w * .12, y - 1, x + w * .88, y + w + 1), w * .1, fill=rgb(c)); e.rectangle((x + w * .2, y - 1, x + w * .8, y + w + 1), fill=200); continue
                    for q, k in ((0, 1.0), (1, .92)): p = [(x + w * (.06 if not q else .94), y + w * .02), (x + w * .5, y + w * .62), (x + w * .5, y + w * 1.02), (x + w * (.06 if not q else .94), y + w * .46)]; d.polygon(p, fill=sh(c, k * 1.04)); e.polygon(p, fill=205 if not q else 190)
        s.karo(ad, f)

    def ip(s, ad, c, n=5):
        def f(d, e, S, im):
            d.rectangle((0, 0, S, S), fill=sh(c, .62)); e.rectangle((0, 0, S, S), fill=60)
            for k in range(-n, 2 * n):
                x = S * k / n
                for q in range(9): t = q / 8 - .5; o = t * S / n * .82; h = 1 - (2 * t) ** 2; d.line((x + o, S, x + o + S * .8, 0), fill=mix(sh(c, .72), sh(c, 1.14), h), width=S // (n * 7)); e.line((x + o, S, x + o + S * .8, 0), fill=int(90 + 130 * h), width=S // (n * 7))
        s.karo(ad, f)

    def bez(s, ad, c, kenar=None, desen=None):
        def f(d, e, S, im):
            for y in range(S): d.line((0, y, S, y), fill=mix(sh(c, 1.08), sh(c, .80), y / S))
            for k in range(7): x = S * (k + .5) / 7; d.rectangle((x - S * .018, 0, x + S * .018, S), fill=sh(c, .84)); e.rectangle((x - S * .03, 0, x + S * .03, S), fill=98)
            if desen: desen(d, e, S)
            if kenar:
                w = S * .055
                for q in ((0, 0, w, S), (S - w, 0, S, S), (0, S - w, S, S)): d.rectangle(q, fill=rgb(kenar)); e.rectangle(q, fill=205)
        s.karo(ad, f)

    def kabuk(s, ad, a, b, n=9):
        def f(d, e, S, im):
            for y in range(S): d.line((0, y, S, y), fill=mix(b, a, y / S))
            for k in range(6): y = S * k / 6; d.line((0, y, S, y), fill=mix(b, a, .8 * (k % 2)), width=S // 40)
            for k in range(n + 1): x = S * k / n; d.line((x, 0, x, S), fill=sh(a, .72), width=S // 60); e.line((x, 0, x, S), fill=60, width=S // 30)
        s.karo(ad, f)

    def altin(s, ad="altin"):
        def f(d, e, S, im):
            for y in range(S): t = y / S; d.line((0, y, S, y), fill=mix("#FFE9A0", "#C98A1E", abs(math.sin(t * 5.2)) ** .8))
        s.karo(ad, f)


class Orgu:
    """Ağ kurucu: köşe (dünya konumu), karo dokusu, ağırlık."""

    def __init__(s, V, KD, BVH, body, arm, z, eye, doku, cats):
        s.V, s.H, s.z, s.eye, s.eye_r, s.d = V, z["H"], z, eye[:2], eye[2], doku; me = body.data; mw = body.matrix_world; s.P = [mw @ v.co for v in me.vertices]; s.W = [[(g.group, g.weight) for g in v.groups] for v in me.vertices]; s.me = me; s.cat = cats
        s.zmin = min(p.z for p in s.P); s.v, s.f, s.uv, s.w = [], [], [], []; s.BVH = BVH; s.KD = KD; s._b = {}; s._k = {}; s.grp = {g.name.split(":")[-1]: g.index for g in body.vertex_groups}

    def bvh(s, kinds):
        if kinds not in s._b:
            ks = kinds.split("+"); ok = [sum(c.get(k, 0) for k in ks) > .5 for c in s.cat]; pol = [tuple(p.vertices) for p in s.me.polygons if all(ok[i] for i in p.vertices)]; s._b[kinds] = s.BVH.FromPolygons(s.P, pol); idx = [i for i, o in enumerate(ok) if o]; kd = s.KD(len(idx)); [kd.insert(s.P[i], i) for i in idx]; kd.balance(); s._k[kinds] = kd
        return s._b[kinds]

    def near(s, p, kinds="torso+hips"):
        """En yakın derinin ağırlığı; gövde eşyasında kol ve bacak payı atılır (kol kalkınca kuşak yırtılmaz)."""
        s.bvh(kinds); w = s.W[s._k[kinds].find(p)[1]]
        if not kinds.startswith("torso"): return w
        ok = {s.grp[k] for k in ("Hips", "Spine", "Spine1", "Spine2", "Neck") if k in s.grp}; w = [(g, q) for g, q in w if g in ok]; t = sum(q for _, q in w)
        return [(g, q / t) for g, q in w] if t > .05 else s.omurga(p.z)

    def omurga(s, zz):
        """Yüksekliğe göre kalça → bel → göğüs geçişi (pelerin tek parça sallanır)."""
        ks = [(k, s.bone[k].z) for k in ("Hips", "Spine", "Spine1", "Spine2") if k in s.grp and k in s.bone]
        if zz <= ks[0][1]: return [(s.grp["Hips"], 1.0)]
        for (a, za), (b, zb) in zip(ks, ks[1:]):
            if zz <= zb: t = (zz - za) / max(1e-6, zb - za); return [(s.grp[a], 1 - t), (s.grp[b], t)]
        return [(s.grp[ks[-1][0]], 1.0)]
    def bas(s): return [(s.grp["Head"], 1.0)]

    def surf(s, kinds, th, zz, gap=0.0, c=(0.0, 0.0)):
        """Düşey eksen çevresinde: th 0 ön (−Y), 90° Okti'nin solu (+X). Yüzey noktası + dışarı boşluk."""
        d = s.V((math.sin(th), -math.cos(th), 0)); o = s.V((c[0], c[1], zz))
        if kinds.startswith("torso"): return o + d * (s.yaricap(th, zz) + max(.004 * s.H, gap - .022 * s.H)), d   # gövde: giyinik yüzey
        h = s.bvh(kinds).ray_cast(o + d * 3 * s.H, -d)
        if h[0] is None: h = s.bvh(kinds).find_nearest(o + d * .2 * s.H)
        return h[0] + d * gap, d

    def yaricap(s, th, zz):
        """Giyinik gövdenin (temel tişört + şort) yumuşatılmış yarıçapı: kuşak ve kayış kıyafetin üstünden, dalgalanmadan geçer."""
        if not hasattr(s, "_r"):
            import numpy as np
            nt, nz = 72, 48; z0, z1 = s.zmin + .04 * s.H, s.z["neck"] + .01 * s.H; R = np.full((nz, nt), np.nan)
            for j in range(nz):
                for i in range(nt):
                    a = i * TAU / nt; d = s.V((math.sin(a), -math.cos(a), 0)); o = s.V((0, 0, z0 + (z1 - z0) * j / (nz - 1)))
                    for b in s.giyinik:
                        h = b.ray_cast(o + d * s.H, -d)
                        if h[0] is not None and (h[0] - o).dot(d) > .02 * s.H: q = (h[0] - o).dot(d); R[j, i] = q if np.isnan(R[j, i]) else max(R[j, i], q)
                ok = ~np.isnan(R[j]); k = np.arange(nt)
                R[j] = np.interp(k, np.concatenate([k[ok] - nt, k[ok], k[ok] + nt]), np.tile(R[j][ok], 3)) if ok.any() else np.nan
            for j in range(nz):
                if np.isnan(R[j]).any(): good = [q for q in range(nz) if not np.isnan(R[q]).any()]; R[j] = R[min(good, key=lambda q: abs(q - j))]
            M = np.maximum(np.maximum(R, np.roll(R, 1, 1)), np.roll(R, -1, 1))
            for _ in range(5): M = (np.roll(M, 1, 1) + 2 * M + np.roll(M, -1, 1)) / 4; P = np.pad(M, ((1, 1), (0, 0)), "edge"); M = (P[:-2] + 2 * P[1:-1] + P[2:]) / 4
            s._r = (np.maximum(M, R * .995), nt, nz, z0, z1)
        M, nt, nz, z0, z1 = s._r; a = (th % TAU) / TAU * nt; i = int(a) % nt; f = a - int(a); v = max(0, min(nz - 1.001, (zz - z0) / (z1 - z0) * (nz - 1))); j = int(v); g = v - j
        return float((M[j, i] * (1 - f) + M[j, (i + 1) % nt] * f) * (1 - g) + (M[j + 1, i] * (1 - f) + M[j + 1, (i + 1) % nt] * f) * g)

    def dome(s, phi, psi, gap=0.0, zc=None):
        """Başın kubbesi: phi öne (+), psi yana; merkezden dışa ışın."""
        d = s.V((math.sin(psi), -math.sin(phi) * math.cos(psi), math.cos(phi) * math.cos(psi))); o = s.V((0, 0, zc if zc is not None else s.eye[1])); h = s.bvh("head").ray_cast(o + d * 3 * s.H, -d)
        if h[0] is None: h = s.bvh("head").find_nearest(o + d * .3 * s.H)
        return h[0] + d * gap, d

    def add(s, p, w): s.v.append(p); s.w.append(w); return len(s.v) - 1

    def grid(s, pts, karo, uvf, wf, out=None, two=False, close=False):
        """pts[j][i] ızgarası → yüzler; out(p) dış yön verir (yoksa sarım olduğu gibi). two: arkası da örülür."""
        nj, ni = len(pts), len(pts[0]); s2 = s.H * .0025
        for side in ((0, 1) if two else (0,)):
            ids = [[s.add(pts[j][i], wf(pts[j][i])) for i in range(ni)] for j in range(nj)]
            for j in range(nj - 1):
                for i in range(ni - (0 if close else 1)):
                    k = (i + 1) % ni; q = [ids[j][i], ids[j][k], ids[j + 1][k], ids[j + 1][i]]; u = [uvf(i, j), uvf(i + 1, j), uvf(i + 1, j + 1), uvf(i, j + 1)]
                    a, b, c, e = (s.v[x] for x in q); n = (c - a).cross(e - b)
                    if n.length < 1e-12: continue
                    m = (a + b + c + e) / 4; flip = out is not None and n.dot(out(m)) < 0
                    if flip != bool(side): q.reverse(); u.reverse()
                    s.f.append(q); s.uv.append([s.d.uv(karo, *x) for x in u])
            if two:   # arka yüz bir tık içeride: titreme olmaz
                if side == 1:
                    for j in range(nj):
                        for i in range(ni): o = out(s.v[ids[j][i]]) if out else s.V((0, 0, 0)); s.v[ids[j][i]] = s.v[ids[j][i]] - o.normalized() * s2 if o.length else s.v[ids[j][i]]

    def tube(s, path, r, karo, wf, sides=10, close=False, tile=1.0, caps=True):
        n = len(path); rings = []; up = s.V((0, 0, 1)); L = 0.0; Ls = []
        for k in range(n):
            a = path[(k - 1) % n] if close or k else path[0]; b = path[(k + 1) % n] if close or k < n - 1 else path[-1]; t = (b - a).normalized()
            if abs(t.dot(up)) > .95: up = s.V((0, 1, 0))
            x = t.cross(up).normalized(); y = x.cross(t).normalized(); up = y; rr = r(k / max(1, n - 1)) if callable(r) else r; rings.append([path[k] + (x * math.cos(q * TAU / sides) + y * math.sin(q * TAU / sides)) * rr for q in range(sides)]); L += (path[k] - path[k - 1]).length if k else 0; Ls.append(L / (tile * s.H * .1))
        if close: rings.append(rings[0]); Ls.append(Ls[-1] + (path[0] - path[-1]).length / (tile * s.H * .1)); path = path + [path[0]]
        cen = path
        for j in range(len(rings) - 1):
            ids = [[s.add(p, wf(p)) for p in rings[j + e]] for e in (0, 1)]
            for i in range(sides):
                k = (i + 1) % sides; q = [ids[0][i], ids[0][k], ids[1][k], ids[1][i]]; a, b, c, e = (s.v[x] for x in q); nn = (c - a).cross(e - b); m = (a + b + c + e) / 4; o = m - (cen[j] + cen[j + 1]) / 2; v0 = Ls[j] % 1.0; v1 = v0 + Ls[j + 1] - Ls[j]
                if v1 > 1: v0, v1 = 0.0, min(1.0, v1 - v0)
                u = [(i / sides, v0), ((i + 1) / sides * .9999, v0), ((i + 1) / sides * .9999, v1), (i / sides, v1)]
                if nn.dot(o) < 0: q.reverse(); u.reverse()
                s.f.append(q); s.uv.append([s.d.uv(karo, *x) for x in u])
        if caps and not close:
            for e in (0, -1):
                rr = (rings[e][0] - path[e]).length; s.ball(path[e], rr * .99, karo, wf, 8, 5)

    def ball(s, c, r, karo, wf, seg=12, rows=8, sq=(1, 1, 1), axis=None, bump=None):
        q = s.V((0, 0, 1)).rotation_difference(axis) if axis is not None else None; pts = []
        for j in range(rows + 1):
            b = -math.pi / 2 + math.pi * j / rows; row = []
            for i in range(seg):
                a = i * TAU / seg; d = s.V((math.cos(a) * math.cos(b), math.sin(a) * math.cos(b), math.sin(b))); k = bump(d) if bump else 1; p = s.V((d.x * sq[0], d.y * sq[1], d.z * sq[2])) * r * k; row.append(c + (q @ p if q else p))
            pts.append(row)
        s.grid(pts, karo, lambda i, j: (i / seg * .9999, j / rows), wf, lambda p: p - c, close=True)

    def leaf(s, at, dr, n, ln, wd, karo, wf, bend=.25, seg=6, cup=.18, tip=1.3):
        """Yaprak / taç yaprağı: dr yönünde uzar, n yüzünün yönü; ucu bend kadar n'den geri kıvrılır."""
        dr = dr.normalized(); sd = dr.cross(n).normalized(); n = sd.cross(dr).normalized(); pts = []
        for j in range(seg + 1):
            t = j / seg; w = wd * math.sin(math.pi * min(1, .06 + t * .94) ** tip) ** .8 if t < 1 else 0; c = at + dr * ln * t + n * (ln * bend * (t - 1.6 * t * t)); pts.append([c + sd * w * q + n * (cup * wd * q * q) for q in (-1, -.5, 0, .5, 1)])
        s.grid(pts, karo, lambda i, j: (i / 4 * .9999, j / seg), wf, lambda p: n, two=True)

    def flower(s, at, n, r, karo, core, wf, petals=5, wide=.62, rot=0.0, lift=.35, stamen=None):
        n = n.normalized(); t = n.cross(s.V((0, 0, 1))); t = t.normalized() if t.length > .1 else s.V((1, 0, 0)); b = n.cross(t).normalized()
        for k in range(petals): a = rot + k * TAU / petals; d = t * math.cos(a) + b * math.sin(a); s.leaf(at + n * r * .10 + d * r * .06, (d + n * lift).normalized(), n, r, r * wide, karo, wf, .16, 5, .30, .62)
        s.ball(at + n * r * .20, r * .24, core, wf, 10, 6, (1, 1, .7), n)
        if stamen: s.tube([at + n * r * .2, at + n * r * .55 + t * r * .06, at + n * r * .88 + t * r * .16], r * .05, stamen, wf, 6); [s.ball(at + n * r * (.62 + .1 * q) + t * r * (.10 + .05 * math.cos(q * 2.4)) + b * r * .07 * math.sin(q * 2.4), r * .055, core, wf, 6, 4) for q in range(4)]

    def band(s, kinds, th0, th1, zf, wd, karo, wf, gap, seg=48, thick=.010, rep=6, close=False, cross=5):
        """Yüzeye yapışık yassı bant (kayış, kuşak): kesiti yastık gibi bombeli; kenarları yüzeye iner."""
        pts = []; n = seg + (0 if close else 1)
        for j in range(cross + 2):
            q = (j - .5) / cross - .5 if 0 < j <= cross else (-.5 if j == 0 else .5); low = j in (0, cross + 1); row = []
            for i in range(n): th = th0 + (th1 - th0) * i / seg; w = wd(i / seg) if callable(wd) else wd; g = gap(th) if callable(gap) else gap; p, d = s.surf(kinds, th, zf(th) + q * w * s.H, (g + (-.006 if low else thick * (1 - (2 * q) ** 4 * .5))) * s.H); row.append(p)
            pts.append(row)
        s.grid(pts, karo, lambda i, j: ((i * rep / seg) % 1 if (i * rep / seg) % 1 or i == 0 else .9999, max(0, min(1, (j - .5) / cross))), wf, lambda p: s.V((p.x, p.y, 0)), close=close)


KARO = {}
def item(fn): KARO[fn.__name__] = fn; return fn


def _bandrep(s): return 1


@item
def hat_flowers(s):
    """Çiçek tacı: sarmaşık halka, üç iri ebegümeci, papatyalar, tomurcuklar."""
    d = s.d; H = s.H; d.ip("dal", "#6B8F3A", 4); d.yaprak("yap", "#4FA24A"); d.yaprak("yap2", "#8CC152", 7); d.petal("p1", "#C2274F", "#FF8FA3"); d.petal("p2", "#E0681C", "#FFD27A"); d.petal("p3", "#FFD9E4", "#FFFFFF"); d.petal("pap", "#E9E2CF", "#FFFFFF"); d.duz("oz", "#FFC02E", "#FFE07A"); d.duz("mor", "#8E6BD1", "#C5A9F2"); w = s.bas(); wf = lambda p: w
    top = s.zmin + H; zc = s.eye[1] + (top - s.eye[1]) * .46; at = lambda th, g=0.0, dz=0.0: s.surf("head", th, zc - .012 * H * math.cos(th) + dz, g * H)
    R = (at(0)[0] - at(math.pi)[0]).length / 2
    for q in (0, 1): s.tube([at(k * TAU / 56, .012 + .006 * math.cos(k * TAU / 56 * 9 + q * math.pi), .010 * H * math.sin(k * TAU / 56 * 9 + q * math.pi))[0] for k in range(56)], .010 * H, "dal", wf, 7, True)
    def put(th, r, karo, core, dz=0, **k): p, n = at(th, .020, dz * R); n = (n + s.V((0, 0, .38))).normalized(); s.flower(p, n, r * R, karo, core, wf, rot=th * 3, **k)
    for th, dz in ((-.62, .0), (.72, .02), (2.5, 0), (-2.3, 0)): put(th, .40, "p1" if abs(th) < 1 and th < 0 else "p2" if th > 0 else "p3", "oz", dz, stamen="oz")
    for th in (-.02, -1.25, 1.42, 1.95, 3.14, -1.80, -2.85): put(th, .25, "pap", "oz", -.02, petals=9, wide=.22, lift=.12)
    r = random.Random(4)
    for k in range(26):
        th = k * TAU / 26 + r.uniform(-.06, .06); p, n = at(th, .014, r.uniform(-.05, .05) * R); t = s.V((n.y, -n.x, 0)) * (1 if k % 2 else -1); s.leaf(p, (t + s.V((0, 0, .9 if k % 3 else -.7)) + n * .55), n, R * r.uniform(.24, .34), R * .085, "yap" if k % 3 else "yap2", wf, .2, 5)
    for k in range(9): th = .35 + k * .698; p, n = at(th, .026, (.09 if k % 2 else -.08) * R); s.ball(p, R * .050, "mor", wf, 8, 6)


@item
def hat_leaf(s):
    """Muz yaprağı şapka: iri yaprak başın kubbesine yatar, kenarları kalkar, sapı arkada kıvrılır; üstünde uğur böceği."""
    d = s.d; H = s.H; d.yaprak("yap", "#58B24C", 13); d.duz("sap", "#7FAE43", "#A9D163"); d.duz("kir", "#E4402E", "#FF7A5C"); d.duz("siy", "#33261F", "#5A463A"); w = s.bas(); wf = lambda p: w; pts = []; nj, ni = 26, 12
    for j in range(nj + 1):
        t = j / nj; phi = -1.24 + 2.36 * t; ww = 1.24 * math.sin(math.pi * (.05 + .93 * t) ** .85) ** .75; row = []
        for i in range(ni + 1):
            b = i / ni * 2 - 1; cut = 1 - .13 * max(0, abs(b) - .55) / .45 * (1 if (j + (1 if b > 0 else 0)) % 4 == 0 else 0); psi = b * ww * cut; lift = .016 + .030 * abs(b) ** 4 + .022 * max(0, t - .85) / .15 + .030 * max(0, .12 - t) / .12; row.append(s.dome(phi, psi, (lift + .010 * abs(b)) * H - (.006 * H if abs(b) < .08 else 0))[0])
        pts.append(row)
    s.grid(pts, "yap", lambda i, j: (i / ni * .9999, j / nj), wf, lambda p: p - s.V((0, 0, s.eye[1])), two=True)
    p = [s.dome(-1.14 - .10 * k, 0, (.026 + .018 * k * k * .5) * H)[0] + s.V((0, 0, .012 * H * k)) for k in range(4)]; s.tube(p, lambda k: .012 * H * (1.1 - .3 * k), "sap", wf, 8)
    q, n = s.dome(.30, .36, .034 * H); s.ball(q, .026 * H, "kir", wf, 12, 8, (1, 1.25, .75), n); hd, _ = s.dome(.44, .36, .036 * H); s.ball(hd, .013 * H, "siy", wf, 8, 6)
    for x, y in ((-.05, .02), (.05, .02), (-.03, -.06), (.04, -.06)): c, _ = s.dome(.30 + y, .36 + x * .8, .052 * H); s.ball(c, .0055 * H, "siy", wf, 6, 4)


@item
def glasses_swim(s):
    """Dalgıç gözlüğü: iki yuvarlak halka göz hizasında yüze yatar, lastiği başın çevresini izler, yanda tokası var. Camı açık: gözler görünür."""
    d = s.d; H = s.H; d.duz("cer", "#18A7B5", "#5FDCE0"); d.duz("las", "#F2673F", "#FF9A70"); d.duz("tok", "#FFD15C", "#FFF0B0"); d.duz("isik", "#FFFFFF", "#FFFFFF"); w = s.bas(); wf = lambda p: w; ex, ez = s.eye; r = max(min(ex * .94, s.eye_r * 1.24), .034 * H); bv = s.bvh("head")
    def face(x, zz, g): h = bv.ray_cast(s.V((x, -3 * H, zz)), s.V((0, 1, 0))); return (h[0] if h[0] is not None else s.V((x, -.2 * H, zz))) + s.V((0, -g * H, 0))
    for q in (-1, 1):
        ring = [(math.cos(k * TAU / 36), math.sin(k * TAU / 36)) for k in range(36)]
        kr = [face(q * ex + c * r * 1.06, ez + e * r * .96, .010) for c, e in ring]; ic = [face(q * ex + c * r * .90, ez + e * r * .81, .021) for c, e in ring]
        duz_ = max((kr[k] - kr[k - 1]).length for k in range(36)) > .05 * H      # göz başın yanından taşıyorsa (Seki) ışın yüzü bulamaz, halka kırılırdı: o zaman düz bir çerçeve, yüze yaslanır
        if duz_:
            iyi = [p for p in kr + ic if p.y < -.10 * H]; mx = sum(p.x for p in iyi) / len(iyi); mz = sum(p.z for p in iyi) / len(iyi); my = sum(p.y for p in iyi) / len(iyi)
            egx = max(0.0, min(.75, abs(sum((p.x - mx) * (p.y - my) for p in iyi) / sum((p.x - mx) ** 2 for p in iyi)))) * q; egz = max(-.35, min(.35, sum((p.z - mz) * (p.y - my) for p in iyi) / sum((p.z - mz) ** 2 for p in iyi)))
            on = min(p.y - egx * (p.x - mx) - egz * (p.z - mz) for p in ic if p.y < -.10 * H) + .012 * H
            def yasla(p, g): return s.V((p.x, on + egx * (p.x - mx) + egz * (p.z - mz) - g * H, p.z))
            kr = [yasla(p, 0) for p in kr]; ic = [yasla(p, .010) for p in ic]
        s.tube(kr, .0125 * H, "cer", wf, 10, True); s.tube(ic, .0055 * H, "tok", wf, 8, True)
        s.tube([face(q * ex + math.cos(a) * r * .66, ez + math.sin(a) * r * .58, .022) for a in (1.95, 2.2, 2.5, 2.75)], .0042 * H, "isik", wf, 6)
        th0 = math.atan2(ex + r * 1.0, -face(q * (ex + r), ez, 0).y)
        while th0 < 1.5 and abs(s.surf("head", q * th0, ez, .011 * H)[0].x) < ex + r * 1.08: th0 += .02      # iri gözde (Seki) lastik camın içinden, gözün önünden başlamasın
        if duz_:      # düz çerçevenin dış kenarından lastiğe kadar kulak
            u = kr[0] if q > 0 else kr[18]; b0 = s.surf("head", q * (th0 + .06), ez, .012 * H)[0]; s.tube([u, u.lerp(b0, .5) + s.V((q * .006 * H, 0, 0)), b0], .012 * H, "las", wf, 8)
        s.band("head", q * th0, q * math.pi, lambda th: ez + .015 * H * (abs(th) - th0) / math.pi, .034, "las", wf, .004, 36, .011, 5); p, n = s.surf("head", q * (th0 + .30), ez + .002 * H, .014 * H); s.ball(p, .021 * H, "tok", wf, 10, 6, (1, 1, .45), n)
    s.tube([face(x * ex * .30, ez + .010 * H * (1 - x * x), .016) for x in (-1, -.5, 0, .5, 1)], .0085 * H, "cer", wf, 8)


def _cape(s, karo, uc=False, boy=1.0, yaka=None, dalga=.012):
    """Pelerin: boyundan iner, sırtın ve kalçanın yüzeyinden hep dışarıda kalır, aşağı doğru açılır."""
    H, z = s.H, s.z; ni, nj = 28, 18; zt = z["neck"] - .004 * H; zb = zt - (zt - (s.zmin + .10 * H)) * .80 * boy; cols = []; half = 1.52
    for i in range(ni + 1):
        u = i / ni * 2 - 1; th = math.pi + u * half; rp = 0.0; col = []; dn = min(zt - .10 * H, zb + abs(u) ** 1.25 * .25 * H) if uc else zb + abs(u) ** 2.2 * .020 * H
        for j in range(nj + 1):
            t = j / nj; zz = zt + (dn - zt) * t; hit = s.yaricap(th, zz); rp = max(hit + .012 * H, rp) if j else hit + .008 * H; fl = rp + .105 * H * t ** 1.4 * (1 - .35 * abs(u)) + dalga * H * t * math.cos(u * 11) * (1 if not uc else .6); col.append(s.V((math.sin(th) * fl, -math.cos(th) * fl, zz)))
        cols.append(col)
    pts = [[cols[i][j] for i in range(ni + 1)] for j in range(nj, -1, -1)]; wf = lambda p: s.omurga(p.z)
    s.grid(pts, karo, lambda i, j: (i / ni * .9999, j / nj), wf, lambda p: s.V((p.x, p.y, 0)), two=True); return [c[0] for c in cols], wf


@item
def cape_leaf(s):
    """Yaprak pelerin: sırtta tek dev yaprak, yakasında küçük yapraklar, önde çiçek toka."""
    d = s.d; H = s.H; d.yaprak("yap", "#4FA24A", 12); d.yaprak("kuc", "#8CC152", 7); d.yaprak("bal", "#E0A63A", 7); d.ip("dal", "#7A5A33", 4); d.petal("pap", "#FFE1C9", "#FFFFFF"); d.duz("oz", "#FF9A2E", "#FFD27A"); top, wf = _cape(s, "yap", True, 1.0); zt = s.z["neck"] - .010 * H; tw = lambda p: s.near(p)
    s.tube([s.surf("torso+hips", k * TAU / 48, zt - .012 * H * (1 + math.cos(k * TAU / 48)), .034 * H)[0] for k in range(48)], .011 * H, "dal", tw, 8, True)
    for k in range(15): u = k / 14 * 2 - 1; th = math.pi + u * 1.95; p, n = s.surf("torso+hips", th, zt - .006 * H, .040 * H); s.leaf(p, n * .8 + s.V((n.y * u * .5, -n.x * u * .5, -.95)), n, .105 * H, .034 * H, "kuc" if k % 3 else "bal", tw, .25, 6)
    p, n = s.surf("torso+hips", 0, zt - .024 * H, .044 * H); s.flower(p, n, .050 * H, "pap", "oz", tw, 8, .30, lift=.2)


@item
def cape_hero(s):
    """Kahraman pelerini: kırmızı kumaş, altın kenar, yıldız toka."""
    d = s.d; H = s.H
    def yildiz(dr, e, S): c = S * .5, S * .46; p = [(c[0] + math.sin(i * math.pi / 5) * S * (.20 if i % 2 == 0 else .095), c[1] - math.cos(i * math.pi / 5) * S * (.20 if i % 2 == 0 else .095)) for i in range(10)]; dr.polygon(p, fill=rgb("#FFC93C")); e.polygon(p, fill=200)
    d.bez("bez", "#D9382F", "#FFC93C", yildiz); d.altin(); d.duz("yaka", "#B42820", "#E8574A"); top, wf = _cape(s, "bez"); zt = s.z["neck"] - .010 * H; tw = lambda p: s.near(p)
    s.tube([s.surf("torso+hips", k * TAU / 48, zt - .010 * H * (1 + math.cos(k * TAU / 48)), .036 * H)[0] for k in range(48)], .015 * H, "yaka", tw, 9, True); p, n = s.surf("torso+hips", 0, zt - .022 * H, .052 * H); s.ball(p, .030 * H, "altin", tw, 14, 8, (1, 1, .42), n)


@item
def set_star_cape(s):
    """Yıldızlı pelerin: gece mavisi, serpme yıldız ve hilal, altın kenar."""
    d = s.d; H = s.H; r = random.Random(9)
    def gok(dr, e, S):
        for k in range(26):
            x, y, q = r.uniform(.1, .9) * S, r.uniform(.08, .86) * S, S * r.choice((.018, .026, .040)); p = [(x + math.sin(i * math.pi / 5) * q * (1 if i % 2 == 0 else .45), y - math.cos(i * math.pi / 5) * q * (1 if i % 2 == 0 else .45)) for i in range(10)]; dr.polygon(p, fill=rgb(r.choice(("#FFE28A", "#FFFFFF", "#8FD7F2")))); e.polygon(p, fill=170)
        dr.ellipse((S * .40, S * .30, S * .64, S * .54), fill=rgb("#FFE28A")); dr.ellipse((S * .47, S * .27, S * .69, S * .49), fill=rgb("#2257C4"))
    d.bez("bez", "#2257C4", "#FFC93C", gok); d.altin(); d.duz("yaka", "#17409A", "#4C82E6"); d.duz("tas", "#3FC6D8", "#C9F5FA"); top, wf = _cape(s, "bez"); zt = s.z["neck"] - .010 * H; tw = lambda p: s.near(p)
    s.tube([s.surf("torso+hips", k * TAU / 48, zt - .010 * H * (1 + math.cos(k * TAU / 48)), .036 * H)[0] for k in range(48)], .015 * H, "yaka", tw, 9, True); p, n = s.surf("torso+hips", 0, zt - .022 * H, .052 * H); s.ball(p, .032 * H, "altin", tw, 14, 8, (1, 1, .40), n); s.ball(p + n * .010 * H, .019 * H, "tas", tw, 12, 8, (1, 1, .6), n)


def _tail(s, th, z0, ln, wd, karo, wf, gap, lean=0.0, frill=None):
    """Atkı / kuşak ucu: gövdenin yüzeyinden aşağı iner, eteğin altında serbest sarkar."""
    H = s.H; pts = []; rp = 0
    for j in range(11):
        t = j / 10; zz = z0 - ln * t; row = []
        for i in range(5): q = i / 4 - .5; a = th + lean * t + q * wd / .17; p, dd = s.surf("torso+hips+legL+legR", a, max(zz, s.zmin + .06 * H), (gap + .010 * (1 - (2 * q) ** 2)) * H); row.append(p)
        pts.append(row)
    pts.reverse(); s.grid(pts, karo, lambda i, j: (i / 4 * .9999, j / 10), wf, lambda p: s.V((p.x, p.y, 0)), two=True)
    if frill:
        for i in range(6): q = i / 5 - .5; a = th + lean + q * wd / .17 * .92; p, dd = s.surf("torso+hips+legL+legR", a, z0 - ln, (gap + .008) * H); s.tube([p, p - s.V((0, 0, .024 * H)) + dd * .003 * H], .0055 * H, frill, wf, 6)


@item
def scarf_knit(s):
    """Örgü atkı: boynu saran kalın halka, önde iki uç, püsküller."""
    d = s.d; H, z = s.H, s.z; R = ["#EE6A2C", "#FBD8A6", "#5C88D8", "#FBD8A6"]; d.orgu("org", R, 8); d.orgu("hal", ["#EE6A2C", "#5C88D8"], 6); d.ip("pus", "#FBD8A6", 3); wf = lambda p: s.near(p); h = z["neck"] - z["hem"]; zt = z["hem"] + h * .80
    for q, dz in ((0, 0.0), (1, .020)): s.tube([s.surf("torso+hips", k * TAU / 44, zt + dz * H + .006 * H * math.sin(k * .57 + q), (.050 - .012 * q) * H)[0] for k in range(44)], .027 * H, "hal", wf, 12, True, 1.4)
    p, n = s.surf("torso+hips", .10, zt - .018 * H, .070 * H); s.ball(p, .036 * H, "org", wf, 12, 8, (1, 1.15, .7), n); hw = lambda p: s.near(p)
    _tail(s, .02, zt - .03 * H, h * 1.05, .075, "org", hw, .040, -.35, "pus"); _tail(s, .20, zt - .03 * H, h * .80, .070, "org", hw, .050, .45, "pus")


@item
def sash_belt(s):
    """Ada kuşağı: belde üç renk dokuma, yanda düğüm ve iki uç."""
    d = s.d; H, z = s.H, s.z
    def cizgi(dr, e, S):
        for a, b, c in ((0, .30, "#D65F86"), (.30, .34, "#FFF1D8"), (.34, .64, "#F2BC3C"), (.64, .68, "#FFF1D8"), (.68, 1, "#3FA05A")): dr.rectangle((0, S * a, S, S * b), fill=rgb(c))
        for k in range(12): x = S * (k + .5) / 12; dr.polygon([(x - S * .03, S * .49), (x, S * .41), (x + S * .03, S * .49), (x, S * .57)], fill=rgb("#3FA05A")); e.line((S * k / 12, 0, S * k / 12, S), fill=100, width=S // 60)
    d.bez("kus", "#FFC93C", None, cizgi); d.ip("pus", "#D65F86", 3); wf = lambda p: s.near(p); h = z["neck"] - z["hem"]; zt = z["hem"] + h * .20; th = -.75
    s.band("torso+hips", 0, TAU, lambda t: zt + .008 * H * math.cos(t - .4), .062, "kus", wf, .034, 60, .012, 6, True); p, n = s.surf("torso+hips", th, zt, .050 * H); s.ball(p, .034 * H, "kus", wf, 12, 8, (1, 1.2, .75), n); hw = lambda p: [(s.grp["Hips"], 1.0)]
    _tail(s, th - .05, zt - .02 * H, .150 * H, .050, "kus", hw, .044, -.28, "pus"); _tail(s, th + .10, zt - .02 * H, .110 * H, .046, "kus", hw, .052, .30, "pus")


@item
def bag_shell(s):
    """Deniz kabuğu çanta: çapraz halat kayış gövdeyi izler, kalçada tarak kabuğu, sedef toka."""
    d = s.d; H, z = s.H, s.z; d.ip("hal", "#D8B47A", 4); d.kabuk("kab", "#E0685A", "#FFD9C2"); d.duz("sed", "#EADFF5", "#FFFFFF"); d.altin(); wf = lambda p: s.near(p); h = z["neck"] - z["hem"]; th0 = 1.15; zm, A = z["hem"] + h * .52, h * .50
    path = [s.surf("torso+hips", k * TAU / 60, zm - A * math.cos(k * TAU / 60 - th0), .036 * H)[0] for k in range(60)]; s.tube(path, .0105 * H, "hal", wf, 8, True)
    c, n = s.surf("torso+hips", th0, zm - A - .035 * H, .050 * H); t = s.V((0, 0, 1)).cross(n).normalized(); up = s.V((0, 0, 1)); R = .088 * H; hw = lambda p: [(s.grp["Hips"], 1.0)]
    for side in (1, -1):   # iki kapak
        pts = []
        for j in range(9):
            r = j / 8; row = []
            for i in range(25): a = (i / 24 - .5) * 2.75; rib = 1 + .035 * math.cos(i / 24 * TAU * 9) * r; dm = .30 * (1 - r ** 2.2) * r ** .35 + .02; row.append(c - up * R * .52 + (t * math.sin(a) + up * math.cos(a) * 1.02) * R * r * rib * (1 - .0 * side) + n * side * dm * R * 1.25)
            pts.append(row)
        s.grid(pts, "kab", lambda i, j: (i / 24 * .9999, j / 8), hw, lambda p, q=side: n * q)
    for q in (-1, 1): s.ball(c - up * R * .50 + t * q * R * .20, R * .16, "kab", hw, 8, 6)
    s.ball(c + n * R * .40 - up * R * .02, R * .17, "sed", hw, 12, 8); s.tube([c + n * R * .30 + (t * math.cos(a) + up * math.sin(a)) * R * .20 - up * R * .02 for a in [k * TAU / 14 for k in range(14)]], R * .035, "altin", hw, 6, True)
    for q in (-1, 1): p = c + up * R * .42 + t * q * R * .46; s.ball(p, R * .085, "altin", hw, 8, 6)


@item
def bracelet_rope(s):
    """Arkadaşlık bileklikleri: iki bilekte örgü ipler ve boncuk."""
    d = s.d; H = s.H; d.ip("a", "#19B5C4", 4); d.ip("b", "#F2673F", 4); d.ip("c", "#FFC93C", 4); d.duz("tah", "#A8713A", "#D7A467"); d.duz("sed", "#EADFF5", "#FFFFFF")
    for side, q in (("Left", "armL"), ("Right", "armR")):
        a, b = s.bone[side + "ForeArm"], s.bone[side + "Hand"]; ax = (b - a).normalized(); x = ax.cross(s.V((0, 1, 0))).normalized(); y = ax.cross(x).normalized(); bv = s.bvh(q); wf = lambda p, q=q: s.near(p, q)
        for k, (t, col) in enumerate(((.60, "a"), (.72, "b"), (.84, "c"))):
            o = a + (b - a) * t; ring = []
            for i in range(28): e = i * TAU / 28; dd = x * math.cos(e) + y * math.sin(e); h = bv.ray_cast(o + dd * .5 * H, -dd); ring.append((h[0] if h[0] is not None and (h[0] - o).length < .14 * H else o + dd * .05 * H) + dd * .005 * H)
            s.tube(ring, .0092 * H, col, wf, 8, True)
            for i, kk in ((21, "tah"), (22, "sed"), (23, "tah")) if k == 1 else ((20 + k, "sed"),): s.ball(ring[i] + (ring[i] - o).normalized() * .006 * H, .0155 * H, kk, wf, 9, 6)


@item
def hat_beanie(s):
    """Örgü bere: başın kubbesini izler, kıvrık fitilli kenar, tepede iri ponpon."""
    d = s.d; H = s.H; d.orgu("org", ["#2AA894", "#23988A", "#2AA894", "#35B5A2"], 9); d.orgu("kat", ["#1C8A7B"], 8, True); d.ip("pon", "#2FAE9A", 7); w = s.bas(); wf = lambda p: w; top = s.zmin + H; z0 = s.eye[1] + (top - s.eye[1]) * .36; ni, nj = 56, 14; pts = []; g = .016
    for j in range(nj + 1): zz = z0 + (top - z0) * math.sin(j / nj * math.pi / 2); pts.append([s.surf("head", i * TAU / ni, min(zz, top - .0015 * H), g * H)[0] + s.V((0, 0, g * H * (j / nj) ** 2)) if j < nj else s.V((0, 0, top + g * H)) for i in range(ni)])
    s.grid(pts, "org", lambda i, j: ((i * 7 / ni) % 1 if (i * 7 / ni) % 1 or i == 0 else .9999, j / nj), wf, lambda p: p - s.V((0, 0, s.eye[1])), close=True)
    s.band("head", 0, TAU, lambda t: z0 + .012 * H, .060, "kat", wf, .016, 64, .016, 8, True, 6); r = random.Random(3); c = s.V((0, 0, top + .050 * H)); s.ball(c, .048 * H, "pon", wf, 18, 12, bump=lambda q: .94)
    for k in range(150): a, b = r.uniform(0, TAU), math.asin(r.uniform(-.8, 1)); q = s.V((math.cos(a) * math.cos(b), math.sin(a) * math.cos(b), math.sin(b))); s.leaf(c + q * .040 * H, q + s.V((r.uniform(-.3, .3), r.uniform(-.3, .3), r.uniform(-.3, .3))), s.V((q.y, -q.x, .3)), .024 * H, .008 * H, "pon", wf, .1, 2)


@item
def hat_star_antenna(s):
    """Yıldız anteni: bandı kubbeye yatar (hazır yay Seki'nin yassı başında havada kalıyordu, 27 Aralık 2026); tepesinde yay ve dolgun yıldız."""
    d = s.d; H = s.H; V = s.V; d.duz("ban", "#B7A2EA", "#D3C6F6"); d.duz("yan", "#35BFD0", "#86E6EE"); d.duz("yay", "#CFEFF6", "#F4FDFF"); d.duz("yil", "#F6B62A", "#FFDF6E"); w = s.bas(); wf = lambda p: w
    def uc(q):      # kulak ya da boynuz başlayınca bant orada biter
        o = s.dome(0, 0)[0]
        for k in range(1, 31):
            p = s.dome(0, q * k * .046)[0]
            if (p - o).length > .024 * H: return (k - 2) * .046
            o = p
        return 1.38
    lim = max(.5, min(uc(-1), uc(1)))
    for y, r, k_ in ((0, .0135, "ban"), (-.095, .0085, "yan"), (.095, .0085, "yan")): s.tube([s.dome(y * (1 - (k / 15 - 1) ** 8), (k / 15 - 1) * lim, .009 * H)[0] for k in range(31)], r * H, k_, wf, 9)
    def yildiz(c, R, n, up):
        t = up.cross(n).normalized(); u = n.cross(t).normalized(); pts = []
        for j in range(9):
            a = -math.pi / 2 + math.pi * j / 8; row = []
            for i in range(30): q = (i * 5 / 30) % 1.0; m = 1 - .50 * (min(q, 1 - q) * 2) ** .85; th = i * TAU / 30; row.append(c + (t * math.sin(th) + u * math.cos(th)) * R * m * math.cos(a) + n * R * .34 * math.sin(a))
            pts.append(row)
        s.grid(pts, "yil", lambda i, j: (i / 30, j / 8), wf, lambda p: p - c, close=True)
    for q in (-1, 1): p, n = s.dome(0, q * lim, .010 * H); s.ball(p + n * .004 * H, .027 * H, "yan", wf, 14, 8, (1, 1, .7), n); yildiz(p + n * .021 * H, .017 * H, n, V((0, 0, 1)))
    p, n = s.dome(0, 0, .016 * H); e = V((.10, 0, 1)).normalized(); x = e.cross(V((0, 1, 0))).normalized(); y = x.cross(e).normalized(); s.ball(p, .020 * H, "yan", wf, 14, 7, (1, 1, .6), V((0, 0, 1)))
    s.tube([p + e * (.012 + .112 * k / 66) * H + (x * math.cos(k * TAU * 5.5 / 66) + y * math.sin(k * TAU * 5.5 / 66)) * .0155 * H for k in range(67)], .0042 * H, "yay", wf, 6); yildiz(p + e * .163 * H, .050 * H, V((0, -1, 0)), e)


@item
def headphones(s):
    """Kulaklık: bandı başın üstüne yatar, yastıkları yan yüzeye oturur; üstünde küçük dalga."""
    d = s.d; H = s.H; d.duz("ban", "#F2788F", "#F58FA3"); d.duz("yas", "#E8657C", "#F58FA3"); d.duz("kap", "#F9A9A2", "#FFD2C9"); d.altin(); d.duz("dal", "#19B5C4", "#7FE3EA"); w = s.bas(); wf = lambda p: w; ez = s.eye[1]; lim = 1.38
    for y, r in ((0, .0165), (-.10, .0095), (.10, .0095)): s.tube([s.dome(y * (1 - (k / 15 - 1) ** 2), (k / 15 - 1) * lim, .015 * H)[0] for k in range(31)], r * H, "ban" if y == 0 else "yas", wf, 9)
    for q in (-1, 1):
        p, n = s.surf("head", q * math.pi / 2, ez - .012 * H, 0); n = (n + s.V((0, 0, .12))).normalized(); c = p + n * .012 * H; s.ball(c, .066 * H, "yas", wf, 20, 8, (1, 1, .42), n); s.ball(c + n * .022 * H, .056 * H, "ban", wf, 20, 8, (1, 1, .42), n); s.ball(c + n * .038 * H, .036 * H, "kap", wf, 16, 8, (1, 1, .36), n)
        t = n.cross(s.V((0, 0, 1))).normalized(); u = t.cross(n).normalized(); s.tube([c + n * .052 * H + t * x * .019 * H + u * math.sin(x * 3.1) * .009 * H for x in (-1, -.66, -.33, 0, .33, .66, 1)], .0042 * H, "dal", wf, 6); s.tube([c + u * .055 * H + n * .006 * H, c + u * .080 * H - n * .004 * H], .0135 * H, "altin", wf, 8)


def eyes(stage, H, zmin): import json, os; q = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "vucut.json")))[stage if stage.startswith("pet_") else "pet_13_" + stage]; return q["goz"][0], q["goz"][2], q["gozr"]      # ölçü art/arkadas/olcu.py


def build(sid, arm, body, z, stage, cats, giyinik):
    """Aksesuarın ağını kurar → (mesh, Doku)."""
    import bpy
    from mathutils import Vector as V
    from mathutils.bvhtree import BVHTree
    from mathutils.kdtree import KDTree
    zmin = min((body.matrix_world @ v.co).z for v in body.data.vertices); d = Doku(); s = Orgu(V, KDTree, BVHTree, body, arm, z, eyes(stage, z["H"], zmin), d, cats); s.giyinik = giyinik; s.bone = {b.name.split(":")[-1]: arm.matrix_world @ b.head_local for b in arm.data.bones}; KARO[sid](s)
    me = bpy.data.meshes.new(sid); inv = body.matrix_world.inverted(); me.from_pydata([inv @ p for p in s.v], [], s.f); uv = me.uv_layers.new(name="UVMap").data; k = 0
    for f, u in zip(me.polygons, s.uv):
        f.use_smooth = True
        for li, q in zip(f.loop_indices, u): uv[li].uv = q
    return me, d, s.w
