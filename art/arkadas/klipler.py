"""Klipler: sayılar Astra 6.3 yönetmen rehberinden (çözümleme notu (yerel)). Her klip kare listesi döndürür: [{poz}], fps 30 (FBX 60'a örneklenir).

Adlar: x y z gövde kayması (m) · hz kalça · don ox oy bütün gövde · kx.. kalça · gx.. gövde · bx.. baş · kLk/i/d/y/e/s/t kol: yana açıklık, öne, dirsek, içe, bilek, el yana, burulma
aLx/y/z/p/d ayak hedefi · kpL kapak · al alt kapak · gx_/gz_ bakış · aw ah ag ağız · yn yanak · '<zincir>:x' zincirin kemik başına kıvrımı"""
import numpy as np
from iskelet import anahtar
FPS = 30; S = lambda a: np.sin(2 * np.pi * a)


def y_(**k): return k


# ---- yüzler (Astra bölüm 7)
NOTR = y_(kpL=.98, kpR=.98, al=0, gx_=0, gz_=0, bb=1., aw=.92, ah=.55, ag=.0, yn=0)
MUTLU = y_(kpL=.92, kpR=.92, al=.15, gx_=0, gz_=.04, bb=1.04, aw=1., ah=.85, ag=.15, yn=.5)
COK = y_(kpL=.96, kpR=.96, al=.50, gx_=0, gz_=.06, bb=1.08, aw=1.1, ah=1.2, ag=.35, yn=1.)
GUL = y_(kpL=0., kpR=0., al=1., gx_=0, gz_=0, bb=1., aw=1.12, ah=1.3, ag=.4, yn=1.2)
SASKIN = y_(kpL=1.14, kpR=1.14, al=0, gx_=0, gz_=0, bb=.84, aw=.62, ah=1.35, ag=-.7, yn=.1)
MERAK = y_(kpL=1.05, kpR=1.05, al=0, gx_=.16, gz_=0, bb=1.07, aw=.62, ah=.55, ag=-.4, yn=.2)
KIRP = y_(kpL=0., kpR=0.); UYKU = y_(kpL=0., kpR=0., al=0, gx_=0, gz_=-.05, bb=1., aw=.72, ah=.12, ag=.1, yn=.3); ODAK = y_(kpL=1., kpR=1., al=.10, gx_=0, gz_=-.05, bb=1.02, aw=.8, ah=.2, ag=.1, yn=.1)
KIS = y_(kpL=.86, kpR=.86, al=.60, gx_=0, gz_=-.05, aw=.75, ah=.18, ag=.1, yn=.3)

# ---- kişilik: dongu = (süre, adım, kalça cm, öne, yan, kol, diz/ayak cm, ek°, baş)
K = {
 'okti': dict(tempo=.95, kk=34, kd=16, ky=6, dur=.0, idle=(3.2, 0, 1.8, 2, 2, 4), walk=(1.2, .60, 4.5, 5, 5, 22, 9, .80), run=(.70, .84, 7, 12, 7, 42, 24, .85), zip=((.20, .88), (.10, 1.10), (.20, 1.02), (.20, 1.06), (.10, .85), (.30, 1.)), yay={'': (1.9, .30, .8, 16)}),
 'cit': dict(tempo=1.15, kk=26, kd=34, ky=16, idle=(2.6, 0, 1.5, 4, 2, 5), walk=(1.0, .50, 5, 7, 5, 28, 11, .70), run=(.50, .60, 8, 16, 6, 52, 29, .75), zip=((.15, .86), (.15, 1.12), (.20, 1.), (.20, 1.05), (.10, .87), (.30, 1.)), yay={'kulak': (3.6, .30, .55, 15), 'kuyruk': (2.6, .36, .42, 9)}),
 'seki': dict(tempo=1.08, kk=34, kd=26, ky=6, idle=(2.8, 0, 1.3, 3, 3, 4), walk=(1.1, .55, 3.8, 8, 6, 25, 10, .80), run=(.60, .72, 6, 19, 8, 46, 26, .85), zip=((.20, .90), (.10, 1.13), (.20, 1.03), (.20, 1.07), (.15, .89), (.25, 1.)), yay={'': (2.2, .34, .6, 10)}),
 'tini': dict(tempo=.90, kk=34, kd=18, ky=10, idle=(3.6, 0, 2.4, 1, 3, 6), walk=(1.133, .56, 5, 4, 6, 24, 12, .85), run=(.70, .84, 9, 11, 8, 39, 31, .85), zip=((.20, .85), (.10, 1.12), (.20, 1.01), (.20, 1.05), (.10, .83), (.30, 1.)), yay={'': (1.9, .26, 1.0, 22)}),
 'komur': dict(tempo=.85, kk=30, kd=22, ky=14, idle=(3.8, 0, 1.2, 5, 2, 3), walk=(1.133, .56, 3.5, 9, 7, 20, 8, .75), run=(.633, .74, 5.5, 17, 9, 36, 21, .80), zip=((.25, .90), (.05, 1.08), (.20, 1.), (.20, 1.04), (.15, .86), (.25, 1.)), yay={'': (3.2, .40, .6, 14)})}


def kim(ad): return 'okti' if ad.startswith('okti') else ad


def taban(ad): k = K[kim(ad)]; return dict(kLk=k['kk'], kRk=k['kk'], kLd=k['kd'], kRd=k['kd'], kLy=k['ky'], kRy=k['ky'], **NOTR)


def ekler(ad, z, t=0.):
    """zincirlerin duruşu: ortak ad → bu karakterin zinciri"""
    return z


def goz_kirp(P, kareler):
    for k in kareler:
        for d, a in ((-2, .55), (-1, .05), (0, 0.), (1, .35), (2, .75), (3, .95)):
            q = P[(k + d) % len(P)]; q['kpL'] = min(q['kpL'], a); q['kpR'] = min(q['kpR'], a)


def idle(ad):
    k = K[kim(ad)]; T, _, kc, one, yan, kol = k['idle']; n = round(T * FPS); P = []
    for i in range(n):
        t = i / n; p = taban(ad); b = .5 - .5 * np.cos(2 * np.pi * t); p.update(ez=1 + kc / 100 * (b - .5) * .9, gx=one * .5 + one * .4 * S(t), gy=yan * .5 * S(t - .1), oy=0, hx=.008 * S(t), bx=-one * .3 - 1.2 * S(t - .12), by=-yan * .6 * S(t - .22), bz=4 * S(t * 1 - .3))
        for s, f in (('L', 0), ('R', .08)): p[f'k{s}k'] += kol * .7 * S(t - .15 - f); p[f'k{s}i'] = kol * .6 * S(t - .3 - f)
        g = np.clip(np.interp(t, [0, .30, .34, .55, .59, .80, .84, 1], [0, 0, .13, .13, -.13, -.13, 0, 0]), -1, 1); p['gx_'] = g; p['bz'] += np.interp(t, [0, .36, .44, .60, .68, .85, .95, 1], [0, 0, -7, -7, 7, 7, 0, 0]) * -1 * -1; P.append(p)
    _ek_dongu(ad, P, 'idle'); goz_kirp(P, [round(n * .33), round(n * .82)] + ([round(n * .82) + 7] if kim(ad) == 'cit' else [])); return P


def _ek_dongu(ad, P, klip):
    """eklerin etkin (fizikten ayrı) hareketi: kuyruk dengesi, kulak, huni, baş kolu dalgası"""
    a = kim(ad); n = len(P); g = dict(idle=.45, walk=1., run=1.5)[klip]; tur = 1
    for i, p in enumerate(P):
        t = i / n
        if a == 'okti':
            for j in range(7):
                for s, sg in (('L', 1), ('R', -1)):
                    w = (.65 if j < 3 else 1. if j < 5 else .85) * g * 6.5; f = t * (1 if klip == 'idle' else 2) - .06 * j - (0 if sg > 0 else .09)
                    for q, m in enumerate((.20, .35, .45)): p[f'head{j}{s}{q}:y'] = -sg * w * m * 2.2 * S(f - .11 * q); p[f'head{j}{s}{q}:z'] = sg * w * m * 1.0 * S(f - .25 - .11 * q)
        elif a == 'cit':
            for q in range(4): p[f'kuyruk{q}:z'] = 4 * g * S(t - .09 * q); p[f'kuyruk{q}:x'] = 2 * g * S(2 * t - .10 * q)
            for s, sg, f in (('L', 1, 0), ('R', -1, .5)):
                v = max(0, S(t + f - .1)) ** 6 * (9 if klip == 'idle' else 8); p[f'kulak{s}:y'] = sg * v
        elif a == 'seki':
            for q in range(5): p[f'kuyruk{q}:z'] = 7 * g * S(t - .13 * q); p[f'kuyruk{q}:x'] = 1.5 * g * S(2 * t - .1 * q)
        elif a == 'tini':
            for s, sg, f in (('L', 1, 0), ('R', -1, .10)):
                for q in range(2): p[f'huni{s}{q}:y'] = sg * 6 * g * S((1 if klip == 'idle' else 2) * t - f - .12 * q); p[f'huni{s}{q}:z'] = sg * 5 * g * S(t - f - .2)
        elif a == 'komur': [p.__setitem__(f'kuyruk{q}:z', 8 * g * S(t * 2 - .1 * q)) for q in range(2)]


def yuru(ad, klip):
    """ayak hedefleriyle yürüme/koşma: basan ayak yerde sabit hızla geriye kayar (dünya konumu sabit)"""
    a = kim(ad); k = K[a]; T, adim, kc, one, yan, kol, ayak, bas = k[klip]; n = round(T * FPS); kos = klip == 'run'; bs = .34 if kos else .58; V = 2 * adim / T; P = []        # bs: ayağın yerde kaldığı oran
    dar = dict(okti=.012, cit=.01, seki=.0, tini=.02 if not kos else -.015, komur=-.005)[a]
    for i in range(n):
        t = i / n; p = taban(ad); p.update(MUTLU if kos else NOTR | y_(aw=1., ah=.7, yn=.3))
        for s, f in (('L', 0.), ('R', .5)):
            u = (t + f) % 1; L = V * T * bs
            if u < bs: w = u / bs; y = -L / 2 + L * w; z = 0.; pt = (-16 if kos else -20) * max(0, 1 - w / .16) + (26 if kos else 24) * max(0, (w - .72) / .28) ** 1.4; z = .10 * np.sin(np.radians(max(0, pt))) * (.9 if pt > 0 else 0) + .035 * np.sin(np.radians(max(0, -pt)))
            else:
                w = (u - bs) / (1 - bs); e = w * w * (3 - 2 * w); y = L / 2 - L * e; h = ayak / 100 * (1. if not kos else .95); z = h * np.sin(np.pi * w ** .85) ** 1.1 + .085 * (1 - w) ** 3 * (.42 if not kos else .5); pt = (24 if not kos else 34) * (1 - w) ** 1.3 - (18 if not kos else 14) * w ** 2
            p[f'a{s}y'] = y; p[f'a{s}z'] = z; p[f'a{s}p'] = pt; p[f'a{s}x'] = -dar * 2; p[f'a{s}d'] = 5
        fz = t * 2; h = kc / 100
        p['hz'] = (-h * .5 * np.cos(2 * np.pi * (fz - .20)) - h * .30 - (.022 if a in ('komur', 'tini') else 0) if not kos else h * .5 * -np.cos(2 * np.pi * (fz - .14)) + h * .15); p['z'] = 0 if not kos else .055 * max(0, np.sin(2 * np.pi * (fz - .42))) ** 1.0
        p['ez'] = 1 + (.012 if not kos else .035) * -np.cos(2 * np.pi * (fz - .17)); p['hx'] = -.016 * S(t + .02) * -1 * (1.4 if a == 'komur' else 1)
        p['gx'] = one + 1.5 * S(fz - .1); p['ky'] = yan * .55 * S(t + .02); p['gy'] = -yan * .9 * S(t + .02); p['kz'] = -(7 if not kos else 10) * np.cos(2 * np.pi * t); p['gz'] = (12 if not kos else 18) * np.cos(2 * np.pi * t)
        p['bx'] = -one * bas - 1.5 * S(fz - .22); p['by'] = yan * bas * .5 * S(t - .02); p['bz'] = -(5 if not kos else 8) * np.cos(2 * np.pi * t) * bas
        for s, sg in (('L', 1), ('R', -1)):
            c = -sg * np.cos(2 * np.pi * (t - .04)); p[f'k{s}i'] = kol * c + (4 if not kos else 6); p[f'k{s}d'] = k['kd'] + ((10 + 10 * c) if not kos else (52 + 12 * c)); p[f'k{s}k'] += (2 if not kos else 6) + 3 * S(fz); p[f'k{s}e'] = 10 * -np.cos(2 * np.pi * (t - .16)) * -sg * -1; p[f'k{s}y'] = k['ky'] + (6 if not kos else 14)
        if a == 'komur': p['kLt'] = p['kRt'] = -40
        P.append(p)
    _ek_dongu(ad, P, klip); goz_kirp(P, [round(n * .7)] if not kos else []); return P


def _kol(k=None, i=None, d=None, y=None, e=None, s=None, yan='LR'):
    o = {}
    for q in yan:
        for ad, v in (('k', k), ('i', i), ('d', d), ('y', y), ('e', e), ('s', s)):
            if v is not None: o[f'k{q}{ad}'] = v
    return o


def _ayak(z=0., y=0., p=0., x=0., yan='LR'): return {f'a{q}{n}': v for q in yan for n, v in (('z', z), ('y', y), ('p', p), ('x', x))}


def zipla(ad):
    """hazırlık · kalkış · tepe (30 cm) · düşüş · iniş · toparlanma"""
    a = kim(ad); k = K[a]; Z = k['zip']; t = np.cumsum([0] + [z for z, _ in Z]); T = t[-1] + .25; n = round(T * FPS); B = taban(ad); g = {q: B[q] for q in B if q[0] == 'k' and q[1] in 'LR'}; t0 = .10
    egil = dict(okti=14, cit=20, seki=22, tini=8, komur=24)[a]; cok = dict(okti=.10, cit=.10, seki=.105, tini=.07, komur=.09)[a]
    TP = dict(okti=(_kol(98, 10, 8, 0), COK), cit=(_kol(30, 60, 78, 36), COK), seki=(_kol(82, 30, 22, 0), MUTLU), tini=(_kol(105, 0, 10, 0), COK), komur=(_kol(62, 34, 20, 0), SASKIN | y_(ag=.2, aw=.95)))[a]
    DS = dict(okti=(_kol(60, 50, 20, 6), SASKIN | y_(ag=.1, aw=.9)), cit=(_kol(74, 34, 26, 0), SASKIN), seki=(_kol(92, 6, 10, 0), ODAK), tini=(_kol(128, 10, 6, 0), MERAK), komur=(_kol(46, 58, 18, 0), ODAK))[a]
    ayT = dict(okti=(.13, .02, 22), cit=(.15, .02, 26), seki=(.11, .06, 24), tini=(.06, .0, 20), komur=(.08, .02, 18))[a]
    ks = [(0, B | y_(ez=1., hz=0., gx=0., bx=0., kx=0.) | _ayak()), (t0 + t[1], ODAK | y_(ez=Z[0][1], hz=-cok, gx=egil, bx=-egil * .6, kx=6) | _kol(g['kLk'] + 6, -42, 12) | _ayak()),
          (t0 + t[2], y_(ez=Z[1][1], hz=0., gx=-5, bx=-8, kx=0) | MUTLU | _kol(g['kLk'] + 26, 58, 18) | _ayak(0, .03, 34)), (t0 + t[3], y_(ez=Z[2][1], gx=3, bx=0) | TP[0] | TP[1] | _ayak(*ayT)),
          (t0 + t[4] - .02, y_(ez=Z[3][1], gx=5, bx=6, gz_=-.09) | DS[1] | y_(gz_=-.09) | DS[0] | _ayak(.0, -.03, -12)), (t0 + t[4] + .5 * Z[4][0], y_(hz=-cok * .9)), (t0 + t[5], y_(ez=Z[4][1], hz=-cok * 1.35, gx=egil * .95, bx=-egil * .5) | KIS | y_(kpL=.05, kpR=.05) | _kol(g['kLk'] + 18, 26, 16) | _ayak()),
          (t0 + t[5] + .16, y_(ez=1.035, hz=.0, gx=-2, bx=2) | MUTLU | _kol(g['kLk'] + 4, 2, g['kLd'])), (t0 + t[6], y_(ez=1., gx=0, bx=0) | MUTLU | g | y_(kLi=0, kRi=0)), (T, B | y_(ez=1.))]
    P = anahtar(ks, T, n); tk, ti = t0 + t[2], t0 + t[4]; 
    for i, p in enumerate(P):
        s = i * T / n; u = (s - tk) / (ti - tk); p['z'] = .30 * 4 * u * (1 - u) if 0 < u < 1 else 0.
        h = np.clip((s - t0) / (T - t0), 0, 1)
        if 0 < u < 1: p['hz'] = p.get('hz', 0) * 0
    if a == 'seki':
        for i, p in enumerate(P):
            s = i * T / n; w = np.exp(-((s - t0 - t[3]) / .13) ** 2); p['aLz'] += .05 * w; p['aRy'] += .07 * w
    return P


def _dalga(P, f): [f(p, i / len(P), i / FPS) for i, p in enumerate(P)]; return P


def happy(ad):
    a = kim(ad); T = dict(okti=1.6, cit=1.2, seki=1.4, tini=1.8, komur=1.7)[a]; n = round(T * FPS); m = dict(okti=2, cit=3, seki=2, tini=3, komur=2)[a]; B = taban(ad); P = []
    for i in range(n):
        t = i / n; p = dict(B); p.update(COK); f = (t * m) % 1; z = max(0, np.sin(2 * np.pi * (f - .22))); yk = dict(okti=.10, cit=.11, seki=.03, tini=.05, komur=.045)[a]; p['z'] = yk * z; c = max(0, np.cos(2 * np.pi * f)); p['ez'] = 1 + .06 * z - .085 * c * (1 if a != 'seki' else .5); p['hz'] = -.045 * c
        for s in 'LR': p[f'a{s}p'] = 26 * z; p[f'a{s}z'] = .03 * z
        w = S(t * m); p['bx'] = -6 + 4 * c; p['by'] = 6 * S(t * m / 2 if m % 2 == 0 else t); 
        if a == 'okti': p.update(_kol(92 + 24 * w, 10, 18, 0, None, 14 * S(t * m - .15))); p['gy'] = 4 * S(t)
        if a == 'cit': p.update(_kol(40, 88 + 10 * w, 70, 34)); [p.__setitem__(f'kuyruk{q}:z', 13 * S(t * 2 - .1 * q)) for q in range(4)]; p.update(kpL=0., kpR=0., al=1.)
        if a == 'seki': p.update(_kol(74 + 10 * w, 24, 48, 4)); p['hx'] = .05 * S(t); p['gy'] = 9 * S(t); p['ky'] = -5 * S(t); p['by'] = -10 * S(t); p['aLz'] += .06 * max(0, S(t + .5)) ; p['aRz'] += .06 * max(0, S(t)); [p.__setitem__(f'kuyruk{q}:z', -14 * S(t - .1 * q)) for q in range(5)]
        if a == 'tini': p.update(_kol(70 + 30 * w, 14, 24, 0)); [p.__setitem__(f'huni{s}{q}:y', sg * 14 * -S(t * m - .12 * q)) for s, sg in (('L', 1), ('R', -1)) for q in range(2)]; p['ez'] += .03 * w
        if a == 'komur': p['kLt'] = p['kRt'] = -80; ac = .5 + .5 * np.cos(2 * np.pi * t * m); p.update(_kol(24 + 30 * ac, 72, 14, 24 - 30 * ac)); p['ez'] += .01
        P.append(p)
    return P


def wave(ad):
    a = kim(ad); T = dict(okti=1.8, cit=1.4, seki=1.6, tini=2.0, komur=1.9)[a]; m = dict(okti=3, cit=4, seki=3, tini=3, komur=2)[a]; T += .5; n = round(T * FPS); B = taban(ad); yk = dict(okti=108, cit=88, seki=84, tini=92, komur=92)[a]; uc = dict(okti=150, cit=130, seki=128, tini=144, komur=156)[a]; g = 20; on = dict(okti=34, cit=22, seki=22, tini=16, komur=20)[a]
    H = y_(kRk=yk, kRi=on, kRd=6, kRy=0, kRb=1 - uc / yk) if a != 'okti' else y_(kRk=108, kRi=0, kRd=-26, kRy=0, kRo=26, kRb=1 - 130 / 108)
    P = anahtar([(0, B | y_(gy=0, by=0, bz=0, kRo=0, kRb=.3)), (.32, MUTLU | H | y_(gy=4, by=-7, bz=-4)), (T - .36, MUTLU | H | y_(gy=4, by=-7, bz=-4)), (T, B | y_(gy=0, by=0, bz=0, kRb=.3, kRo=0))], T, n)
    for i, p in enumerate(P):
        s = i / FPS; w = np.clip((s - .24) / .12, 0, 1) * np.clip((T - .30 - s) / .12, 0, 1); q = np.sin(2 * np.pi * m * (s - .28) / (T - .6)); p['kRs'] = w * g * q; p['kRb'] -= w * (13 if a != 'okti' else 24) * q / yk; p['kRk'] += w * 3 * q; p['ez'] = 1 + .012 * w * abs(q); p['by'] += 2 * w * q
        if a == 'okti':
            for j, f in ((3, .10), (4, .2)): p[f'head{j}R1:y'] = p[f'head{j}R2:y'] = 11 * w * np.sin(2 * np.pi * (m * (s - .28) / (T - .6) - f))
        if a == 'cit': p['kulakL:y'] = -10 * w * max(0, q); p['kulakR:y'] = 10 * w * max(0, -q); [p.__setitem__(f'kuyruk{x}:z', 7 * w * np.sin(2 * np.pi * (s * 1.6 - .1 * x))) for x in range(4)]
        if a == 'seki': [p.__setitem__(f'kuyruk{x}:z', -9 * w * np.sin(2 * np.pi * (m * (s - .28) / (T - .6) - .1 * x))) for x in range(5)]
        if a == 'tini': [p.__setitem__(f'huniL{x}:y', 13 * w * -q) for x in range(2)]
    return P


def sleep(ad):
    """oturup uyur: gövde yere iner, bacaklar öne uzanır"""
    a = kim(ad); T = dict(okti=4.8, cit=4.2, seki=4.6, tini=5.2, komur=5.0)[a]; n = round(T * FPS); P = []; ot = dict(okti=.235, cit=.17, seki=.22, tini=.12, komur=.145)[a]
    for i in range(n):
        t = i / n; b = .5 - .5 * np.cos(2 * np.pi * t); p = taban(ad); p.update(UYKU); p.update(otur=1, hz=-ot, hy=.05, ez=1 + .030 * (b - .4), gx=11 - 3 * b, bx=13 - 2.5 * b, by=8 + 1.5 * S(t - .1), kx=-6); p.update(_kol(24, 34 + 2 * b, 44, 34) if not ad.startswith('okti_uzun') else _kol(20, 48 + 2 * b, 62, 40))
        uz = dict(okti=.27 if ad != 'okti_uzun4' else .42, cit=.21, seki=.31, tini=.19, komur=.21)[a]
        for s in 'LR': p[f'a{s}y'] = -uz; p[f'a{s}p'] = -46; p[f'a{s}x'] = .05
        if a == 'okti':
            for j in range(7):
                for s, sg in (('L', 1), ('R', -1)): p[f'head{j}{s}0:y'] = sg * (10 if j > 2 else 2) + sg * 1.5 * b; p[f'head{j}{s}1:y'] = sg * (6 if j > 2 else 4)
        if a == 'cit': [p.__setitem__(f'kuyruk{q}:z', -20 - 1.5 * b) for q in range(4)]; p['kulakL:y'] = 14; p['kulakR:y'] = -14
        if a == 'seki': [p.__setitem__(f'kuyruk{q}:z', 13 + 1.5 * b) for q in range(5)]
        if a == 'tini': p.update({'huniL0:y': 16, 'huniL1:y': 14, 'huniR0:y': -20, 'huniR1:y': -16})
        if a == 'komur': p['kLt'] = p['kRt'] = 165; p.update(_kol(22, 30, 46, 40))
        P.append(p)
    return P


# ---- özgün hareketler (Astra bölüm 6)
def ozgun(ad, no):
    a = kim(ad); B = taban(ad); D = dict(ez=1., hz=0., hx=0., gx=0., gy=0., gz=0., bx=0., by=0., bz=0., kx=0., don=0.) | _kol(None, 0, None, None, 4, 0) | _ayak(); B = B | D
    Y = lambda on, ar, y1, y2: {f'head{j}{s}{q}:y': sg * -(on if j < 3 else ar) * (.5, .8, 1.)[q] for j in range(7) for s, sg in (('L', 1), ('R', -1)) for q in range(3)}
    if (a, no) == ('okti', 1):        # Mercan Yelpazesi: eğil, al, yelpaze aç, göğse götür
        T = 2.3; P = anahtar([(0, B | MERAK | y_(gx_=.0, gz_=-.14, bx=10) | Y(0, 0, 0, 0)), (.40, y_(hz=-.12, gx=30, bx=2, ez=.94) | SASKIN | y_(aw=.6, gz_=-.14) | _kol(18, 62, 10, 16) | Y(6, 6, 0, 0)), (.62, _kol(10, 66, 14, 20) | y_(hz=-.13, gx=33)), (.98, COK | y_(hz=.0, gx=-5, bx=-8, ez=1.05, gz_=-.02) | _kol(26, 74, 30, 34) | Y(34, 60, 0, 0)), (1.25, Y(30, 54, 0, 0)), (1.62, y_(ez=1., gx=0, bx=4) | MUTLU | y_(gz_=-.10, al=.4) | _kol(20, 46, 84, 34) | Y(4, 10, 0, 0)), (1.95, y_(bx=6)), (T, B | Y(0, 0, 0, 0))], T, round(T * FPS))
    elif (a, no) == ('okti', 2):      # Minik Gelgit: dalga soldan sağa bütün baş kollarından geçer
        T = 2.6; P = anahtar([(0, B), (.35, y_(by=8, gy=-3) | MUTLU | y_(gx_=.20)), (1.2, y_(by=0) | y_(gx_=0)), (1.9, y_(by=-8, gy=3) | COK | y_(gx_=-.20)), (T, B)], T, round(T * FPS)); sira = [(j, 'L') for j in (6, 5, 4, 3, 2, 1, 0)] + [(j, 'R') for j in range(7)]
        for i, p in enumerate(P):
            s = i / FPS
            for sd, t0_ in (('L', .30), ('R', 1.25)):          # dalga önce sol koldan, sonra sağ koldan geçer: omuz, dirsek, el
                w_ = [np.sin(np.pi * np.clip((s - t0_ - g_ * (1 if sd == 'R' else -1) * .12) / .95, 0, 1)) ** 2 for g_ in (0, 1, 2)]; p[f'k{sd}k'] += 62 * w_[0]; p[f'k{sd}b'] = .3 - .75 * w_[1]; p[f'k{sd}s'] = 34 * (w_[2] - .5 * w_[0]); p[f'k{sd}i'] = 10 * w_[0]
            q_ = np.sin(2 * np.pi * np.clip((s - .2) / 2.2, 0, 1)); p['hx'] = .05 * q_; p['gy'] = -7 * q_; p['ky'] = 4 * q_; p['ez'] = 1 + .03 * abs(q_)
            for m, (j, y) in enumerate(sira):
                for q in range(3): u = (s - .15 - m * .115 - q * .07) / .62; w = np.sin(np.pi * np.clip(u, 0, 1)) ** 2; p[f'head{j}{y}{q}:y'] = (-1 if y == 'L' else 1) * (56 if j > 2 else 40) * (.7, .8, .6)[q] * w
    elif (a, no) == ('cit', 1):       # Kozalak Tartısı
        T = 2.6; P = anahtar([(0, B | MERAK | y_(gx_=0, gz_=-.12, bx=8)), (.32, y_(hz=-.09, gx=26, ez=.94) | _kol(16, 60, 16, 12) | ODAK), (.62, y_(hz=0, gx=-2, bx=-2, ez=1.04) | _kol(34, 56, 40, 0) | MERAK | y_(gx_=0)), (T - .4, y_(ez=1., gx=0) | COK), (T, B)], T, round(T * FPS))
        for i, p in enumerate(P):
            s = i / FPS; w = np.clip((s - .62) / .15, 0, 1) * np.clip((1.95 - s) / .15, 0, 1); q = np.sin(2 * np.pi * (s - .62) * 1.5); p['kLi'] += 24 * w * q; p['kRi'] -= 24 * w * q; p['by'] += 14 * w * q; p['gy'] += 7 * w * q; p['hx'] -= .025 * w * q; p['gx_'] += .16 * w * q; v = np.clip((s - 1.75) / .7, 0, 1); [p.__setitem__(f'kuyruk{x}:z', 15 * np.sin(2 * np.pi * (v * 2 - .1 * x)) * np.sin(np.pi * v)) for x in range(4)]; p['kulakL:y'] = p['kulakR:y'] = 0; p['kulakL:y'] = -9 * w; p['kulakR:y'] = 9 * w
    elif (a, no) == ('cit', 2):       # Yaprak Pusulası
        T = 2.4; P = anahtar([(0, B | y_(**{'kulakL:z': 0, 'kulakL:y': 0, 'kulakR:y': 0, 'kulakR:z': 0})), (.15, MERAK | y_(gx_=.20, ez=1.02)), (.42, y_(bz=24, gz=10, by=5, **{'kulakL:z': -26, 'kulakL:y': -8}) | _kol(26, 24, 60, 30)), (.80, y_(bz=24, gz=10)), (.92, y_(gx_=-.20)), (1.16, y_(bz=-24, gz=-10, by=-5, **{'kulakR:z': 26, 'kulakR:y': 12, 'kulakL:z': 0, 'kulakL:y': 0})), (1.52, y_(bz=-24, gz=-10)), (1.85, COK | y_(bz=0, gz=0, by=0, ez=1.04, gx_=0, **{'kulakL:y': -12, 'kulakR:y': 12, 'kulakR:z': 0}) | _kol(48, 40, 60, 0)), (T, B | y_(**{'kulakL:y': 0, 'kulakR:y': 0}))], T, round(T * FPS)); goz_kirp(P, [round(.84 * FPS)])
    elif (a, no) == ('seki', 1):      # Yastık Yoklaması
        T = 2.2; P = anahtar([(0, B), (.28, MERAK | y_(gx_=.05, gz_=-.15, bx=14, gx=9, hx=-.055, gy=-5, aLz=.12, aLy=-.05, aLp=6) | y_(kLk=70, kLi=6, kLd=14, kRk=30, kRi=48, kRd=74, kRy=22, kRe=20)), (.52, KIS | y_(gz_=-.15, aLz=.02, aLy=-.16, aLp=26)), (.66, y_(aLz=.055, aLp=10)), (.82, y_(aLz=.02, aLp=26)), (1.08, SASKIN | y_(aLz=0, aLp=0, ez=1.03) | _kol(74, 30, 40, 0)), (1.45, COK | y_(hx=.02, gy=3, bx=-4, gx=0, ez=.97)), (1.7, y_(ez=1.02) | MUTLU), (T, B)], T, round(T * FPS)); [p.__setitem__(f'kuyruk{q}:z', 12 * np.sin(2 * np.pi * (i / FPS * 1.1 - .1 * q)) * np.sin(np.pi * i / len(P))) for i, p in enumerate(P) for q in range(5)]
    elif (a, no) == ('seki', 2):      # Kuyruk Virgülü: döner, kuyruk ucu kıvrılır, eller belde
        T = 2.7; KV = lambda *d: {f'kuyruk{q}:z': d[q] for q in range(5)}; KX = lambda *d: {f'kuyruk{q}:x': d[q] for q in range(5)}
        P = anahtar([(0, B | KV(0, 0, 0, 0, 0) | KX(0, 0, 0, 0, 0)), (.42, ODAK | y_(ez=.95, hz=-.04, don=0) | KV(12, 10, 8, 8, 8)), (1.02, COK | y_(ez=1.04, hz=0, don=-150, bx=-3, bz=22) | _kol(70, 0, 20, 0) | KV(-6, -14, -20, -26, -30) | KX(-10, -8, -6, 0, 0)), (1.55, GUL | y_(don=-150, bz=26, ez=1.) | KV(-2, -16, -26, -36, -44)), (2.05, MUTLU | y_(don=0, bz=0) | _kol(46, -12, 58, 44) | KV(4, 2, 0, -6, -10) | KX(0, 0, 0, 0, 0)), (2.45, y_(bx=-7, ez=1.02) | _kol(46, -12, 58, 44)), (T, B | KV(0, 0, 0, 0, 0))], T, round(T * FPS))
    elif (a, no) == ('tini', 1):      # Çifte Dinleme
        T = 2.8; H = lambda a1, b1, a2, b2: {'huniL0:z': a1, 'huniL1:y': b1, 'huniR0:z': a2, 'huniR1:y': b2}
        P = anahtar([(0, B | KIS | H(0, 0, 0, 0)), (.42, MERAK | y_(gx_=.20, bz=5, by=10, gz=3) | H(30, -30, 0, 0) | _kol(40, 20, 90, 30, yan='L')), (.95, y_(gx_=.18)), (1.15, SASKIN | y_(gx_=.18, bz=5, by=12) | H(30, -30, 26, 32) | _kol(26, 34, 84, 42)), (1.55, MUTLU | y_(bz=0, by=0, gz=0, gx_=0) | H(10, -10, -10, 10) | _kol(34, 0, 18, 10)), (T, B | H(0, 0, 0, 0))], T, round(T * FPS))
        for i, p in enumerate(P): s = i / FPS; w = np.clip((s - 1.5) / .2, 0, 1) * np.clip((T - .1 - s) / .3, 0, 1); q = np.sin(2 * np.pi * (s - 1.5) * 1.9); p['by'] += 10 * w * q; p['gy'] -= 4 * w * q; p['ez'] += .02 * w * abs(q); p['huniL1:y'] += 14 * w * q; p['huniR1:y'] += 14 * w * q
    elif (a, no) == ('tini', 2):      # Karın Melodisi: üç işaret sırayla parlar ('isik' film ve oyunda ışıma)
        T = 3.0; P = anahtar([(0, B | y_(isik=0)), (.35, MUTLU | y_(gz_=-.10, bx=8) | _kol(20, 30, 72, 44)), (.70, SASKIN | y_(aw=.55, gz_=-.10, ez=1.03)), (1.5, COK | y_(bx=-4)), (2.3, GUL), (2.7, MUTLU), (T, B)], T, round(T * FPS))
        for i, p in enumerate(P):
            s = i / FPS; p['isik'] = tuple(float(np.exp(-((s - .75 - .42 * j) / .20) ** 2) + np.exp(-((s - 2.15) / .22) ** 2)) for j in range(3)); w = np.sin(np.pi * np.clip((s - .5) / 2.1, 0, 1)); q = np.sin(2 * np.pi * s * 1.25); p['gy'] += 5 * w * q; p['by'] -= 6 * w * q; p['ez'] += .025 * w * np.sin(4 * np.pi * s * 1.25)
            for y, sg in (('L', 1), ('R', -1)): p[f'huni{y}0:y'] = 11 * w * np.sin(2 * np.pi * (s * 1.25 - .15)); p[f'huni{y}1:y'] = 13 * w * np.sin(2 * np.pi * (s * 1.25 - .3))
    elif (a, no) == ('komur', 1):     # Avuç Eleği: çömel, kaz, silkele, göster
        T = 2.9; P = anahtar([(0, B | ODAK | y_(gz_=-.12)), (.35, KIS | y_(hz=-.10, gx=34, bx=-4, ez=.95) | _kol(20, 52, 4, 8)), (.52, _kol(18, 46, 6, 12) | y_(hz=-.105, gx=35)), (.70, _kol(20, 58, 10, 8) | y_(hz=-.10, gx=33)), (.88, _kol(18, 46, 6, 12) | y_(hz=-.105, gx=35)), (1.18, MERAK | y_(gx_=0, gz_=-.10, hz=-.02, gx=4, bx=6, ez=1.02) | _kol(16, 78, 14, 16)), (1.80, y_(gx=2)), (2.05, SASKIN | y_(gz_=-.08)), (2.4, COK | y_(gx=-6, bx=-4, ez=1.04) | _kol(24, 92, 22, 10)), (T, B)], T, round(T * FPS))
        for i, p in enumerate(P): s = i / FPS; w = np.clip((s - 1.15) / .1, 0, 1) * np.clip((1.85 - s) / .1, 0, 1); q = np.sin(2 * np.pi * s * 5.5); p['kLy'] += 9 * w * q; p['kRy'] -= 9 * w * q; p['gz'] += 3 * w * q
    elif (a, no) == ('komur', 2):     # Burun Selamı
        T = 2.4; P = anahtar([(0, B), (.30, MERAK | y_(gx_=0, gz_=.08, bx=-14, gx=-4, ez=1.02)), (.85, y_(bx=-12)), (1.18, COK | y_(gx=20, bx=12, hz=-.03, ez=.97, gz_=0) | _kol(58, 44, 10, 0)), (1.55, y_(gx=20, bx=10)), (1.95, MUTLU | y_(gx=-2, bx=0, hz=0, ez=1.02) | _kol(30, 0, 22, 14)), (T, B | y_(ez=1.))], T, round(T * FPS))
        for i, p in enumerate(P): s = i / FPS; p['burun'] = float(np.sin(2 * np.pi * (s - .35) * 5) * np.sin(np.pi * np.clip((s - .35) / .45, 0, 1)))
        goz_kirp(P, [round(2.05 * FPS)])
    return P


AD = {'okti': ('Mercan Yelpazesi', 'Minik Gelgit'), 'cit': ('Kozalak Tartısı', 'Yaprak Pusulası'), 'seki': ('Yastık Yoklaması', 'Kuyruk Virgülü'), 'tini': ('Çifte Dinleme', 'Karın Melodisi'), 'komur': ('Avuç Eleği', 'Burun Selamı')}
def comel(ad):
    """koşu oyununda kayma: 0,83. saniyede en alçak, orada durur; sonra doğrulur"""
    a = kim(ad); B = taban(ad); T = 1.5; n = round(T * FPS); c = dict(okti=.17, cit=.17, seki=.13, tini=.12, komur=.13)[a]; e = dict(okti=30, cit=32, seki=36, tini=16, komur=30)[a]
    ks = [(0, B | y_(ez=1., hz=0., gx=0., bx=0.) | _ayak()), (.45, y_(hz=-c * .6, gx=e * .6, bx=-e * .3) | ODAK), (.83, y_(ez=.90, hz=-c, gx=e, bx=-e * .75) | ODAK | _kol(46, 34, 16, 0)), (1.05, y_(ez=.90, hz=-c, gx=e, bx=-e * .75)), (T, B | y_(ez=1., hz=0., gx=0., bx=0.))]
    return anahtar(ks, T, n)


DONGU = {'idle', 'walk', 'run', 'happy', 'sleep'}
def klip(ad, n): return dict(idle=idle, happy=happy, wave=wave, sleep=sleep, jump=zipla, squat=comel).get(n, lambda q: yuru(q, n) if n in ('walk', 'run') else ozgun(q, int(n[-1])))(ad)


# elde görünen küçük eşya: klip → [(tür, kemikler, başlangıç, bitiş)]  (filmde ve oyunda aynı an)
ESYA = {('okti', 'o1'): [('kabuk', ('elL', 'elR'), .60, 2.05)], ('cit', 'o1'): [('meyve', ('elL',), .34, 2.30), ('fistik', ('elR',), .34, 2.30)], ('komur', 'o1'): [('kehribar', ('elR',), 1.75, 2.70)]}
