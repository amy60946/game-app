"""Okti'nin derisi: renk geçişi, kabartı (papilla), renk kesecikleri (kromatofor), deri dokusu; vantuz, göz ve dudak parçaları.
Hepsi ağın köşelerinde hesaplanır (yüksek ağ), sonra oyun ağına pişirilir. Renkler sRGB."""
import numpy as np
from scipy.spatial import cKDTree
from sdf import spline


def hexc(s): return np.array([int(s[i:i + 2], 16) for i in (0, 2, 4)]) / 255.


C = dict(tepe=hexc('4F62E8'), ust=hexc('3F8FF0'), orta=hexc('35BFE6'), alt=hexc('6FE3DC'), karin=hexc('A9F0E2'), ic=hexc('E9C8F2'), ic2=hexc('C79BE8'),
         leke=hexc('3A4FD0'), acik=hexc('9CF3F0'), uc=hexc('5A55E0'), dudak=hexc('FF6A5E'), dudak2=hexc('D9364A'), agiz=hexc('6E1230'),
         vantuz=hexc('F3DDF6'), vantuz2=hexc('D9BDEF'), cukur=hexc('A98FD6'))


def palet(sp): C.update({k: hexc(v) for k, v in sp['renk'].items()}); return C


def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): t = np.asarray(t)[..., None]; return a * (1 - t) + b * t


def nearest(p, L):
    """Her nokta için en yakın kol: sıra, eğri üstü oran, vantuz yüzüyle açı (1 = vantuz yüzü), yüzeye oran."""
    best = np.full(len(p), 9.); idx = np.zeros(len(p), int); u = np.zeros(len(p)); w = np.zeros(len(p))
    for i, l in enumerate(L):
        d, j = cKDTree(l.c).query(p); s = d - l.r[j]; m = s < best
        q = p - l.c[j]; q /= np.linalg.norm(q, axis=1)[:, None] + 1e-9
        best[m] = s[m]; idx[m] = i; u[m] = (j / (len(l.c) - 1))[m]; w[m] = (q * l.v[j]).sum(1)[m]
    return idx, u, w, best


def blue(p, r, rng):
    """Yüzeye eşit dağılmış noktalar (Poisson): kabartı ve lekelerin yeri."""
    q = p[rng.permutation(len(p))]; g = {}; out = []; cell = r / np.sqrt(3)
    for x in q:
        k = tuple(np.floor(x / r).astype(int)); ok = True
        for a in (-1, 0, 1):
            for b in (-1, 0, 1):
                for c in (-1, 0, 1):
                    for y in g.get((k[0] + a, k[1] + b, k[2] + c), ()):
                        if ((x - y) ** 2).sum() < r * r: ok = False; break
                    if not ok: break
                if not ok: break
            if not ok: break
        if ok: g.setdefault(k, []).append(x); out.append(x)
    return np.array(out)


def skin(v, n, L, sp, rng, part):
    """(renk, kabartı yüksekliği) her köşe için."""
    palet(sp); kisa = sp['stage'] == 'yavru'; sc = 1.0 if kisa else .80
    z = v[:, 2]; top = sp['top']; hz = sp['face'][0][2]
    idx, u, w, dist = nearest(v, L); names = np.array([l.name for l in L]); nm = names[idx]
    on = smooth(.035, -.004, dist)                                       # kol yüzeyi mi
    # baş kolunun ucu mantoya yaklaşınca mantonun ona bakan yüzü kol sayılmasın (leylak leke): yüzey kolun kendi dışına bakmalı
    for i, l in enumerate(L):
        if not l.name.startswith('head'): continue
        M = idx == i; q = v[M] - l.c[np.rint(u[M] * (len(l.c) - 1)).astype(int)]; dis = smooth(.05, .45, (q * n[M]).sum(1) / (np.linalg.norm(q, axis=1) + 1e-9))
        on[M] *= dis * (1 - smooth(.45, .60, u[M]) * smooth(.002, .007, dist[M]))      # kolun serbest yarısında yalnız kendi yüzeyi
    head = z > (sp['web'][3] - .10); isarm = np.char.startswith(nm, 'arm') | np.char.startswith(nm, 'thumb') | np.char.startswith(nm, 'fing')
    ishead = np.char.startswith(nm, 'head'); isleg = np.char.startswith(nm, 'leg') | np.char.startswith(nm, 'toe')
    tip = np.where(np.char.startswith(nm, 'arm'), smooth(.55, 1, u), np.where(np.char.startswith(nm, 'leg'), smooth(.30, 1.10, u) * .85, smooth(*sp.get('uc_u', (.35, 1)), u)))
    # taban: tepede çivit, aşağı doğru turkuaz (bugünkü Okti'nin rengi), karın açık
    hh = (z - hz) / (top - hz)
    c = mix(C['alt'], C['orta'], smooth(-.55, .05, hh)); c = mix(c, C['ust'], smooth(.05, .55, hh)); c = mix(c, C['tepe'], smooth(.50, 1.0, hh))
    body = smooth(.25, .75, part)
    cb = mix(C['orta'], C['alt'], smooth(.30, .75, z / sp['torso'][1][0][2])); belly = smooth(.25, .95, -n[:, 1]) * smooth(.22, .06, np.abs(v[:, 0]) / (1 if kisa else .75))
    cb = mix(cb, C['karin'], .75 * belly * (1 - on * (isarm | isleg)))
    c = mix(c, cb, body)
    c = mix(c, C['uc'], .85 * tip * on)                                  # uçlar çivit
    under = smooth(.35, .80, w) * on * np.where(isarm, smooth(.22, .42, u), np.where(np.char.startswith(nm, 'leg'), smooth(.34, .48, u) * smooth(.86, .74, u), np.where(ishead, smooth(*sp.get('alt_u', (.22, .40)), u), 1.)))
    sole = smooth(-.35, -.85, n[:, 2]) * (z < .12 * (1 if kisa else .8)) * body; under = np.maximum(under * (1 - .0 * sole), sole)
    face = np.exp(-((v - np.array([0, sp['face'][0][1] - sp['face'][1][1], hz])) / (np.array([.30, .30, .20]) * sc)) ** 2 @ np.ones(3))
    c = mix(c, C['alt'], .55 * face * (1 - body))
    e_ = sp['eye']                                                       # yanakta hafif pembe: sıcak ifade
    for s in (1, -1): c = mix(c, hexc('F2A3C4' if 'agiz3' not in sp else 'E9B4F2'), (.42 if 'agiz3' not in sp else .60) * np.exp(-(np.linalg.norm((v - np.array(e_['c']) * [s, 1, 1] - np.array([s * .72, .25, -1.28]) * e_['r']) / (e_['r'] * np.array([.80, 1.2, .50])), axis=1)) ** 2) * (1 - body))
    # deri dokusu: küçük, yumuşak hücreler (gerçek ahtapotun ağ desenli derisi)
    r = .026 * sc; s1 = blue(v[::3], r, rng); d, j = cKDTree(s1).query(v, k=6); amp = rng.uniform(.35, 1.0, len(s1)); wid = rng.uniform(.30, .74, len(s1)) * r
    peb = (amp[j] * np.exp(-(d / wid[j]) ** 2)).sum(1); cell = np.clip(peb, 0, 1); calm = np.clip(1 - 1.15 * face - .75 * belly * body - .85 * under, .08, 1)
    h = (peb - .5) * .0024 * sc * calm * (1 - .52 * (1 - body) * smooth(.1, .5, hh))
    tone = amp[j[:, 0]]
    c = mix(c, C['leke'], (.16 * (1 - cell)) * calm); c = mix(c, C['acik'], .16 * smooth(.5, 1, cell) * calm)
    # kabartılar: tepede, sırtta ve kolların dışında iri; yüzde ve karında yok
    back = smooth(-.2, .5, n[:, 1]); dome = smooth(.25, .75, hh)
    s2 = blue(v[::5], .088 * sc, rng); big = rng.uniform(.45, 1.0, len(s2)) ** 1.4 * .030 * sc
    d2, j2 = cKDTree(s2).query(v); prof = np.exp(-(d2 / big[j2]) ** 2 * 1.4); zone = np.clip(np.where(part < .5, .25 + .75 * np.maximum(dome, back), .35 + .35 * back + .35 * (isarm | isleg)), 0, 1) * calm
    h += prof * big[j2] * .11 * zone
    c = mix(c, C['acik'], .38 * prof ** 2 * zone)
    # renk kesecikleri: mantoda üç büyük, asimetrik öbek (arkadan tanınsın) + seyrek küçük benek
    R = sp['dome'][0][1][0]; o = np.array(sp['dome'][0][0]); K = [((-.42, .92, .34), .56), ((.60, .84, -.10), .44), ((.22, .70, .92), .40)]
    q = (v - o) / R; ob = np.max([smooth(w_ * 1.05, w_ * .45, np.linalg.norm(q - k, axis=1)) for k, w_ in K], 0) * (1 - body); c = mix(c, C['leke'], .30 * smooth(.05, .8, ob))      # öbeğin altı bir ton koyu: uzaktan tek leke okunur
    limbz = body * (.35 * back + .45 * tip * on + .12)
    for gap, rad, a, big_ in ((.088, .030, .52, True), (.050, .0115, .46, False)):
        s3 = blue(v[::4], gap * sc, rng); rr = rng.uniform(.62, 1.15, len(s3)) * rad * sc; jj = cKDTree(v).query(s3)[1]; pr = np.clip(ob[jj] * 1.3 + limbz[jj] * (.55 if big_ else .9) + (0 if big_ else .10), 0, 1) * (1 if big_ else .80); keep = rng.random(len(s3)) < pr * (sp.get('benek', 1) if not big_ else 1)
        d3, j3 = cKDTree(s3).query(v); q3 = (v - s3[j3]) / (rr[j3][:, None] + 1e-9); wob = 1 + .12 * np.sin(2.1 * q3[:, 0] + j3) + .12 * np.sin(2.3 * q3[:, 2] + 2 * j3)
        c = mix(c, C['leke'], a * smooth(1.14, .80, d3 / (rr[j3] * wob)) * keep[j3] * smooth(.15, .6, calm))
    c = mix(c, mix(C['ic'], C['ic2'], .5 * tip), .92 * under)            # vantuz yüzü: açık leylak
    if 'agiz3' in sp:                                                    # ağız içi, altta yumuşak somon kenar, üstte ince petrol çizgi
        a = sp['agiz3']; dm = a.d(v[:, 0], v[:, 1], v[:, 2])[0]; yk = np.abs(v[:, 1] - a.c[1]) < .09; X = v[:, 0] / a.w; alt_ = smooth(.004, -.010, v[:, 2] - a.c[2] - a.gul * X ** 2); q_ = sp['b']; ken = smooth(.0125 * q_, .004 * q_, dm) * (1 - .55 * (1 - alt_)) * yk
        c = mix(c, mix(hexc('2C6F86'), hexc('EE9A88'), alt_), .85 * ken * smooth(.0105 * q_ * (.35 + .65 * alt_) + .002, .003, dm)); c = mix(c, hexc('5A2A4A'), smooth(.0030, -.0005, dm) * yk); h = h * (1 - ken)
    return np.clip(c, 0, 1), h, dict(under=under, on=on, u=u, idx=idx)


# ---- vantuz: tek çizim, oyunda da aynı küçük doku karesini kullanır
PROF = [(1.00, -.30), (1.02, .02), (.98, .22), (.84, .34), (.66, .30), (.50, .12), (.36, -.06), (.0, -.14)]


def sucker_mesh(seg, rings=PROF):
    v = []; uv = []; f = []
    for r, z in rings[:-1]:
        a = np.arange(seg) * 2 * np.pi / seg; v += [(r * np.cos(t), r * np.sin(t), z) for t in a]; uv += [(.5 + .48 * r / 1.02 * np.cos(t), .5 + .48 * r / 1.02 * np.sin(t)) for t in a]
    m = len(v); v.append((0, 0, rings[-1][1])); uv.append((.5, .5))
    for i in range(len(rings) - 2):
        for j in range(seg):
            a, b = i * seg + j, i * seg + (j + 1) % seg; f += [(a, b, b + seg), (a, b + seg, a + seg)]
    b0 = (len(rings) - 2) * seg
    for j in range(seg): f.append((b0 + j, b0 + (j + 1) % seg, m))
    return np.array(v), np.array(uv), np.array(f)


def suckers(L, F, sp):
    """İki sıralı, şaşırtmalı, uca doğru küçülen vantuzlar: (merkez, yön, yarıçap, kol sırası, oran). Sayı ve çap SPEC'te."""
    out = []; rule = {'arm': (.40, .97), 'thumb': (.42, .92), 'leg': (.40, .74), 'head': (.36, .97)}; big, small = sp['cap']

    def put(c, d, r, rad, i, u):
        t = np.linspace(.3 * r, 2.4 * r, 80); f = F.sample(c + d * t[:, None]); h = np.argmax(f > 0); p = c + d * t[h]; e = F.h
        gr = np.array([F.sample((p + e * o)[None])[0] - F.sample((p - e * o)[None])[0] for o in np.eye(3)]); gr /= np.linalg.norm(gr) + 1e-9
        if f[h] > 0 and gr.dot(d) > .45 and not (p[2] < .025): out.append((p, gr, rad, i, u))
    for i, l in enumerate(L):
        key = next(k for k in rule if l.name.startswith(k)); a, b = rule[key] if key != 'head' else getattr(l, 'bas', None) or sp.get('vantuz_bas', rule[key]); n = getattr(l, 'say', None) or sp['say'][key]; n = int(2 * n) / 2; q = np.linspace(0, 1, int(2 * n))
        rad = big + (small - big) * q ** .9; rad = rad * {'thumb': .55, 'head': .92, 'leg': 1.0, 'arm': 1.0}[key]
        if key == 'leg': rad = big * (.62 + .38 * q)
        s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(l.c, axis=0), axis=1))]; w = np.r_[0, np.cumsum(rad[:-1] + rad[1:])]; pos = (a + (b - a) * w / w[-1]) * s[-1]
        for m in range(int(2 * n)):
            j = np.interp(pos[m], s, np.arange(len(s))); k = min(int(j), len(s) - 2); g = lambda x: x[k] + (x[k + 1] - x[k]) * (j - k); r = g(l.r); side = 1 if m % 2 else -1
            an = np.radians(31) * side; d = g(l.v) * np.cos(an) + g(l.b) * np.sin(an); put(g(l.c), d / np.linalg.norm(d), r, min(rad[m], r * .46), i, pos[m] / s[-1])
    t = sp['toe']                                              # ayak ucunda, önden görünen küçük dizi
    for s in (1, -1):
        i = next(k for k, l in enumerate(L) if l.name == ('legL' if s > 0 else 'legR'))
        for an in np.linspace(-58, 58, t['n']): w = np.radians(an + 6 * s); d = np.array([np.sin(w), -np.cos(w), -.22]); put(np.array(t['c']) * [s, 1, 1], d / np.linalg.norm(d), .10, t['r'] * (1 - .25 * abs(an) / 58), i, .95)
    return out


def place(mesh, items, lift=0.0):
    """Vantuz ağını yüzeye dizer."""
    v0, uv0, f0 = mesh; V = []; UV = []; Fc = []; own = []
    for k, (p, n, r, *_rest) in enumerate(items):
        a = np.cross(n, [0, 0, 1] if abs(n[2]) < .9 else [1, 0, 0]); a /= np.linalg.norm(a); b = np.cross(n, a)
        V.append(p + r * (v0[:, :1] * a + v0[:, 1:2] * b + (v0[:, 2:] + lift) * n)); UV.append(uv0); Fc.append(f0 + k * len(v0)); own.append(np.full(len(v0), k))
    return np.vstack(V), np.vstack(UV), np.vstack(Fc), np.concatenate(own)
